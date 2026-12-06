# Protein Underground

A satirical first-person co-op black-market sim for Steam. A cartoonishly authoritarian vegan regime has banned protein, and you build an underground supply network to bring it back to the people, while the regime fights back with ever more ridiculous decrees.

## Status

Pre-production. The greybox vertical slice is next.

## Design documents

- Game design document: https://claude.ai/artifact/9kwum12tJ2MzcQB1ok6rja
- Vertical slice and tech plan: https://claude.ai/artifact/WGWpHrSRNzjUbJDayBX4hN
- Networking decision record: [docs/NETWORKING.md](docs/NETWORKING.md)

## Tech

- Unity 6, Universal Render Pipeline, 3D, Windows first
- Netcode for GameObjects, player-hosted co-op for 1 to 4 players
- Git LFS for art and audio (install Git LFS before cloning)

## Project layout (once the Unity project exists)

```
Assets/_Project/
  Scripts/   one folder and assembly definition per system
  Data/      ScriptableObjects: products, customers, covers, decrees
  Prefabs/
  Scenes/
  Art/
```
