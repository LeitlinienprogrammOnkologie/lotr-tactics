# lotr-tactics

A strategy simulation of the War of the Ring that mostly plays itself, across the whole theatre of the war. The book's events happen only when the simulation leads to them, and the player, as Fate, tips the odds. The engine is a generic simulator of epic fantasy worlds that evolve, and the War of the Ring is the scenario it's proved on.

## Language

### Runs and scenarios

**Run**:
One play-through of a scenario, from its start date to its ending.
_Avoid_: Game, match, playthrough, session

**Scenario**:
One war, simulated across its whole world from one canonical start, such as the War of the Ring from 23 September 3018. It's the data a run starts from: calendar, map, starting world, sides, anchors, verdict conditions, settings and fate budget.
_Avoid_: Level, mission, setup, world

**Starting world**:
Who and what is where in a scenario on its start date: every faction, character, army and item, and their dispositions, states and goals.
_Avoid_: Initial state, setup, world state

**Slice**:
One of the first three milestones' small scenarios (the road to Rivendell, Helm's Deep, Rohan and the Ents), each a few weeks of one region. They're now test fixtures, not scenarios to play.
_Avoid_: Mini-scenario, level, chapter

**Invented test world**:
A small scenario in the tests set in no book, the Ember War, on its own map and calendar, with three sides whose hostility changes during the run. It proves the engine knows no setting, and grows a case with each generic mechanic.
_Avoid_: Test setting, fake world, second setting

**Tick**:
One simulated day.
_Avoid_: Turn, step

**Chronicle**:
The dated record of the notable events of a run, written as narrative.
_Avoid_: Log, history, journal

**Chronicle entry**:
One event in the chronicle, together with which factions know about it.
_Avoid_: Log line, message

### Canon and Fate

**Canon**:
Tolkien's published works and those his family edited, from *The Hobbit* to the *Letters*, with Appendix B as the reference timeline of the War of the Ring. It's never the films or later adaptations.
_Avoid_: Lore, the script, the story

**Anchor**:
An event the scenario's author wrote, canonical where the scenario has a canon, that rolls only once, when its preconditions first arise in a run, then fires with a probability. Each records its source.
_Avoid_: Scripted event, trigger, story beat

**Arc**:
A stretch of a scenario's story, such as the road to Rivendell, whose anchors are written and shown together. Each file of anchors names its arc.
_Avoid_: Chapter, storyline, act

**Hinge**:
An anchor the story swings on, really in doubt, and the only kind Fate can place on in a scenario of a whole war. Other anchors follow from what came before.
_Avoid_: Turning point (that's an event that decides the war's course), crux, key anchor, choice

**Incident**:
A small, non-canonical event drawn at random for a company or an army where it stands or travels, such as foul weather, a helpful farmer or a spy at an inn. It only nudges the run, and Fate can't act on it.
_Avoid_: Random event, encounter (that's a fight between companies), happening, scripted event

**Place incident**:
An incident that belongs to one place. A company or army meets it on a day it comes to that place, stopping there or passing through, never while it waits there, and it can happen at most once per run.
_Avoid_: Local event, place event

**Common incident**:
An incident that can happen at any place or on any route its filters allow, to each company or army at most once per run. After it happens, nobody meets it for a cooldown.
_Avoid_: Global event, generic incident

**Lasting condition**:
A state an **incident** puts on a route or place for some days, such as a pass closed by snow.
_Avoid_: Status effect, modifier, buff

**Rule**:
The one shape behind anchors, incidents, item effects and verdicts: a trigger, conditions, a probability and effects. They differ in how they roll, whether Fate may act on them, and their source.
_Avoid_: Script, trigger, event handler

**Fate**:
The player's role: a power on no side that makes hinges more or less likely by spending fate points.
_Avoid_: Player intervention, influence, cheat

**Placement**:
Fate points put on one anchor to make it more or less likely. It counts for more if it has stood long enough when the anchor rolls, and can be withdrawn until then, at a cost after the day it was made. On the slices it has no bonus and no cost.
_Avoid_: Bet, wager, boost

**Fate point**:
What Fate spends. One is free until it's placed, and then stands until its anchor rolls, which spends it. A withdrawal returns it or loses it, and it's locked if the run ends first.
_Avoid_: Token, charge

**Fate price**:
What a fate point does to an anchor, as the scenario chooses. With the odds price, a whole war's, it multiplies or divides a hinge's odds. With the percentage price, the slices', it shifts any anchor by percentage points.
_Avoid_: Exchange rate, cost

**Early bonus**:
How many times a placement counts on a hinge, with the odds price, once it has stood for enough days when the hinge rolls.
_Avoid_: Interest, foresight bonus

**Weight of fate**:
How much more a placement counts on a hinge that involves a character around whom fate gathers. Such a character doesn't bend anything by themselves.
_Avoid_: Luck, destiny, plot armour

**Fate budget**:
The fixed number of fate points a scenario gives the player.
_Avoid_: Mana, energy

### World

**Map**:
A scenario's network of places and routes.
_Avoid_: World graph, board

**Region**:
A named group of places on a map, such as the Shire, the Misty Mountains or Ithilien. Each place belongs to exactly one.
_Avoid_: Area, zone, province, territory

**Edge place**:
A place that stands for a land beyond the scenario's theatre, such as Harad or Umbar, that armies arrive from but that has no interior of its own.
_Avoid_: Off-map place, spawn point, border

**Place**:
A named location on the map, such as Bree, Moria or Edoras.
_Avoid_: Node, location, tile, hex

**Route**:
A way between two places, with its travel time, terrain and danger.
_Avoid_: Edge, path, road, link

**Terrain**:
The kind of ground a route crosses, such as a road, a forest or the sea, named in the map's data. On a map calibrated to dated journeys it is also a pace, since every route of a terrain goes at the pace those journeys set for it, so travellers of different paces need terrains of different names. The viewer draws each as the way it makes.
_Avoid_: Ground, surface, biome

**Owner**:
The faction a place belongs to. Armies of a side hostile to the owner's can take it from them.
_Avoid_: Controller, holder (which belongs to items)

**Capture**:
A place passing to another faction at the end of a day, because an army of a side hostile to its owner's stands there and none of its owner's side does. It goes to the first such army's faction in scenario order.
_Avoid_: Conquest, seizure, takeover

**Fortifications**:
How strongly a place is built for defence: 0 for an open place, more for walls and keeps. They make the place's defenders harder to hurt.
_Avoid_: Defences, walls, fort level

**Garrison**:
The armies of a place's owner's side that are at the place. It isn't kept apart from them.
_Avoid_: Guard, defenders, holding force

**Faction**:
A people or power with its own leader and dispositions, such as Gondor, Mordor or the Ents.
_Avoid_: Nation, kingdom, team, player

**Main faction**:
The one faction that decides a character's side and what they believe, whatever other groups they belong to.
_Avoid_: Home faction, primary allegiance

**Leader**:
The member of a faction whose state drives its disposition, through their pull, and its conduct, named in scenario data. They stay the leader while they're alive and in Middle-earth, even captured, dominated, corrupted or given up in despair. Killed or gone, they're succeeded by the next in the faction's line of succession. Not an army leader.
_Avoid_: Ruler, commander, king, head

**Line of succession**:
The members of a faction who take over its leadership, in order, once the leader is killed or leaves Middle-earth. Those in line who are killed or gone are skipped, and a faction with no one left in line has no leader.
_Avoid_: Heirs, chain of command, succession order

**Pull**:
The daily move a faction's leader gives its dispositions, at the end of each day, toward the side they're in play for: while they're active, the side the faction started on, or for a faction that started neutral, the side it's on now; the side they switched to once corrupted; and their dominator's while dominated. So a faction swayed off its side comes back once its leader is free, and a faction that was won is held on the side it joined. A captured leader, a leader who has given up, the active leader of a faction that started neutral and is neutral still, and a faction with no leader pull nowhere, and a fixed faction never moves. The rate is scenario data.
_Avoid_: Drag, drift, leader effect, influence

**Side**:
One of the allegiances a scenario declares, with an id and a name, whose survival decides a run, such as the Free Peoples' and Sauron's. It holds the chronicle's wording for a faction joining it and for its winning. A faction joins one when its disposition toward it reaches +60, and stays on it until that disposition comes back inside +30. Its members, armies and places are on its side as it is now, and sides are open to see.
_Avoid_: Team, alliance, alignment

**Hostile**:
Said of two sides at war with each other, as the scenario declares and anchors can change. Armies of hostile sides fight, companies of hostile sides fall upon each other, and a move toward one side is a move away from every side hostile to it.
_Avoid_: Enemy (for two sides; whoever someone faces in a fight is still their enemy), opposed, at war, opposite

**Ally**:
A side not hostile to another, such as the Crown and the Marches before they fall out. Its armies stand beside the other's characters only against an enemy it is hostile to as well.
_Avoid_: Friend, partner, coalition

**Neutral**:
A faction or character currently on no side: no disposition has reached +60, or the one toward their side has come back inside +30 since it last did.
_Avoid_: Unaligned, independent

**Disposition**:
How far a faction or factionless character leans toward one side, from −100 to +100. Each holds one toward every side, they can move during a run, and their side follows them.
_Avoid_: Loyalty, alignment, attitude, reputation

**Fixed**:
Said of a faction's disposition that nothing in a run can move, as marked in scenario data.
_Avoid_: Locked, frozen, unswayable, immovable

**Cares**:
The places a faction cares about, such as its land or its forests, listed in scenario data. A side it isn't on harming one of them, by an army standing, fighting or capturing there, sways the faction away from that side, and so toward the sides hostile to it.
_Avoid_: Interests, homeland, territory, holdings

**Harm**:
What an army of a side does to a place a faction cares about by standing there at the end of a day, fighting a battle there or capturing it. Each side that harms one of the faction's places moves its disposition away from that side, once per place each day, by the scenario's harm shift. Only a side the faction isn't on harms it, and neutral armies harm no one.
_Avoid_: Damage, ravaging, despoiling, threat

**Sway**:
To move a faction's dispositions towards a side, either through an envoy winning persuasion contests with it or through events. A fixed disposition can't be swayed.
_Avoid_: Recruit, convince, convert

**Sway phase**:
The part of the end of each day in which dispositions move by what the day brought, in a fixed order: harm first, then the envoys' persuasion contests, then each leader's pull. It comes after the day's battles, anchors, incidents, captures and successions and before the end conditions, and a change of side it brings takes effect from the next day. An anchor's shift is the one move outside it.
_Avoid_: Diplomacy phase, sway step, disposition update

**Envoy**:
A character striving to sway a faction: they make for wherever its leader is, and each day they stand there, argue for their side in a persuasion contest. A faction with no leader can't be reached by envoys, and a neutral envoy argues for no side.
_Avoid_: Diplomat, ambassador, emissary

**Resistance**:
How hard a faction is to sway, from 1 to 10 like a rating: what an envoy's persuasion is set against at the leader's place when no one of a side hostile to the envoy's is there to argue back.
_Avoid_: Stubbornness, defiance, will (which is a character's pool)

### Characters and their condition

**Character**:
A named individual, such as Frodo, Saruman or Beorn.
_Avoid_: Unit, hero, agent, NPC

**Company**:
A group of characters travelling together as one. The Fellowship is one company.
_Avoid_: Party, group, squad, band

**Rating**:
A character's mostly fixed measure of one ability: prowess, stealth, perception, leadership or persuasion.
_Avoid_: Attribute, skill, stat

**Pool**:
A character's measure of inner strength that drains and recovers: will or hope.
_Avoid_: Meter, resource, gauge

**Will**:
The pool that resists corruption.
_Avoid_: Willpower, resolve, sanity

**Hope**:
The pool that resists despair. It responds to what the character's faction believes, not to the truth.
_Avoid_: Morale (which belongs to armies), courage

**State**:
Where a character stands in the war: active, corrupted, subdued, gave up or killed.
_Avoid_: Status, condition

**Active**:
In play for their side.
_Avoid_: Alive, free

**Corrupted**:
Will broken, so the character has switched to the side named by what corrupted them, such as the Ring's maker's, and is in play for it, whatever their faction does later.
_Avoid_: Turned, fallen, evil

**Corruption power**:
How strongly an item corrupts. Of the items a character holds that can corrupt, the one with the greatest names the side they go to.
_Avoid_: Strength (a lure's), potency, influence

**Subdued**:
Captured, imprisoned or dominated, and able to come back through rescue or escape, or for the dominated, once their dominator leaves them.
_Avoid_: Captured (too narrow), defeated

**Dominated**:
Subdued by a named character, their dominator, at the same place, as Théoden is by Gríma. A dominated character doesn't act and stays where they are, and goes free when their dominator is no longer at their place or an anchor frees them. Not corrupted: they don't switch side.
_Avoid_: Bewitched, enthralled, spellbound, possessed

**Dominator**:
The character who holds a dominated character, at the same place. A faction leader they dominate pulls the faction toward the dominator's side.
_Avoid_: Master, captor (which belongs to captives), controller

**Gave up**:
Hope gone, either in despair or by leaving Middle-earth.
_Avoid_: Despaired, retired, fled

**Killed**:
Dead, permanently out of the war.
_Avoid_: Destroyed, eliminated

### Items

**Item**:
An object a character holds whose effects come from data. The One Ring is an item.
_Avoid_: Artifact, relic, object

**Holder**:
The character who currently has an item. The Ring-bearer is the Ring's holder.
_Avoid_: Owner, carrier, wielder

**Claim**:
When a holder whose will is spent refuses to give up or destroy an item.
_Avoid_: Seize, possess

**Bound**:
Tied in existence to an item, so that destroying the item brings down the character or faction bound to it: the character is killed, and the faction's armies lose morale.
_Avoid_: Linked, dependent

**Maker**:
The character who made an item. An item can give their faction's armies strength and morale when it is **returned to its maker**, and drain the hope of those hostile to them while they hold it. A maker who has held it from the start has not had it returned.
_Avoid_: Creator, forger, master

### Knowledge

**Belief**:
Something a faction holds to be true about the world. It may be stale or false.
_Avoid_: Knowledge, intel, fog of war, awareness

**Signal**:
News an item's use sends straight to a named faction, such as wearing the Ring alerting Mordor.
_Avoid_: Ping, alert

**Sighting**:
A belief that a faction has gained through detection or a signal.
_Avoid_: Reveal, spotting

**Detection**:
A contest between a searcher's perception and a target's stealth.
_Avoid_: Spotting, scouting roll

### Decisions and conflict

**Goal**:
Something a character or faction strives for, such as carrying an item to a place or holding a place, weighted in scenario data.
_Avoid_: Objective, mission, order, quest

**Caution**:
How much a character weighs danger against their goals when choosing a way: a route's own danger, and the hunters their faction believes are near it, both counted in travel days. An army's caution weighs the hostile armies its faction believes outnumber it.
_Avoid_: Fear, risk aversion

**Route preference**:
A character's lean towards or away from a route, set in scenario data to nudge runs towards canon without forcing it.
_Avoid_: Waypoint, scripted path

**Contest**:
An opposed test of one rating against another, settled by chance.
_Avoid_: Roll, check, test

**Encounter**:
A company falling upon a company of a hostile side that it has spotted and wants to take on, such as one it hunts, settled by prowess contests: each character at risk escapes, is subdued or is killed.
_Avoid_: Skirmish, combat, ambush, fight

**Army**:
A body of nameless troops with strength and morale. Armies never count towards the ending.
_Avoid_: Unit, host, troops, force

**Strength**:
The whole number of troops in an army.
_Avoid_: Size, troop count, power, health

**Morale**:
An army's will to fight, from 0 to 100. When it breaks, the army retreats or routs.
_Avoid_: Hope (which belongs to characters), spirit, cohesion

**Army leader**:
The character who leads an army. Their company marches with the army, and losing them costs the army morale. Not a faction's leader.
_Avoid_: Commander, general, captain

**March pace**:
How many days an army takes for each travel day of a route: below 1 for riders, above 1 for slow troops.
_Avoid_: Speed, movement rate

**Battle**:
Hostile armies fighting at one place, one round per day, until no two hostile sides are left there. Any number of sides can fight in one, each striking at the sides hostile to it.
_Avoid_: Combat, engagement, fight

**Round**:
One day of a battle.
_Avoid_: Turn, phase

**Strike**:
What one side deals in a round: its armies' strength scaled by morale and its leadership, times the casualty rate, split among the hostile sides at the place in proportion to their strength scaled by morale. A side's losses in a round are the sum of the strikes aimed at it.
_Avoid_: Attack, damage

**Siege**:
A battle at a fortified place that lasts several days.
_Avoid_: Assault (one round of a siege)

**Overrun**:
A hostile army falling on a company whose side, and whose allies who would fight that army, have no army at the place, putting its characters at risk unless it slips away.
_Avoid_: Ambush, massacre, sweep

**Retreat**:
An army whose morale broke in a battle leaving it along a route to an adjacent place with no hostile army, preferring one its side owns.
_Avoid_: Withdrawal, fall back, flee

**Rout**:
An army whose morale broke with nowhere to retreat to, or fell below the rout threshold, leaving the run for good.
_Avoid_: Flight, scatter, disband

### Endings

**Ending rule**:
The rule that a run ends once a side's last stand closes and only one side, or none, still stands: the one left wins if it has active characters, and otherwise the run is a draw.
_Avoid_: Win condition, game over

**Last stand**:
The window after a side has lost its last active character, during which any change that gives it an active character again revives it. A last stand that closes with the side still empty means the side has fallen, for the rest of the run.
_Avoid_: Grace period, overtime

**Stall rule**:
The rule that a run in which no character changes state for a long stretch ends as undecided.
_Avoid_: Timeout, stalemate

**Turning point**:
An event that decides the war's course without ending the run, such as the Ring's destruction.
_Avoid_: Ending, victory

**Verdict**:
The side a run's war is decided for, recorded once as a turning point when a verdict condition first holds, or when the ending rule leaves one side standing. The run plays on past it.
_Avoid_: Victory, win, result, outcome

**Verdict condition**:
A condition in a scenario's data that decides the war for a side, such as the Ring destroyed for the Free Peoples' side.
_Avoid_: Win condition, victory condition

**Aftermath**:
The part of a run after its verdict, played out under the same rules until the ending rule ends it.
_Avoid_: Epilogue, overtime, mop-up

**Playing on**:
Simulating a run further after its ending, on request, with no ending checked again and Fate closed. How many days it's played on is an input of the run.
_Avoid_: Continuing, overtime, sandbox mode

**End condition**:
An extra way a slice can end a run, on top of the ending rule. A scenario of a whole war has none.
_Avoid_: Win condition, exit condition
