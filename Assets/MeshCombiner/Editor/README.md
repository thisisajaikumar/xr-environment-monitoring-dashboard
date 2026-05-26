# Mesh Combiner Tool for Unity 6+

A production-ready, editor-only mesh combining tool that reduces draw calls in
static environments by merging child MeshFilters grouped by shared material.

---

## Quick Start

1. Copy the `Editor/` folder into your Unity project at any path under `Assets/`
   (e.g. `Assets/Tools/MeshCombiner/Editor/`).
2. Unity will automatically compile the scripts — no assembly definition required.
3. Open the tool via **Tools ▶ Mesh Combiner**.
4. Drag a root GameObject into the **Root GameObject** slot.
5. Configure options and click **Combine Meshes**.

> **Unity version:** 6.0 (6000.0) or newer. The scripts use no deprecated APIs
> and are compatible with the Built-in, URP, and HDRP render pipelines.

---

## File Structure

```
Editor/
├── MeshCombinerSettings.cs    # Data-only: all user-configurable options
├── MeshCombinerUtility.cs     # Static helpers: collection, naming, file I/O
├── ChunkProcessor.cs          # Spatial grid partitioner
├── MeshCombinerProcessor.cs   # Core pipeline + CombineResult DTO
└── MeshCombinerWindow.cs      # EditorWindow UI
```

---

## Feature Overview

| Feature | Details |
|---|---|
| Material-grouped combining | One draw call per unique material across all children |
| Multi-material objects | Each submesh/material pair binned independently |
| Transform baking | `localToWorldMatrix` baked so world positions are exact |
| UInt32 index format | Combined meshes support >65 535 vertices |
| Include inactive toggle | Opt-in to process disabled GameObjects |
| Disable / delete originals | Deactivate or permanently remove source objects |
| MeshCollider generation | Attach physics colliders to every combined object |
| Hierarchy grouping | All output parented under a single named root |
| Chunk-based combining | Spatial grid cells for better GPU frustum culling |
| Configurable chunk size | World-unit cell side length (default 50) |
| Chunk-centre pivot | Pivot at cell centre or world origin |
| Save mesh assets | `.asset` files via `AssetDatabase.CreateAsset` |
| Generate prefabs | Save combined root as a Prefab |
| Progress bar | `EditorUtility.DisplayProgressBar` for chunked operations |
| Full Undo support | All scene mutations registered with `Undo` |
| Results panel | Input count, output count, estimated draw-call reduction |

### Explicit exclusions (by design)

- **SkinnedMeshRenderer** — not supported; skeletal meshes must stay separate.
- **Runtime logic** — zero runtime overhead; all code lives under `Editor/`.
- **Texture atlasing** — out of scope for this version; safe to add later.

---

## Architecture

The tool follows a strict separation of concerns:

```
MeshCombinerWindow          (UI layer)
    │  owns
    ▼
MeshCombinerSettings        (plain data — no Unity API calls)
    │  passed to
    ▼
MeshCombinerProcessor       (processing layer — no GUI API calls)
    │  uses
    ├── MeshCombinerUtility (stateless helpers)
    └── ChunkProcessor      (stateless spatial partitioner)
    │  returns
    ▼
CombineResult               (diagnostic DTO — read by UI)
```

### Key design decisions

**`BuildMaterialGroups`** iterates every submesh of every MeshFilter and bins
each `(filter, subMeshIndex)` pair by its assigned material.  This correctly
handles multi-material objects where different submeshes use different materials.

**`BuildCombinedMesh`** calls `CombineMeshes` with `mergeSubMeshes: true`.
Because all items in a bucket share the same material, merging into a single
submesh is correct and yields exactly one draw call per combined object.

**Pivot handling** — when chunking, the pivot is either the chunk's world-centre
or the world origin.  The pivot is subtracted from each source object's
`localToWorldMatrix` before passing it to `CombineInstance.transform`, so all
vertices end up relative to the pivot in local space.

---

## Lightmapping & Static Batching Notes

- Combined objects are marked `isStatic = true` automatically.
- UV2 channels are **not** modified; Unity's lightmap UV generation (via
  **Generate Lightmap UVs** on mesh import or `Unwrapping.GenerateSecondaryUVSet`)
  will need to be re-run on the combined meshes if you use baked lighting.
- Save combined meshes as assets (`Save Mesh Assets` option) before baking so
  the Lighting window can reference stable asset GUIDs.

---

## Extending the Tool

### Add a new option

1. Add the field to `MeshCombinerSettings.cs`.
2. Expose it in `MeshCombinerWindow.cs` (`DrawCoreOptions` or a new section).
3. Read it in `MeshCombinerProcessor.cs`.

### Swap the spatial strategy

`ChunkProcessor.GroupIntoChunks` returns a
`Dictionary<Vector3, List<MeshFilter>>`.  Replace or supplement it with any
strategy (octree, visibility-set, manually-defined zones) that produces the same
type.

### Add texture atlasing

After `BuildCombinedMesh` returns, remap UVs and replace material references
before calling `PersistMeshAsset`.  The processor is structured so this can be
inserted without restructuring the rest of the pipeline.

### Integration with Addressables / LOD

Call the tool programmatically from another editor script:

```csharp
var settings = new MeshCombinerSettings
{
    rootObject      = myRoot,
    saveMeshAssets  = true,
    meshAssetSavePath = "Assets/LOD/Combined"
};
var result = new MeshCombinerProcessor(settings).Execute();
Debug.Log($"Combined {result.InputMeshCount} → {result.OutputObjectCount} objects.");
```

---

## Troubleshooting

| Symptom | Likely cause | Fix |
|---|---|---|
| No meshes found | Inactive objects excluded | Enable **Include Inactive** |
| Pink / missing material | Source material was `null` | Assign materials before combining |
| Combined mesh at wrong position | Chunking pivot mismatch | Toggle **Chunk Centre Pivot** |
| Mesh asset not saved | Path doesn't start with `Assets/` | Use the **Browse** button |
| Lightmap UVs broken after bake | UVs not regenerated | Re-unwrap UV2 on the combined mesh asset |

---

## License

MIT — free to use, modify, and distribute in commercial projects.
