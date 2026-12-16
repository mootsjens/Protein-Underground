# Crown Park estates

Follow the path east of the Maple Heights fountain. At Kingpin rank (1,000 reputation), the gold gate retracts and the Golden Broccoli becomes a delivery destination. The crew keeps access if its reputation drops.

![Crown Avenue in Unity](images/crown-park.png)

## The villain’s residence

Number 5 stands at the end of Crown Avenue. Its **Villain Residence** setting adds the dark green facade, ribbed dome, gold finials, broccoli standards and carpeted steps. The golden broccoli statue sits directly on the stone pedestal. The monument belongs to Crown Park so moving or shuffling a house leaves the delivery landmark in place.

![The residence and broccoli monument](images/crown-manor.png)

## Build an estate

Choose **Protein Underground → Houses → Add Modular Estate**. The front faces local +Z. Reserve 22 metres across, 6 metres behind the origin and 11.5 metres in front. Place the root on level ground and align its front path with the sidewalk.

Use **Shuffle estate** to try combinations, or choose the finish, roof, portico, windows and garden separately. Toggle twin towers, balconies and the garage. Garage On Left places the driveway on the negative X side. Doors and garages are closed exterior scenery.

![Twin towers and temple entrance](images/modular-estate.png)

Each lot under **Greybox → Crown Park** is editable. Keep custom props on the lot root so they survive rebuilding. Call `Rebuild()` after scripted changes and rebake the Greybox navigation surface after moving lots or changing collision geometry.

The five original designs are in `Editor/EstateBuilder.cs`. The district and gate live in `World/CrownPark.cs`, with the individual estate parts in `World/ModularEstate.cs`.
