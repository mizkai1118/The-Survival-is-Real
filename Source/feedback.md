# The Survival is Real: feedback list

Rules: one item at a time, highest priority first. Test in game before starting the next.
Status: Open, Ready to test, Done.

## Done

| Item | Version | Result |
|---|---|---|
| Stamina bar too far from the character | v0.3.1 | Done, confirmed in game |
| Texture folder and tidy files | v0.3.2 | Done, confirmed in game |
| Images missing in v0.3.2 | v0.3.2 | Works with mod files directly in the mod folder |

## Open, in priority order

### 1. Combat ignores stamina (major bug)
- **Report:** In combat, my characters and NPCs (for example Sand Ninjas) keep running and charging, even in a chase.
- **Wanted:** Running, jogging and weapon swings use stamina in combat too. An exhausted character cannot keep running, in or out of combat.
- **Cause (from Meitou 0.56.0 source):** The game applies a mod's speed limit only out of combat (`SpeedCaps.Apply`).
- **Planned fix:** Use a Harmony patch so the exhausted limit also works in combat (`MovementSystem.PathSpeed` and `SteerToAim`).
- **Test:** Chase and be chased until stamina is empty. Both sides must slow to a walk.
- **Status:** Code written (v0.3.4), waiting for the GitHub build and a game test

### 2. Stamina bar flickers (major bug)
- **Report:** While running, the bar sometimes flickers on and off.
- **Wanted:** A steady bar while stamina is used by running, jogging and combat.
- **First check:** Two possible causes, neither confirmed: a new image loading each time the level changes, or stamina moving around the "full" point where the bar hides.
- **Found in Meitou 0.56.0 docs:** An image shows nothing until it has loaded on its first draw, which fits the first cause.
- **Test:** Jog, sprint and fight while zoomed in and out.
- **Status:** Open

### 3. No stamina for animals and skeletons (medium)
- **Wanted:** No stamina, no exhaustion and no bar for animals and skeletons.
- **Test:** Run animals and skeletons, then show everyone's bars.
- **Status:** Open

### 4. Alt + X shows everyone's stamina (medium, control change)
- **Wanted:** Alt + X shows NPC bars, instead of Left Alt alone.
- **To decide:** Hold the keys, or press once for on and again for off.
- **Status:** Open

### 5. Portrait Side Bar stamina (new feature, large)
- **Wanted:** A setting to choose "Genshin style" (beside the character) or "Portrait Side Bar" (right beside the portrait, so the view is not covered).
- **First check:** Whether Meitou lets a mod find where the portraits are on screen.
- **Test:** Switch the setting, change interface scale, select different characters.
- **Status:** Open

## Noticed by Claude in the code (not reported, not tested)

- Dehydration may still kill when "Death from dehydration" is off.
- An item described as "undrinkable" counts as drinkable.
- Parts of PLAN.md describe older stamina rules.
