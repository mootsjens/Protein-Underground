# Modular houses

Use **Protein Underground → Houses → Add Modular House** in Unity. The new house appears at the Scene view pivot's X/Z coordinates at ground level. You can also right-click a parent in the Hierarchy and choose **Protein Underground → Modular House**.

1. Move the house root to the lot. Its blue local **+Z** axis points toward the street.
2. Choose **Cottage** for the honey clapboard style or **Shuffle design** to try a new combination. Adjust any individual part in the Inspector. The ten swatches change the wall paint.
3. Choose **None** for unwanted extensions or fittings. The **Decorations** dropdown supports several choices at once.
4. Duplicate the root with **Ctrl+D**, move the copy and change its design. Multi-select houses to edit shared settings together.

![Six example houses generated in Unity](images/modular-houses.png)

## Placement

The main shell is 10 m wide and 8 m deep. The origin is the centre of the ground floor. Leave about 6.5 m to each side, 5 m behind and 9 m in front for the garden and fence. Allow another 5 m on the garage side. **Garage On Left** means the negative local X side. Place the lot on level ground.

These are exterior buildings with closed doors and windows. Townspeople can still go in: `ModularHouse.AddDoorways` reports the front door (`Doorway.All` in `World/Doorway.cs` collects every door), and passers-by are given one as their home. Modular buildings and estates do the same. While someone is inside, players can knock on the door to bring them out, but nobody answers after curfew. Keep the ground just outside a front door on the navigation surface so they can reach it. The carport is open. The shell, porch, garage, mailbox and fences generate box colliders. The front path and driveway have openings in the fence. For AI navigation, include the house in the level's navigation surface and rebake after placement.

## Extending a design

The root stores the choices. Its generated child, meshes and materials are temporary. Put custom props and gameplay anchors directly under the root so they survive regeneration. If a script changes several settings, call `house.Rebuild()` once after the last change. The Inspector refreshes automatically.

The implementation lives in `Assets/_Project/Scripts/World/ModularHouse*.cs`. The main file owns wall finishes and the palette. Roof, Joinery and Yard contain the interchangeable parts. Add new options at the end of the corresponding enum to preserve existing scene selections.
