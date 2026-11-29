---
feature: MetalBlitzVerticalSlice
status: approved
confidence: 78
updated: 2026-11-29
---

# Metal Blitz - Vertical Slice

## Summary
One heroine (Sgt. Rhea "Sparks" Calloway) runs and guns through Stage 1 "Medina"
([Stage1_Medina.md](Stage1_Medina.md)), rescues prisoners, swaps weapons, blasts the Iron Jackal
Legion and beats General Krane's Scarab Crusher, inside a complete arcade shell (title, lives,
continues, results, high scores). Player fantasy: an unstoppable, wisecracking action hero in an
explosive, funny, colourful world. README: [README.md](README.md).

Tags: **MVP** = build now; **Later** = follow-up.

## Rules

### Player (MVP)
1. One hit from any enemy bullet, blast, melee or hazard kills (arcade). Fall into a pit kills.
2. Move left/right; facing flips with movement. Crouch (S) lowers hitbox to 0.9 u and slows to 0; may
   shoot while crouched. Jump has variable height (release early = lower, cut velocity by 50%).
3. Aim 4 directions: forward, up (W), down (only airborne, S+jump), and crouch-forward. No 8-way.
4. Shoot (J): fires current weapon, auto-repeat at its rate. Pistol is infinite.
5. Grenade (L): arc throw, bounces once, explodes on first enemy/ground contact after 0.6 s max or on
   enemy touch. Limited stock; pickups add. Cannot throw while in melee animation.
6. Knife: pressing Shoot with an enemy (or destructible) inside 1.0 u in front triggers knife slash
   instead of a shot; 0.3 s anim, one hit. Works while crouched/airborne.
7. Prisoner rescue: touching a bound prisoner (or knife/shot, shot does not hurt prisoners) frees
   him; he salutes, hops out, drops one item (see Pickups), then runs off-screen. +500 pts.
8. Weapon pickups replace current special weapon (one slot) with full ammo; ammo 0 -> pistol.
   Picking the same weapon adds ammo (up to cap).
9. Death: 1.2 s death animation (comic launch + spin), life -1, respawn at last checkpoint
   (walk-in from left) with pistol, 10 grenades, 2.5 s invulnerability (blink). Camera stays.
10. Lives 3 at start. Extra life at 20,000 pts and each 50,000 after. 0 lives -> Game Over
    screen with 10 s continue countdown; Continue (press Start) restores 3 lives, score reset to 0
    to 0 (arcade style; high-score table unaffected); max 3 continues ("credits").

### Weapons (MVP: Pistol, Heavy MG, Shotgun, Rocket; Flame/Laser Later)
11. Weapons are pickup crates (from prisoners, shot crates, barrels). Ammo shown in HUD. Bullets
    despawn off-screen or at range limit. Player bullets don't hit prisoners/civilians.
12. Rocket and grenade splash damages enemies and destructibles only; the player and prisoners are
    immune to the player's own splash (no self-damage).

### Enemies (MVP: 3 types)
13. **Rifleman**: walks toward player, stops at 7 u, 0.5 s aim telegraph (raised rifle + "!" flash),
    shoots 1 bullet (speed 7 u/s, readable, can be jumped). Dies in 1 pistol hit; comic death
    animations vary (3 variants: flying hat, boxers drop, face-plant).
14. **Grenadier**: stands on rooftops/balconies, 1.2 s windup, lobs arc grenade to player's position
    at throw time; HP 2.
15. **Gatling Cart**: wheeled cart with turret, stationary, 1.0 s spin-up flash then 1.5 s burst of
    bullets in 3 volleys aimed at player; HP 10; vulnerable all-round; explodes big.
16. Enemies never spawn on-screen or within 3 u of the player; max 8 live enemies at once.

### Boss "Scarab Crusher" (General Krane) - MVP, 3 phases
17. Arena 20 u wide, locked camera. Boss HP 240 (pistol-equivalent hits; weapon crates provided).
    Phase thresholds 100% -> 60% -> 30%. Every attack has >= 0.6 s telegraph (colour flash + sound).
    - Phase 1 (100-60%): Stomp-charge across the arena (telegraph: dust and rev 1 s; player jumps
      it), then fires 3-round cannon arc shells that land with a ground marker 0.8 s early.
    - Phase 2 (60-30%): adds Shrapnel Spray (fan of 5 bullets, 0.8 s telegraph) and summons 2
      Riflemen from side doors every 15 s.
    - Phase 3 (30-0%): armour breaks, Krane exposed on top (weak spot, damage x1.5), chains
      Charge + Spray with shorter recovery; at 10% HP "sparking" comic panic.
    Death: 3 s chain explosion, camera shake, Krane ejects and flies into the fountain (comic).
18. Boss defeat -> all enemies die, prisoner 5 released, 1.5 s freeze, then Mission Complete.

### Game flow (MVP)
19. Title screen: logo "METAL BLITZ", animated heroine, "PRESS START" blinking (arcade "INSERT COIN"
    feel: pressing Start plays a coin sound and adds a credit counter "CREDITS 03"). Menu: Start,
    Options (Master/Music/SFX volume 0-100 %), High Scores, Quit.
20. Mission Start banner "MISSION 1 - MEDINA" 2.5 s, then "GO!" and gameplay.
21. Pause (Esc/Start): freezes game, menu Resume / Options / Quit to Title; audio ducks to 30 %.
22. Mission Complete: banner, then tally one line at a time (0.6 s each, skippable): Score,
    Prisoners rescued x 1000, Accuracy bonus, Time bonus, Total. Then name entry (3 letters) if high
    score, then High Score table (top 5, persisted via PlayerPrefs/JSON), then return to Title.
23. Game Over: after final continue refused/expired -> table -> Title.

### Vehicle (Later)
24. "Humphrey", the Dromedary Walker: a two-legged armoured camel-like walker (original joke: spits
    plasma, kicks, 3 HP bars, armoured, jump-and-shoot, cannon, vulcan). Reason for Later: needs a
    second controller, animation set, and balancing; not required to prove the core loop. The stage
    reserves slot 5 for it. Mid-boss "Bulwark Mule" also Later.

### Pickups and scoring
25. Items: Heavy MG crate, Shotgun, Rocket Launcher, Grenade box (+10), Medal/Coin (500, hidden),
    Fruit (100), Saffron bar (1000), 1-Up (rare, drops from prisoner 4).
26. Medals: 3 hidden "gold lanterns" give 2000 each.

## Tuning table
Units: Unity units (u), seconds (s). Player ~ 1 x 1.5 u.

### Player
| Field | Value |
|---|---|
| runSpeed | 5.0 u/s |
| jumpVelocity | 14 u/s (gravity 35 u/s^2 -> apex ~2.8 u) |
| coyoteTime / jumpBuffer | 0.1 s / 0.12 s |
| hitbox standing / crouching | 0.7x1.4 u / 0.7x0.9 u |
| respawnInvuln | 2.5 s |
| startingLives / continues | 3 / 3 |
| extraLifeScore | 20,000 then every 50,000 |
| startGrenades | 10 (cap 20) |
| meleeRange / damage / cooldown | 1.0 u / 3 / 0.3 s |

### Weapons
| Weapon | Dmg | Rate (shots/s) | Ammo (pickup/cap) | Speed (u/s) | Range (u) | Notes |
|---|---|---|---|---|---|---|
| Pistol | 1 | 4 | inf | 18 | 14 | single |
| Heavy MG | 1 | 12 | 200 / 300 | 22 | 16 | spread +-2 deg |
| Shotgun | 1 x5 pellets | 2 | 30 / 50 | 16 | 6 | +-12 deg fan, pierces 1 |
| Rocket | 6 splash r1.5 | 2.5 | 30 / 40 | 12 | 20 | slight homing Later |
| Grenade | 5 splash r2.0 | 0.3 s lockout | 10 / 20 | arc v=9 | - | 1 bounce |

### Enemies
| Enemy | HP | Speed (u/s) | Telegraph | Attack | Score |
|---|---|---|---|---|---|
| Rifleman | 1 | 2.5 | 0.5 s | bullet 7 u/s, cd 2.0 s | 100 |
| Grenadier | 2 | 0 (static) | 1.2 s | arc grenade, cd 3.0 s | 200 |
| Gatling Cart | 10 | 0 | 1.0 s | 3x0.5 s bursts, 8 shots/s, bullet 6 u/s | 500 |
| Destructible stall | 3 | - | - | - | 50 |

### Boss (Scarab Crusher)
| Field | Phase 1 | Phase 2 | Phase 3 |
|---|---|---|---|
| HP band | 240-144 | 144-72 | 72-0 |
| Attack interval | 3.5 s | 2.8 s | 2.0 s |
| Charge speed | 8 u/s | 9 u/s | 10 u/s |
| Telegraph | 1.0 s | 0.8 s | 0.6 s |
| Shell marker lead | 0.8 s | 0.8 s | 0.6 s |
| Weak spot multiplier | 1.0 | 1.0 | 1.5 |

### Scoring
| Event | Points |
|---|---|
| Rifleman / Grenadier / Cart / Stall | 100 / 200 / 500 / 50 |
| Boss | 10,000 |
| Prisoner rescued | 500 + 1000 at tally |
| Knife kill bonus | +100 |
| Fruit / Saffron / Gold lantern | 100 / 1000 / 2000 |
| Accuracy bonus | accuracy% x 50 (max 5000) |
| Time bonus | max(0, (240 - seconds)) x 25 |
| Unused grenades | 100 each |

## Feedback
- Shots: muzzle flash 2 frames, shell casing, SFX per weapon (pistol pop, MG chatter 12/s).
- Hit: enemy white flash 0.05 s, hit-stop 0.04 s on kills of heavies; light camera shake 0.1 s on
  rocket/grenade (amp 0.15 u), strong shake 0.4 s on boss death (amp 0.5 u).
- Explosions: orange-white flash, smoke, debris; stalls burst into spice-coloured clouds.
- Player death: flash red, hit-stop 0.1 s, launch with spin; "WAAH" voice-style comic SFX.
- Prisoner rescue: jingle, name popup "Hamid the Spice Merchant!", salute pose.
- HUD (MVP): top-left score and "1UP lives x3", top-centre grenade count and ammo ("inf" for pistol),
  top-right prisoners rescued icons, "GO ->" arrow blinking when screen unlocks, credits counter.
- Audio: original gnawa/chaabi-flavoured stage loop, boss loop, jingles; announcer-style voice
  ("MISSION START", "HEAVY MACHINE GUN!") - placeholder synthesized.
- Camera: horizontal follow with lead 2 u in facing direction, no backward scroll, Pixel Perfect.

## Edge cases
- Player dies simultaneously with boss death: death counts, mission still completes, life lost.
- Dying with 0 lives mid-grenade explosion: explosion still scores.
- Pressing Shoot at point-blank prefers knife; if enemy leaves range during windup, knife still fires.
- Respawn on a checkpoint with enemies alive: encounter resets (enemies respawn) only for locked
  sections; defeated wave counts are not preserved.
- Prisoner freed while off-screen is impossible; killed prisoners can't happen (immune).
- Pit fall: respawn at checkpoint, not at fall position.
- Pause during boss death sequence is allowed; time bonus excludes paused time.
- Rolling over weapon cap: ammo clamps; picking up lower ammo doesn't reduce.
- Controller disconnect pauses the game.

## Acceptance criteria
1. AC-1: The player runs at 5.0 u/s (+-0.1) and jumps to apex 2.8 u (+-0.2); releasing jump early
   yields an apex < 2.0 u.
2. AC-2: Any enemy bullet, explosion or melee on the player kills them (life -1) unless invulnerable.
3. AC-3: Aim up, forward and (airborne) down fire in the correct direction; crouch hitbox is 0.9 u.
4. AC-4: Pistol never runs out; Heavy MG fires 12 +-1 shots/s with 200 ammo, then reverts to pistol.
5. AC-5: Shotgun fires 5 pellets in a fan; Rocket deals splash damage in r=1.5 u.
6. AC-6: Grenades: 10 at start, decrement per throw, deal 5 damage in r=2.0 u, explode on contact.
7. AC-7: Shoot with an enemy within 1.0 u in front triggers a knife attack (damage 3) rather than a shot.
8. AC-8: Rescuing a prisoner gives +500 and spawns exactly one item drop per prisoner.
9. AC-9: Rifleman dies in 1 pistol hit, Grenadier in 2, Cart in 10; scores 100/200/500.
10. AC-10: Every enemy attack plays its telegraph for >= 0.5 s before damage can occur.
11. AC-11: Player respawns at the last checkpoint with pistol, 10 grenades and 2.5 s invulnerability.
12. AC-12: With 0 lives the Continue screen shows a 10 s countdown; Start continues (max 3), otherwise Game Over.
13. AC-13: Extra life awarded at 20,000 and every 50,000 points thereafter.
14. AC-14: Stage has 4 spawn/checkpoints (start, CP1-3), a locked-camera encounter in sections 2, 4, 5, 6.
15. AC-15: Camera never scrolls left; "GO ->" appears when an encounter is cleared.
16. AC-16: Boss has 3 phases at 60 % and 30 % HP, each attack telegraphed >= 0.6 s, weak spot x1.5 in phase 3.
17. AC-17: Defeating the boss triggers Mission Complete with the tally (prisoners x1000, accuracy, time bonus).
18. AC-18: HUD shows score, lives, grenades, ammo and prisoners rescued and updates within one frame.
19. AC-19: Title -> Stage -> Results -> High Score -> Title flow works; high scores (top 5) persist between runs.
20. AC-20: Pause freezes gameplay (timeScale 0) and Options volume sliders change audio levels.
21. AC-21: All input works on keyboard and gamepad via the Input System.
22. AC-22: Destructible stalls (HP 3) break and drop a score item.
23. AC-23: Max 8 live enemies; no enemy spawns on-screen within 3 u of the player.
24. AC-24: No third-party SNK assets or names are present; all names match this doc.

## Open questions
> TODO(design): Name for the heroine and faction are invented placeholders (Rhea "Sparks" Calloway, Iron Jackal Legion) - confirm or replace.
> TODO(design): Vehicle in MVP or Later? Recommended Later (cost); confirm.
> TODO(design): Mid-boss (Bulwark Mule) cut from MVP - confirm.
> TODO(design): Is the project folder/name "Metal Slug X" to be renamed to Metal Blitz (product name, bundle id)?
> TODO(design): Cultural review - want a Moroccan consultant/reader to sanity check props, signage, music.
> TODO(design): Original art direction: placeholder boxes vs free pack (see free-asset-sourcing)?
> TODO(design): Co-op, rebinding, flame/laser weapons, scoreboard online: Later.
> TODO(design): Continue rules - arcade-style score reset on continue vs. keeping score.
