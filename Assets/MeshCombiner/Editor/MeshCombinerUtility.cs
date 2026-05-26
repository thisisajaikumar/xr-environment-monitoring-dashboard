// =============================================================================
// MeshCombinerUtility.cs
// Place this file in: Assets/Editor/MeshCombiner/
// =============================================================================

using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEditor;

namespace MeshCombinerTool
{
    /// <summary>
    /// Stateless helper methods used across the combiner pipeline.
    /// Centralising these here makes both the processor and the chunk logic
    /// easier to read and keeps the SRP intact.
    /// </summary>
    public static class MeshCombinerUtility
    {
        // ── Mesh Collection ──────────────────────────────────────────────────

        /// <summary>
        /// Returns every MeshFilter beneath <paramref name="root"/> that has:
        /// <list type="bullet">
        ///   <item>a non-null shared mesh,</item>
        ///   <item>a sibling MeshRenderer, and</item>
        ///   <item>an enabled renderer (unless <paramref name="includeInactive"/> is true).</item>
        /// </list>
        /// SkinnedMeshRenderers are intentionally ignored.
        /// </summary>
        public static List<MeshFilter> CollectMeshFilters(
            GameObject root,
            bool includeInactive)
        {
            if (root == null) return new List<MeshFilter>();

            var candidates = root.GetComponentsInChildren<MeshFilter>(includeInactive);
            var result     = new List<MeshFilter>(candidates.Length);

            foreach (var filter in candidates)
            {
                if (filter == null || filter.sharedMesh == null) continue;

                var renderer = filter.GetComponent<MeshRenderer>();
                if (renderer == null)                               continue;
                if (!includeInactive && !renderer.enabled)          continue;

                result.Add(filter);
            }

            return result;
        }

        // ── Spatial Chunking Helpers ─────────────────────────────────────────

        /// <summary>
        /// Returns the integer grid key for a world-space position.
        /// Each component is floored so that all points inside the same cell
        /// map to the same key vector.
        /// </summary>
        public static Vector3 GetChunkKey(Vector3 worldPosition, float chunkSize)
        {
            return new Vector3(
                Mathf.Floor(worldPosition.x / chunkSize),
                Mathf.Floor(worldPosition.y / chunkSize),
                Mathf.Floor(worldPosition.z / chunkSize));
        }

        /// <summary>
        /// Returns the world-space centre of the chunk identified by
        /// <paramref name="chunkKey"/> (as produced by <see cref="GetChunkKey"/>).
        /// </summary>
        public static Vector3 GetChunkCenter(Vector3 chunkKey, float chunkSize)
        {
            // Add 0.5 so we land in the middle of the cell, not its corner.
            return (chunkKey + Vector3.one * 0.5f) * chunkSize;
        }

        /// <summary>Returns a deterministic, human-readable name for a chunk key.</summary>
        public static string GetChunkName(Vector3 chunkKey)
        {
            return $"Chunk_{(int)chunkKey.x}_{(int)chunkKey.y}_{(int)chunkKey.z}";
        }

        // ── Naming ───────────────────────────────────────────────────────────

        /// <summary>
        /// Strips characters that are illegal in file/asset names so that the
        /// result can be used safely as an AssetDatabase path segment.
        /// </summary>
        public static string SanitizeName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "Unnamed";

            var invalid = System.IO.Path.GetInvalidFileNameChars();
            var sb      = new StringBuilder(name.Length);

            foreach (char c in name)
                sb.Append(System.Array.IndexOf(invalid, c) >= 0 ? '_' : c);

            return sb.ToString();
        }

        // ── File System ──────────────────────────────────────────────────────

        /// <summary>
        /// Creates <paramref name="path"/> on disk (including any missing parent
        /// directories) and refreshes the AssetDatabase so Unity picks up the
        /// new folder immediately.
        /// </summary>
        public static void EnsureDirectory(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            if (System.IO.Directory.Exists(path)) return;

            System.IO.Directory.CreateDirectory(path);
            AssetDatabase.Refresh();
        }
    }
}
