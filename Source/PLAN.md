# The Survival is Real: master plan

## 1. Goal
Thirst, stamina, fatigue and soreness for Kenshi on Meitou Client, with drinks, water gathering and an original stamina arc.

## 2. Rules
- Write our own C#. Zomboid files are a reference for behaviour only and never go into this repository.
- One milestone at a time. A box is ticked only after it works in game.
- Balance numbers live in `Tune` (Needs.cs) until M12 moves them into settings.
- No strain debuff in combat. Soreness only slows skill gains.

## 3. Current state (v0.2.0): compiles against Meitou 0.56.0 and 0.57.0, not yet run in game
Coded: M1-M7 and M10-M12, except presets and sleep on bedrolls. Boxes stay unticked until tested.
Differences from the design: clean misses cost nothing (the game reports no event for them); "death at 48 hours" counts from 0 water;
the meter is labelled Endurance to avoid the KenZzz clash.

## 4. Design and translation
| Zomboid idea (reference file) | Kenshi version | Code |
|---|---|---|
| Fitness level 0-10 (IsoGameCharacter) | Athletics / 10 | `stats.Athletics` |
| Running drains, load makes it worse (IsoPlayer.updateEndurance) | Same, scaled by carried weight | `Encumbrance.Factor` |
| Fatigue slows recovery (IsoPlayer) | Same | recovery multiplier |
| Walking tires you when nearly spent (IsoPlayer) | Walking drains below 25 stamina | tick rule |
| Sleep clears fatigue, last part slower (IsoPlayer) | Fast above 30, slower below; bed beats ground | `InSomething` |
| Weapon weight and Strength (IsoGameCharacter) | Each swing costs more if heavy, less if strong | needs swing hook (check) |
| Stiffness, delayed, wears off (BodyPart, Fitness) | One soreness value, 0-100 | `IExperienceFilter` |
| Thirst over time (IsoGameCharacter.updateThirst) | Thirst rises with time and exertion | tick |

### Soreness (Humans, Shek, Hivers only)
- Sources: swings, hard running, heavy loads.
- Half of new soreness applies at once, half after a few game hours.
- Strength, Athletics, Dexterity gain = `0.5 - 0.4 * soreness / 100`.
- Recovers only when no delayed soreness is pending; much faster in bed.
- Numbers are starting guesses.

### Exhausted (stamina 0)
- Starts at 0 stamina, ends when stamina is back to 25.
- Walk only: no jogging or running (Meitou speed cap hook; verify).
- Strength, Dexterity, Athletics and all melee, block and attack skills act close to 1: very slow swings, weak block, rarely hit.
- While exhausted, walking recovers +5 per game hour (replaces the -5 walking rule, which would otherwise trap them). Standing recovers normally.

### Dehydration (like starving; skeletons exempt)
- 50-100 fine; 25-50 mild penalties and auto-drink; 1-25 heavy penalties, slower stamina recovery.
- 0: health meter drains. After 12 game hours collapse, then gradual damage; death at 48 hours without water.
- Drinking stops damage; injuries heal normally. Verify damage, knockout and kill hooks first.

### Settings (M12)
Use Meitou `AddSettings` with `[Setting(label, Hint, Min, Max, Step)]`; values persist in meitou.user.json.
- Presets: Relaxed, Normal (default), Harsh.
- Thirst: loss per hour, amount per drink, auto-drink level, death on/off.
- Stamina: run, fight, swing and weapon-weight costs, recovery, exhaustion exit level.
- Fatigue: gain per hour, gain per stamina spent, sleep recovery.
- Soreness: on/off, buildup, recovery, gain rate fresh and sore.
- UI: arc on/off, position, size.
- Reset to defaults. Gameplay values must be host-controlled in multiplayer (`Server` flag; verify).

### Drinks
Tea lowers fatigue. Coffee raises it (as requested). Energy drink refills stamina. Collecting gives Kenshi’s Water item, drinkable as is. Boiling comes later (M8). Other drinks are made from Water. More drinkables: drinkables.txt, or "drinkable" in an item’s description.

## 5. Milestones
- [ ] M0 Build: compiles and the mod loads. Test: log has no errors.
- [ ] M1 Water: collect, drink. Test: only works standing in water.
- [ ] M2 Stamina, fatigue, thirst. Test: run, fight, sleep, save and reload.
- [ ] M3 UI: arc position, length, colours; panel. Test: switch characters.
- [ ] M4 Walking rule and two-speed sleep.
- [ ] M5 Weapon swing cost. First confirm swing and weapon weight hooks.
- [ ] M6 Soreness. First confirm race detection and experience filter use.
- [ ] M7 KenZzz compatibility (rename or merge the "Stamina" meter).
- [ ] M8 Gathering polish (containers, animation, boiling).
- [ ] M10 Exhausted state. Test: forced to walk, penalties lift at 25.
- [ ] M11 Dehydration and auto-drink. Test: collapse, rescue, death.
- [ ] M12 Settings. Test: change a value, restart, confirm it stays and applies.
- [ ] M9 Balance pass and release notes.

## 6. Open questions
- Do brewed drinks need ingredients or fire?
- Do animals and skeletons keep thirst, stamina and fatigue? (Currently yes, for all player characters.)
- Send CombatManager and ZomboidGlobals only if you want rates close to Zomboid's.

## 7. Versions and rollback
- Version = `v0.MILESTONE.FIX`; set it in meitou.json, commit, tag.
- Save: `git add -A && git commit -m "M1: water works" && git tag v0.1.1`
- List: `git log --oneline --decorate`
- Look at an old version: `git switch --detach v0.1.0`, return with `git switch main`
- Undo one bad commit safely: `git revert <commit>`
- Back up your game save before testing. Git does not roll back saves.

## 8. Changelog
- v0.1.0: first untested source and this plan.
- v0.1.1: mod title changed to The Survival is Real (not yet tested).
- v0.1.2: own water gathering with Kenshi Water; boiling and BBGoat removed (not yet tested).
- v0.1.3: plan only: Exhausted state and dehydration designed.
- v0.1.4: plan only: settings menu.
- v0.2.0: features coded, compiled against release 0.57.0 (untested in game).
- v0.2.1: built against 0.56.0; minimum game version 0.56.0 (untested in game).
- v0.3.0 (from in-game testing): gauge follows characters and scales with zoom; Alt shows everyone; NPCs have stamina;
  sprint 2 s / jog 6 s at athletics 1; stamina refills while walking; run again at 50; exhausted = half attack and dexterity;
  Endurance bar removed. These replace the earlier stamina and exhausted rules above.
- v0.3.1: gauge no longer divided by UI scale (was drawn too far and too big); left/right and up/down settings in source.
  The shipped DLL was patched by hand for the position fix only; rebuild to get the two settings (untested in game).

- v0.3.2: files reorganized; images moved to textures/. DLL patched by hand for the new image paths (untested in game).

- v0.3.4: exhausted characters are held to walking in combat too (Harmony patch); GitHub build added (untested).
