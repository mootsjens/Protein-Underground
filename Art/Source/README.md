# Art/Source

The original models (straight from the image-to-3D tool or Blender) and their cleaned `.blend` files. This folder is
outside `Assets/`, so Unity never imports the heavy originals. Everything here goes through Git LFS (`.glb`, `.gltf`,
`.fbx`, `.obj`, `.blend`, `.stl` and textures).

One folder per model, for example:

```
Art/Source/Workbench/
  workbench_raw.glb      <- your file, never overwritten
  reference.png          <- optional: the image you generated it from
  model.json             <- what it is (Claude writes this if you don't)
  Workbench_clean.blend  <- written by the optimiser
```

See `docs/ART_PIPELINE.md` for the rules and what happens next.
