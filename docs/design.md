# lotr-tactics: design

Agreed on 2026-11-30 in a design grilling session, and revised on 2026-12-02 in a second one that made a scenario one war across its whole world and the engine a generic simulator of such wars. A third, on 2026-12-03, settled Fate's reach, price and hinges, and widened the goal to epic fantasy worlds that evolve. Terms in **bold** are defined in [GLOSSARY.md](../GLOSSARY.md); the load-bearing decisions have ADRs in [docs/adr/](adr/).

## 1. What it is

A strategy simulation of the War of the Ring that mostly plays itself. Each **run** replays the events of *The Lord of the Rings* across the whole theatre of the war at once, but the book's events happen only if the simulation leads there, so runs diverge into many different outcomes. The player is **Fate**: they watch and occasionally tip the odds.

- **A generic simulator of epic fantasy worlds that evolve, proved on the War of the Ring** ([ADR-0008](adr/0008-whole-world-scenarios-for-any-setting.md), amended). Within a war the world changes for good, and the world a war leaves behind can start the next one. Other wars of Middle-earth, such as the War of Wrath or the war of the Elves and Sauron in the Second Age, or other settings, are scenarios it could run. The engine grows by adding mechanics with generic names, and everything particular to a setting is data. A second setting is decided once the War of the Ring runs as a whole world. *The Wheel of Time* is the leading candidate, and until then every generic mechanic from milestone 5 on is checked against what it would need.
- **Personal and non-commercial.** It's not for public release, so canon names and lore can be used freely.
- **Source canon is Tolkien's published works and those his family edited**: *The Hobbit*, *The Lord of the Rings* with its appendices, *The Silmarillion*, *Unfinished Tales*, *The History of Middle-earth*, *The Nature of Middle-earth* and the *Letters*. Never the films or later adaptations.
  - The War of the Ring's **anchors** come only from *The Lord of the Rings* and its appendices, apart from the long shots with no canonical basis (§3). Appendix B, "The Tale of Years", is the backbone of the anchor timeline.
  - **Incidents** (§4.1) and **monsters** may draw on the whole canon, or on plain geography, and each records its source.

## 2. Scenarios and time

- A **scenario** is one war, simulated across its whole world from one canonical start ([ADR-0008](adr/0008-whole-world-scenarios-for-any-setting.md)). It's pure data: calendar and start date, the map, the **starting world** (every faction, character, army and item, and who is where), the sides and their hostility, **anchors**, **verdict** conditions, settings (battles, detection, contests, sway, the ending rule) and the **fate budget**. The engine has no setting's content of its own ([ADR-0005](adr/0005-engine-knows-no-middle-earth.md)).
- **The War of the Ring** starts on 23 September 3018, when Frodo leaves Bag End. Every run starts there. It runs until the ending rule (§10) fires, not to a fixed date, and plays on past the war's verdict.
- **The same rules run everywhere, every day.** Every faction, character and army exists from the first day and acts on its own goals and beliefs, whether or not anything is happening near it. There's no coarser mode for quiet regions.
- **Nothing appears from nowhere.** A force that exists on the start date is in the world from the first day. An unroused force, such as the Ents, the Huorns, the éoreds or the Rangers, is an ordinary army holding its home place, and anchors, and from milestone 6 incidents, rouse it by rewriting its goals. An anchor adds an army only for a force truly raised during the war, such as the muster of Dunharrow, until there's a mechanic for mustering.
- **Each being has one id** in a scenario, with its values as they stand on the start date.
- **Data layout**: a scenario is a folder, such as `data/scenarios/war-of-the-ring/`, split by kind: the scenario file (calendar, map and settings), factions, characters (one file per people or faction), armies, items, and anchors (one file per arc, so each milestone adds files rather than editing one). `scenario.json` lists the other files in order, since a browser can't list a folder and a fixed order keeps runs deterministic. A listed file may hold any of those lists, and the companies and the places' owners and fortifications too, so a people's companies can stand beside its characters. One with anchors names their arc. The engine reads the files as one scenario, in the listed order. An id defined twice is a load error naming both files, and every load error names the file it's in. A scenario may also be a single file, as the fixtures are.
- **Scenarios share only what they reference**: calendars, and a library of common incidents in `data/incidents/`. Each scenario has its own map, cast, factions and anchors, so a being who lives through several ages, as Galadriel, Elrond or Sauron, is defined anew in each with the values of that age.
- One **tick** is one day. The calendar belongs to the scenario. The War of the Ring uses Shire Reckoning, twelve 30-day months plus the extra days.
- **The slices are test fixtures.** The road to Rivendell, Helm's Deep, and Rohan and the Ents were milestones 1 to 3's scenarios. They live in the tests, frozen with their golden runs and tuned shares, as benches for one mechanic each, and aren't kept in step with the War of the Ring. They keep the date end conditions a slice needs (§10).
- **The invented test world** is a fourth fixture, the Ember War (`tests/LotrTactics.Tests/Fixtures/the-ember-war/`), set in no book, on its own map and its own calendar (the Lantern Count). Two allied realms, the Crown and the Marches, fight a horde hostile to both, until an anchor turns the Marches against the Crown and makes peace between them and the horde. Its fate points are priced by the odds (§3), and it has one hinge. It has golden runs with and without placements, its tests show each rule of a war among many sides in play, and it grows a case with each later generic mechanic ([ADR-0008](adr/0008-whole-world-scenarios-for-any-setting.md)). A build test checks that the core's compiled names and strings say neither "good" nor "evil", so no fixed pair of sides can come back.

## 3. The player: Fate

- Fate takes no side and has no objective. A run ends on its own terms and leaves a **chronicle**.
- Fate acts **only on anchors**, and in a scenario of a whole war only on its **hinges** ([ADR-0010](adr/0010-fate-works-on-the-odds-of-hinges.md), from milestone 5): the few anchors in each arc where the story is really in doubt, at about 50–85%, and the long shots. Anchors that follow from an earlier one are shown, but Fate can't place on them. Tuning an arc to Fate's reach (§15) can take a chance outside that: the Road's has a hinge at 95% and an anchor that follows at 75% (§16).
- One whole **fate point** doubles or halves a hinge's odds, so no hinge ever becomes certain. At most 4 points stand on one hinge, for or against, counted before the early bonus. Points for and against never stand on one hinge together: Fate withdraws first to place the other way.
- The slices keep the price they were tuned with: 1 point shifts any anchor by 10 percentage points, with none of the rules on hinges, early points, limits and the cost of withdrawing. Which of the two **fate prices** a scenario has is in its data, and so is every number of either.
- Fate does not act on **incidents** (§4.1). They are colour drawn at random, outside Fate, so the fate budget keeps its meaning ([ADR-0007](adr/0007-incidents-are-outside-fate-and-change-no-state.md)).
- A **placement** can be made at any time, even before the anchor's preconditions arise. It applies if and when the anchor rolls.
- **Committing early pays, and is a gamble.** Points that have stood for 30 days when their hinge rolls count one and a half times, each placement by its own age, for or against. If the hinge never becomes possible, the points stay locked.
- A placement can be withdrawn until its hinge rolls. On the day it was made that returns all of its points, as an undo. After that a withdrawal returns a share of the points it takes back, rounded down over all of them together: half to start with, as in the Ember War, so a single point is lost and two return one. The share is scenario data (`fate.odds.withdrawal.returns`), from none to all, to be tuned like the rest. If some of them were placed that day, those come back in full, and the share is of the rest. Fate's account says how many points were lost, and they can't be placed again.
- A placement made after its anchor has rolled has no effect and costs nothing. But what Fate gives a run is checked as if no anchor ever rolls, so a late placement can still be refused, as when it would go past the limit with the points already spent there.
- The budget is fixed per scenario, with no regeneration: one pot for the whole war, its aftermath included. It's about 12 points for the War of the Ring, to be tuned, and a whole number wherever Fate places whole points.
- **Reach**: spending the whole budget well on the Ring's destruction brings it from 10–15% of runs to about 40%, and in each arc 3 points spent well move its main outcome by 10 to 20 percentage points, for or against. No arc lacks a lever (§15).
- Events with no canonical basis, such as "the Eagles come", are anchors with a near-zero base probability that Fate can raise. They're hinges.
- Every placement is recorded as a timestamped input, so a run stays reproducible.

## 4. Canon and emergence: anchors

A pure re-enactment would be a cutscene. A pure simulation would lose most runs to Sauron, because the canonical victory is a long shot by design. Anchors sit in between ([ADR-0001](adr/0001-canon-as-conditional-anchors.md)).

- An **anchor** is a canonical event, or in an invented world one its author wrote, with **preconditions** on the run's state (who is where, a date window, which anchors have already fired, a battle being fought at a place, who owns a place, where an army stands, which side a faction is on, whether two sides are hostile, whether an item has been destroyed, who holds an item) and a **base probability**.
- It rolls only when its preconditions hold. If the Fellowship took the Gap of Rohan, "Gandalf falls in Khazad-dûm" never rolls.
- It rolls once, on the first day its preconditions hold. Whether it fires or not, it never rolls again.
- Preconditions on the war are checked at the end of the day, after the day's battles and before its captures. An anchor on a battle rolls on a day a round is fought there, even one that ends the battle. An anchor on a place's owner sees a capture the day after it. An army that has routed or been destroyed is at no place. An anchor on a faction's side, or on whether two sides are hostile, sees them as they stand when the anchor is considered, including a change of side or of hostility an earlier anchor in the list brought about that day.
- Anchors chain: preconditions can name other anchors that have fired. Most anchors in a chain follow, and a hinge is where the chain can go another way.
- A hinge's base probability is above 0% and below 100%, since odds can't move either. A scenario with the odds price doesn't load otherwise.
- Each anchor records its **source** in the scenario's own words, such as "Appendix B" or "a legend of the Crown", so nothing assumes there is a book. With the odds price every anchor needs one, and the slices' anchors have none.
- An anchor may name the one it **follows**, in its own arc or another, and never round in a circle. That is for the viewer, which folds followers away (milestone 5). Nothing in a run reads it, so the preconditions still say what must have happened.
- An anchor can also be written for a **role**, such as "a ruler who dies with no heir", and fits whoever fills it in that run ([ADR-0001](adr/0001-canon-as-conditional-anchors.md), amended). How is decided with the rule primitive (milestone 6).
- When an anchor fires, it applies effects from a fixed set:
  - change a character's **state**, which frees a dominated character made active
  - move characters
  - transfer or destroy an **item**
  - rewrite **goals**
  - shift a faction's **disposition** toward or away from a side, which a fixed faction's skips
  - make two sides hostile, or end their hostility (§5), which is skipped and noted if it already holds
  - add or remove an **army**, adjust its strength or morale, or rewrite its goals, as an order sends it out or rouses a force holding its home
  - adjust a **pool**
  - **plant a belief**, true or false
- Preconditions on items ask whether an item has been destroyed, or whether a character, or someone on a side, holds it, each or its opposite. They see items as they stand when the anchor is considered, and the side the holder is on then. No one holds a destroyed item.
- An effect that can no longer apply when its anchor fires, such as harming a character who's already dead, a hand-over the holder refuses or destroying an item away from the one place it can be destroyed, is skipped, and the chronicle notes it. The anchor's other effects still apply.
- Examples: the Council of Elrond rewrites the company's goal to "destroy the Ring at Sammath Naur". Pippin's look into the palantír plants a false belief in Sauron that a hobbit carries the Ring towards Isengard.
- Canon is also nudged softly: the goal weights and route preferences in the scenario data lean towards what happened in the books, so the conditions for anchors arise often without being forced.

### 4.1 Incidents

Between anchors the world would be quiet. **Incidents** are small, non-canonical events drawn at random for a company or an army where it stands or travels: rain on the road, gossip at an inn, midges in a marsh, deserters slipping away in the night. They only nudge a run. Canon and the big turns stay with anchors, and Fate can't act on incidents ([ADR-0007](adr/0007-incidents-are-outside-fate-and-change-no-state.md)).

- **Place incidents** belong to one place. A company or army meets them on a day it comes to the place, stopping there or passing through, not while it waits there, so places give their colour to travellers and a company waiting somewhere doesn't spend it first. Each happens at most once per run, whoever meets it. **Common incidents** can happen anywhere their filters allow, at a place or on a route, to each company or army at most once per run, so nobody reads the same entry about themselves twice; after one happens, nobody meets it for a cooldown.
- **Data**: place incidents live in a file per map, `incidents/<map>.json` beside the scenario's `maps/` folder, keyed by place id, so every scenario on that map shares them and the map stays as its import writes it (§13). The slices keep theirs in their fixtures (`tests/LotrTactics.Tests/Fixtures/<slice>/incidents/`); milestone 6 grows the shared library in `data/incidents/`. Common incidents live in the same file. A scenario's `incidents` section names the file and sets the tuning values (§16). A scenario without one has no incidents and plays as before.
- Each incident has an id, a name, a weight, optional filters (who can meet it: company or army, one side, and for a common incident where: at a place or on a route, and on which terrains), its effects and a template. It names no character ([ADR-0005](adr/0005-engine-knows-no-middle-earth.md)): its template has the slots `{date}`, `{subject}` (the company's or army's name), `{place}` or `{from}` and `{to}`, and `{character}` where an effect picked one member.
- **Drawing**: at the end of each day, after the anchors' end-of-day roll and the armies that lost their leader, and before captures, the sway phase (§8) and the ending checks, each company with a member who acts, then each army, draws once against the daily chance. A company marching with an army draws nothing of its own. On a hit, one incident is drawn by weight from those that fit: the incidents that haven't happened yet of the place the subject came to that day (the last, if it came to several), and the common incidents that fit where it stands at the end of the day, that aren't on cooldown and that it hasn't met before. If none fits, nothing happens. A common incident that happens goes on cooldown for the whole run: nobody meets it again that day or for the cooldown's days after (§16), and the subject that met it never meets it again. A place incident's entry names its place even when the subject has passed on from it.
- A company is on the side of each of its members who act, so a `side` filter lets it meet an incident if one of them is on that side. Sides are as they stand that day (§5, §8): a company or army on no side, neutral, meets only incidents without a `side` filter, can't be given away to anyone, and learns of no one. No entry a company can meet makes the company's name the subject of a verb, since a company can be one character or several. A `terrain` filter limits a common incident on a route to those route terrains and doesn't keep it from a place; a common incident's template can use `{place}` only if it happens only at places, and `{from}` and `{to}` only if only on routes.
- Every draw is on its own `incidents` stream, keyed by the tick and the subject, so switching incidents on never shifts another stream's draws (§12).
- **Effects** come from a light set, each acting on the subject that met the incident:
  - adjust the hope or will of a company's members who act, all of them or one drawn at random; an incident never takes a pool below 1, so it can't by itself make anyone give up or be corrupted
  - cost a company or army part of its next day's travel or march (delays met the same day add up, to at most the whole day)
  - give a company's whereabouts away to the sides hostile to it: every faction on one gains a sighting, as detection would give, and hunters act on it
  - tell a company or army where the nearest hostile company or army within reach (in travel days) truly is, with a sighting for each of its factions; with no one in reach it is silent
  - wear down or hearten an army, never below a strength of 1 or the break threshold
- No incident kills, subdues, moves a character, changes a goal or disposition, or touches an item, and none can change a character's state. The loader rejects any other effect.
- An incident for armies alone may wear down or hearten one; an incident a company could meet may not. An effect with no one to act on, such as members' pools when an army meets an incident for either, does nothing, and an army never meets an incident that names one member.
- An incident's entry is known to the subject's factions, and one that gives a company away also to those it was given away to.
- A run's snapshot carries its incident state: the place incidents that have happened, when each common incident last happened and who has met it, and the delays waiting for the next day. Batch runs report how many runs saw each incident and the first seed that did.

### Where incidents go next

**Incidents** (§4.1, built in the random-events effort) are drawn for a company or an army, only nudge a run, and Fate can't act on them. Milestone 6 grows them into what the whole world needs, as decided in the grilling of 2 December 2026:

- Besides companies and armies, an incident can act on a **place** or **region**, rolling once a day, as "a storm closes the Redhorn Pass".
- Incidents can apply **lasting conditions** that end after some days: a route closed or slowed, or a place harder to see in. Lasting conditions apply to routes and places only, at first. A condition on a character, such as being lost or sick, is expressed through the pools.
- Incidents can **rouse a force**, rewriting the goals of an army holding its home, as when its home is attacked. That widens the rule that incidents change no state, so it amends [ADR-0007](adr/0007-incidents-are-outside-fate-and-change-no-state.md).
- **Common incidents** become a library shared between scenarios, dozens of them, such as weather, wolves, sickness and desertion. **Place incidents** can also belong to a region, so every place can meet a few from its own and its region's, drawn from canon or from geography, such as the Watcher at the West-gate or the snow on Caradhras. Every incident records its source: the work and chapter, or "geography".
- Fate still can't act on incidents (§3).
- Milestone 6 writes the incidents for Eriador and the Westfold on the War of the Ring's map. Each later arc writes the incidents for the regions it adds, so no region's incidents are written blind.

### Rules

Anchors, incidents, item effects (§5) and verdicts (§10) converge on one primitive in milestone 6: a **rule**, made of a trigger (each day, on arrival, while held, on destruction), conditions, a probability and effects ([ADR-0005](adr/0005-engine-knows-no-middle-earth.md), amended). The kinds differ only in how they roll (once, again and again, with a cooldown), whether Fate may act on them, and their source. Behaviours that need real logic, such as the lure's pull scaled by an item's power against a character's will, stay generic mechanics in code that rules switch on.

## 5. World model

### Map

A graph of named **places** joined by **routes** that carry travel time, terrain and danger. It's not a hex or tile grid.

- **The War of the Ring's map covers the theatre of the war**: Eriador from the Grey Havens and the ruins of the North Kingdom to Rivendell, the Misty Mountains, Rhovanion (Mirkwood, Dale, Erebor, Lórien, Dol Guldur), Rohan, Gondor and Mordor. It has 142 places in 32 regions: every place Appendix B names for 3018–3019, every faction's seat, and the edge places. They are the ones the user reviewed in `docs/war-of-the-ring/places.md`, and `data/maps/war-of-the-ring.import.json` imports them into `data/maps/war-of-the-ring.json`.
- **Edge places** stand for lands beyond the theatre, such as Harad by the Harad Road, Rhûn, and Umbar by sea. Armies arrive from them, but they have no interior of their own. An edge place is an ordinary place, except that no army can capture it: armies and companies stand there, fight there and march from it, and it keeps the owner it starts with, or none. A capture goal on one is a load error.
- Places are grouped into **regions**: named groups of places, such as the Shire, the Old Forest, the Misty Mountains, Mirkwood, the Emyn Muil, the Dead Marshes and Ithilien. Each place belongs to exactly one region, recorded in the import recipe. A map may declare no regions, as the slices' do, but if it declares any, every place, edge places too, names one. Incidents can belong to a region or a place (§4).
- Every place has a description in our own words, written in the import recipe and copied into the map.

**Geometry source: ME-GIS** ([andrewheiss/ME-GIS](https://github.com/andrewheiss/ME-GIS)). Its layers are a named-place point layer, roads, rivers and the coastline, in UTM zone 31N metres. A one-off tool, `tools/LotrTactics.MapImport`, converts them into the map data, following an import recipe (`data/maps/*.import.json`) that names the places and routes:
- **Positions**: each place keeps its GIS coordinates in metres, together with each route's line, in a positions file under the git-ignored `data/gis/positions/` (§13). Places, coastline and rivers therefore line up with no extra alignment. The committed map holds no coordinates.
- **Topology**: routes follow the road lines, with places snapped to them. Places the layer lacks, such as Crickhollow, the Brandywine Bridge, Bucklebury Ferry, the Last Bridge and the Ford of Bruinen, are added by hand at road and river crossings or part of the way along a road. Ways off the roads, such as through the Old Forest, run straight from place to place. A place the layer lacks off the roads, such as the western eaves of Fangorn, is added by hand part of the way along such a straight way.
- **Travel times come from the books, not from GIS lengths.** ME-GIS isn't drawn to Tolkien's scale: its Shire is about 50 miles across, where the Prologue says 120, and the Rivers layer cites MERP maps as its origin. Route travel times are calibrated against the dated journeys in Appendix B, for example Bree on 29 September, Weathertop on 6 October and the Ford of Bruinen on 20 October 3018. GIS lengths serve only to split a journey between its routes in proportion.
  - The import recipe holds the dated journeys (`calibration`), each with its source noted. Travellers arrive at a dated stop by the end of its date, so they spend that night there, as the hobbits did under Weathertop. Rests on the way, such as the day with Bombadil, are folded into the travel days.
  - A map can have several dated journeys, as the Westfold has Théoden's ride to the Hornburg and Isengard's host marching there by the Fords of Isen. They're calibrated in order: a route an earlier journey has set keeps its days, and a later journey's remaining days go to its other routes. A journey whose routes are all set already only checks that it arrives in time.
  - Every route off the dated journeys goes at the pace they set for its terrain, so other ways are plausible alternatives.
  - So a terrain's name also names a pace, and travellers of different paces need different names, since a route takes everyone the same days. On the War of the Ring's map `road` is the hobbits' pace on foot and `highway` the riders' and armies', `forest` the hobbits' and `entwood` the Ents'. A terrain no dated journey crosses takes its pace from the recipe's `kmPerDay`, as the sea does at 60 km a day.
  - A dated journey that would mislead the calibration stays in the recipe as uncalibrated, with the reason, so it sets and checks nothing. Gríma's flight from Edoras to Isengard (2 to 5 March) is one: the books give no reason he took three days, or say which way he rode.

### Factions and sides

- A **faction** is a people or power. In the War of the Ring they're the real peoples, 21 of them: the Shire, Bree, the Dúnedain of the North, Rivendell, Lindon, Lórien, the Woodland Realm, the Beornings, Erebor, Dale, Fangorn, Rohan, the Drúedain, Gondor, the Dead of Dunharrow, Dunland, Isengard, Mordor, and the Haradrim, the Easterlings and the Corsairs of Umbar. There is no catch-all faction for the Free Peoples: the Fellowship belong to their own peoples. Gandalf and Radagast belong to no faction, while Saruman leads Isengard.
- A character names their **main faction**, which decides their side and what they believe, so other memberships can be added later ([ADR-0008](adr/0008-whole-world-scenarios-for-any-setting.md), amended). A faction's members are the characters who name it, in the scenario's order of characters. The slices were written before this, and their factions list their members instead. A scenario does one or the other throughout, and a run reads both the same.
- A scenario declares its **sides**, any number of them, and which sides are **hostile** to which ([ADR-0009](adr/0009-sides-are-scenario-data.md)). A side is what swaying moves a faction toward and what the ending rule counts. Hostility is what armies, encounters, captives, companions and envoys read. **Neutral** is on no side.
  - Hostility is symmetric. An anchor, and later an incident, can make two sides hostile or end their hostility during a run, as Isengard and Mordor might fall out when Saruman reaches for the Ring.
  - A change of hostility is a chronicle entry known to every faction, since hostility is open to see as sides are ([ADR-0002](adr/0002-utility-ai-on-faction-beliefs.md)'s amendment). It applies the moment its anchor fires, as a disposition shift does.
  - Each side has an id, which the rest of the data names it by, and a name, which reports print ("good side"). It also holds the chronicle's wording for what belongs to it: a faction joining it, and its winning. `neutral` is no side and can't be a side's id, nor can `either`, which an incident's side filter uses for any side. There are no default sides: every scenario declares its own.
  - The slices, written before sides were data, have two sides hostile to each other, good and evil.
  - Battles, dispositions, corruption and the ending rule work with any number of sides: allies stand together, and a side strikes at every side hostile to it (§9).
- Every faction, and every character outside a faction, has a **disposition** toward each side, from −100 to +100. Its side follows from them.
  - Reaching **+60** toward a side joins it. Of several sides at +60 or more, it joins the one it favours most, and a faction on a side moves to another only when its disposition toward that one reaches +60 and is higher than toward its own.
  - Coming back inside **+30** toward its own side (below +30) returns it to **neutral**. The gap between the two thresholds stops flip-flopping.
  - A move toward a side raises the disposition toward it and lowers it by the same amount toward every side hostile to it. A move away does the reverse. With two sides hostile to each other, this is a single disposition from −100 to +100 (toward good d, toward evil −d), and a scenario with two sides may write it as one number.
- Dispositions move during a run, so the gap is real. A run keeps each faction's dispositions and side, starting from the scenario's: a faction starts on the side its dispositions give at +60, and neutral otherwise. As its dispositions move, each kept between −100 and +100, its side follows the thresholds, so a faction at +45 toward a side is on it if it has been at +60 since it was last inside +30, and neutral if it hasn't. A move that takes a faction from one side straight past another's threshold joins that side, and one that passes inside +30 on the way but stops short of +60 toward another leaves the faction neutral.
  - An anchor's effect moves a disposition when it fires (§4), and the sway phase at the end of each day (§8) moves it by what the day brought: harm to the places a faction cares about, envoys' won persuasion contests, and the leader's pull (below).
  - A change of side is a chronicle entry known to every faction, since sides are open to see.
- Everything that depends on side reads the faction's side, and the hostility between sides, as they are now, so a change of side or of hostility takes effect everywhere at once, and a change made at the end of a day holds the next day:
  - **Armies** become hostile, or stop being hostile, to the armies of hostile sides: they sight them, fight them and take their places. A battle ends once no two sides left at the place are hostile, through a change of side or of hostility as through anything else.
  - **Places** go with their owner, so a place is on its owner's side as it is now. A capture goal on a place the striver's own side now owns counts as holding it.
  - **Companions** on hostile sides part ways at the end of the day their side or their sides' hostility changed: the newly hostile one leaves alone, as a corrupted character does. When two sides become hostile, neither changed, so the company keeps those who come first in it, and each companion of a side newly hostile to one of them leaves alone. Neutrals may travel with anyone.
  - **Captives** whose captors' side is no longer hostile to theirs walk free, as an escape.
  - **Army leaders** lead only an army of their own side, so a leader whose faction leaves the army's side no longer leads it, as when a leader switches side. A leader whose faction changes side with the army's leads it still.
  - **The ending rule** counts the sides as they are now (§10).
  - **Beliefs** are kept as they are.
- Some dispositions are **fixed** in data, such as Mordor's and the Nazgûl's. Nothing in a run moves a fixed disposition: an anchor's shift on one is skipped and noted. Fixed is a plain flag for now: a disposition fixed only while a named leader leads, as Isengard's is while Saruman leads it, waits for a later milestone.
- Characters inherit their faction's side. Characters without a faction carry their own disposition: in the War of the Ring Gandalf, Radagast, Bombadil, Gwaihir, Gollum and the named monsters. A run's snapshot gives the side each character is on now, apart from their faction, so the viewer reads one in no faction, or one an item turned, on theirs.
- A faction's **leader** drives it. At the end of each day the leader **pulls** the faction's disposition toward the side they're in play for, by the scenario's rate (`sway.leaderPull`), stopping at +100 toward that side, and the side follows the thresholds.
  - An active leader pulls toward the side their faction started on, so a faction swayed off it comes back once its leader is free, even from neutral or from another side. A faction that started neutral is pulled toward the side it's on now: once it's won, its leader holds it on that side, and while it's still neutral, its leader pulls nowhere.
  - A corrupted leader pulls toward the side they switched to.
  - A dominated leader pulls the faction toward the dominator's side. Théoden dominated by Gríma means a Rohan sliding out of the war.
  - A captured leader, a leader who has given up, the active leader of a faction that started neutral and is neutral still, and a faction with no leader pull nowhere, and a fixed faction never moves.
  - Left long enough under a corrupted or dominated leader, a faction crosses the thresholds. Rohan could leave the war, and in a long enough run join Isengard.
  - The pull is the sway phase's last step (§8). It comes after the day's battles, anchors, captures, freeings of the dominated (below) and successions, so a leader who took over or went free that day pulls that evening, and before the end conditions. A change of side it brings takes effect from the next day: anchors see it at their next roll.
  - A leader who has given up stalling the faction, as with Denethor's Gondor, comes later.
- A faction may name its leader and a **line of succession** in scenario data, all members of the faction. The leader changes only when they're killed or leave Middle-earth. At the end of that day, the next character in line who is alive and still in Middle-earth takes over, skipping any who aren't, with a chronicle entry known to every faction. With no one left in line, the faction has no leader. A leader who is captured, dominated, corrupted or has given up stays the leader.

### Characters

**Ratings** run from 1 to 10 and are mostly fixed:

| Rating | Used for |
| --- | --- |
| Prowess | Fighting and duels |
| Stealth | Avoiding detection |
| Perception | Detecting others |
| Leadership | Army morale, battle bonuses, holding a company together |
| Persuasion | Swaying neutrals as an envoy |

**Pools** run from 0 to 100, drain and recover:

| Pool | Guards against | At zero |
| --- | --- | --- |
| Will | Corruption | The character becomes corrupted |
| Hope | Despair | The character gives up |

Hope reacts to **beliefs**, not the truth. A faction that believes the Ring-bearer is dead loses hope even if he's alive. Nothing lowers it from beliefs yet (§17): anchors and incidents lower it as events do, and an item back with its maker drains it by who truly holds the item, as milestone 5's spec asked.

### Character states

| State | Meaning | Reversible? |
| --- | --- | --- |
| Active | In play for their side | n/a |
| Corrupted | Will broken. The character **switches side**, to the side named by what corrupted them: a broken Boromir to Sauron's, a turned Sméagol to the Free Peoples' | Yes, through specific events (an anchor's redemption) |
| Subdued | Captured, imprisoned or dominated (Théoden under Gríma's hold) | Yes, by rescue or escape, or for the dominated, once the dominator leaves them |
| Gave up | Hope at zero | Despair yes, if hope is restored. Leaving Middle-earth (sailing West) no |
| Killed | Dead | No |

Individual corruption pulls one character out of their faction's side. Boromir breaking doesn't take Gondor with him.

- A corrupted character is in play for the side they switched to: they act for it and count for it in the ending rule (§10). They leave companions of their old side and go on alone, and they search for, report to and decide by the first faction in the scenario that is on the side they switched to (none if no faction is on it). One corrupted to the side they were on already keeps serving their own faction while it is on that side.
- The side they switch to is named by what corrupted them: the item whose drain or claim broke their will names the side it corrupts to (for the Ring, its maker's side), and an anchor that corrupts a character names the side too. Each item that can corrupt has a **corruption power**. Holding several, the one with the greatest decides, whichever of them broke their will or is claimed, and the first in the scenario's order if they are equal. A will that runs out with no such item held, as when a wound lowers it, fails to the side named by the last thing that lowered it: an anchor effect that lowers a will names a side as an item does. A character already on the named side is corrupted but stays on it. The side is recorded when they're corrupted, and their faction changing side later doesn't change theirs. A new side forming in the middle of a run, as one who claims the Ring might become a rival Dark Lord, waits for a scenario that needs it.
- They stay on that side if they're then subdued or killed. A corrupted character who escapes is corrupted again, and only redemption back to active returns them to their faction's side, as it is then.

An active character whose hope reaches 0 **gives up**, with a chronicle entry known to the factions of those travelling with them. They go no way of their own, but stay in their company with what they carry, so they go where companions who act take it.

- It's settled where a failing will is: once a day after the item effects, and again after each anchor that fires, in the scenario's order of characters.
- Will comes first. One whose will is spent too, or who claims an item, is corrupted instead. No one does both on one day: if an anchor makes them active again that day, the other waits for the next.
- A subdued character with no hope left gives up once they're free. A corrupted one doesn't, unless they're redeemed with their hope still at 0.
- Only an anchor undoes it, by making them active again. It must raise their hope too, or they give up again at once, as a character redeemed with no will left is corrupted again. Hope that rises doesn't restore them by itself.

**Domination** is a kind of subdued: the character is held by a named character, their **dominator**, at the same place, as Théoden is by Gríma. It isn't corruption: a corrupted Théoden would switch side and ride off to serve Isengard, while a dominated one sits passive at Edoras as his people slide out of the war.

- A scenario can start a character dominated, naming the dominator. It's a load error if the dominator isn't at the same place at the start, is on the dominated character's own side, or starts dominated themselves. Neutral isn't a side, so a neutral may dominate a neutral.
- A dominated character doesn't act, can't lead an army (one they were to lead goes on without a leader, with the usual morale loss) and doesn't count for the ending rule, like anyone subdued.
- They stay where they are. When their company sets out from their place, on its own way or with an army, they stay behind, alone.
- They make no escape contest.
- They go free, active again where they stand and in the company they're in, in two ways, each with a chronicle entry naming the dominator, known to the freed character's faction and the dominator's:
  - At the end of a day their dominator isn't at their place, for any reason: gone on their way or moved off, killed, or taken. A dominator is at the place as an anchor's presence test sees it, so one who is subdued or has given up holds no one, even where they stand. This comes after the day's captures and before successions and the sway phase (§8), so a freed leader pulls their faction back toward the side it started on that same evening.
  - When an anchor's change-state effect makes them active, at once.
- Any other change of state, such as being killed, ends the domination too, with that change's own entry.
- Of the subdued, only a dominated leader pulls their faction, toward their dominator's side, while a captured leader pulls nowhere.

### Companies, armies, places, items

- A **company** is a group of characters travelling together and moving as one. A member whose own best action differs strongly from the company's leaves it, and the leader's leadership holds the group together. The Fellowship can therefore break up on its own, not only through the Amon Hen anchor.
- An **army** has strength, morale, a faction and an optional leader. Armies and nameless troops never count towards the ending. An army's leader stays in their company, which marches with the army instead of going its own way, so whoever travels with the leader goes too. When the leader is killed, subdued, gives up or switches side, the army loses morale and goes on without a leader. A company can march with only one army: one that comes to hold the leaders of two, which only an anchor can bring about, marches with the army that joined the run last, and the other goes on without a leader.
- A **place** has an owner, fortifications and a garrison.
- An **item** has a holder and effects defined in data. The effect types are:

| Effect | Meaning (One Ring example) |
| --- | --- |
| Drain | The holder's will drains daily, faster while worn |
| Worn | A large stealth bonus, but each use sends a **signal** to a named faction (Mordor) that becomes a **sighting** |
| Lure | Characters nearby want to take it, scaled by the item's power against their will. This is how Boromir's breaking and Gollum's pursuit emerge |
| Restricted destruction | It can only be destroyed at one place (Sammath Naur), even by force. It's where its holder is, and on a route that's at no place. A killed holder is nowhere |
| Claim | A holder whose will runs out claims it and won't give it up or destroy it, and is corrupted to the side the item names, unless they hold one of greater corruption power. Captors can still take it by force |
| Bound | When it's destroyed, bound characters are killed for good (Sauron, the Nazgûl) and bound factions' armies lose morale |
| Returned to maker | The first time the maker holds it again, their faction's armies gain strength and morale. While they hold it, the hope of every character on a side hostile to the maker's drains daily |

**Bound** is settled the moment an anchor destroys the item, wherever those bound to it are:

- Each bound character is killed, whatever their state, in the scenario's order of characters. No one killed them, so no one takes what they carried but a companion who isn't killed with them. A character killed already or gone for good is left as they are.
- Then each army in the run of a bound faction loses the morale the data gives, down to 0. An army whose morale this takes below the break threshold doesn't break there and then, since armies break in battle alone: it stands or marches on as it is, and retreats or routs after the next round it fights. The same goes for morale an anchor takes and for a leader lost.
- Each death and each army's loss has a chronicle entry, known to those who know the anchor fired, and to the factions of those travelling with the dead and to the army's.

**Returned to maker** asks for an item that names its maker, and for the item to have passed to them during the run:

- A maker who holds it from the start gets nothing until they've lost it and hold it again. A killed maker gets nothing.
- The gain comes once in a run for an item, to each army then in the run of the faction the maker is in by then, with one chronicle entry for the return. It's settled just before the day's item effects and again once an anchor's effects have applied, however the item came to the maker.
- The drain on hope is one of the day's item effects, so it starts that day if the maker took the item in the day's encounters, and the next day if an anchor brought it to them. It falls on every day they hold it, a second time they regain it too. Sides and hostility are read as they stand that day. It reaches a character in any state but killed or gone for good, and one whose hope runs out gives up as from any other cause.

The Ring is ordinary data built from these effects. Gollum at the Cracks of Doom is an anchor, not special code.

## 6. Knowledge: beliefs

Each faction acts on its own **beliefs**, not the true state of the world ([ADR-0002](adr/0002-utility-ai-on-faction-beliefs.md)).

- Beliefs are last-known positions that age, rumours and reports.
- They're updated by scouting, **detection**, messengers, palantíri, **signals** and anchors that plant beliefs.
- Characters in a faction share its beliefs instantly. How fast news travels inside a faction is deferred.
- This is what makes the plot possible. Sauron learns where the Ring is only in flashes (Weathertop, Amon Hen, the palantír), and he assumes his enemies want to wield it, not destroy it.

## 7. How characters and factions decide

- **Utility AI**: each decision-maker scores its possible actions against its goals, using its faction's beliefs, and picks the best ([ADR-0002](adr/0002-utility-ai-on-faction-beliefs.md)).
- **Goals** come from a fixed generic vocabulary:
  - reach a place
  - carry an item to a place
  - destroy an item
  - acquire an item
  - hunt a character or item
  - protect a character or place
  - hold a place
  - capture a place
  - sway a faction
- Scenario data gives each character and faction a weighted goal list. Anchors can rewrite goals.
- An army's goals come from scenario data, anchors and, later, incidents. Factions don't yet choose their own armies' goals, so in a run that has diverged far from canon nobody sends new forces anywhere unless an anchor or incident does. Factions choosing their armies' goals on their beliefs comes once the whole world's stalls show where it's needed (§17).
- A goal to sway a faction makes its **envoy** go wherever the faction's leader is, scored like a goal to reach that place: the place the leader stands at the start of the day, or the place they're making for if they're on a route, so the envoy follows a leader who moves. Where a faction's leader is, is open to its envoys: another exception to deciding on beliefs, which [ADR-0002](adr/0002-utility-ai-on-faction-beliefs.md)'s second amendment records. A faction with no leader can't be reached, so the goal leads nowhere. It leads nowhere either for an envoy who travels with the leader already, who goes wherever their company goes. A fixed faction can't be the goal of an envoy at all: the scenario fails to load.
- **Armies** have weighted goals too: reach, hold, capture or protect a place. They decide where to march the same way, scoring each way against their goals and their faction's beliefs. Hostile armies the faction believes outnumber an army count as danger at and near where they're believed to be, in proportion to their strength advantage and less at a fortified place the army's side owns. So an outnumbered army tends to make for fortifications, and one that hasn't seen the enemy marches on. Staying counts the time lost, a day or less where the army's quickest route is shorter, so an army with goals close together settles at one of them rather than swinging between them. Who owns a place, and which side each faction is on now, are open to see, like the map: exceptions to deciding on beliefs that [ADR-0002](adr/0002-utility-ai-on-faction-beliefs.md)'s amendments record. Factions at a battle learn that an army routed or destroyed there is gone, and stop fearing it.

## 8. Swaying neutrals

Neutrals are in play, and any side can win them over. That's a major source of different outcomes.

- **Envoys**: a character travels to a faction's leader (§7) and wins persuasion **contests**. Examples are Gandalf at Edoras and Saruman's agents in Dunland.
  - At the end of each day, an envoy who acts and is on a side, standing at the place where the leader of a faction they strive to sway stands, makes one persuasion contest for that faction. It's set against the best persuasion among the characters there who act and are on a side hostile to the envoy's, as Gandalf argues against Gríma at Edoras. With no such rival there, it's set against the faction's **resistance**, from 1 to 10 in scenario data.
  - A win moves the faction's disposition towards the envoy's side by the scenario's envoy shift. Two envoys of one side there both contest, and either can win.
  - A neutral envoy argues for no side and makes no contest. A subdued envoy, or one on a route or at another place, makes none. A faction with no leader, or a fixed one, can't be reached by envoys.
  - Envoys contest in the scenario's order of characters, and each contest draws from the keyed random source at (envoy, tick, faction).
  - Contests aren't chronicle entries. A change of side they bring is.
- **Events**: something a neutral cares about is helped or harmed. What they care about is tagged in data: forests, their land, their people, an oath. Isengard felling Fangorn pushes the Ents away from Isengard's side and toward the sides hostile to it. Orcs raiding Beorn's land does the same for Beorn.
  - So far a faction **cares** about places, listed in scenario data (`cares`), and only harm counts. Helping, and caring about characters or oaths, come later.
  - At the end of each day, for each place a faction cares about, each side that had an army standing there at the end of the day, fighting a battle there or capturing it that day harms it, once per side per place. Each harm moves the faction away from that side by the **harm shift** (`sway.harmShift`, §16).
  - Only a side the faction isn't on harms it, and neutral armies harm no one. A neutral faction is harmed by every side, so a battle at one of its places, where two hostile sides fight, leaves it where it was. A faction on a side is harmed only by other sides, and harm by a side hostile to its own binds it closer to its own, and its own side's armies in its land, as Rohan's garrisons in the Westfold, harm nothing.
  - An army that marches off from a place or through it, or is on a route at the end of the day, doesn't harm it. A side whose armies were destroyed or fled in a battle there that day still fought there.
  - A faction's harm from all its places is added up into one move a day. Fixed factions never move.
  - Harm isn't a chronicle entry: what shows is the change of side it leads to.
- Swaying acts on a faction as a whole: win over Théoden, and Rohan rides. Characters without a faction are swayed individually.
- Allies can fall back to neutral when their disposition toward their side comes inside +30, as the Dunlendings might once Saruman abandons them.

### The sway phase

Everything that moves dispositions day by day does it in one phase at the end of the day: after the day's battles, the anchor roll, the incidents (§4.1), the captures and the successions, and before the verdicts, the end conditions and the ending rule (§10). Its steps come in a fixed order:

1. Harm to the places factions care about.
2. Envoys' persuasion contests.
3. Leaders' pull (§5).

- Each step visits the factions, or the envoys, in scenario order, and a change of side is a chronicle entry, known to every faction, when it happens.
- A change of side made in the phase takes effect from the next day. So the pull uses a leader who took over that day, harm sees that day's captures, and anchors' side preconditions see the new side from the next day's roll.
- Harm and the envoys' contests read the day as it stood before the phase, sides included: an army whose faction changes side in the phase harms as its new side only from the next day, and an envoy, or a rival, whose faction changes side in it argues for its new side only from the next day.
- An anchor's shift (§4) is the one move outside the phase: it applies when its anchor fires, so a later anchor in the same roll sees it.

## 9. Conflict

- A **contest** sets one rating against another. The chance of success is a logistic curve of the rating difference, adjusted for terrain, a worn item, fortifications and so on, and drawn from the deterministic randomness source.
- **Detection** is a daily contest between the hunters' perception and the weakest stealth in the target company, with a large bonus to the hunters if the Ring is worn. Companies at the same place or on the same route search each other, and a company at a place also sees along the routes from it, as far as the scenario's reach in travel days, so the hunted can see their hunters coming, or riding on along the way they meant to take, and turn aside before they meet. Only companies that meet can fall upon each other.
- **Encounters**: a company that spots a company of a hostile side falls upon it if it wants to: one of its characters hunts someone in it, or an item their faction believes someone in it holds, or is lured by such an item. A company that spots an enemy it wants nothing of, such as its hunters, only learns where they are. Each active character of the spotted company makes a prowess contest against the enemy's best prowess, with the difference in the two companies' best leadership as a bonus. Winning, they escape. Losing, a second contest decides whether they're overpowered and taken (subdued, travelling with their captors) or killed, so the outmatched are mostly taken alive and even contests are the deadliest. A character takes part in at most one encounter a day. The winners take what those they overcame carried; when none of them is left to take a killed holder's items, a companion takes them up. A holder at risk may first put on an item with the worn effect and try to slip away, their stealth plus its bonus against the enemy's best perception, though the eyes of the faction its signal goes to are not fooled and see the wearer better; they do when the chance it adds outweighs its signal and extra drain. A subdued character makes a daily escape contest of stealth against their captors' best perception, and walks free if no captor is left, or none is of a side hostile to theirs any more (§5). Only active characters act: travel, search, hide, fight and pursue goals.
- **Battles**: hostile armies at the same place fight one **round** per day.
  - Casualties come from strength, modified by fortifications, terrain, leaders and morale, plus seeded noise.
  - Any number of sides can fight at one place, along the lines of hostility. In a round, each side's strike is split among the hostile sides present in proportion to their effective strength, and a side's losses are the sum of what's aimed at it, shared among its armies. Allies standing together don't fight each other, and a side with no enemy at the place stands by. With two hostile sides, each strikes the other whole.
  - When morale breaks, the army retreats along a route to an adjacent place where no army of a side hostile to it stands, an ally's being no bar, preferring one its side owns, or routs.
  - A battle ends once no two hostile sides have armies left at the place: through a round, by marching away, or because an anchor removed its last army there, which ends the battle that same day.
  - A **siege** is a battle at a fortified place that lasts several days.
  - A place is **captured** at the end of a day when no army of its owner's side is there and an army of a side hostile to it is: it passes to the faction of the first such army in scenario order, even an ally of the side that fought for it. An ally of the owner's side neither takes it nor keeps it. A place no one owns goes to the first army of any side to stand there alone, so not while allies hold it together. A place a neutral owns is taken by no one, and neither is an edge place (§5).
  - Characters present add their leadership. Each active character at a battle whose side, or an ally's, has an army there (an ally being a side not hostile to theirs that is hostile to the enemy there, so it would fight beside them) makes a daily risk contest of their prowess against the battle danger, scaled by the hostile share of the strength there: the hostile sides' armies against their own side's and their allies'. The walls shelter the garrison's characters as they shelter its armies: for characters of the owner's side the danger is divided by the same factor as the garrison's casualties. Losing, a second contest decides whether they're taken (held by the enemy army's leader, travelling with them, or by the army itself where it stands) or killed, as in an encounter. There are no wounds yet. A character in a battle that day takes part in no encounter.
  - A company of a side with no army of its own or an ally's at a place where an army of a side hostile to it stands is **overrun**, an army at peace with both changing nothing: unless it slips away, its weakest stealth against the army's perception, its characters face the same risk at twice the danger. Captives an army holds without a leader escape against its perception while it stands where they were taken, and walk free once it's gone.
  - Supply and attrition are deferred.

## 10. How a run ends

The war is decided by a **verdict**, and the run plays on past it until one side has fallen ([ADR-0003](adr/0003-run-until-one-side-falls.md), amended).

- **Verdicts**: a scenario lists verdict conditions in data, each a condition from the anchors' preconditions and the side it decides for. The War of the Ring has two: the Ring destroyed (the Free Peoples' side wins) and the Ring held by its maker again (Sauron's side wins). The ending rule gives a verdict too when one side is left standing before any verdict condition held.
  - Each verdict condition has an id, the side it decides for, at least one condition, all of which must hold, and the template of its entry. Its id can't be an end condition's or one of the ending rule's own endings.
  - They're checked once a day, after the sway phase (§8) and before the end conditions and the ending rule, in scenario order. So a verdict sees the day's captures and changes of side, which anchors see only in the next day's roll, and its entry comes before the ending's if both fall on one day.
  - A run records one verdict, the first, as a chronicle entry known to every faction, and never changes it. Its snapshot carries the verdict from then on.
  - The ending rule's verdict has the ending's id, such as `west-wins`, and no entry of its own, since the ending's entry tells it. A draw, an undecided run and an end condition give none, and neither does anything in a scenario without verdict conditions, as the slices are.
  - The verdict is a **turning point**, not an ending. After the Ring's destruction comes the mop-up of Saruman, Wormtongue and the rest; in the books Saruman lasts until the Scouring of the Shire. The aftermath plays out under the same rules, and the Ring's bound and returned-to-maker effects (§5) give it its consequences.
  - The viewer plays on past the verdict for as long as the person wants to watch. Batch runs stop at the verdict, since playing on can't change it, unless asked to play the aftermath out. A verdict of the ending rule's comes with the ending, so such a run counts as ended, not as stopped.
- **Ending rule**: checked at the end of every tick. When a side has no active characters, a **last stand** of 90 days opens for it.
  - During the last stand, anything that gives the fallen side an active character revives it, and the run continues: a neutral swayed by events, a subdued character escaping, a character in despair regaining hope, a corrupted character redeemed.
  - If the last stand closes with the side still empty, the side falls, for the rest of the run. Once only one side that can fall still stands, it wins if it has an active character. While two or more still stand, even one in its own last stand, the run goes on. If every side falls, the run is a draw, as when every side left falls in the same tick, or a last stand closes while the one other side still standing is empty too.
  - A side that has never had an active character can't fall, so a scenario with no one on a side never opens a last stand for it.
  - Sides are counted as they are at the end of each tick (§5). A side that gains its first character during a run, as a faction is swayed to it, can fall from then on, and a faction swayed to a side in its last stand revives it. A side whose characters' faction falls back to neutral loses them, and can fall.
  - With two sides, this is the rule as the slices have always played it.
- **Who counts**: named characters on a side who are in play: active ones, and corrupted ones for the side they switched to (§5). Neutrals count for no side, and a neutral who stays neutral never holds a last stand open.
- **Stall rule**: if no character changes state for 365 days, counted from the last change or the start, the run ends as **undecided**, with a summary of where things stand.
- Each tick checks the verdict conditions, unless the run has its verdict, then the scenario's end conditions, then the last stands, then the stall rule. The lengths of the last stand and the stall rule are scenario data.
- **Playing on**: an ending is final. Simulating a run that has ended is an error, and it stays as it was on its last day, for the CLI and for batches. The viewer can ask for the days after it, one at a time.
  - A day played on past the ending is lived under the same rules as any other, except that no ending is checked again and **Fate is closed**: her locked placements no longer shift anchors, and an input after the ending is too late. Anchors still roll at their own chances. The run keeps the ending it had.
  - Verdict conditions are still checked, so a war that ended undecided can be decided while it's played on. A verdict already recorded never changes.
  - How many days a run is played on is an **input**, as a placement is (§12). The snapshot carries it once it's above zero.
- **End conditions** in a scenario add to the ending rule and never replace it. Only the slices, now test fixtures, use them: a scenario of a whole war ends by the ending rule alone. Besides a date, a character reaching a place and an item held by a side, a slice can end when a place is owned by a faction or a side, or when all the armies a faction has fielded are gone (routed, destroyed or removed). Armies never count towards the ending rule itself.

## 11. Chronicle and viewer

- Every notable event produces a **chronicle entry** from a template in data: anchors firing, battles, changes of state, sightings, sides changing, hostility between sides beginning or ending, leaders succeeded, dominated characters going free, incidents (§4.1), and the verdict. Templates have slots for names, places and dates.
- A sighting is written only when it's news to the faction that made it: a company or army it has never seen, or saw somewhere else, or hasn't seen for a day. A scenario can make a company that stays where it was seen news again only after more days unseen, and write only sightings of companies on a side hostile to the faction's (§16), as the War of the Ring does, whose friends of many factions would otherwise fill its chronicle seeing each other. Every sighting still renews the faction's beliefs, so these change what the chronicle says and nothing a run does.
- Each entry records **which factions know about it**, so the viewer can show the true history or one side's picture of events.
- No LLM narration for now. A post-run "retell this chronicle as prose" feature using the local Ollama setup is a possible later addition.
- The viewer is a web app that runs the core in the browser, so Fate can act while a run plays ([ADR-0004](adr/0004-deterministic-headless-core.md), amended December 2026). It has five parts:
  - a 2D stylised map of the place graph, drawn from the GIS coastline and rivers, with tokens moving along routes, coloured by side as sides are now (a company's is the side its first member in play is on, which the snapshot gives for each character), and routes drawn as the way their terrain makes (a road, a track, a pass, a way underground or by water). On the whole world's map it pans and zooms, names the regions when zoomed out, and the person chooses which company or army the clock follows
  - the chronicle
  - a **faction panel** showing each faction's side, its leader and its leaning across the sides: its disposition toward each side, marked where it joins a side (+60) and falls back to neutral (inside +30). It holds the War of the Ring's 21 factions, as it holds any run of more than eight, a line each grouped by side, with a leader named on it only when they are not active
  - an **anchor panel** showing pending anchors, their current probabilities and where fate has been placed. On the whole world it shows every anchor from the first day, grouped by arc, near ones first, with the anchors that follow from another folded under it and no buttons. A hinge has −1 and +1, "less likely" and "more likely", its source, its chance now and once the early bonus counts for the points on it, and what a withdrawal would return and lose. It never says how much a hinge would move the war
    - Near is when an anchor rolls. The lookahead knows it for the next two days, and before that an anchor's date windows, and those of the anchors it needs, say from which day it could. The core works that out, and whether an anchor can no longer come to pass, from nothing but dates and what has already rolled, so it gives nothing away
    - A hinge never folds: one that follows from another anchor stands by itself and says which. An anchor folds only within its own arc
    - The card for Fate's moment, the day before an anchor rolls, offers only hinges. Any other anchor rolls without that warning, and is a turning point once it has
    - On the slices, whose points buy percentage points on any anchor, the panel lists the anchors in the scenario's order, each with its buttons, and the card for Fate's moment offers them all
  - time controls: pause, speed and step one tick

  A dominated character is shown as dominated by their dominator, by name. A change of side, two sides becoming hostile or making peace, a dominated character going free and a succession hold the watch longer, get a card over the map and stop the clock, as anchors rolling, deaths and battles do.

  The verdict gets a card and stops the clock like any turning point, and the run plays on from there. A run ends with a summary comparing it against canon, such as "19 of 31 anchors happened". The summary opens before the last day's cards, so a verdict that comes on the day the run ends, the ending rule's among them, has no card of its own. The summary names the verdict and offers to **play on**, and then the days go by as before until the person has seen enough, with how and when the run ended in the status line (§10).

## 12. Architecture and stack

The project follows the layout of the sibling `new-tellus` repo ([ADR-0004](adr/0004-deterministic-headless-core.md)):

- **Core**: a .NET 10 class library with no user interface. All state in a run is a pure function of (scenario, seed, fate placements, days played on past its ending, engine version). The core counts its own work deterministically (`Run.Work`: decisions made, paths searched and the places they reach, pairs checked for sight, anchors considered, companies and armies looked through, sides compared and more, each said in `WorkCounts`), so cost can be compared across machines and changes. Reading a run adds nothing to it, and the counts never depend on the machine, the clock or other runs. Most of a day's work is what the day before did already, so a run keeps it (who stands where, what a company's members are together, an army's last decision, a company at rest) beside what it follows from, and does it again only once that has changed. So a rule changes the companies, armies, states, sides, goals and dispositions of a run only through the parts of the run that keep them, which note the change for what follows from it. Whatever follows from a scenario alone, such as how many travel days apart places are, or the cheapest ways of those who weigh routes alike while no hunter is near, is worked out once for all its runs, which read it and don't count it as their work.
- **CLI**: single runs that print the chronicle, plus **batch** runs across many seeds that report how often each anchor fired, how runs ended and, with armies, how often each place changed owner and each army was broken (retreated, routed or was destroyed in a battle, or was removed by an anchor, which is also counted apart). Where a faction has a leader or a disposition moves, a batch also reports, for each faction, how often it ended on each side, changed side and had its leader succeeded, and, with incidents, how many runs saw each incident. With verdict conditions, a single run prints its verdict after the chronicle: the side, what decided the war and when, or none. It ends with how every army it fielded stood, or how, where and when it left the run, and then where each faction with a leader, or whose disposition moved, stood: its disposition, side and leader. The disposition is one number with two sides hostile to each other, and otherwise one toward each side. Both take the same fate placements. `batch --processes <n>` shares the seeds out over several processes of the CLI, one by default, and the report is the same to the byte with any number (ADR-0004, amended December 2026). Batch runs stop at a run's verdict unless `--aftermath` asks them to play the aftermath out, and with verdict conditions they tally the verdicts: for each condition, and each ending of the ending rule that gave one, how many runs it decided, the first such seed and the side, and how many runs had none. A run stopped at its verdict is counted as that among the endings, and everything else a batch reports then counts up to that day. Neither kind of run is ever played on past its ending. Batch runs are how anchor probabilities, goal weights and the fate budget get tuned.
- **Tests**: xUnit.
- **Viewer**: a React app built with Vite, running locally, with the core compiled to WebAssembly in a Web Worker (ADR-0004, amended December 2026). It reads the core's state and event stream and makes Fate's inputs, and the core never references it.
- **Data**: maps, scenarios and the shared event library are JSON files. A scenario is a folder of them (§2).
- **Determinism is enforced at build time**:
  - `BannedSymbols.txt` (RS0030) bans `System.Random`, wall-clock time, `Guid.NewGuid`, `Stopwatch`, hash codes that vary between runs, and parallel loops.
  - All randomness goes through a counter-based keyed random source, **copied** from `new-tellus` (`Tellus.Core.Randomness.KeyedRandom`), not shared, so the two repos stay independent.
  - Loops that combine results run in a fixed order.
- **Saves and replays** follow from determinism: a run is fully described by its scenario, seed and timestamped fate placements, and how many days it was played on past its ending, if any.

## 13. Content rules

- I (Claude) draft the map and scenario data from facts in the books: names, Appendix B dates, routes and travel times. You review it, especially the anchor list and its probabilities, because that's where the game's feel lives.
- Every chronicle template, anchor description and place description is written in our own words. Text from the books is never quoted.
- Anchors come from *The Lord of the Rings* and its appendices. Incidents and monsters may draw on the whole canon (§1) or on geography, and each records its source, so the user can review them and drop any that drift.
- **Third-party map material stays out of git, because this repo is public.**
  - The raw ME-GIS layers live in `data/gis/me-gis/`. ME-GIS has no licence; its README asks people to request permission and says personal and educational use is usually approved.
  - Running `tools/fetch-map-data.ps1` after cloning downloads them. The script reads `data/gis/*.manifest.json`, which is committed and pins each source at an exact commit with every file's SHA-256 hash. It skips files that are already correct and fails if anything doesn't match, so every machine runs on identical map data.
  - The map posters in `images/` are Tokie Pang's copyrighted artwork. They're kept only as a visual reference.
  - Coordinates and route geometry derived from ME-GIS stay local too. The map import writes them to `data/gis/positions/`, where a viewer can read them.
  - All of these folders are in `.gitignore`.
- **Settled (was an open question):** no coordinates or geometry derived from ME-GIS are committed, because ME-GIS has no licence. The committed map (`data/maps/*.json`) holds only places, routes, terrain, danger and travel days, and its import recipe holds only names and choices. Anyone with the layers can rebuild the positions by running the import. Committing positions would still need the ME-GIS authors' permission first.

## 14. Milestones

Milestones 1 to 3 built the mechanics on slices of the war. Their scenarios are now test fixtures (§2). From milestone 4 on, every milestone builds toward one scenario, the War of the Ring, across its whole world ([ADR-0008](adr/0008-whole-world-scenarios-for-any-setting.md)).

### Milestone 1: The road to Rivendell (core and CLI only)

- **Dates**: 23 September 3018 to about 20 October 3018. That's when Frodo reaches Rivendell.
- **Map**: about 15–20 places from Hobbiton to Rivendell.
- **Characters**: Frodo, Sam, Merry, Pippin, Strider, the Nazgûl and Glorfindel.
- **Mechanics**: the Ring's item effects, belief-driven hunting by the Nazgûl, detection, companies, 4–6 anchors (the Black Riders in the Shire, Weathertop, the Ford of Bruinen), and fate placements through CLI flags.
- **Output**: a dated chronicle for a single run, and anchor frequencies across N seeds in batch mode.
- **End conditions**: the Ring-bearer reaches Rivendell, the Ring is lost to the enemy, or the date reaches 30 October 3018. The universal ending rule still applies.
- **Not included**: armies, battles, swaying and the viewer.

### Milestone 2: Helm's Deep (armies and battles)

- **Dates**: 2 March 3019, when Théoden rides west from Edoras, to 7 March 3019. Appendix B puts the second battle of the Fords of Isen on 2 March and the battle of the Hornburg on the night of 3 to 4 March.
- **Map**: the Westfold, nine places from Isengard and the Fords of Isen to Edoras, Helm's Dike, the Hornburg and the Deep.
- **Characters**: Théoden, Éomer, Aragorn, Legolas, Gimli, Gamling, Háma, Erkenbrand, Gandalf and Saruman, in Rohan, the Free Peoples and Isengard.
- **Armies**: Saruman's Uruk-hai and Dunlendings (10,000 between them) against Théoden's éoreds, the Hornburg's garrison and Erkenbrand's Westfold riders (3,000 between them).
- **Mechanics**: armies, owned and fortified places, battles and sieges, retreats and routs, captures, characters at risk in battle, and anchors that add, remove and adjust armies.
- **Anchors**: the second battle of the Fords of Isen, Gandalf leaving the king to seek Erkenbrand, the Huorns gathering at the mouth of the Deeping-coomb, Gandalf and Erkenbrand coming at dawn, the Huorns swallowing the broken host, and the Hornburg stormed in the night, which has no canonical basis. The Huorns are the army of a fourth faction, Fangorn, with no characters. See [m2-anchors.md](m2-anchors.md).
- **End conditions**: the Hornburg falls to Isengard, Isengard's armies are broken (the Hornburg holds), or the date reaches 7 March 3019. The universal ending rule still applies.
- **Tuning**: with no fate placements the Hornburg holds in about two runs in three, falls in about one in four, and is left undecided in under one in ten. See [m2-tuning.md](m2-tuning.md).
- **Not included**: swaying, faction leaders, the Ring and the viewer.

### Milestone 3: Rohan and the Ents (faction leaders and swaying)

- **Dates**: 30 February 3019, when the Entmoot begins at Derndingle, to 7 March 3019. Appendix B puts the meeting of Aragorn, Legolas and Gimli with Gandalf in Fangorn on 1 March; Gandalf healing Théoden, the end of the Entmoot and the Ents' march on Isengard, which they reach that night, on 2 March; and the battle of the Hornburg and the Ents breaking Isengard on 3 March.
- **Map**: Fangorn and the Westfold, the Westfold's nine places with the same ids, and Derndingle and the western eaves of Fangorn, joined by forest routes from the edge of Fangorn to Isengard. Helm's Deep keeps its own map.
- **Factions**: Rohan (good at +80, led by Théoden then Éomer, resistance 5, caring about its six places in the Westfold), Isengard (fixed at −100, led by Saruman), the Free Peoples (fixed at +100) and Fangorn (neutral at +42, led by Treebeard, resistance 9, caring about the edge of Fangorn, Derndingle and the western eaves). Saruman's felling of Fangorn's trees before the run is carried by Fangorn's starting disposition.
- **Characters**: Treebeard, with Merry and Pippin, the envoys to Fangorn, at Derndingle; Gandalf, Aragorn, Legolas, Gimli and Éomer at the edge of Fangorn; Théoden at Edoras, dominated by Gríma, the envoy to Rohan, with Háma; Gamling in the Hornburg, Erkenbrand at the Fords of Isen and Saruman in Isengard.
- **Armies**: Saruman's Uruk-hai and Dunlendings (10,000 between them, as in Helm's Deep) and his garrison (500) holding Isengard, and his tree-fellers (500) at the western eaves, against the Hornburg's garrison and Erkenbrand's Westfold riders (1,000 each, as in Helm's Deep). Every army has one place goal. Théoden's éoreds, the Ents and the Huorns come only by anchors.
- **Mechanics**: dispositions that move with the gap between ±60 and ±30, fixed factions, leaders, lines of succession and their pull, domination, envoys and their persuasion contests, harm to the places a faction cares about, anchors that shift a disposition or depend on a faction's side, and the sides tally and closing faction lines.
- **Anchors**: Aragorn, Legolas and Gimli meeting Gandalf in Fangorn, Éomer arrested at Gríma's word, Saruman's host marching from Isengard (a rewrite of its armies' goals), Gandalf healing Théoden at Edoras (which frees the king and Éomer, calls out the éoreds and sends Gríma fleeing), the Ents marching on Isengard once Fangorn is on the good side and breaking it, Helm's Deep's six (Gandalf now leaves the king for Erkenbrand only if he healed him, and the Huorns come only once Fangorn is on the good side), and the Entmoot turning away from war, which has no canonical basis. See [m3-anchors.md](m3-anchors.md).
- **Without anchors**: the Entmoot is a real question. The tree-fellers' felling alone never brings Fangorn to the good side within the week, and the hobbits' arguments alone do in under half the runs; together they do in about four runs in five, by 2 March in nearly half. Gríma holds the king and argues at Edoras, and with no Gandalf to answer him he takes Rohan out of the war in nearly every run. The host stays in Isengard, and every run ends on 7 March.
- **Tuning**: with no fate placements Isengard's armies are broken in about half the runs, the Hornburg falls in about one in four, and the week is left undecided in about one in four. Fangorn ends on the good side in about three runs in four and Rohan in nearly all. See [m3-tuning.md](m3-tuning.md).
- **End conditions**: the Hornburg falls to Isengard, Isengard's armies are broken (the host, the garrison and the tree-fellers all gone, the books' outcome), or the date reaches 7 March 3019. The universal ending rule still applies.
- **Not included**: a leader who gave up stalling their faction, despair from beliefs, swaying characters without a faction, helping what a faction cares about, Dunland as a faction of its own, and the Ring.

### Milestone 4: Sides as data

- **Mechanics**: sides declared in scenario data, any number of them, with hostility between them that anchors can make or end ([ADR-0009](adr/0009-sides-are-scenario-data.md)); a disposition toward each side; corruption to the side an item or anchor names; the ending rule over any number of sides; everything that read "the other side" reading hostility.
- **Proof**: a refactor whose proof is exact. The three slices move to the tests as fixtures, and their golden runs and tuned shares don't move.
- **Invented test world**: a small invented setting in the tests with three sides whose hostility changes during a run, which fails the build if an assumption from Middle-earth creeps back in.
- **Viewer**: the faction panel shows each faction's leaning across many sides.
- **Not included**: any new content, verdicts, the whole world's map and cast, hidden allegiance.

### Milestone 5: One world

Built in three parts, each with its own exit checks and merge ([spec](../.scratch/m5-one-world/spec.md)). **5A, an engine for one world**: the mechanics below without War of the Ring content, and a generated world fast enough to tune. **5B, Fate's new rules**. **5C, the War of the Ring's world**: the map, the starting world, the anchors and the viewer's whole world. Speed came first: 1,000 half-year runs of a generated world of the planned size took about 50 minutes in December 2026, some 1,450 times the reference batch, and the target is 50 times (§15). 5A brought them to 41 to 45 times, about 20 seconds, as the reference got faster too.

- **Map**: the War of the Ring's theatre, 142 places in 32 regions, three of them edge places, and 218 routes, imported from ME-GIS and calibrated to 19 of Appendix B's dated journeys. The slices' maps become regions of it, with one set of ids.
- **Starting world on 23 September 3018**: every faction, 21 of them (the real peoples, with Dunland its own), every character who acts in Appendix B in 3018–3019, leads a faction or an army, or is a named monster, 76 of them in 66 companies, and every army, 48 of them, each holding its home place until an anchor sends it out. Each being has one id. All of it is as the user reviewed it in `docs/war-of-the-ring/`.
- **Anchors**: the slices' anchors merged into the world with the new ones and split by arc: 43 in four arcs, ten of them hinges. Most of the chain between the Ford of Bruinen and Fangorn (the Council of Elrond, Moria, Lórien, the Breaking of the Fellowship) is still missing, so runs wander after Rivendell, and the Shadow wins nearly every war (`docs/war-of-the-ring-tuning.md`).
- **Fate**: hinges, the odds price, the limit, the early bonus and the cost of withdrawing (§3, [ADR-0010](adr/0010-fate-works-on-the-odds-of-hinges.md)), as scenario data beside the slices' price, with a case in the invented test world. A placement's strength is worked out as one product, so a **weight of fate** can join it. The road to Rivendell's missing hinges, from the books: Gildor's Elves, Bombadil and the decoy beds at Bree, with their list and probabilities for the user's review. The road's frozen slice doesn't get them. Without Fate, Frodo reaches Rivendell with the Ring in about 64% of runs, and three points spent well move that by 14 to 18 percentage points either way, once three of the Road's chances were tuned (§16).
- **Characters** each name their **main faction**, which decides their side and beliefs, rather than a faction listing its members, so other memberships can be added later ([ADR-0008](adr/0008-whole-world-scenarios-for-any-setting.md), amended).
- **Verdicts**: generic verdict conditions in data, the Ring's two verdicts, playing on past the verdict, and batch runs stopping at it. The Ring's restricted destruction, bound and returned-to-maker effects, and anchor preconditions on items.
- **Viewer**: the whole map with pan and zoom, region names and routes drawn as ways, choosing which company or army the clock follows, a faction panel for the War's 21 factions, and playing on past the verdict.
- **Cost**: the core's work counts, pinned by a test; a generated world at 1×, 2× and 4× size, and at 1× and 4× length, reporting how costs grow; and the world's speed check as a multiple of a reference batch.
- **Not included**: incidents on the new map, factions choosing their armies' goals, and the arcs' content beyond the road's hinges.

### Milestone 6: Incidents across the world

- **Mechanics**: the rule primitive (§4), with anchors and incidents moved onto it, and anchors that can be written for roles; incidents acting on a place or region as well as on companies and armies; region incidents; lasting conditions on routes and places; incidents that rouse a force.
- **Content**: the shared library of common incidents, and the place and region incidents for Eriador and the Westfold on the War of the Ring's map, each with its source.
- Item effects and verdicts move onto the rule primitive once it exists.

### Later: one arc per milestone

In the books' order, each adding its anchors, hinges among them, regions and events to the same world, and meeting Fate's reach for its arc (§15): Moria and Lórien (which needs capabilities, for the West-gate), the Breaking of the Fellowship, Gondor and Denethor (with a leader who gave up stalling their faction, and despair from beliefs), and the road to Mount Doom. Factions choosing their armies' goals gets a milestone of its own once the whole world's stalls show where it's needed.

## 15. Definition of done

As in `new-tellus`:

- Every exit check is an automated xUnit test, and a milestone closes only when all of them pass.
- The core is built test-first.
- A **golden-run test** pins the chronicle for a fixed scenario and seed, so any change in behaviour shows up.
- A **batch-speed check** proves tuning is practical. The slices' check is absolute: 1,000 runs of each in under a minute. The whole world's is a multiple of a reference batch (the road to Rivendell fixture's 1,000 runs) timed just before it, so it passes or fails the same way on a slow and a fast machine. Until there was a whole world, the generated one stood in for it: 1,000 half-year runs of it take at most 50 times the reference batch. `WorldSpeedTests` times both in turns, by CPU time, once the suite's other tests have finished. The War of the Ring's check is the same, with the same limit, on 1,000 of its runs, each played to its verdict (`WarOfTheRingSpeedTests`, milestone 5). As a third of those are decided by December 3018, a report beside it, not a check, times 1,000 half-year runs of the war as the generated world's are, so that the two can be set side by side.
- **Fate's reach** (§3) is checked by batch tests on both seed ranges, as the slices' targets are. `FateReach` in the tests measures it, for any scenario, outcome and list of placements. For each arc: 3 points spent well move its main outcome by 10 to 20 percentage points, for and against (for the Road, `WarOfTheRingRoadTests`). Once every arc is written: a fixed plan that spends the whole budget well, early where that makes sense, brings the Ring's destruction to about 40%.
- The core's **work counts** for a generated world are pinned like a golden run, and a generated world at 1×, 2× and 4× size, and at 1× and 4× length, reports the growth of cost as an exponent, which doesn't depend on the machine. The report is asked for, with an environment variable (`CostReport` in the tests says how), since it is timed by itself, with no other test sharing its process.
- The whole world has a golden run of its own, pinned again deliberately when a milestone closes: the War of the Ring's seed 1, played to the war's ending.
- The **invented test world** passes, so no setting's assumptions are in the engine.

## 16. Tuning values

Every number below is a starting value. Batch runs will settle them.

| Value | Starting point |
| --- | --- |
| Fate budget, the War of the Ring | ~12 points, in scenario data (`fate.budget`); 12 in the slices and the Ember War |
| Fate price | The War of the Ring: 1 point doubles or halves a hinge's odds, in scenario data (`fate.odds.perPoint`). The slices: 1 point per 10 percentage points (`fate.costPer10Points`) |
| Points on one hinge | At most 4, for or against, before the early bonus, in scenario data (`fate.odds.limit`) |
| Early bonus | Points that have stood 30 days when their hinge rolls count 1.5 times, in scenario data (`fate.odds.early`); 5 days in the Ember War, whose hinge rolls on day 7 |
| Withdrawal | With the odds price, all points back on the day they were placed, then half, rounded down, in scenario data (`fate.odds.withdrawal.returns`, §3); half in the Ember War too |
| Hinge base probabilities | About 50–85%, and near zero for long shots. Anchors that follow are near-certain. The Road's chances in the War of the Ring were tuned to Fate's reach, which leaves `strider-joins-at-bree` a hinge at 95% and `glorfindel-clears-the-bridge`, which follows `gildors-elves`, at 75% ([tuning](war-of-the-ring-tuning.md), ticket 29 of milestone 5). Whether to keep them is the user's to say (milestone 5's spec, "Open for the user") |
| Disposition join / revert thresholds | +60 / inside +30, toward a side |
| Leader's pull (disposition points a day a faction's leader moves it toward the side they're in play for) | 5, in scenario data (`sway.leaderPull`); 2 in Rohan and the Ents. It was set so when, at 5, a dominated Théoden and Gríma's counsel took Rohan out of the war in nearly every run without Gandalf; at the tuned envoy shift Gríma's counsel alone does that, the pull hardly shows within the week, and the tuning kept it ([m3-tuning.md](m3-tuning.md)); 1 in the War of the Ring, the smallest whole step, since it acts on every day of a war of months (ticket 25) |
| Envoy shift (how far an envoy's won persuasion contest moves the faction's disposition) | 5, in scenario data (`sway.envoyShift`); 15 in Rohan and the Ents, so that one winning argument at the Entmoot, with the felling at the eaves, brings the Ents in, while their resistance makes it a real question ([m3-tuning.md](m3-tuning.md)); 15 in the War of the Ring too, since an envoy argues only where the faction's leader stands, and the Entmoot's anchors count on it (ticket 25) |
| Resistance (what an envoy's persuasion is set against with no rival there) | 5, the same as an unrated rating, unless a faction sets its own from 1 to 10 in scenario data (`factions[].resistance`); in Rohan and the Ents, Rohan 5 and Fangorn 9, where Merry wins about one contest in eight and Pippin one in thirteen |
| Harm shift (disposition points a faction moves away from a side, each day, for each place it cares about that the side harmed that day) | 5, in scenario data (`sway.harmShift`): an evil army standing in one place that a neutral at 0 cares about takes it to the good side in 12 days; 2 in Rohan and the Ents, so that the felling alone takes Fangorn from +42 only to +58 by 7 March; 1 in the War of the Ring, as the leader's pull is (ticket 25) |
| Corruption power (how strongly an item corrupts: of those a character holds, the greatest names the side they go to) | 1 unless an item sets its own, more than 0, in scenario data (`items[].corruptionPower`) |
| Last stand | 90 days |
| Whole-world speed check | The generated world: 1,000 half-year runs in at most 50 times the reference batch (milestone 5). The War of the Ring: 1,000 runs to the verdict in at most 50 times the reference batch too, which they meet in 18 to 20 times (ticket 29 of milestone 5). Its 1,000 half-year runs, which aren't checked, take 15.7 to 16.7 times (milestone 5's whole-branch review) |
| Target for the finished War of the Ring, with no fate placements | The Ring destroyed in about 10–15% of runs, the evil side winning most of the rest, and the remainder undecided or a side falling without the Ring |
| Target for Fate's reach | The whole budget spent well on it: the Ring destroyed in about 40% of runs. 3 points spent well in one arc: its main outcome moves 10–20 percentage points |
| Stall rule | 365 days without a change of state |
| Ratings / pools | 1–10 / 0–100 |
| Contest curve steepness | 0.5, in scenario data (`contests.steepness`) |
| Daily incident chance (a company's or army's chance to meet an incident on a given day) | 0.15 as a starting value, in scenario data (`incidents.dailyChance`); 0.3 in the road to Rivendell and Helm's Deep, about two incidents a week for a company on the move, fewer for one that waits, which keeps both milestones' target shares ([m1-tuning.md](m1-tuning.md#incidents), [m2-tuning.md](m2-tuning.md#incidents)) |
| Common incident cooldown (days after a common incident happens before anyone can meet it again) | 5, in scenario data (`incidents.cooldown`; 0 if left out); 5 in the road to Rivendell and Helm's Deep |
| Detection reach along the routes from a place | 1 travel day in milestone 1, in scenario data (`detection.reach`) |
| Sightings in the chronicle (how many days a faction goes without seeing a company before seeing it where it was is news again, and whether the chronicle writes sightings of every company or only of those hostile to the faction that saw them) | A day and every company, in scenario data (`detection.newsAgainAfterDays`, 1 if left out, and `detection.chronicled`, `"all"` if left out), as the slices and the Ember War have it; a week and `"hostile"` in the War of the Ring, where friends of many factions standing together filled the chronicle, nearly all of a year's, with sightings of each other (tickets 25 and 32). They change only the chronicle's lines (§11) |
| Army detection bonus (rating points added to detecting an army; armies search and hide at rating 5) | 20, in scenario data (`battles.armyDetectionBonus`) |
| Army caution (how much an army weighs believed stronger hostile armies against its goals) | 0.1: a host ten times as strong where an action leads costs it 0.9, in scenario data (`battles.armyCaution`) |
| Leadership bonus in battle | 0.05: a side strikes 1 + 0.05 × its best leadership present as hard, in scenario data (`battles.leadershipBonus`) |
| Morale lost when an army's leader is killed, subdued or gives up | 20, in scenario data (`battles.leaderlessMoraleLoss`) |
| Battle danger (rating points against a character's prowess at a battle each day, times twice the enemy's share of the effective strength there, divided for the garrison's characters as its casualties are) | 2, in scenario data (`battles.battleDanger`); 1 in Helm's Deep, where at 2 Gandalf and Aragorn fell in too many runs, and in the War of the Ring, which takes the later slices' battle values: with them its armies' trial battles come out as the review found them ([armies](war-of-the-ring/armies.md), ticket 26) |
| Battle casualty rate | 0.1 of the enemy's strength scaled by morale, per round, in scenario data (`battles.casualtyRate`) |
| Battle casualty noise | 0.2, each army's losses scaled by 1 + 0.2 × a normal draw (`battles.noise`) |
| Morale lost for losing strength | 100 for the whole strength, in proportion for less (`battles.moraleLoss`) |
| Fortifications factor (a garrison's losses, and the danger to its characters, are divided by 1 plus this times the place's fortifications) | 0.5 per point of fortifications, in scenario data (`battles.fortificationsFactor`) |
| Break threshold (morale below which an army retreats after a round) | 30, in scenario data (`battles.breakThreshold`) |
| Rout threshold (morale below which a broken army routs even with somewhere to go) | 10, in scenario data (`battles.routThreshold`) |
| Anchor base probabilities, goal weights, drain rates | Set during milestone 1 ([m1-tuning.md](m1-tuning.md)); Helm's Deep's anchors and battle values in milestone 2 ([m2-tuning.md](m2-tuning.md)); Rohan and the Ents' anchors and sway values in milestone 3 ([m3-tuning.md](m3-tuning.md)); the War of the Ring's 43 anchors and the One Ring's values as the review proposed them ([war-of-the-ring/anchors.md](war-of-the-ring/anchors.md)), in scenario data (ticket 27 of milestone 5), with three of the Road's chances tuned since (ticket 29, and above): the Ring drains 0.3 will a day, the Nine and Sauron die with it and Mordor's armies lose 60 morale, and once it is back with Sauron his armies gain 10 morale and everyone on a side hostile to his loses 1 hope a day |

## 17. Deliberately deferred

- How fast news travels inside a faction
- A leader who gave up stalling their faction, and hope draining from beliefs into despair ([ADR-0002](adr/0002-utility-ai-on-faction-beliefs.md)): nothing in milestone 3's slice makes a character give up without an anchor, so both come with the milestone that brings Denethor
- Supply and attrition
- Epilogue effects after a turning point beyond the Ring's own bound and returned-to-maker effects
- LLM narration of the chronicle
- Scored challenges for the player
- The viewer's art style
- One run flowing through ages of war and peace, with births, ageing and deaths: a possible direction, not a promise ([ADR-0008](adr/0008-whole-world-scenarios-for-any-setting.md), amended)
- Starting a war from the world another left behind, designed when there's a second war to start
- Built when a scenario first needs them ([ADR-0008](adr/0008-whole-world-scenarios-for-any-setting.md)):
  - stats a scenario declares beyond the engine's ratings and pools, when an event or arc first needs one
  - capabilities, and routes only some may use, at the Moria arc (the West-gate), later the Paths of the Dead and the Eagles
  - a map pipeline that doesn't depend on ME-GIS, for a map with no GIS source, such as Beleriand
  - factions choosing their armies' goals, once the whole world's stalls show where it's needed
  - hidden allegiance, a true side others don't see ([ADR-0009](adr/0009-sides-are-scenario-data.md))
  - what makes a world evolve within a war: a new side forming in the middle of a run, a faction splitting or falling, heirs and new leaders, places ruined
  - a character's **weight of fate** ([ADR-0010](adr/0010-fate-works-on-the-odds-of-hinges.md))
  - belonging to more than one faction, beyond the main one
  - characters who come back from death, and wills worn down by a condition rather than an item
  - a corruption power of the One Ring's own, once a second item that corrupts joins it: the power only ranks the items one character holds, and the War of the Ring has one
  - sea travel and fleets
  - renaming `LotrTactics`, once a second setting is real
