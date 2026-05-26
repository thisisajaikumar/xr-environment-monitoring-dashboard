// =============================================================================
// MeshCombinerSettings.cs
// Place this file in: Assets/Editor/MeshCombiner/
// =============================================================================

using UnityEngine;

namespace MeshCombinerTool
{
    /// <summary>
    /// Plain data class that stores all user-configurable options for a mesh
    /// combine operation. Decoupled from both the UI and the processing logic
    /// so settings can be serialised, cloned, or extended without touching
    /// either of those layers.
    /// </summary>
    [System.Serializable]
    public class MeshCombinerSettings
    {
        // ── Core ────────────────────────────────────────────────────────────

        /// <summary>The root whose entire child hierarchy will be processed.</summary>
        public GameObject rootObject;

        /// <summary>
        /// When true, inactive GameObjects (and their disabled renderers) are
        /// included in the combine pass.
        /// </summary>
        public bool includeInactive = false;

        /// <summary>
        /// Parent all generated combined objects under a single root GameObject
        /// to keep the hierarchy tidy.
        /// </summary>
        public bool keepHierarchyClean = true;

        /// <summary>Add a MeshCollider component to every combined object.</summary>
        public bool generateColliders = false;

        // ── Post-combine behaviour ───────────────────────────────────────────

        /// <summary>Deactivate the original source GameObjects after combining.</summary>
        public bool disableOriginals = true;

        /// <summary>
        /// Permanently destroy the original source GameObjects after combining.
        /// When true this overrides <see cref="disableOriginals"/>.
        /// </summary>
        public bool deleteOriginals = false;

        // ── Spatial Chunking ─────────────────────────────────────────────────

        /// <summary>
        /// Partition meshes into spatial grid cells before combining.
        /// Each cell produces its own set of combined objects, improving
        /// frustum culling efficiency for large environments.
        /// </summary>
        public bool useChunking = false;

        /// <summary>World-space side length of each cubic chunk cell.</summary>
        public float chunkSize = 50f;

        /// <summary>
        /// When true the pivot of each combined mesh is placed at the centre of
        /// its chunk cell. When false the world origin (0,0,0) is used.
        /// </summary>
        public bool useChunkCenterAsPivot = true;

        // ── Asset Saving ─────────────────────────────────────────────────────

        /// <summary>Persist combined Mesh objects as .asset files on disk.</summary>
        public bool saveMeshAssets = false;

        /// <summary>Project-relative folder path for saved mesh assets.</summary>
        public string meshAssetSavePath = "Assets/_Doggo Island/Meshes/CombinedMeshes";

        /// <summary>
        /// Save the combined-root GameObject (or chunk containers) as a Prefab
        /// asset so the result can be instantiated and managed separately.
        /// </summary>
        public bool generatePrefabs = false;

        /// <summary>Project-relative folder path for saved prefab assets.</summary>
        public string prefabSavePath = "Assets/_Doggo Island/Prefab/CombinedPrefabs";
    }
}