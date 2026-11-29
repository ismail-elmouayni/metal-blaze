---
feature: Stage1_Medina
status: approved
confidence: 78
updated: 2026-11-29
---

# Stage 1 - Medina

## Summary
A 4-5 minute walk through a Moroccan-inspired old town liberated from the Iron Jackal Legion: from
the city gate through a spice souk, rooftops, a blue-washed lane, to a fountain square and the
general. Playable length ~380 units (at ~5 u/s plus fights). Part of [MetalBlitzVerticalSlice](MetalBlitzVerticalSlice.md).

## Art and music direction
- Look: hand-drawn pixel art, warm sand/terracotta palette, saturated accents (teal zellige, saffron,
  paprika red, indigo). Placeholder: flat-colour boxes with correct silhouettes (MVP); real art Later.
- Props: horseshoe arches, Bab gate, zellige tile floors, lanterns, carpets, pottery, tagine pots,
  mint-tea trays, spice cones, awnings, wooden shutters, rooftop laundry, satellite dishes (humor).
- Parallax (4 layers): sky + minaret/palm silhouettes, far rooftops, mid facades, foreground arches.
- Music (original, never sampled): gnawa/chaabi-inspired - guembri-style bass ostinato, qraqeb
  (metal castanet) rhythm, call-and-response vocal chops; boss theme adds driving percussion.
  Keep it tasteful; no religious chant, no call to prayer in gameplay audio.
- Respect: no mockery of dress, religion or language; shopkeepers are heroes who help (throw tea
  glasses, tip you off). Optional consultation with a Moroccan reviewer (see open questions).

## Layout (x in Unity units from start)
| Sec | x range | Name | Content | Status |
|---|---|---|---|---|
| 1 | 0-60 | Bab Gate Approach | Mission banner, tutorial prompts. 3 Riflemen walk-ins, 1 prisoner (tea-seller) behind a crate, weapon crate (HMG) | MVP |
| 2 | 60-140 | Spice Souk | Destructible stalls (spice-cloud smoke, score items), 2 waves (4 Riflemen + 1 Grenadier on balcony), prisoner 2 (rolls carpet) drops grenades | MVP |
| CP1 | 140 | Fountain nook | Checkpoint (lantern lights up) | MVP |
| 3 | 140-215 | Riad Rooftops | Stairs up to roofs, jump gaps (1.5 u, bottomless fall = death), Grenadiers on roofs, prisoner 3 hanging in laundry drops Shotgun | MVP |
| CP2 | 215 | Rooftop minaret base | Checkpoint | MVP |
| 4 | 215-290 | Blue Lane | Chefchaouen-blue walls, narrow lane, Gatling Cart #1 behind barricade, Riflemen from doorways, prisoner 4 drops Rocket Launcher | MVP |
| CP3 | 290 | Zellige archway | Checkpoint | MVP |
| 5 | 290-340 | Cart Gauntlet (vehicle slot) | MVP: 2 Gatling Carts + sniper-less waves, 2 crates of grenades. Later: replaced by Dromedary Walker "Humphrey" ride | MVP / Later |
| 6 | 340-380 | Fountain Square | Locked arena 20 units wide, boss "Scarab Crusher", 2 free weapon crates, prisoner 5 appears after boss | MVP |

Mid-boss (Bulwark Mule walker at the Bab inside section 5) is Later.

Total: 5 prisoners (1 hidden above a stall in Sec 2, reachable by jumping), 4 checkpoint-ish
respawns (start, CP1-CP3), ~20 Riflemen, 5 Grenadiers, 3 Gatling Carts, 1 boss.

## Encounter rules
1. Entering a lock trigger stops camera scrolling until all spawned enemies in the encounter die
   (sections 2, 4, 5, 6); sections 1 and 3 are free-scroll with trigger-based spawns.
2. Waves spawn off-screen (>= 1 unit past camera edge) walking in, or from doors/rooftops with a
   0.5 s open-door telegraph.
3. Camera never scrolls backward; left edge is a solid wall.
4. Destructible stalls (HP 3) are cover for enemies and player; destroyed -> drop 1 score item
   (fruit 100 pts) and spawn debris/smoke.
