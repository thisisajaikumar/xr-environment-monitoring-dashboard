// =============================================================================
// MeshCombinerProcessor.cs
// Place this file in: Assets/Editor/MeshCombiner/
// =============================================================================

using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace MeshCombinerTool
{
    // =========================================================================
    // Result / diagnostics DTO
    // =========================================================================

    /// <summary>
    /// Immutable-ish DTO returned by <see cref="MeshCombinerProcessor.Execute"/>.
    /// The UI layer reads this to populate the results panel; nothing in the
    /// processing layer depends on it after it is handed back.
    /// </summary>
    public class CombineResult
    {
        public bool Success;
        public int InputMeshCount;
        public int OutputObjectCount;
        public int EstimatedDrawCallReduction;

        public readonly List<string> Warnings = new List<string>();
        public readonly List<string> Log = new List<string>();

        internal void AddWarning(string msg) => Warnings.Add(msg);
        internal void AddLog(string msg) => Log.Add(msg);
    }

    // =========================================================================
    // Processor
    // =========================================================================

    /// <summary>
    /// Orchestrates the full mesh-combine pipeline:
    /// <list type="number">
    ///   <item>Validate settings and collect valid MeshFilters.</item>
    ///   <item>Optionally partition into spatial chunks.</item>
    ///   <item>For each group, classify submesh/material pairs and build one
    ///         combined mesh per material.</item>
    ///   <item>Create scene objects, optionally save assets, optionally save prefab.</item>
    ///   <item>Handle originals (disable / delete).</item>
    /// </list>
    ///
    /// This class contains zero UI code.  All progress/logging flows through
    /// <see cref="CombineResult"/> and Unity's built-in progress bar API.
    /// </summary>
    public class MeshCombinerProcessor
    {
        private readonly MeshCombinerSettings _settings;
        private CombineResult _result;

        public MeshCombinerProcessor(MeshCombinerSettings settings)
        {
            _settings = settings;
        }

        // ── Public entry point ────────────────────────────────────────────────

        /// <summary>Runs the full pipeline and returns a diagnostic result object.</summary>
        public CombineResult Execute()
        {
            _result = new CombineResult();

            // ── Validate ──────────────────────────────────────────────────────
            if (_settings.rootObject == null)
            {
                _result.AddWarning("Root object is null. Assign a GameObject and try again.");
                _result.Success = false;
                return _result;
            }

            // ── Collect ───────────────────────────────────────────────────────
            var allFilters = MeshCombinerUtility.CollectMeshFilters(
                _settings.rootObject, _settings.includeInactive);

            if (allFilters.Count == 0)
            {
                _result.AddWarning("No valid MeshFilters found beneath the root object.");
                _result.Success = false;
                return _result;
            }

            _result.InputMeshCount = allFilters.Count;
            _result.AddLog($"Collected {allFilters.Count} MeshFilter(s) for processing.");

            // ── Ensure save directories exist ─────────────────────────────────
            if (_settings.saveMeshAssets)
                MeshCombinerUtility.EnsureDirectory(_settings.meshAssetSavePath);

            if (_settings.generatePrefabs)
                MeshCombinerUtility.EnsureDirectory(_settings.prefabSavePath);

            // ── Create combined-root container ────────────────────────────────
            GameObject combinedRoot = null;
            if (_settings.keepHierarchyClean)
            {
                combinedRoot = new GameObject($"{_settings.rootObject.name}_Combined");
                Undo.RegisterCreatedObjectUndo(combinedRoot, "Mesh Combiner: Create Root");
                _result.AddLog($"Created hierarchy root '{combinedRoot.name}'.");
            }

            // ── Run pipeline ──────────────────────────────────────────────────
            try
            {
                if (_settings.useChunking)
                    RunChunkedPass(allFilters, combinedRoot);
                else
                    ProcessGroup(allFilters, combinedRoot, "Combined", Vector3.zero);

                HandleOriginals(allFilters);

                if (_settings.generatePrefabs && combinedRoot != null)
                    SavePrefab(combinedRoot);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                _result.EstimatedDrawCallReduction =
                    Mathf.Max(0, _result.InputMeshCount - _result.OutputObjectCount);

                _result.AddLog(
                    $"Complete. {_result.OutputObjectCount} combined object(s) created. " +
                    $"~{_result.EstimatedDrawCallReduction} fewer draw call(s).");

                _result.Success = true;
            }
            catch (System.Exception ex)
            {
                _result.AddWarning($"Unexpected exception: {ex.Message}\n{ex.StackTrace}");
                _result.Success = false;
                Debug.LogException(ex);
            }
            finally
            {
                // Always clear the progress bar, even on failure.
                EditorUtility.ClearProgressBar();
            }

            return _result;
        }

        // ── Chunked pass ──────────────────────────────────────────────────────

        private void RunChunkedPass(List<MeshFilter> filters, GameObject parent)
        {
            var chunks = ChunkProcessor.GroupIntoChunks(filters, _settings.chunkSize);
            int totalChunks = chunks.Count;
            int chunkIndex = 0;

            _result.AddLog(
                $"Chunk mode: {totalChunks} cell(s), size = {_settings.chunkSize} world units.");

            foreach (var kvp in chunks)
            {
                Vector3 key = kvp.Key;
                List<MeshFilter> chunkFilters = kvp.Value;
                string chunkName = MeshCombinerUtility.GetChunkName(key);

                EditorUtility.DisplayProgressBar(
                    "Mesh Combiner",
                    $"Processing {chunkName}  ({chunkIndex + 1} / {totalChunks})",
                    (float)chunkIndex / totalChunks);

                Vector3 pivot = _settings.useChunkCenterAsPivot
                    ? MeshCombinerUtility.GetChunkCenter(key, _settings.chunkSize)
                    : Vector3.zero;

                ProcessGroup(chunkFilters, parent, chunkName, pivot);
                chunkIndex++;
            }
        }

        // ── Group processing (one group = one chunk, or the whole scene) ──────

        /// <summary>
        /// Splits <paramref name="filters"/> into per-material buckets,
        /// builds a combined mesh for each bucket, and creates the scene objects.
        /// </summary>
        private void ProcessGroup(
            List<MeshFilter> filters,
            GameObject parent,
            string groupName,
            Vector3 pivot)
        {
            var materialGroups = BuildMaterialGroups(filters);

            if (materialGroups.Count == 0)
            {
                _result.AddWarning($"Group '{groupName}' produced no material buckets.");
                return;
            }

            // Create a container to keep the hierarchy clean.
            var container = new GameObject(groupName);
            Undo.RegisterCreatedObjectUndo(container, "Mesh Combiner: Create Group");
            container.transform.position = pivot;

            if (parent != null)
                container.transform.SetParent(parent.transform, worldPositionStays: true);

            foreach (var kvp in materialGroups)
            {
                Material mat = kvp.Key;
                var items = kvp.Value;

                string safeName = mat != null
                    ? MeshCombinerUtility.SanitizeName(mat.name)
                    : "NoMaterial";
                string objName = $"{groupName}_{safeName}";

                // ── Build mesh ────────────────────────────────────────────────
                Mesh combinedMesh = BuildCombinedMesh(items, pivot);
                if (combinedMesh == null)
                {
                    _result.AddWarning($"Mesh build failed for '{objName}'. Skipping.");
                    continue;
                }

                combinedMesh.name = $"{objName}_Mesh";

                // ── Optionally persist mesh asset ──────────────────────────────
                if (_settings.saveMeshAssets)
                    PersistMeshAsset(combinedMesh);

                // ── Create scene object ────────────────────────────────────────
                CreateCombinedObject(objName, combinedMesh, mat, container, pivot);
                _result.OutputObjectCount++;
            }
        }

        // ── Material grouping ─────────────────────────────────────────────────

        /// <summary>
        /// Iterates every submesh of every MeshFilter and bins each
        /// (filter, subMeshIndex) pair by the material assigned to that submesh
        /// slot.  This correctly handles multi-material objects where different
        /// submeshes use different materials.
        /// </summary>
        private static Dictionary<Material, List<(MeshFilter filter, int subMeshIndex)>>
            BuildMaterialGroups(List<MeshFilter> filters)
        {
            var groups =
                new Dictionary<Material, List<(MeshFilter, int)>>();

            foreach (var filter in filters)
            {
                if (filter == null || filter.sharedMesh == null) continue;

                var renderer = filter.GetComponent<MeshRenderer>();
                if (renderer == null) continue;

                Material[] materials = renderer.sharedMaterials;
                int subMeshCount =
                    Mathf.Min(filter.sharedMesh.subMeshCount, materials.Length);

                for (int i = 0; i < subMeshCount; i++)
                {
                    Material mat = (i < materials.Length) ? materials[i] : null;

                    if (!groups.TryGetValue(mat, out var bucket))
                    {
                        bucket = new List<(MeshFilter, int)>();
                        groups[mat] = bucket;
                    }

                    bucket.Add((filter, i));
                }
            }

            return groups;
        }

        // ── Mesh building ─────────────────────────────────────────────────────

        /// <summary>
        /// Builds a single merged <see cref="Mesh"/> from a list of
        /// (MeshFilter, subMeshIndex) pairs.
        ///
        /// Key decisions:
        /// <list type="bullet">
        ///   <item>
        ///     <see cref="UnityEngine.Rendering.IndexFormat.UInt32"/> is used so
        ///     the combined mesh can exceed 65 535 vertices without overflow.
        ///   </item>
        ///   <item>
        ///     <c>localToWorldMatrix</c> is baked so every vertex lands at its
        ///     correct world position after combining.
        ///   </item>
        ///   <item>
        ///     When a non-zero <paramref name="pivot"/> is supplied the matrix is
        ///     pre-multiplied by a translation so the pivot becomes the local
        ///     origin of the resulting mesh.
        ///   </item>
        ///   <item>
        ///     <c>mergeSubMeshes: true</c> fuses all entries into a single
        ///     submesh so the combined object needs only one draw call.
        ///   </item>
        /// </list>
        /// </summary>
        private static Mesh BuildCombinedMesh(
            List<(MeshFilter filter, int subMeshIndex)> items,
            Vector3 pivot)
        {
            if (items == null || items.Count == 0) return null;

            var instances = new CombineInstance[items.Count];

            for (int i = 0; i < items.Count; i++)
            {
                var (filter, subMeshIndex) = items[i];

                // Bake the full world-space transform of the source object.
                Matrix4x4 matrix = filter.transform.localToWorldMatrix;

                // Offset vertices so that 'pivot' becomes the local origin.
                if (pivot != Vector3.zero)
                    matrix = Matrix4x4.Translate(-pivot) * matrix;

                instances[i] = new CombineInstance
                {
                    mesh = filter.sharedMesh,
                    subMeshIndex = subMeshIndex,
                    transform = matrix
                };
            }

            var mesh = new Mesh
            {
                // UInt32 avoids the 65 535-vertex limit on large combined meshes.
                indexFormat = UnityEngine.Rendering.IndexFormat.UInt32
            };

            // mergeSubMeshes = true  → one submesh, one draw call.
            // useMatrices    = true  → apply the baked transforms above.
            mesh.CombineMeshes(instances, mergeSubMeshes: true, useMatrices: true);
            mesh.RecalculateBounds();

            // Optimize() reorders vertices/indices for better GPU cache performance.
            mesh.Optimize();

            return mesh;
        }

        // ── Scene-object creation ─────────────────────────────────────────────

        private void CreateCombinedObject(
            string name,
            Mesh mesh,
            Material material,
            GameObject parent,
            Vector3 position)
        {
            var go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, "Mesh Combiner: Create Object");

            go.transform.SetParent(parent.transform, worldPositionStays: false);
            go.transform.position = position;

            // Mark static so Unity can include this in static batching / lightmaps.
            go.isStatic = true;

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;

            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;

            if (_settings.generateColliders)
            {
                var col = go.AddComponent<MeshCollider>();
                col.sharedMesh = mesh;
            }
        }

        // ── Asset persistence ─────────────────────────────────────────────────

        private void PersistMeshAsset(Mesh mesh)
        {
            string path = AssetDatabase.GenerateUniqueAssetPath(
                $"{_settings.meshAssetSavePath}/{mesh.name}.asset");

            AssetDatabase.CreateAsset(mesh, path);
            _result.AddLog($"Saved mesh asset: {path}");
        }

        private void SavePrefab(GameObject go)
        {
            string path = AssetDatabase.GenerateUniqueAssetPath(
                $"{_settings.prefabSavePath}/{go.name}.prefab");

            PrefabUtility.SaveAsPrefabAssetAndConnect(
                go, path, InteractionMode.AutomatedAction);

            _result.AddLog($"Saved prefab: {path}");
        }

        // ── Handle originals ──────────────────────────────────────────────────

        /// <summary>
        /// Either disables or destroys each original source object, depending on
        /// settings.  All operations are registered with the Undo system.
        /// </summary>
        private void HandleOriginals(List<MeshFilter> filters)
        {
            if (!_settings.deleteOriginals && !_settings.disableOriginals) return;

            foreach (var filter in filters)
            {
                if (filter == null || filter.gameObject == null) continue;

                if (_settings.deleteOriginals)
                {
                    Undo.DestroyObjectImmediate(filter.gameObject);
                }
                else // disableOriginals
                {
                    Undo.RecordObject(filter.gameObject, "Mesh Combiner: Disable Original");
                    filter.gameObject.SetActive(false);
                }
            }

            string action = _settings.deleteOriginals ? "Deleted" : "Disabled";
            _result.AddLog($"{action} {filters.Count} original object(s).");
        }
    }
}