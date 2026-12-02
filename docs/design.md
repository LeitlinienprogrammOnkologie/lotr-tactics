# lotr-tactics: design

Agreed on 2026-11-30 in a design grilling session. Terms in **bold** are defined in [GLOSSARY.md](../GLOSSARY.md); the load-bearing decisions have ADRs in [docs/adr/](adr/).

## 1. What it is

A strategy simulation of the War of the Ring that mostly plays itself. Each **run** replays the events of *The Lord of the Rings* on a map of Middle-earth, but the book's events happen only if the simulation leads there, so runs diverge into many different outcomes. The player is **Fate**: they watch and occasionally tip the odds.

- **Personal and non-commercial.** It's not for public release, so canon names and lore can be used freely.
- **Source canon is the books**, including the appendices, never the films. Appendix B, "The Tale of Years", is the backbone for the anchor timeline.

## 2. Scenarios and time

- A **scenario** is pure data: calendar and start date, the starting world (who is where, army strengths, item holders, dispositions), **anchors**, extra **end conditions** and the **fate budget**. The engine has no Middle-earth content of its own ([ADR-0005](adr/0005-engine-knows-no-middle-earth.md)).
- The **map** is shared data that scenarios reference.
- One **tick** is one day. The calendar belongs to the scenario. The default uses Shire Reckoning, twelve 30-day months plus the extra days.
- The **default scenario** starts on 23 September 3018, when Frodo leaves Bag End. It runs until the ending rule (§9) fires, not to a fixed date. Other scenarios can start at other points or set other situations up.

## 3. The player: Fate

- Fate takes no side and has no objective. A run ends on its own terms and leaves a **chronicle**.
- Fate acts **only on anchors**. Spending fate points raises or lowers an anchor's probability, towards canon or away from it.
- Fate does not act on **incidents** (§4.1). They are colour drawn at random, outside Fate, so the fate budget keeps its meaning ([ADR-0007](adr/0007-incidents-are-outside-fate-and-change-no-state.md)).
- A **placement** can be made at any time, even before the anchor's preconditions arise. It applies if and when the anchor rolls.
- A placement can be withdrawn for a refund until its anchor rolls. If the anchor never becomes possible, the points stay locked: committing early is the gamble.
- A placement made after its anchor has rolled has no effect and costs nothing.
- The budget is fixed per scenario, with no regeneration. Starting values are about 12 points for the default scenario and 1 point per 10 percentage points of shift, both to be tuned.
- Events with no canonical basis, such as "the Eagles come", are anchors with a near-zero base probability that Fate can raise.
- Every placement is recorded as a timestamped input, so a run stays reproducible.

## 4. Canon and emergence: anchors

A pure re-enactment would be a cutscene. A pure simulation would lose most runs to Sauron, because the canonical victory is a long shot by design. Anchors sit in between ([ADR-0001](adr/0001-canon-as-conditional-anchors.md)).

- An **anchor** is a canonical event with **preconditions** on the run's state (who is where, a date window, which anchors have already fired, a battle being fought at a place, who owns a place, where an army stands, which side a faction is on) and a **base probability**.
- It rolls only when its preconditions hold. If the Fellowship took the Gap of Rohan, "Gandalf falls in Khazad-dûm" never rolls.
- It rolls once, on the first day its preconditions hold. Whether it fires or not, it never rolls again.
- Preconditions on the war are checked at the end of the day, after the day's battles and before its captures. An anchor on a battle rolls on a day a round is fought there, even one that ends the battle. An anchor on a place's owner sees a capture the day after it. An army that has routed or been destroyed is at no place. An anchor on a faction's side sees the side as it stands when the anchor is considered, including a change of side an earlier anchor in the list brought about that day.
- Anchors chain: preconditions can name other anchors that have fired.
- When an anchor fires, it applies effects from a fixed set:
  - change a character's **state**, which frees a dominated character made active
  - move characters
  - transfer or destroy an **item**
  - rewrite **goals**
  - shift a faction's **disposition** by an amount either way, which a fixed faction's skips
  - add or remove an **army**, adjust its strength or morale, or rewrite its goals, as an order sends it out
  - adjust a **pool**
  - **plant a belief**, true or false
- An effect that can no longer apply when its anchor fires, such as harming a character who's already dead or a hand-over the holder refuses, is skipped, and the chronicle notes it. The anchor's other effects still apply.
- Examples: the Council of Elrond rewrites the company's goal to "destroy the Ring at Sammath Naur". Pippin's look into the palantír plants a false belief in Sauron that a hobbit carries the Ring towards Isengard.
- Canon is also nudged softly: the goal weights and route preferences in the scenario data lean towards what happened in the books, so the conditions for anchors arise often without being forced.

### 4.1 Incidents

Between anchors the world would be quiet. **Incidents** are small, non-canonical events drawn at random for a company or an army where it stands or travels: rain on the road, gossip at an inn, midges in a marsh, deserters slipping away in the night. They only nudge a run. Canon and the big turns stay with anchors, and Fate can't act on incidents ([ADR-0007](adr/0007-incidents-are-outside-fate-and-change-no-state.md)).

- **Place incidents** belong to one place. A company or army meets them on a day it comes to the place, stopping there or passing through, not while it waits there, so places give their colour to travellers and a company waiting somewhere doesn't spend it first. Each happens at most once per run, whoever meets it. **Common incidents** can happen anywhere their filters allow, at a place or on a route, to each company or army at most once per run, so nobody reads the same entry about themselves twice; after one happens, nobody meets it for a cooldown.
- **Data**: place incidents live in a file per map, `data/incidents/<map>.json`, keyed by place id, so every scenario on that map shares them and the map stays as its import writes it (§13). Common incidents live in the same file. A scenario's `incidents` section names the file and sets the tuning values (§16). A scenario without one has no incidents and plays as before.
- Each incident has an id, a name, a weight, optional filters (who can meet it: company or army, good or evil side, and for a common incident where: at a place or on a route, and on which terrains), its effects and a template. It names no character ([ADR-0005](adr/0005-engine-knows-no-middle-earth.md)): its template has the slots `{date}`, `{subject}` (the company's or army's name), `{place}` or `{from}` and `{to}`, and `{character}` where an effect picked one member.
- **Drawing**: at the end of each day, after the anchors' end-of-day roll and the armies that lost their leader, and before captures, the sway phase (§8) and the ending checks, each company with a member who acts, then each army, draws once against the daily chance. A company marching with an army draws nothing of its own. On a hit, one incident is drawn by weight from those that fit: the incidents that haven't happened yet of the place the subject came to that day (the last, if it came to several), and the common incidents that fit where it stands at the end of the day, that aren't on cooldown and that it hasn't met before. If none fits, nothing happens. A common incident that happens goes on cooldown for the whole run: nobody meets it again that day or for the cooldown's days after (§16), and the subject that met it never meets it again. A place incident's entry names its place even when the subject has passed on from it.
- A company is on the side of each of its members who act, so a `side` filter lets it meet an incident if one of them is on that side. Sides are as they stand that day (§5, §8): a company or army on no side, neutral, meets only incidents without a `side` filter, can't be given away to anyone, and learns of no one. No entry a company can meet makes the company's name the subject of a verb, since a company can be one character or several. A `terrain` filter limits a common incident on a route to those route terrains and doesn't keep it from a place; a common incident's template can use `{place}` only if it happens only at places, and `{from}` and `{to}` only if only on routes.
- Every draw is on its own `incidents` stream, keyed by the tick and the subject, so switching incidents on never shifts another stream's draws (§12).
- **Effects** come from a light set, each acting on the subject that met the incident:
  - adjust the hope or will of a company's members who act, all of them or one drawn at random; an incident never takes a pool below 1, so it can't by itself make anyone give up or be corrupted
  - cost a company or army part of its next day's travel or march (delays met the same day add up, to at most the whole day)
  - give a company's whereabouts away to the other side: every faction there gains a sighting, as detection would give, and hunters act on it
  - tell a company or army where the nearest hostile company or army within reach (in travel days) truly is, with a sighting for each of its factions; with no one in reach it is silent
  - wear down or hearten an army, never below a strength of 1 or the break threshold
- No incident kills, subdues, moves a character, changes a goal or disposition, or touches an item, and none can change a character's state. The loader rejects any other effect.
- An incident for armies alone may wear down or hearten one; an incident a company could meet may not. An effect with no one to act on, such as members' pools when an army meets an incident for either, does nothing, and an army never meets an incident that names one member.
- An incident's entry is known to the subject's factions, and one that gives a company away also to those it was given away to.
- A run's snapshot carries its incident state: the place incidents that have happened, when each common incident last happened and who has met it, and the delays waiting for the next day. Batch runs report how many runs saw each incident and the first seed that did.

## 5. World model

### Map

A graph of named **places** (about 80–150 in the full map) joined by **routes** that carry travel time, terrain and danger. It's not a hex or tile grid.

**Geometry source: ME-GIS** ([andrewheiss/ME-GIS](https://github.com/andrewheiss/ME-GIS)). Its layers are a named-place point layer, roads, rivers and the coastline, in UTM zone 31N metres. A one-off tool, `tools/LotrTactics.MapImport`, converts them into the map data, following an import recipe (`data/maps/*.import.json`) that names the places and routes:
- **Positions**: each place keeps its GIS coordinates in metres, together with each route's line, in a positions file under the git-ignored `data/gis/positions/` (§13). Places, coastline and rivers therefore line up with no extra alignment. The committed map holds no coordinates.
- **Topology**: routes follow the road lines, with places snapped to them. Places the layer lacks, such as Crickhollow, the Brandywine Bridge, Bucklebury Ferry, the Last Bridge and the Ford of Bruinen, are added by hand at road and river crossings or part of the way along a road. Ways off the roads, such as through the Old Forest, run straight from place to place. A place the layer lacks off the roads, such as the western eaves of Fangorn, is added by hand part of the way along such a straight way.
- **Travel times come from the books, not from GIS lengths.** ME-GIS isn't drawn to Tolkien's scale: its Shire is about 50 miles across, where the Prologue says 120, and the Rivers layer cites MERP maps as its origin. Route travel times are calibrated against the dated journeys in Appendix B, for example Bree on 29 September, Weathertop on 6 October and the Ford of Bruinen on 20 October 3018. GIS lengths serve only to split a journey between its routes in proportion.
  - The import recipe holds the dated journeys (`calibration`), each with its source noted. Travellers arrive at a dated stop by the end of its date, so they spend that night there, as the hobbits did under Weathertop. Rests on the way, such as the day with Bombadil, are folded into the travel days.
  - A map can have several dated journeys, as the Westfold has Théoden's ride to the Hornburg and Isengard's host marching there by the Fords of Isen. They're calibrated in order: a route an earlier journey has set keeps its days, and a later journey's remaining days go to its other routes. A journey whose routes are all set already only checks that it arrives in time.
  - Every route off the dated journeys goes at the pace they set for its terrain, so other ways are plausible alternatives.
  - A dated journey that would mislead the calibration stays in the recipe as uncalibrated, with the reason, so it sets and checks nothing. Gríma's flight from Edoras to Isengard (2 to 5 March) is one: the books give no reason he took three days, or say which way he rode.

### Factions and sides

- A **faction** is a people or power: Gondor, Rohan, Mordor, Isengard, Lórien, the Ents, Dunland and so on.
- Every faction, and every character outside a faction, has a **disposition** from −100 (evil) to +100 (good). The **side** follows from it.
  - Reaching **±60** joins that side.
  - Coming back inside **±30** (below +30 from the good side, above −30 from the evil side) returns to **neutral**. The gap between the two thresholds stops flip-flopping.
- Dispositions move during a run, so the gap is real. A run keeps each faction's disposition and side, starting from the scenario's: a faction starts on the side its disposition gives at ±60, and neutral otherwise. As its disposition moves, kept between −100 and +100, its side follows the thresholds, so a faction at +45 is good if it has been at +60 since it was last inside ±30, and neutral if it hasn't. A move that takes a faction from one side straight past the other's threshold joins that side, and one that passes inside ±30 on the way but stops short of it leaves the faction neutral.
  - An anchor's effect moves a disposition when it fires (§4), and the sway phase at the end of each day (§8) moves it by what the day brought: harm to the places a faction cares about, envoys' won persuasion contests, and the leader's pull (below).
  - A change of side is a chronicle entry known to every faction, since sides are open to see.
- Everything that depends on side reads the faction's side as it is now, so a change of side takes effect everywhere at once, and a change made at the end of a day holds the next day:
  - **Armies** become hostile, or stop being hostile, to the other side's armies: they sight them, fight them and take their places. A battle ends once one side has no army left at the place, through a change of side as through anything else.
  - **Places** go with their owner, so a place is on its owner's side as it is now. A capture goal on a place the striver's own side now owns counts as holding it.
  - **Companions** on opposite sides part ways at the end of the day their side changed: the newly opposed one leaves alone, as a corrupted character does. Neutrals may travel with either side.
  - **Captives** whose captors are no longer of the side opposed to them walk free, as an escape.
  - **Army leaders** lead only an army of their own side, so a leader whose faction leaves the army's side no longer leads it, as when a leader switches side. A leader whose faction changes side with the army's leads it still.
  - **The ending rule** counts the sides as they are now (§10).
  - **Beliefs** are kept as they are.
- Some dispositions are **fixed** in data, such as Mordor's and the Nazgûl's. Nothing in a run moves a fixed disposition: an anchor's shift on one is skipped and noted. Fixed is a plain flag for now: a disposition fixed only while a named leader leads, as Isengard's is while Saruman leads it, waits for a later milestone.
- Characters inherit their faction's side. Characters without a faction (Beorn, Bombadil, Radagast, Gollum) carry their own disposition.
- A faction's **leader** drives it. At the end of each day the leader **pulls** the faction's disposition toward the side they're in play for, by the scenario's rate (`sway.leaderPull`), stopping at ±100, and the side follows the thresholds.
  - An active leader pulls toward the side their faction started on, so a faction swayed off it comes back once its leader is free, even from neutral or from the other side. A faction that started neutral is pulled toward the side it's on now: once it's won, its leader holds it on that side, and while it's still neutral, its leader pulls nowhere.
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

Hope reacts to **beliefs**, not the truth. A faction that believes the Ring-bearer is dead loses hope even if he's alive.

### Character states

| State | Meaning | Reversible? |
| --- | --- | --- |
| Active | In play for their side | n/a |
| Corrupted | Will broken. The character **switches side**: a broken Boromir to evil, a turned Sméagol to good | Yes, through specific events (an anchor's redemption) |
| Subdued | Captured, imprisoned or dominated (Théoden under Gríma's hold) | Yes, by rescue or escape, or for the dominated, once the dominator leaves them |
| Gave up | Hope at zero | Despair yes, if hope is restored. Leaving Middle-earth (sailing West) no |
| Killed | Dead | No |

Individual corruption pulls one character out of their faction's side. Boromir breaking doesn't take Gondor with him.

- A corrupted character is in play for the side they switched to: they act for it and count for it in the ending rule (§10). They leave companions of their old side and go on alone, and they search for, report to and decide by the first faction in the scenario that is on the side they switched to (none if no faction is on it).
- The side they switched to is recorded when they're corrupted: the other side from the one they were on then. Their faction changing side later doesn't change theirs.
- They stay on that side if they're then subdued or killed. A corrupted character who escapes is corrupted again, and only redemption back to active returns them to their faction's side, as it is then.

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
| Restricted destruction | It can only be destroyed at one place (Sammath Naur) |
| Claim | A holder whose will runs out claims it and won't give it up or destroy it. Captors can still take it by force |
| Bound | When it's destroyed, bound characters are killed (Sauron, the Nazgûl) and bound factions' armies suffer a morale collapse |
| Returned to maker | If the maker holds it again, their faction's armies gain strength and morale, and every good character's hope drains daily |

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
- A goal to sway a faction makes its **envoy** go wherever the faction's leader is, scored like a goal to reach that place: the place the leader stands at the start of the day, or the place they're making for if they're on a route, so the envoy follows a leader who moves. Where a faction's leader is, is open to its envoys: another exception to deciding on beliefs, which [ADR-0002](adr/0002-utility-ai-on-faction-beliefs.md)'s second amendment records. A faction with no leader can't be reached, so the goal leads nowhere. It leads nowhere either for an envoy who travels with the leader already, who goes wherever their company goes. A fixed faction can't be the goal of an envoy at all: the scenario fails to load.
- **Armies** have weighted goals too: reach, hold, capture or protect a place. They decide where to march the same way, scoring each way against their goals and their faction's beliefs. Hostile armies the faction believes outnumber an army count as danger at and near where they're believed to be, in proportion to their strength advantage and less at a fortified place the army's side owns. So an outnumbered army tends to make for fortifications, and one that hasn't seen the enemy marches on. Staying counts the time lost, a day or less where the army's quickest route is shorter, so an army with goals close together settles at one of them rather than swinging between them. Who owns a place, and which side each faction is on now, are open to see, like the map: exceptions to deciding on beliefs that [ADR-0002](adr/0002-utility-ai-on-faction-beliefs.md)'s amendments record. Factions at a battle learn that an army routed or destroyed there is gone, and stop fearing it.

## 8. Swaying neutrals

Neutrals are in play, and either side can win them over. That's a major source of different outcomes.

- **Envoys**: a character travels to a faction's leader (§7) and wins persuasion **contests**. Examples are Gandalf at Edoras and Saruman's agents in Dunland.
  - At the end of each day, an envoy who acts and is on a side, standing at the place where the leader of a faction they strive to sway stands, makes one persuasion contest for that faction. It's set against the best persuasion among the characters there who act and are on the side opposed to the envoy's, as Gandalf argues against Gríma at Edoras. With no such rival there, it's set against the faction's **resistance**, from 1 to 10 in scenario data.
  - A win moves the faction's disposition towards the envoy's side by the scenario's envoy shift. Two envoys of one side there both contest, and either can win.
  - A neutral envoy argues for no side and makes no contest. A subdued envoy, or one on a route or at another place, makes none. A faction with no leader, or a fixed one, can't be reached by envoys.
  - Envoys contest in the scenario's order of characters, and each contest draws from the keyed random source at (envoy, tick, faction).
  - Contests aren't chronicle entries. A change of side they bring is.
- **Events**: something a neutral cares about is helped or harmed. What they care about is tagged in data: forests, their land, their people, an oath. Isengard felling Fangorn pushes the Ents towards good. Orcs raiding Beorn's land does the same for Beorn.
  - So far a faction **cares** about places, listed in scenario data (`cares`), and only harm counts. Helping, and caring about characters or oaths, come later.
  - At the end of each day, for each place a faction cares about, each side that had an army standing there at the end of the day, fighting a battle there or capturing it that day harms it, once per side per place. Each harm moves the faction away from that side by the **harm shift** (`sway.harmShift`, §16).
  - Only a side the faction isn't on harms it, and neutral armies harm no one. A neutral faction is harmed by both sides, so a battle at one of its places, where both sides fight, leaves it where it was. A faction on a side is harmed only by the other side, which binds it closer to its own, and its own side's armies in its land, as Rohan's garrisons in the Westfold, harm nothing.
  - An army that marches off from a place or through it, or is on a route at the end of the day, doesn't harm it. A side whose armies were destroyed or fled in a battle there that day still fought there.
  - A faction's harm from all its places is added up into one move a day. Fixed factions never move.
  - Harm isn't a chronicle entry: what shows is the change of side it leads to.
- Swaying acts on a faction as a whole: win over Théoden, and Rohan rides. Characters without a faction are swayed individually.
- Allies can fall back to neutral when their disposition comes inside ±30, as the Dunlendings might once Saruman abandons them.

### The sway phase

Everything that moves dispositions day by day does it in one phase at the end of the day: after the day's battles, the anchor roll, the incidents (§4.1), the captures and the successions, and before the end conditions and the ending rule. Its steps come in a fixed order:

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
- **Encounters**: a company that spots a company of the other side falls upon it if it wants to: one of its characters hunts someone in it, or an item their faction believes someone in it holds, or is lured by such an item. A company that spots an enemy it wants nothing of, such as its hunters, only learns where they are. Each active character of the spotted company makes a prowess contest against the enemy's best prowess, with the difference in the two companies' best leadership as a bonus. Winning, they escape. Losing, a second contest decides whether they're overpowered and taken (subdued, travelling with their captors) or killed, so the outmatched are mostly taken alive and even contests are the deadliest. A character takes part in at most one encounter a day. The winners take what those they overcame carried; when none of them is left to take a killed holder's items, a companion takes them up. A holder at risk may first put on an item with the worn effect and try to slip away, their stealth plus its bonus against the enemy's best perception, though the eyes of the faction its signal goes to are not fooled and see the wearer better; they do when the chance it adds outweighs its signal and extra drain. A subdued character makes a daily escape contest of stealth against their captors' best perception, and walks free if no captor is left, or none is of the side opposed to theirs any more (§5). Only active characters act: travel, search, hide, fight and pursue goals.
- **Battles**: hostile armies at the same place fight one **round** per day.
  - Casualties come from strength, modified by fortifications, terrain, leaders and morale, plus seeded noise.
  - When morale breaks, the army retreats along a route or routs.
  - A battle ends once one side has no army left at the place: through a round, by marching away, or because an anchor removed its last army there, which ends the battle that same day.
  - A **siege** is a battle at a fortified place that lasts several days.
  - A place is **captured** at the end of a day when no army of its owner's side is there and an army of the other side is: it passes to that army's faction. A place no one owns goes to the first army of either side to stand there alone. A place a neutral owns is taken by no one.
  - Characters present add their leadership. Each active character at a battle whose side has an army there makes a daily risk contest of their prowess against the battle danger, scaled by the enemy's share of the strength there. The walls shelter the garrison's characters as they shelter its armies: for characters of the owner's side the danger is divided by the same factor as the garrison's casualties. Losing, a second contest decides whether they're taken (held by the enemy army's leader, travelling with them, or by the army itself where it stands) or killed, as in an encounter. There are no wounds yet. A character in a battle that day takes part in no encounter.
  - A company of a side with no army at a place where a hostile army stands is **overrun**: unless it slips away, its weakest stealth against the army's perception, its characters face the same risk at twice the danger. Captives an army holds without a leader escape against its perception while it stands where they were taken, and walk free once it's gone.
  - Supply and attrition are deferred.

## 10. How a run ends

The war plays out until one side has fallen ([ADR-0003](adr/0003-run-until-one-side-falls.md)).

- **Ending rule**: checked at the end of every tick. When a side has no active characters, a **last stand** of 90 days opens.
  - During the last stand, anything that gives the fallen side an active character revives it, and the run continues: a neutral swayed by events, a subdued character escaping, a character in despair regaining hope, a corrupted character redeemed.
  - If the last stand closes with the side still empty, the other side wins.
  - If both sides are empty in the same tick, the run is a draw. More generally, a last stand that closes while the other side has no active characters either ends the run as a draw.
  - A side that has never had an active character can't fall, so a scenario with no one on a side never opens a last stand.
  - Sides are counted as they are at the end of each tick (§5). A side that gains its first character during a run, as a faction is swayed to it, can fall from then on, and a faction swayed to a side in its last stand revives it. A side whose characters' faction falls back to neutral loses them, and can fall.
- **Who counts**: named characters on a side who are in play: active ones, and corrupted ones for the side they switched to (§5). Neutrals count for neither side, and a neutral who stays neutral never holds a last stand open.
- **Stall rule**: if no character changes state for 365 days, counted from the last change or the start, the run ends as **undecided**, with a summary of where things stand.
- Each tick checks the scenario's end conditions first, then the last stands, then the stall rule. The lengths of the last stand and the stall rule are scenario data.
- **Turning points, not endings**: the Ring being destroyed (its "bound" effect fires) or reclaimed by its maker changes the war decisively, but the run plays on. After the Ring's destruction comes the mop-up of Saruman, Wormtongue and the rest. In the books Saruman lasts until the Scouring of the Shire.
- **End conditions** in a scenario add to the ending rule and never replace it. Slice scenarios use them (see milestone 1). Besides a date, a character reaching a place and an item held by a side, a scenario can end when a place is owned by a faction or a side, or when all the armies a faction has fielded are gone (routed, destroyed or removed). Armies never count towards the ending rule itself.

## 11. Chronicle and viewer

- Every notable event produces a **chronicle entry** from a template in data: anchors firing, battles, changes of state, sightings, sides changing, leaders succeeded, dominated characters going free, incidents (§4.1). Templates have slots for names, places and dates.
- Each entry records **which factions know about it**, so the viewer can show the true history or one side's picture of events.
- No LLM narration for now. A post-run "retell this chronicle as prose" feature using the local Ollama setup is a possible later addition.
- The viewer is a web app that runs the core in the browser, so Fate can act while a run plays ([ADR-0004](adr/0004-deterministic-headless-core.md), amended December 2026). It has five parts:
  - a 2D stylised map of the place graph, drawn from the GIS coastline and rivers, with tokens moving along routes, coloured by side as sides are now
  - the chronicle
  - a **faction panel** showing each faction's disposition on a bar marked where it joins a side (±60) and falls back to neutral (inside ±30), its side and its leader
  - an **anchor panel** showing pending anchors, their current probabilities and where fate has been placed
  - time controls: pause, speed and step one tick

  A dominated character is shown as dominated by their dominator, by name. A change of side, a dominated character going free and a succession hold the watch longer, get a card over the map and stop the clock, as anchors rolling, deaths and battles do.

  A run ends with a summary comparing it against canon, such as "19 of 31 anchors happened".

## 12. Architecture and stack

The project follows the layout of the sibling `new-tellus` repo ([ADR-0004](adr/0004-deterministic-headless-core.md)):

- **Core**: a .NET 10 class library with no user interface. All state in a run is a pure function of (scenario, seed, fate placements, engine version).
- **CLI**: single runs that print the chronicle, plus **batch** runs across many seeds that report how often each anchor fired, how runs ended and, with armies, how often each place changed owner and each army was broken (retreated, routed or was destroyed in a battle, or was removed by an anchor, which is also counted apart). Where a faction has a leader or a disposition moves, a batch also reports, for each faction, how often it ended on each side, changed side and had its leader succeeded, and, with incidents, how many runs saw each incident. A single run ends with how every army it fielded stood, or how, where and when it left the run, and then where each faction with a leader, or whose disposition moved, stood: its disposition, side and leader. Both take the same fate placements. Batch runs are how anchor probabilities, goal weights and the fate budget get tuned.
- **Tests**: xUnit.
- **Viewer**: a React app built with Vite, running locally, with the core compiled to WebAssembly in a Web Worker (ADR-0004, amended December 2026). It reads the core's state and event stream and makes Fate's inputs, and the core never references it.
- **Data**: the map and scenarios are JSON files.
- **Determinism is enforced at build time**:
  - `BannedSymbols.txt` (RS0030) bans `System.Random`, wall-clock time, `Guid.NewGuid`, `Stopwatch`, hash codes that vary between runs, and parallel loops.
  - All randomness goes through a counter-based keyed random source, **copied** from `new-tellus` (`Tellus.Core.Randomness.KeyedRandom`), not shared, so the two repos stay independent.
  - Loops that combine results run in a fixed order.
- **Saves and replays** follow from determinism: a run is fully described by its scenario, seed and timestamped fate placements.

## 13. Content rules

- I (Claude) draft the map and scenario data from facts in the books: names, Appendix B dates, routes and travel times. You review it, especially the anchor list and its probabilities, because that's where the game's feel lives.
- Every chronicle template, anchor description and place description is written in our own words. Text from the books is never quoted.
- **Third-party map material stays out of git, because this repo is public.**
  - The raw ME-GIS layers live in `data/gis/me-gis/`. ME-GIS has no licence; its README asks people to request permission and says personal and educational use is usually approved.
  - Running `tools/fetch-map-data.ps1` after cloning downloads them. The script reads `data/gis/*.manifest.json`, which is committed and pins each source at an exact commit with every file's SHA-256 hash. It skips files that are already correct and fails if anything doesn't match, so every machine runs on identical map data.
  - The map posters in `images/` are Tokie Pang's copyrighted artwork. They're kept only as a visual reference.
  - Coordinates and route geometry derived from ME-GIS stay local too. The map import writes them to `data/gis/positions/`, where a viewer can read them.
  - All of these folders are in `.gitignore`.
- **Settled (was an open question):** no coordinates or geometry derived from ME-GIS are committed, because ME-GIS has no licence. The committed map (`data/maps/*.json`) holds only places, routes, terrain, danger and travel days, and its import recipe holds only names and choices. Anyone with the layers can rebuild the positions by running the import. Committing positions would still need the ME-GIS authors' permission first.

## 14. Milestones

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

### Later

- The viewer starts once there's something worth watching, and its technology is chosen then.
- The full default scenario grows out of the milestones.

## 15. Definition of done

As in `new-tellus`:

- Every exit check is an automated xUnit test, and a milestone closes only when all of them pass.
- The core is built test-first.
- A **golden-run test** pins the chronicle for a fixed scenario and seed, so any change in behaviour shows up.
- A **batch-speed check** proves tuning is practical: for example, 1,000 milestone-1 runs in under a minute on the development machine.

## 16. Tuning values

Every number below is a starting value. Batch runs will settle them.

| Value | Starting point |
| --- | --- |
| Fate budget, default scenario | ~12 points |
| Fate cost | 1 point per 10 percentage points |
| Disposition join / revert thresholds | ±60 / ±30 |
| Leader's pull (disposition points a day a faction's leader moves it toward the side they're in play for) | 5, in scenario data (`sway.leaderPull`); 2 in Rohan and the Ents. It was set so when, at 5, a dominated Théoden and Gríma's counsel took Rohan out of the war in nearly every run without Gandalf; at the tuned envoy shift Gríma's counsel alone does that, the pull hardly shows within the week, and the tuning kept it ([m3-tuning.md](m3-tuning.md)) |
| Envoy shift (how far an envoy's won persuasion contest moves the faction's disposition) | 5, in scenario data (`sway.envoyShift`); 15 in Rohan and the Ents, so that one winning argument at the Entmoot, with the felling at the eaves, brings the Ents in, while their resistance makes it a real question ([m3-tuning.md](m3-tuning.md)) |
| Resistance (what an envoy's persuasion is set against with no rival there) | 5, the same as an unrated rating, unless a faction sets its own from 1 to 10 in scenario data (`factions[].resistance`); in Rohan and the Ents, Rohan 5 and Fangorn 9, where Merry wins about one contest in eight and Pippin one in thirteen |
| Harm shift (disposition points a faction moves away from a side, each day, for each place it cares about that the side harmed that day) | 5, in scenario data (`sway.harmShift`): an evil army standing in one place that a neutral at 0 cares about takes it to the good side in 12 days; 2 in Rohan and the Ents, so that the felling alone takes Fangorn from +42 only to +58 by 7 March |
| Last stand | 90 days |
| Stall rule | 365 days without a change of state |
| Ratings / pools | 1–10 / 0–100 |
| Contest curve steepness | 0.5, in scenario data (`contests.steepness`) |
| Daily incident chance (a company's or army's chance to meet an incident on a given day) | 0.15 as a starting value, in scenario data (`incidents.dailyChance`); 0.3 in the road to Rivendell and Helm's Deep, about two incidents a week for a company on the move, fewer for one that waits, which keeps both milestones' target shares ([m1-tuning.md](m1-tuning.md#incidents), [m2-tuning.md](m2-tuning.md#incidents)) |
| Common incident cooldown (days after a common incident happens before anyone can meet it again) | 5, in scenario data (`incidents.cooldown`; 0 if left out); 5 in the road to Rivendell and Helm's Deep |
| Detection reach along the routes from a place | 1 travel day in milestone 1, in scenario data (`detection.reach`) |
| Army detection bonus (rating points added to detecting an army; armies search and hide at rating 5) | 20, in scenario data (`battles.armyDetectionBonus`) |
| Army caution (how much an army weighs believed stronger hostile armies against its goals) | 0.1: a host ten times as strong where an action leads costs it 0.9, in scenario data (`battles.armyCaution`) |
| Leadership bonus in battle | 0.05: a side strikes 1 + 0.05 × its best leadership present as hard, in scenario data (`battles.leadershipBonus`) |
| Morale lost when an army's leader is killed, subdued or gives up | 20, in scenario data (`battles.leaderlessMoraleLoss`) |
| Battle danger (rating points against a character's prowess at a battle each day, times twice the enemy's share of the effective strength there, divided for the garrison's characters as its casualties are) | 2, in scenario data (`battles.battleDanger`); 1 in Helm's Deep, where at 2 Gandalf and Aragorn fell in too many runs |
| Battle casualty rate | 0.1 of the enemy's strength scaled by morale, per round, in scenario data (`battles.casualtyRate`) |
| Battle casualty noise | 0.2, each army's losses scaled by 1 + 0.2 × a normal draw (`battles.noise`) |
| Morale lost for losing strength | 100 for the whole strength, in proportion for less (`battles.moraleLoss`) |
| Fortifications factor (a garrison's losses, and the danger to its characters, are divided by 1 plus this times the place's fortifications) | 0.5 per point of fortifications, in scenario data (`battles.fortificationsFactor`) |
| Break threshold (morale below which an army retreats after a round) | 30, in scenario data (`battles.breakThreshold`) |
| Rout threshold (morale below which a broken army routs even with somewhere to go) | 10, in scenario data (`battles.routThreshold`) |
| Anchor base probabilities, goal weights, drain rates | Set during milestone 1 ([m1-tuning.md](m1-tuning.md)); Helm's Deep's anchors and battle values in milestone 2 ([m2-tuning.md](m2-tuning.md)); Rohan and the Ents' anchors and sway values in milestone 3 ([m3-tuning.md](m3-tuning.md)) |

## 17. Deliberately deferred

- How fast news travels inside a faction
- A leader who gave up stalling their faction, and hope draining from beliefs into despair ([ADR-0002](adr/0002-utility-ai-on-faction-beliefs.md)): nothing in milestone 3's slice makes a character give up without an anchor, so both come with the milestone that brings Denethor
- Supply and attrition
- Aftermath and epilogue effects after a turning point
- LLM narration of the chronicle
- Scored challenges for the player
- The viewer's art style
