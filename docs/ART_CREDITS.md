# Art credits and licences

Every model in the game must be safe to sell. Each one is listed here when it goes into the game.

| Model | In the game as | Source tool | Plan or licence | Added |
|---|---|---|---|---|
| Workbench | `Assets/_Project/Art/Models/Workbench` (garage workbench) | Supplied by the owner as `workbench.fbx` (88 MB, about 700,000 triangles, 4096 px textures); made from an image with ComfyUI's native TRELLIS.2 pipeline (with Pixal3D). | **MIT** (TRELLIS.2 code and weights; confirmed by the owner, 2026-12-08). ComfyUI's implementation replaces the original pipeline's non-commercial nvdiffrast and nvdiffrec parts, so the generated model can be used commercially. The licence covers the tool, not the model, so no notice has to ship with the game. Pixal3D (TencentARC) is also MIT-licensed (huggingface.co/TencentARC/Pixal3D) | 2026-12-08, 0.1.10 |
| Folding table | `Assets/_Project/Art/Models/FoldingTable` (the folding packing table) | Built by Claude in Blender 5.3 from a script, `FoldingTable/Source/make_folding_table.py` (plastic top, steel tube legs, rubber feet; 884 triangles) | The project's own work: no third-party assets | 2026-12-10, 0.1.17 |
| The crew's statue | `Assets/_Project/Resources/CrewStatue.obj` (the bronze bodybuilder; about 38,500 triangles) | Posed and sculpted by Claude from a script, `Tools/ArtPipeline/statue`, on top of the MakeHuman / MPFB2 base body, shape targets and skin weights | **CC0 1.0** (base body); the rest is the project's own work | 2026-12-25 |
| Minister Thyme's statue | `Assets/_Project/Resources/ThymeStatue.obj` (outside the Ministry; about 61,000 triangles) | Sculpted by Claude from a script, `Tools/ArtPipeline/statue/thyme.py`. Only the hands come from the MakeHuman / MPFB2 base body | **CC0 1.0** (hands); the rest is the project's own work | 2026-12-25 |

## Fonts

| Font | Used for | Licence |
|---|---|---|
| Bowlby One (Vernon Adams), `Assets/_Project/Art/Fonts` | The title on the start screen | **SIL Open Font License 1.1**: may be sold with the game; its licence text (`OFL-bowlbyone.txt`) goes along |
| Lilita One (Juan Montoreano), `Assets/_Project/Art/Fonts` | The start screen's menu | **SIL Open Font License 1.1** (`OFL-lilitaone.txt`) |

Placeholders built in code (the bench shelf's tofu boxes, oat milk cartons and kale smoothie bags, and the greybox) are
the project's own work.
