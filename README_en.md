# Seraph Status HUD

**Seraph Status HUD 1.0.0** for Vintage Story **1.22.x** shows active effects, bleeding on targeted creatures and environmental alerts in the upper-right corner of the screen. Hover over an icon to see what triggered it, how strong the effect is or how much time remains.

[简体中文](README.md) · [Icon preview](icons/preview.png) · [API documentation](API.md)

> Seraph Status HUD is an unofficial, fan-made Vintage Story mod. It is not affiliated with Anego Studios. All rights to Vintage Story materials remain with their respective owners.

## Installation

Place `seraphstatushud-1.0.0.zip` in the `Mods` folder of your game data directory. Leave the file zipped. Install it once for singleplayer. For multiplayer, install the same version on the server and every client.

## Compatibility

All integrations below are optional. Icons appear only while the corresponding conditions are active. When the last effect ends, the HUD hides the icon area.

| Mod | Integration | Notes |
| --- | --- | --- |
| Seraph: A Living Survival Simulation 1.0.24 | Player status | Shows bleeding, dehydration, drowsiness, dark adaptation and tea alertness. Seraph continues to provide the gauges, body diagram and character panel. |
| Herbal Infusions 1.42.2 / 1.47.0 | Herbs and drinks | Supports 13 ingredient effects, 12 wood-aging effects, shared drinking and intoxication. Hover for stat changes and remaining in-game minutes. |
| SlowTox 5.1.0 | Alcohol and tolerance | Distinguishes tipsiness, drunkenness and excessive drinking. Shows changes to melee damage, mining speed and walking speed, plus residual tolerance after sobering up. |
| Progressive Bleeding 1.7.1 | Target bleeding | Aim at a bleeding creature to see stacks and HP lost per second. Looking away clears the icon. Applies to non-player creatures only. |
| Downed 2.10.1 | Rescue and recovery | Shows whether you can be revived, are in critical condition or are unconscious. Hover for the phase countdown or a pending server decision. |
| Opttage IA 0.9.3 | Fire deterrents and meat bait | Shows fires within deterrent range and active meat bait you dropped. Carrying meat alone does not trigger the bait indicator. |
| Real Smoke 2.0.0 | Smoke exposure | Detects smoke within half a block of your eyes. The icon indicates exposure alone and cannot tell you whether you are taking damage. |
| Smoke and Scent | Campfires, smoke and meat scent | Nearby lit campfires, smoke exposure and the scent of raw meat or carcasses you carry can all appear at once. |

## Features

- **Icon layout** — The HUD starts with two columns of 48 × 48 icons spaced 6 GUI units apart. It moves around the minimap and other interface elements, adding columns or shrinking icons when space is tight.
- **Dark adaptation** — With Seraph installed, a gray eye means your vision is adjusting to the dark. Once you adapt, the eye opens and small white glints appear.
- **Bleeding severity** — The streaks on the target icon indicate severity. One stack is light, two are moderate and three or more are heavy. Hover for the exact count.
- **Intoxication** — When intoxication is enabled in SlowTox, the HUD uses its drinking stages and hides the duplicate Herbal Infusions icon. Ingredient, aging and shared-drink effects keep their own icons.
- **Environmental alerts** — Opttage IA and Real Smoke work independently of Smoke and Scent. When several mods trigger the same icon, the tooltip lists each source. For example, the meat icon can show both raw meat in your inventory and active bait you dropped earlier.

![64 distinct status icons and badges](icons/preview.png)

## Herbal Infusions effect limit

Herbal Infusions keeps up to three ingredient effects by default. At the limit, a new effect replaces the one with the least time left. Aging and shared drinking use separate slots. Aging effects from different woods replace one another.

To change the limit, edit `MaxActiveBuffs` in `ModConfig/herbalinfusions.json` in singleplayer or on the server, then reload the world. This changes how many bonuses apply. You need to regain any effects that were already replaced.

## Development and build

Mod authors can use the [client API and examples](API.md) to publish icons and localized tooltips without referencing the HUD assembly.

Building from source requires PowerShell 7 and the .NET 10 SDK. Replace the example path with the client directory containing `VintagestoryAPI.dll` and run the command from the repository root.

```powershell
./build.ps1 -VsGamePath 'D:\Games\VintageStory'
```

The build uses the included PNGs and writes `artifacts/seraphstatushud-1.0.0.zip`.

## Authors and licensing

HansJack developed the mod. Status icons are by ch4Ver and HansJack.

The [MIT License](LICENSE) covers the project code. CC0 1.0 applies only to the rights HansJack can waive in original contributions to the designated icons. Game and third-party materials retain their own terms. See [Asset Credits](ASSET-CREDITS.md) and [Third-Party Notices](THIRD-PARTY-NOTICES).
