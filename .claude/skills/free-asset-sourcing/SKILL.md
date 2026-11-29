---
name: free-asset-sourcing
description: Find, license-check, download and import free 2D/3D art, audio and fonts (CC0 or commercial-friendly) or Unity-provided samples, and record credits in docs/ThirdPartyAssets.md. Use when a feature needs sprites, tilesets, models, textures, VFX, sounds or music and no original asset exists yet.
---

# Free asset sourcing

Goal: get usable placeholder or final assets **legally**, keep them organized, and keep credits.

## Hard rules
- **Allowed licenses**: CC0 / Public Domain (preferred), CC-BY 3.0/4.0 (credit required),
  publisher licenses that explicitly allow commercial use in games (e.g. Unity Asset Store EULA,
  itch.io/CraftPix pack licenses that say so). Read the license text on the page **and** in the
  downloaded archive.
- **Forbidden**: CC-BY-NC / NC-SA / ND (non-commercial or no-derivatives), "personal use only",
  unclear/no license, AI-scraped packs without provenance, and **any ripped commercial game
  assets** (Metal Slug/SNK sprites from sprite-rip sites, sounds ripped from games). When unsure → don't
  use it; ask the user.
- Ask the user before downloading packs > 100 MB or importing a `.unitypackage`.

## Where to look (see `references/sources.md` for details and URLs)
1. **Unity-provided first** – Package Manager samples (2D Animation, URP, Input System,
   Tilemap Extras), Unity Asset Store free packs (user must click "Add to My Assets" with their
   account; then import via Package Manager → My Assets).
2. **CC0 libraries** – Kenney, Quaternius, Poly Haven, ambientCG, Kay Lousberg (free packs),
   OpenGameArt (filter CC0), Freesound (filter CC0), Sonniss GDC bundles (royalty-free).
3. **itch.io free game assets** – only packs whose page states commercial use is allowed.

## Workflow
1. Define the need precisely (style: pixel art 32 PPU, palette; size; animations needed:
   idle/run/jump/shoot/die; format: PNG sheet, Aseprite, FBX/glTF, OGG/WAV).
2. Search the sources (WebFetch/WebSearch). Prefer one coherent pack over mixing styles.
3. Verify license → note URL, author, license, date.
4. Download into `_Downloads/<Source>_<Pack>/` (git-ignored) with `curl -L -o` /
   `Invoke-WebRequest`; unzip there. Inspect `.unitypackage` contents with
   `unity assets inspect <file>` before importing.
5. Copy **only the files needed** into `Assets/ThirdParty/<Source>_<Pack>/` (keep the original
   `LICENSE`/`License.txt` next to them). For `.unitypackage`: `unity assets import <file>`
   (Editor must be closed for batch import; asks permission). Unity creates `.meta` files – never write them.
6. Set import settings through the Editor (pixel art: Point filter, no compression, PPU 32;
   models: scale 1, materials extracted to URP) – see `unity-2d-specialist` / `unity-3d-specialist`.
7. Append a row to `docs/ThirdPartyAssets.md` (create with this header if missing):
   `| Asset | Author | Source URL | License | Path in project | Credit required |`
8. Report what was imported, where, the license, and any credit line to add to the game credits.
