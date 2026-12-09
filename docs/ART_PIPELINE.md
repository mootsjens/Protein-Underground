# Art pipeline: from your model to a game-ready asset

**Who does what:** you make the models (in Blender, or with an image-to-3D tool), and Claude makes them game-ready: clean-up,
a lower triangle count, the texture baked onto the new mesh, moving parts cut apart, pivots, then the import into Unity and
the swap for the greybox block.

The gameplay is built in greybox first. A part of the game gets its real models once it has stopped changing (roughly:
unchanged for two versions). The style is settled early, on one or two test models.

## 1. For you: making a model

### What to drop in

Put each model in its own folder under `Art/Source/` (at the repo root, **outside** `Assets/`, so Unity never imports the
million-triangle originals):

```
Art/Source/
  Workbench/
    workbench_raw.glb        <- straight from the tool, untouched (.glb, .gltf, .fbx, .obj or .blend)
    reference.png            <- optional: the image you generated it from
    notes.txt                <- optional: "the drawer should open", "top must be flat", ...
```

Then tell Claude which **game object** it replaces (for example "the garage workbench" or "the oat-milk carton in the
packing view") and which parts must move (flaps, lids, doors). Big files go through Git LFS automatically. Claude never
overwrites your original.

### Tips for image-to-3D

- **One object per model.** Generate the workbench, not the whole garage. A scene comes out as one fused blob that can't
  be cut apart cleanly.
- **A plain reference image:** the object alone, front-lit with soft even light, on a plain light background, seen from
  a slight angle above the front (about three-quarters). No strong shadows, reflections, or text you want to keep sharp:
  shadows get painted into the texture, and small text turns to mush (labels are better added in the game).
- **Simple, chunky shapes work best**, which suits our exaggerated style anyway. Thin parts (cables, straps, chair legs)
  often come out broken.
- **Moving parts:** generate the object closed (a closed carton, a shut door). Claude cuts the moving parts off and gives
  them hinges. If a part really matters, you can also generate it on its own (just the lid).
- **Licence:** check that your tool's plan allows **commercial use** of what it generates. Free plans often don't, or
  require a credit. Note the tool and plan in `notes.txt`. The reference image must be yours too (your drawing, photo, or an
  image you generated with the right to use it), not someone else's art or a real brand's product.

### If you model in Blender yourself

Follow the rules in section 2, and the model drops straight in with little to fix.

## 2. The rules every model ends up following

| Rule | Value |
|---|---|
| Scale | 1 Blender unit = 1 metre. The player is 1.8 m tall, doors are about 1 m wide and 2.1 m high, the packing bench top is at 1.0 m |
| Orientation | +Z up, the **front faces −Y** in Blender (the front view, numpad 1, looks at the front). Unity then gets +Y up and the front towards +Z (the object's forward), with no root rotation |
| Origin | At the **bottom centre**, on the floor, so the model stands where it is placed |
| Transforms | Applied: location 0, rotation 0, scale 1 |
| Moving parts | Separate objects, each with its origin **on its hinge** (a flap's origin on its fold line, a door's on its hinge side). Image-to-3D meshes are one piece, so Claude cuts them apart and closes the holes |
| Normals | Facing out, smooth shading by angle, no holes that show |
| Textures | One albedo texture per model at most, or a shared material. No lighting painted in |

### Triangle budgets

| Category (`category` in model.json) | Example | Triangles | Texture | LODs |
|---|---|---|---|---|
| `prop`: small prop | bin, crate, sign, bottle | 300 to 1,500 (default 1,200) | 512 px | no |
| `hero_prop`: packing-view prop, seen up close | carton, egg box, tofu wrapper | up to 3,000 (default 3,000) | 1024 px | no |
| `furniture` | workbench, fridge, bed | up to 3,000 | 1024 px | 2 |
| `character` | officer, Big Ron, Granny Edda | 5,000 to 10,000 (default 8,000) | 2048 px | no |
| `building` | by size: shed 2,000, house 5,000, town hall up to 10,000 (default 8,000) | | 2048 px or tiling materials | 2 |

LODs are at 50% and 20% of the main mesh.

### Palette and materials

The world is **colourful but slightly dystopian**: warm, saturated colours for the people and the black market, and cold,
clean ones for the regime.

| Use | Colours |
|---|---|
| Black market, garage, farm | warm wood browns, rust orange, mustard yellow, faded red |
| The regime (checkpoint, officers, posters) | mint green, lettuce green, clinical white, steel grey |
| Protein goods | milk white, egg cream, meat pink, whey-tub blue |
| Accents and signs | bright yellow and red, used sparingly |

- URP Lit materials, smoothness low (0.1 to 0.3): matte and chunky, not glossy.
- Textures carry the colour and some wear; no baked-in shadows or highlights, since the game's lighting does that.
- Where several props share colours, they share a material or an atlas (fewer draw calls).

### Naming

- Folder and model name in PascalCase: `Art/Source/Workbench/` becomes `Assets/_Project/Art/Models/Workbench/Workbench.fbx`,
  `Workbench_Albedo.png`, `Workbench_Mat.mat`, `Workbench.prefab`.
- Parts: `<Model>_<Part>`, for example `Carton_Body`, `Carton_FlapL`, `Carton_FlapR`, `Carton_Top`, `Fridge_Door`.
  The packing view finds its props by these names.
- LODs: `<Model>_LOD0`, `_LOD1`, `_LOD2` (Unity builds the LOD group from these names).

## 3. For Claude: the tools

### Step 1: the optimiser (Blender, headless)

A sidecar `model.json` next to the source says what the model is:

```json
{
  "name": "Workbench",
  "source": "workbench_raw.glb",
  "category": "furniture",
  "target_height": 1.0,
  "rotate_z": 0
}
```

| Field | Meaning |
|---|---|
| `name` | Model name, also the output folder |
| `source` | The source file, relative to the json |
| `category` | `prop`, `hero_prop`, `furniture`, `character` or `building`: sets the triangle budget, texture size and LODs |
| `target_height` or `target_size` | Height in metres, or the longest side in metres |
| `triangles`, `texture_size`, `lods` | Optional: override the category defaults |
| `bake` | `auto` (bake when the source has colour), `always` or `never` |
| `rotate_z` | Optional: degrees, to turn the front towards −Y |

Run it with Blender 5.3 (the Steam install on this PC):

```powershell
& "C:\Program Files (x86)\Steam\steamapps\common\Blender\blender.exe" -b --factory-startup -P Tools/ArtPipeline/optimize_model.py -- Art/Source/Workbench/model.json
```

It:

1. Imports the source and joins its meshes.
2. Cleans: merges by distance, removes loose vertices, degenerate faces and tiny floating specks.
3. Scales to the target size, turns it (`rotate_z`), and puts the origin at the bottom centre with transforms applied.
4. Decimates (Collapse) to the budget.
5. Recalculates normals and smooths by angle.
6. Makes new UVs and bakes the original's colour onto the low-poly mesh, since decimation ruins generated UVs. This also
   works for colour stored per vertex (common in OBJ/PLY exports).
7. Makes 2 LODs for furniture and buildings.
8. Exports `<Name>.fbx` and `<Name>_Albedo.png` to `Assets/_Project/Art/Models/<Name>/`, writes `<Name>_report.json`
   there (triangles before and after, size, texture), and saves `<Name>_clean.blend` next to the source.

**Parts that must stay sharp (0.1.10).** Objects whose names start with `Keep_` are left out of the join, clean-up and
decimation: they are moved and scaled with the model, used as bake sources too, and joined in after decimation. Use this
for thin, straight parts that decimation would eat (shelf boards, posts) or that the scan got wrong (a bench top). The
model's size and origin count them too. Before baking, every material's Metallic is set
to 0, because a diffuse bake of a fully metallic material comes out black.

**The workbench (0.1.10).** The owner's `workbench.fbx` is `Art/Source/Workbench/workbench_raw.fbx`.
`prep_workbench.py` (run headless in Blender, no arguments) keeps only the bench mesh, stands it upright and squares
it up, cuts away the boxes, the scale and the tape dispenser that were modelled onto it and the scanned top (lumpy and
full of holes), adds plain `Keep_Boards` (4 shelves and a middle post) and a flat `Keep_Top`, and saves `workbench_prepped.blend` and `shelves.json` (the shelf heights the bench
shelf's props stand on). Then the optimiser runs on `model.json` as usual: 699,942 triangles (109,016 after the cut)
became 3,083 (LODs 1,540 and 616), with a 1024 px texture. `<Name>_clean.blend` is not committed; the optimiser makes it again.

**New colours on the same model (0.1.10).** The source's own texture had the old boxes and tools painted into it, so
the bake came out as dark camouflage. `Art/Source/Workbench/retexture_workbench.py` (run headless, no arguments) keeps
`Workbench_clean.blend` as it is (mesh, UVs and LODs) and paints new textures onto its UVs: wooden planks on the top and
the shelf boards, dark worn iron on the legs, rails and posts. It also writes `<Name>_MetallicSmooth.png` (red =
metallic, alpha = smoothness), which `ModelImportPipeline` now imports as data and puts on the material, so the iron
catches a little light and the wood stays matte.

`Tools/ArtPipeline/make_test_mesh.py` makes a fake image-to-3D model to test it on (a lumpy textured crate of about
200,000 triangles with floating specks, 37 times too big and turned):

```powershell
& "C:\Program Files (x86)\Steam\steamapps\common\Blender\blender.exe" -b --factory-startup -P Tools/ArtPipeline/make_test_mesh.py -- Art/Source/_PipelineTest
```

On that crate (0.1.5): 196,708 triangles became 1,200 as a `prop` (0.97 × 0.67 × 0.60 m, 512 px) and 3,000/1,500/600 as
`furniture` with LODs, in about 4 seconds each, with the planks and the green band still on the texture.

### Step 2: the manual part (in Blender, by hand or through the Blender connection)

The script makes the mesh light and tidy; it doesn't understand the object. Then, as needed:

- **Cut moving parts apart** (flaps, lids, doors) into `<Model>_<Part>` objects, close the holes, and put each origin on
  its hinge.
- **Rebuild shapes that must be straight** (boxes, cartons, the bench top) as simple geometry, and bake the texture from
  the original onto them.
- Tone down shadows painted into the texture.

### Step 3: into Unity

Anything under `Assets/_Project/Art/Models/` is imported automatically with our settings (`ModelImportPipeline`): metres,
axis conversion baked in, no cameras, lights, animation or imported materials, mesh compression on, read/write off. Then:

**Protein Underground ▸ Art ▸ Make Prefabs From Optimised Models** makes, for each model folder:

- `<Name>_Mat.mat`: URP Lit with the baked texture (or a plain colour to tint).
- `<Name>.prefab`: a **logic root** with a simple box collider (a capsule for characters), and the model as a child called
  `Visual`. Scripts, network components and gameplay colliders go on the root, so the visual can be swapped later
  without code changes. Running it again replaces only `Visual`, the material texture and the collider size; anything
  added to the root stays.

To swap a greybox block, the block's game object keeps its scripts and colliders, and its cube renderer is replaced by
the model's `Visual`. Then check in play mode with screenshots, and write a short report: triangles before and after,
texture size, and anything worth changing at the source.

## 4. Credits

Like the sounds (see `AUDIO_CREDITS.md`), every model must be safe to sell. Claude lists each model in
`docs/ART_CREDITS.md` (model, source tool, plan or licence, date) when it goes into the game.

## 5. Suggested order

1. **Workbench and one oat-milk carton** (body plus three flaps): small, seen up close, and they test everything, from
   scenery to a prop with moving parts in the packing view.
2. The rest of the garage (fridge, crates, bed, sign), then Big Ron or an officer as the first character.
3. Town street and the checkpoint, Edda's farm, the other characters, and the packing props once the packing design is
   final.
