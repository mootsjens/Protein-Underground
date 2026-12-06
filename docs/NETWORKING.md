# Networking decision record

## Decision

- **Stack:** Netcode for GameObjects (`com.unity.netcode.gameobjects`).
- **Topology:** one player hosts (listen server); no dedicated servers.
- **Prototype connection:** host and join by code through Unity Multiplayer Services.
- **Steam (before the demo):** Steam lobbies and invites through Steamworks, with Steam networking as the transport via a community transport. Gameplay code must not depend on the transport.

## Requirement that decided it

Trusted, casual co-op for up to 4 friends with no competitive or twitch gameplay, built on regular GameObjects, physics and animation. That matches the "trusted co-op or party game, a few players, no responsiveness requirement" case, where Netcode for GameObjects needs the least code and setup. Unity Netcode (formerly Netcode for Entities) adds prediction, rollback and lag compensation, which this game does not need.

If the game later adds competitive play, physics contact between players that must feel instant, or many more players, revisit this decision.

## Rules

1. The host decides everything that matters (money, heat, searches, prices, customer moods). Clients send requests.
2. One writer per value.
3. Sync state, not presentation: sounds, animation, VFX and UI are derived locally.
4. Persistent or late-join data is synced state; one-shot effects are RPCs.
5. Every feature is tested with 2 players using Multiplayer Play Mode before it is considered done.
6. Solo play is a host with no clients, using the same code path.

## Installed version

- Unity Editor: 6000.6.12f1
- Netcode for GameObjects (com.unity.netcode.gameobjects): 2.14.0
- Multiplayer Services (com.unity.services.multiplayer): 2.5.1
