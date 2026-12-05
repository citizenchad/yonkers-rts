# Yonkers notes

After every significant pass, add a new entry at the top of this file and overwrite `STATUS.md`. Keep the older entries. Do not put machine paths, credentials, or local save files in either file.

## Alpha 0.8

**Version:** Alpha 0.8, shown on the splash and the main menu.

**What changed:** QA notes now live in the repo. `NOTES.md` keeps the history. `STATUS.md` is the short current page and is replaced each pass.

**Known issues:**

- An empty tank starts the return, but a hard bank can circle the pad. This run descended to about y 0.65 and was still returning with fuel 0 when the extra ticks ended.
- Aircraft are still box meshes. Tight turns bank to a knife edge.
- Wall drag is a straight row or column.
- Later waves stop adding bodies at 120. Hit points and the brute mix keep rising.
- A locked screenshot file can fail the first save. This run threw one IOException on `qa-screenshots/bottleneck.png`, then rewrote the file.

**QA:** Play-mode run, log in `qa-screenshots/qa.txt`.

- Maps still differ. Farmland 20480 verts, y 0.50–1.50. Hills 22880 verts, y 0.50–2.00. Swamp 18952 verts, y 0.16–0.50. Bottleneck 17684 verts, y 0.50–2.00. Reroll seed 739630 changed that mesh to 18148 verts.
- Scout takeoff went from y 0.70 to 5.90, attack state, fuel 18.6, then 16.4 while banked (roll -52). Forced empty tank entered return (fuel 0, about 3.4 m out, nose -14). It did not finish refueling inside the scripted window.
- Gunship reached cruise at y 4.10, fuel 23.8, roll -46. A strafing pass nosed down to -16 and took a 24-hit-point zombie from 24 to -4. Damage 28, range 12.5, cost still 22.
- Dragged wall occupied a cell. A turret placed. A raised cell stayed at height 2 and the terrain mesh stayed.
- First wave waited. After start, the run reached wave index 1 and went back to waiting. `allSpawned` stayed false. The command post was at full health.
- Air, balanced, and ground each built their building and a unit.
- Console: one IOException while saving the bottleneck screenshot. No compile errors. Gameplay checks above still completed.

## Alpha 0.7

**Version:** Alpha 0.7.

**What changed:** The gunship became a wide attack plane with a chin gun, engine pods, stores, and twin tails. Scout, gunship, and fighter bank into turns and nose down on a pass.

**Known issues at the time:** Box meshes, knife-edge banks, axis-aligned walls, wave cap of 120. The wide combat frame did not show the aircraft.

**QA:** Play-mode, errors 0. Scout climbed, banked (roll 52), returned, and relaunched on a full tank. Gunship cruise roll -46. Strafe damage 28 dropped a zombie from 24 to -4. Walls, four map presets, three factions, and the endless wave loop all ran.

## Alpha 0.6

**Version:** Alpha 0.6.

**What changed:** Planes take off, fly a sortie, and return to the pad on low fuel. Walls drag out as one solid line. The map grew to 56 by 68 around the same yard.

**Known issues at the time:** Aircraft were simple, banks were milder, and a drag could not turn a corner.

**QA:** Play-mode, errors 0. Scout climbed from y 0.70 to 5.90, returned, refueled, and launched again. A dragged wall blocked a cell. The four presets kept different heights. The first wave waited, then the run continued.

## Alpha 0.5

**Version:** Alpha 0.5.

**What changed:** Dusk art got thicker, and waves no longer end on a final victory. The horde grows until the command post falls. Headcount caps at 120.

**QA:** Play-mode, errors 0. Four presets rendered with different height ranges. The first wave waited. Clearing a wave started the next countdown.
