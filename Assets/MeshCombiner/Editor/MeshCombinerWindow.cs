// =============================================================================
// MeshCombinerWindow.cs
// Place this file in: Assets/Editor/MeshCombiner/
//
// Open via:  Tools ▶ Mesh Combiner
// =============================================================================

using UnityEngine;
using UnityEditor;

namespace MeshCombinerTool
{
    /// <summary>
    /// EditorWindow that surfaces all <see cref="MeshCombinerSettings"/> options
    /// to the artist and drives a single <see cref="MeshCombinerProcessor"/> run.
    ///
    /// This class is deliberately thin: it owns the settings object and the last
    /// result, but contains no mesh or asset logic whatsoever.  All layout is
    /// done with <c>EditorGUILayout</c> so the window resizes naturally.
    /// </summary>
    public class MeshCombinerWindow : EditorWindow
    {
        // ── State ─────────────────────────────────────────────────────────────

        // Settings are kept as a member so values survive domain-reloads when
        // the window is docked (Unity serialises EditorWindow fields).
        [SerializeField] private MeshCombinerSettings _settings = new MeshCombinerSettings();

        private Vector2 _mainScrollPos;
        private Vector2 _logScrollPos;

        // Foldout states
        private bool _showChunking = false;
        private bool _showSave     = false;
        private bool _showResults  = false;

        private CombineResult _lastResult;

        // Cached style – built lazily because GUIStyle cannot be constructed in
        // a field initialiser (GUI system is not ready at that point).
        private GUIStyle _headerStyle;

        // ── Menu item ─────────────────────────────────────────────────────────

        [MenuItem("Tools/Mesh Combiner")]
        public static void OpenWindow()
        {
            var window = GetWindow<MeshCombinerWindow>("Mesh Combiner");
            window.minSize = new Vector2(390, 480);
            window.Show();
        }

        // ── OnGUI ─────────────────────────────────────────────────────────────

        private void OnGUI()
        {
            EnsureStyles();

            _mainScrollPos = EditorGUILayout.BeginScrollView(_mainScrollPos);

            DrawHeader();
            GUILayout.Space(6);

            DrawRootSection();
            GUILayout.Space(4);
            DrawCoreOptions();
            GUILayout.Space(4);
            DrawAfterCombineOptions();
            GUILayout.Space(4);
            DrawChunkingSection();
            GUILayout.Space(4);
            DrawSaveSection();
            GUILayout.Space(14);

            DrawCombineButton();

            if (_lastResult != null)
            {
                GUILayout.Space(10);
                DrawResultsSection();
            }

            EditorGUILayout.EndScrollView();
        }

        // ── Section renderers ─────────────────────────────────────────────────

        private void DrawHeader()
        {
            EditorGUILayout.LabelField("⬡  Mesh Combiner", _headerStyle);
            EditorGUILayout.HelpBox(
                "Merges child MeshFilters by shared material to reduce draw calls. " +
                "Designed for static geometry (environments, props, terrain details).",
                MessageType.Info);
        }

        // ─────────────────────────────────────────────────────────────────────

        private void DrawRootSection()
        {
            DrawSectionLabel("Root Object");

            _settings.rootObject = (GameObject)EditorGUILayout.ObjectField(
                new GUIContent("Root GameObject",
                    "The parent whose entire child hierarchy will be processed."),
                _settings.rootObject, typeof(GameObject), allowSceneObjects: true);

            if (_settings.rootObject != null)
            {
                int total = _settings.rootObject
                    .GetComponentsInChildren<MeshFilter>(_settings.includeInactive)
                    .Length;

                string activeNote = _settings.includeInactive ? "(including inactive)" : "(active only)";
                EditorGUILayout.HelpBox(
                    $"  {total} MeshFilter(s) found {activeNote}.",
                    MessageType.None);
            }
        }

        // ─────────────────────────────────────────────────────────────────────

        private void DrawCoreOptions()
        {
            DrawSectionLabel("Options");

            _settings.includeInactive = EditorGUILayout.Toggle(
                new GUIContent("Include Inactive",
                    "Also process GameObjects / renderers that are currently disabled."),
                _settings.includeInactive);

            _settings.keepHierarchyClean = EditorGUILayout.Toggle(
                new GUIContent("Keep Hierarchy Clean",
                    "Parent all combined objects under a single new root GameObject."),
                _settings.keepHierarchyClean);

            _settings.generateColliders = EditorGUILayout.Toggle(
                new GUIContent("Generate MeshColliders",
                    "Attach a MeshCollider to every combined object after combining."),
                _settings.generateColliders);
        }

        // ─────────────────────────────────────────────────────────────────────

        private void DrawAfterCombineOptions()
        {
            DrawSectionLabel("After Combining");

            // Read both current values first to detect changes cleanly.
            bool disableToggle = EditorGUILayout.Toggle(
                new GUIContent("Disable Originals",
                    "Deactivate the original source GameObjects after combining."),
                _settings.disableOriginals);

            bool deleteToggle = EditorGUILayout.Toggle(
                new GUIContent("Delete Originals",
                    "Permanently destroy original source objects. Overrides Disable."),
                _settings.deleteOriginals);

            // Mutual-exclusion: delete takes priority.
            if (deleteToggle)
            {
                _settings.deleteOriginals  = true;
                _settings.disableOriginals = false;
            }
            else
            {
                _settings.deleteOriginals  = false;
                _settings.disableOriginals = disableToggle;
            }

            if (_settings.deleteOriginals)
                EditorGUILayout.HelpBox(
                    "⚠  Original objects will be permanently deleted (undo-able in-session).",
                    MessageType.Warning);
        }

        // ─────────────────────────────────────────────────────────────────────

        private void DrawChunkingSection()
        {
            _showChunking = DrawFoldout(_showChunking, "Chunk-Based Combining");
            if (!_showChunking) return;

            using (new EditorGUI.IndentLevelScope())
            {
                _settings.useChunking = EditorGUILayout.Toggle(
                    new GUIContent("Enable Chunking",
                        "Partition meshes into a spatial grid before combining. " +
                        "Each cell produces its own combined object set, improving " +
                        "frustum culling for large open environments."),
                    _settings.useChunking);

                if (_settings.useChunking)
                {
                    _settings.chunkSize = EditorGUILayout.FloatField(
                        new GUIContent("Chunk Size (world units)",
                            "The side length of each cubic spatial cell."),
                        _settings.chunkSize);

                    // Clamp to a sensible minimum to avoid degenerate cells.
                    _settings.chunkSize = Mathf.Max(1f, _settings.chunkSize);

                    _settings.useChunkCenterAsPivot = EditorGUILayout.Toggle(
                        new GUIContent("Chunk Centre Pivot",
                            "Place each combined mesh's pivot at the centre of its " +
                            "chunk cell rather than at the world origin."),
                        _settings.useChunkCenterAsPivot);
                }
            }
        }

        // ─────────────────────────────────────────────────────────────────────

        private void DrawSaveSection()
        {
            _showSave = DrawFoldout(_showSave, "Save Assets to Disk");
            if (!_showSave) return;

            using (new EditorGUI.IndentLevelScope())
            {
                // ── Mesh assets ────────────────────────────────────────────────
                _settings.saveMeshAssets = EditorGUILayout.Toggle(
                    new GUIContent("Save Mesh Assets",
                        "Write each combined Mesh as a .asset file so it persists " +
                        "across domain reloads and can be referenced from other scenes."),
                    _settings.saveMeshAssets);

                if (_settings.saveMeshAssets)
                {
                    _settings.meshAssetSavePath = EditorGUILayout.TextField(
                        new GUIContent("Mesh Path", "Project-relative folder (will be created if absent)."),
                        _settings.meshAssetSavePath);

                    if (GUILayout.Button("Browse…", GUILayout.Width(72)))
                    {
                        string chosen = EditorUtility.OpenFolderPanel(
                            "Select Mesh Save Folder", "Assets", "");
                        if (!string.IsNullOrEmpty(chosen))
                            _settings.meshAssetSavePath = FileUtil.GetProjectRelativePath(chosen);
                    }
                }

                GUILayout.Space(4);

                // ── Prefabs ────────────────────────────────────────────────────
                _settings.generatePrefabs = EditorGUILayout.Toggle(
                    new GUIContent("Generate Prefab",
                        "Save the combined hierarchy root as a Prefab asset."),
                    _settings.generatePrefabs);

                if (_settings.generatePrefabs)
                {
                    _settings.prefabSavePath = EditorGUILayout.TextField(
                        new GUIContent("Prefab Path", "Project-relative folder (will be created if absent)."),
                        _settings.prefabSavePath);

                    if (GUILayout.Button("Browse…", GUILayout.Width(72)))
                    {
                        string chosen = EditorUtility.OpenFolderPanel(
                            "Select Prefab Save Folder", "Assets", "");
                        if (!string.IsNullOrEmpty(chosen))
                            _settings.prefabSavePath = FileUtil.GetProjectRelativePath(chosen);
                    }

                    if (!_settings.keepHierarchyClean)
                        EditorGUILayout.HelpBox(
                            "Enable 'Keep Hierarchy Clean' to ensure a single root " +
                            "exists to save as a Prefab.",
                            MessageType.Warning);
                }
            }
        }

        // ─────────────────────────────────────────────────────────────────────

        private void DrawCombineButton()
        {
            bool canRun = _settings.rootObject != null;

            using (new EditorGUI.DisabledScope(!canRun))
            {
                Color prev = GUI.backgroundColor;
                GUI.backgroundColor = canRun
                    ? new Color(0.35f, 0.85f, 0.45f)
                    : prev;

                if (GUILayout.Button("  ▶  Combine Meshes", GUILayout.Height(38)))
                    RunCombine();

                GUI.backgroundColor = prev;
            }

            if (!canRun)
                EditorGUILayout.HelpBox(
                    "Assign a Root GameObject above to enable combining.",
                    MessageType.Warning);
        }

        // ─────────────────────────────────────────────────────────────────────

        private void DrawResultsSection()
        {
            _showResults = DrawFoldout(_showResults, "Last Operation Results");
            if (!_showResults) return;

            var r = _lastResult;

            using (new EditorGUI.IndentLevelScope())
            {
                // Summary row
                string statusIcon = r.Success ? "✔" : "✖";
                EditorGUILayout.LabelField($"Status",     $"{statusIcon}  {(r.Success ? "Success" : "Failed")}");
                EditorGUILayout.LabelField("Input Meshes",        r.InputMeshCount.ToString());
                EditorGUILayout.LabelField("Combined Objects",    r.OutputObjectCount.ToString());
                EditorGUILayout.LabelField("Est. Draw-Call Δ",   $"−{r.EstimatedDrawCallReduction}");

                // Warnings
                if (r.Warnings.Count > 0)
                {
                    GUILayout.Space(4);
                    foreach (string w in r.Warnings)
                        EditorGUILayout.HelpBox(w, MessageType.Warning);
                }

                // Log
                if (r.Log.Count > 0)
                {
                    GUILayout.Space(4);
                    EditorGUILayout.LabelField("Log", EditorStyles.boldLabel);
                    _logScrollPos = EditorGUILayout.BeginScrollView(
                        _logScrollPos, GUILayout.MaxHeight(110));

                    foreach (string entry in r.Log)
                        EditorGUILayout.LabelField(entry, EditorStyles.miniLabel);

                    EditorGUILayout.EndScrollView();
                }
            }
        }

        // ── Combine execution ─────────────────────────────────────────────────

        private void RunCombine()
        {
            if (_settings.rootObject == null)
            {
                EditorUtility.DisplayDialog(
                    "Mesh Combiner",
                    "Please assign a Root GameObject before combining.",
                    "OK");
                return;
            }

            // Build a friendly confirmation message.
            string afterNote = _settings.deleteOriginals
                ? "\n\n⚠  Original objects will be permanently DELETED."
                : _settings.disableOriginals
                    ? "\nOriginal objects will be deactivated."
                    : "";

            bool confirmed = EditorUtility.DisplayDialog(
                "Mesh Combiner",
                $"Combine all meshes under '{_settings.rootObject.name}'?{afterNote}",
                "Combine", "Cancel");

            if (!confirmed) return;

            var processor = new MeshCombinerProcessor(_settings);
            _lastResult   = processor.Execute();
            _showResults  = true;

            if (_lastResult.Success)
            {
                Debug.Log(
                    $"[MeshCombiner] ✔ Combined {_lastResult.InputMeshCount} mesh(es) → " +
                    $"{_lastResult.OutputObjectCount} object(s). " +
                    $"~{_lastResult.EstimatedDrawCallReduction} fewer draw call(s).");
            }
            else
            {
                Debug.LogWarning(
                    "[MeshCombiner] ✖ Operation failed. See the Results panel for details.");
            }

            // Force repaint so the results section appears immediately.
            Repaint();
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        private void EnsureStyles()
        {
            if (_headerStyle != null) return;

            _headerStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize  = 14,
                alignment = TextAnchor.MiddleLeft
            };
        }

        /// <summary>
        /// Draws a labelled section divider (bold mini-label with a separator line).
        /// </summary>
        private static void DrawSectionLabel(string label)
        {
            GUILayout.Space(2);
            EditorGUILayout.LabelField(label, EditorStyles.boldLabel);
            // Thin horizontal rule
            Rect r = EditorGUILayout.GetControlRect(false, 1);
            EditorGUI.DrawRect(r, new Color(0.4f, 0.4f, 0.4f, 0.6f));
            GUILayout.Space(2);
        }

        /// <summary>Draws a foldout header and returns the new open/closed state.</summary>
        private static bool DrawFoldout(bool state, string label)
        {
            GUILayout.Space(2);
            return EditorGUILayout.Foldout(state, label, toggleOnLabelClick: true,
                EditorStyles.foldoutHeader);
        }
    }
}
