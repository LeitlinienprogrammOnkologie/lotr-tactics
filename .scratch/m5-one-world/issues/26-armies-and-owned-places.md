# 26: Armies and owned places

**Part:** 5C

**What to build:** The reviewed armies and owned places are scenario data.

**Blocked by:** 22, 25

**Status:** done

- [x] Every army and owned place is as reviewed, and the content tests cover them.
- [x] With no anchors, no unroused force leaves its home in the first three months, and the Done section says which armies meet and fight.

**Done (agent), 4 December 2026:**

- **The data.** `data/scenarios/war-of-the-ring/armies.json`, listed last in `scenario.json`'s `files`, holds the owned places and the armies of the accepted `docs/war-of-the-ring/armies.md`, as it has them:
  - `places`: the 93 owned places, the 35 fortified ones in their table's order with their fortifications, then the 58 open ones by owner in the order of their table, with none. The 49 places no one owns aren't listed. `harad`, `rhun` and `umbar`, the edge places, have their owners, and `umbar` its fortifications of 2.
  - `armies`: the 48 armies of 17 factions in the document's order, which is the cast's order of factions, each with its id, name, faction, strength, morale, `at` its home, `marchPace` (written out, 1 too), its leader where the document names one (22 do), and one goal, `holdPlace` its home at weight 4. No army has a capture goal, so none has one on an edge place.
  - **Nothing departs from the document**, so `armies.md` didn't change. The data was written from its tables by a throwaway script, and the tests read them again.
- **`scenario.json`** gains what armies need, which ticket 25 left out:
  - The fourteen templates for armies marching and sighted, battles and sieges, armies destroyed, retreating and routing, characters killed or taken in battle, places captured and armies losing their leader. They're the later slices' sentences, the army's name read as a plural, with "on the way from" as the cast's sightings have it, and `battleEnds` naming the sides: `{losses:free-peoples}` and `{losses:shadow}`. The templates anchors' effects need (`armyRemoved`, `effectSkipped` and the like) are 27's.
  - `battles`: the eleven values Helm's Deep and Rohan and the Ents share, the battle danger of 1 among them where the default is 2. **With them the review's trials come out again**: I changed one army's hold of its home into an order to capture (weight 100, 4 for Osgiliath) in a throwaway copy, 60 seeds of 90 days each. Mirkwood's Orcs take the Elvenking's halls in 3 of 60 after 10 or 11 days of fighting, the Morgul host takes Osgiliath in all after 1, the Black Gate's Orcs Cair Andros in all after 1 or 2, the Easterlings Dale in all after 3 to 6, and Moria's Orcs never take Caras Galadhon, all as the review found. Dol Guldur's Orcs take Caras Galadhon in 14 of 60 after 9 to 35 days, where the review had 12 of 60 after 9 to 20.
- **Which armies meet and fight in the first three months: none.** No army leaves its home, loses a man or a point of morale, sees anyone, is seen, fights or takes a place, and no place changes owner. Sight reaches those at one's own place and those on a way from it within a day's travel, never another place, so armies holding their homes see only each other at a shared home, all friends. With no anchors no army marches, and no enemy comes to any army's home or onto a way out of it: the travellers, the Black Riders and everyone else keep to the ways ticket 25 found. The same holds for a whole year:
  - In 200 seeds played to 23 September 3019, no army moved or changed on any day, and no entry of the chronicle names an army.
  - `batch` of 1,000 runs: every run undecided by the ending rule, no place captured and no army broken.
  - The chronicle of seeds 1 to 3 over the whole year is the same to the byte as with the scenario of ticket 25 (e1aa96e's data), which has no armies. Only `run`'s closing table of armies is new.
- **Sightings.** The armies add none, as they see no one, so the chronicle is ticket 25's. In the three months, 571 to 651 of its 634 to 714 entries are sightings in seeds 1 to 20, about 90% (seed 1: 619 of 682). In a year it's about 2,960 of 3,020. I changed no rule, as the user has the question.
- **How long it takes**, in Release on this machine: a three-month run takes about 2 to 3 ms of play and a year 7 to 11 ms, in turns of 20 runs once the code is warm, and up to 12 and 55 ms in the first turns. `lotr-tactics run` plays the year to the ending rule in 1.06 s, nearly all of it starting and loading, and `batch` of 1,000 years in one process takes 7.7 s.
- **Tests** (`T/WarOfTheRing/`):
  - `ArmiesList` reads `armies.md`'s tables: each army row under its `### <name> (`<faction>`)` heading in `## The armies`, and the tables under `### Fortified places`, `### Open places` and `### Places no one owns`. It fails on a row it can't read.
  - `WarOfTheRingArmyTests` (7): the armies are the review's, in its order, with faction, strength, morale, pace, home and leader; each holds its home at weight 4; the owned places are the review's with their owners and fortifications, and every place of the map is in exactly one of its three tables; every army's home is its own faction's, but Erech, which is Gondor's while the Oathbreakers stand there; each leader starts alone at the army's home and leads only it; no army shares an id with an army, faction, character, company or place, or a name with an army or company; and battles take the later slices' values. Each failed on data changed for the purpose and put back: the strength of Lossarnach's men, Pelargir's fortifications, Erech left without an owner (two tests), Erebor's weight, Dale's leader, the Huorns given Treebeard's company's name, and a battle danger of 2.
  - `WarOfTheRingThreeMonthsTests` (seeds 1 to 5): every army stands at its home with its strength and morale on each of the 90 days to 23 December 3018, no army is broken, no place taken or changes owner, no entry names an army, and everyone is active. It failed with the Morgul host ordered to capture Osgiliath, as did ticket 25's month test, since Gothmog went with it.
  - `WarOfTheRingMonthTests`: its comments say that the armies hold their homes. It passed unchanged with the armies in.
- **Docs.** Design §16: the War of the Ring's battle danger of 1, and why its battle values are the later slices'.
- **Wheel of Time check:** nothing generic was built, only content and its tests.
- **Expected files changed:** none. No slice file and nothing of the Ember War changed.
- **Merge.** `m5-one-world` hadn't moved from my base (e1aa96e), so there was nothing to merge.
- **Checks.** Release build with 0 warnings. `dotnet test`: 2,393 passed, none skipped or failed (2,381 before). `baseline/compare-slices.sh` with 100 seeds and batches of 1,000: 900 runs and 9 batches, none differ. The web checks weren't run, since nothing they read changed: `data/scenarios/` isn't served yet.
- **For later tickets:**
  - 27, orders: `rewriteArmyGoals` puts its goals in place of all the army's, its hold of its home among them. An army an order sends out holds nothing it isn't told to.
  - 27, sight: an army learns of an enemy only once one stands at its place or on a way out of it within a day's travel, so a roused host is seen only after it sets out, and the next army on its way learns of it a day or less before it comes. Every army holds its home at weight 4, at which a small one may still flee a great host it knows of (armies, "23, small armies"), so an order that has to keep one in place needs a greater weight.
  - 27, leaders: 22 armies have leaders, among them Treebeard (`ents`), Elfhelm (`eoreds`), Théodred (`theodreds-riders`), Gothmog (`morgul-host`) and Uglúk (`ugluks-band`). Their companies go where their armies go, so an anchor that gives one of them a goal of their own moves them only once the army is gone or they no longer lead it, and anyone who joins their company marches with the army.
  - 27, templates: `armyRemoved` for `ents-break-isengard` and `huorns-swallow-the-host`, and `effectSkipped`. No anchor should need `armyAppears`, since every army is there from the first day.
  - 27 and 29: the order of the armies is the document's, so the Dunlendings stand before Isengard's armies and a place they take together goes to Dunland (anchors, "What the slices assumed").
  - 28: the scenario lists 19 files. `batch` now prints a row of captures for each of the 142 places.
  - Anyone changing the armies or the owned places: change `armies.md` and `armies.json` together. The tests read its tables (`## The armies` with its `### <name> (`<faction>`)` headings, `### Fortified places`, `### Open places`, `### Places no one owns`), so a rewrite of the prose touches nothing.
