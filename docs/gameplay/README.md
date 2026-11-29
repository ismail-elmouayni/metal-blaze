---
feature: GameOverview
status: approved
confidence: 78
updated: 2026-11-29
---

# Metal Blitz - Game Summary

## Pitch
**Metal Blitz** is an original 2D side-scrolling run-and-gun arcade game. One hit kills you, enemies
fall in comic heaps, set pieces explode, and every 30-60 s something new shows up (weapon, prisoner
drop, big enemy). Vertical slice: one heroine, one stage (Stage 1 "Medina", a Moroccan-inspired old
town), one boss, a full arcade shell (title, continue, results, high scores).
Reference (gameplay feel only, no assets/names): genre pages such as
[Metal Slug Wiki - Gameplay Elements](https://metalslug.fandom.com/wiki/Gameplay_Elements) and
[Metal Slug (Wikipedia)](https://en.wikipedia.org/wiki/Metal_Slug).
"Third person" is interpreted as the genre-standard 2D side view.

## Pillars
1. Instant, readable action - every shot, hit and death is loud and clear.
2. Humor and spectacle - exaggerated reactions, explosive destructibles.
3. Arcade fairness - one-hit deaths, readable telegraphs (>= 0.5 s), lives/continues, score chasing.
4. Variety in short bursts - weapon/section changes every 30-60 s.
5. Respectful culture - Moroccan locals are civilians and allies, never enemies; the setting is a
   celebration, not a joke.

## Core loop
Advance right -> screen "locks" for an encounter -> kill wave -> "GO ->" arrow -> free prisoners /
smash crates for weapon + score items -> checkpoint -> boss -> results tally -> high score.

## Controls
| Action | Keyboard | Gamepad |
|---|---|---|
| Move | A / D (or arrows) | Left stick / D-pad |
| Aim up | W (or Up) | Stick/D-pad up |
| Crouch / aim down (airborne) | S (or Down) | Stick/D-pad down |
| Jump | K (or Space) | South (A) |
| Shoot / knife (auto when enemy in reach) | J | West (X) |
| Grenade | L | East (B) |
| Start / insert coin / confirm | Enter | Start / South |
| Pause | Esc | Start |
Input via the Input System asset (`InputSystem_Actions`); rebinding is Later.

## Characters
- **Heroine - Sgt. Rhea "Sparks" Calloway** (MVP, sole playable). 27, demolitions-trained
  scout-sergeant of the "Blitz Unit". Confident, wisecracking, never rattled; carries her pistol
  "Doll" and a lucky brass lighter. Practical outfit: olive-and-sand cargo trousers, boots, fingerless
  gloves, tank top under open flak vest, red bandana, ponytail. Athletic, charismatic; tasteful
  proportions, no exaggerated fan service. Signature taunt: blows on her pistol barrel and tips
  the bandana. Victory pose: back-to-camera shoulder-glance, thumbs-up, lighter flick (spark).
- **Enemy faction - the Iron Jackal Legion** (MVP): invading mercenary army in jackal-grey
  uniforms with brass jackal-head badges, led by **General Orso Krane**. Comic: they panic, drop
  trousers (polka-dot boxers) when hit by explosions, wave white flags when out of ammo (Later).
- **Civilians / prisoners**: Moroccan shopkeepers, tea-sellers, musicians held captive by the
  Legion. Prisoners are named on rescue ("Hamid the Spice Merchant"), thank the player in a comic pose.

## Stage list
| # | Stage | Status |
|---|---|---|
| 1 | Medina (Moroccan-inspired street) - see [Stage1_Medina.md](Stage1_Medina.md) | MVP |
| 2+ | Later (desert caravan road, coastal fort) | Later |

## Scope and platform
PC (Windows) first, 16:9, 640x360 reference at 32 PPU (20 x 11.25 Unity units), Pixel Perfect
Camera. Gamepad + keyboard. 1 player (co-op Later). Run length 4-6 min.

## Feature index
| Feature doc | Status | Confidence |
|---|---|---|
| [MetalBlitzVerticalSlice](MetalBlitzVerticalSlice.md) (player, weapons, enemies, boss, flow, HUD, scoring, audio) | needs-validation | 78 |
| [Stage1_Medina](Stage1_Medina.md) (layout, encounters, art/music direction) | needs-validation | 78 |
| Vehicle (Dromedary Walker "Humphrey") | Later | - |
| Mid-boss, flame/laser weapons, co-op, rebinding | Later | - |
