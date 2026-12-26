# Burrows buildings

![Main Street in Burrows](images/burrows.png)

Use **Protein Underground → Houses → Add Modular Building** in Unity. Place the root at ground level and select the faces that border a street. Front is local +Z and right is local +X. Pick shops, apartments, workshops or a mix. The remaining elevations face service lanes.

**Shuffle architecture** changes the palette, windows, roof and finishes. It keeps the lot dimensions and frontage type. The ten original lots are under **Greybox → Blocks**. Keep the billboard offsets when restyling them. Building_08 now occupies only the northern part of its lot so the co-op has room on Main Street. Rebake navigation if you move or resize a lot.

## Willow Green

Follow either cross street west to Willow Lane. The park between the two junctions has a phone map pin, a duck pond you can wade into and a walkable bandstand. The four homes flanking it use the regular Modular House component. They are closed exterior sets.

![Willow Green](images/willow-overview.png)
![Willow Lane](images/willow-lane.png)

## Green Leaf Co-op

The Main Street map pin marks the entrance. Walk down the central aisle to shop with Fern. The displays are decorative. The shell, shelves, lighting and signs come from GreenLeafMarket on Greybox/GreenLeafCoop. Keep CashierFern under that root so the checkout trigger and the counter move together.

![Green Leaf storefront](images/green-leaf.png)
![Green Leaf checkout](images/green-leaf-inside.png)

BurrowsExpansionBuilder places both sites during a greybox rebuild. The garage, lock-up and detention wing use separate Town Exterior components.

![Garage and Lock-Up 7](images/burrows-garage.png)

## Dot's Diner and Ration Depot No. 4

Building_05 and Building_07 have a room behind the Main Street side (their right-hand side), built in `ModularBuilding.MainStreet.cs`. **Protein Underground → Set Up Main Street** opens them, places Dot and Clerk Turnip, adds the two directors and rebakes navigation. Everything in the rooms is measured from the middle of the shop front, with +Z towards the street, so the booths citizens sit in and the ration line move with the building. Furniture and window panes have their colliders on the `Room` child, because walls on the model itself also decide who can't be seen from the street.

## Doors for passers-by

Passers-by walk in and out of the ground-floor doors. `ModularBuilding.AddDoorways` works out where Store, Workshop and Lobby draw each door, so if you move a door in `Elevation`, move it there too. `DoorwayTests` checks the result. Apartment lobbies count as homes and shop and workshop doors count as errands. Houses and villas use their front door, and the Minister's residence has none.
