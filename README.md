# The Survival is Real

Thirst, stamina, fatigue and soreness for Kenshi on Meitou Client (0.56.0 or newer).

## Install
Put these files in `Kenshi\mods\The Survival is Real`, then enable the mod in the launcher.
`meitou.json` and `SurvivalNeeds.dll` must be directly inside that folder.

## Folders
| Place | Contents |
|---|---|
| Main folder | `SurvivalNeeds.dll`, `meitou.json`, `drinkables.txt`, the `.mod` file |
| `textures/` | Stamina bar and panel images |
| `Source/` | C# code, `PLAN.md` and `feedback.md` |

## Build
In `Source`, run `build.bat "C:\path\to\Meitou"`. Needs the .NET 11 SDK. It puts the new DLL in the mod folder.
