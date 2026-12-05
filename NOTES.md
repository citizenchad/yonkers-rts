# Yonkers notes

After every significant pass, add a new entry at the top of this file and overwrite `STATUS.md`. Keep the older entries. Do not put machine paths, credentials, or local save files in either file.

## Alpha 1.2

**Version:** Alpha 1.2, shown on the splash and the main menu.

**What changed:** Each faction now has its own shapes and colors. Lanterns are pale, with long thin aircraft, a low hangar, a light rail wall, and a tall sensor turret with a glowing lamp. Marshals are tan, with a crenellated barracks, a plain turret, rifle troops, and a swept fighter. Wardens are olive and heavier: a plant with stacks, a thick armored wall, a low bunker turret, and a wide tank with a long barrel. Aircraft are smaller and thinner than the last pass. Faction trim marks the nose, the wall cap, or the roof.

**What looks better:** The three lineup shots read as different armies. A pale flying wing is not the olive tank, and the walls are no longer one shared concrete slab. The gunship side view is a slim twin-tail shape with a nose light.

**Known issues:**

- The models are still blocky. Lanterns are a refined low-poly read, not smooth anime surfaces. The dusk sun warms the pale paint, so it does not stay a cool blue.
- `qa-screenshots/gunship-side.png` shows the new silhouette, and the plane is small in that wide frame.
- Some trees still draw on top of black, unexplored ground.
- Planes are still simple. This run's scripted strafe only nosed down to -4.
- The automated run did not click a mine, a ditch, a research, or a skill-tree rank.
- Wall drag is still a straight row or column. Later waves still cap at 120 bodies. Path searches are still limited to six a frame.

**QA:** Play-mode run, log in `qa-screenshots/qa.txt`. Console: errors 0.

- Lanterns lined 3 aircraft. Marshals lined 3. Wardens lined 4. Shots: `qa-screenshots/look-lanterns.png`, `qa-screenshots/look-marshals.png`, `qa-screenshots/look-wardens.png`. Wider yard shots are `faction-air.png`, `faction-balanced.png`, and `faction-ground.png`.
- The rest of the run still held. Post at 28,34. Supplies 220. A rifle moved 1.0 along a path. Fog revealed 658 cells. The scout refueled and launched again. Fire still stopped at 8 trees. The post was alive when the next countdown started.

## Alpha 1.1

**Version:** Alpha 1.1, shown on the splash and the main menu.

**What changed:** Gunships, artillery, mortars, bombers, and cannons can set trees on fire. A rifle cannot. Fire damages the tree and then deletes it, and that cell is no longer blocked. Fire can hop to a nearby tree, but only inside about 10 meters of the spark, only a couple of hops, and only while fewer than 12 trees are burning. Each fire is a tall emissive column, a point light, and a gray smoke cube.

**Known issues:**

- The flames are blocky columns, in keeping with the rest of the art. Smoke is one gray cube and is easy to lose against the dusk sky.
- The test clearing was eight trees. `qa-screenshots/fire-cleared.png` shows scorch marks and a small gap, with the surrounding trees still standing.
- Some trees still draw on top of black, unexplored ground. `qa-screenshots/combat.png` shows that leak.
- Planes are still low-poly. One strafe in this run nosed down to -16. Another stayed near level.
- The automated run did not click a mine, a ditch, a research, or a skill-tree rank.
- Wall drag is still a straight row or column. Later waves still cap at 120 bodies. Path searches are still limited to six a frame.

**QA:** Play-mode run, log in `qa-screenshots/qa.txt`. Console: errors 0.

- Farmland had 182 trees. A rifle lit 0. A gunship lit 2. A moment later 4 were burning and 2 had caught from a neighbor. The cluster then died out at 8 trees. Peak was 8, under the cap of 12. None were still burning. The stump cell was open. A tree farther from the spark did not catch.
- `qa-screenshots/fire-start.png` and `qa-screenshots/fire-spread.png` show the yellow columns on the canopies. `qa-screenshots/fire-cleared.png` shows those columns gone and dark scorch squares left behind.
- The rest of the run still held. The post was at 28,34. Supplies were 220 after the wall line and a turret. A rifle followed a path and moved 1.8. Fog revealed 658 cells. The scout refueled and launched again. All three factions built. The first wave waited, and the post was alive when the next countdown started.

## Alpha 1.0

**Version:** Alpha 1.0, shown on the splash and the main menu.

**What changed:** The player places the command post on dry ground and expands from there. There is no free wall ring and no map shift that recenters the world on the click. A run starts with 280 supplies. Units can be selected, given a move order with a formation preview, and set to Hold, Chase, or Attack-Move. Ground units path around blocked cells. Fog of war hides unexplored terrain. Producers can auto-queue. New pieces: engineer, mortar, bomber, mines, slow fields, clear and ditch tools, a four-branch scrap skill tree, and four in-run researches. The camera zooms faster and can edge-scroll. Settings can toggle edge scroll and fog.

**Known issues:**

- Some trees still draw on top of black, unexplored ground. `qa-screenshots/combat.png` shows that leak.
- Planes are smaller and bank less extremely. They are still low-poly. The scripted strafe hit, and the nose stayed level in that sample.
- The automated run did not click a mine, a ditch, a research, or a skill-tree rank. Those paths compile and have buttons.
- Wall drag is still a straight row or column. Later waves still cap at 120 bodies.
- Path searches are limited to six a frame. That is a step toward large battles, not a huge horde.

**QA:** Play-mode run, log in `qa-screenshots/qa.txt`. Console: errors 0.

- The clicked cell became the post at 28,34. Supplies were 220 after the wall line and a turret, down from 280. No starter ring.
- A rifle was ordered along a path (`path True`) and moved 1.8. Fog revealed 658 cells around the post.
- Maps still differ. Farmland 20556 verts. Hills 22648. Swamp 18920, y 0.16–0.50. Bottleneck 17968. Reroll seed 355431 changed the mesh to 18188 verts.
- Scout climbed from y 0.70 to 5.50. Forced empty tank entered return, and the extra ticks refueled it and launched again (fuel 17.3, y 5.50). Gunship cruise was y 3.70 with roll -28. A pass took a zombie from 24 hit points to -4.
- First wave waited. The run reached the next countdown with the post at full health. All three factions built. A raised cell stayed at height 2.
- `qa-screenshots/placement.png` is the map before the post is placed. `qa-screenshots/faction-ground.png` is an open yard with a plant and a tank, not a free wall ring.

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
