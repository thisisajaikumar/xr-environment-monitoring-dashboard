// =============================================================================
// ChunkProcessor.cs
// Place this file in: Assets/Editor/MeshCombiner/
// =============================================================================

using System.Collections.Generic;
using UnityEngine;

namespace MeshCombinerTool
{
    /// <summary>
    /// Responsible solely for partitioning a flat list of MeshFilters into
    /// spatial grid cells.  The processor calls this when chunking is enabled
    /// and then iterates the resulting dictionary to combine each cell
    /// independently.
    ///
    /// Keeping this in its own class means spatial strategies (e.g. octree,
    /// camera-frustum based) can be swapped in later without touching the
    /// main processor.
    /// </summary>
    public static class ChunkProcessor
    {
        /// <summary>
        /// Distributes <paramref name="filters"/> into a dictionary keyed by
        /// their integer grid cell.  Filters whose <c>transform.position</c>
        /// falls inside the same cell share a key.
        ///
        /// The key is the raw integer floor-vector returned by
        /// <see cref="MeshCombinerUtility.GetChunkKey"/>; multiply by
        /// <paramref name="chunkSize"/> (and optionally add half a cell) to
        /// recover world-space coordinates.
        /// </summary>
        /// <param name="filters">Pre-validated list with no null entries.</param>
        /// <param name="chunkSize">World-space side length of each cubic cell.</param>
        public static Dictionary<Vector3, List<MeshFilter>> GroupIntoChunks(
            IEnumerable<MeshFilter> filters,
            float chunkSize)
        {
            var chunks = new Dictionary<Vector3, List<MeshFilter>>();

            foreach (var filter in filters)
            {
                if (filter == null) continue;

                var key = MeshCombinerUtility.GetChunkKey(filter.transform.position, chunkSize);

                if (!chunks.TryGetValue(key, out var bucket))
                {
                    bucket = new List<MeshFilter>();
                    chunks[key] = bucket;
                }

                bucket.Add(filter);
            }

            return chunks;
        }
    }
}