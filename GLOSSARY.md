# lotr-tactics

A strategy simulation of the War of the Ring that mostly plays itself. The book's events happen only when the simulation leads to them, and the player, as Fate, tips the odds.

## Language

### Runs and scenarios

**Run**:
One play-through of a scenario, from its start date to its ending.
_Avoid_: Game, match, playthrough, session

**Scenario**:
The data a run starts from: calendar, starting world, anchors, end conditions and fate budget.
_Avoid_: Level, mission, setup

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
The events of the books, with Appendix B as the reference timeline. It's never the films.
_Avoid_: Lore, the script, the story

**Anchor**:
A canonical event that rolls only when its preconditions arise in a run, then fires with a probability.
_Avoid_: Scripted event, trigger, story beat

**Incident**:
A small, non-canonical event drawn at random for a company or an army where it stands or travels, such as foul weather, a helpful farmer or a spy at an inn. It only nudges the run, and Fate can't act on it.
_Avoid_: Random event, encounter (that's a fight between companies), happening, scripted event

**Place incident**:
An incident that belongs to one place. A company or army meets it on a day it comes to that place, stopping there or passing through, never while it waits there, and it can happen at most once per run.
_Avoid_: Local event, place event

**Common incident**:
An incident that can happen at any place or on any route its filters allow, to each company or army at most once per run. After it happens, nobody meets it for a cooldown.
_Avoid_: Global event, generic incident

**Fate**:
The player's role: a power on no side that shifts anchor probabilities by spending fate points.
_Avoid_: Player intervention, influence, cheat

**Placement**:
Fate points put on one anchor to raise or lower its probability. It can be withdrawn until that anchor rolls.
_Avoid_: Bet, wager, boost

**Fate budget**:
The fixed number of fate points a scenario gives the player.
_Avoid_: Mana, energy

### World

**Map**:
The network of places and routes that scenarios share.
_Avoid_: World graph, board

**Place**:
A named location on the map, such as Bree, Moria or Edoras.
_Avoid_: Node, location, region, tile, hex

**Route**:
A way between two places, with its travel time, terrain and danger.
_Avoid_: Edge, path, road, link

**Owner**:
The faction a place belongs to. Armies of the other side can take it from them.
_Avoid_: Controller, holder (which belongs to items)

**Capture**:
A place passing to another faction at the end of a day, because an army of that faction's side stands there and none of its owner's side does.
_Avoid_: Conquest, seizure, takeover

**Fortifications**:
How strongly a place is built for defence: 0 for an open place, more for walls and keeps. They make the place's defenders harder to hurt.
_Avoid_: Defences, walls, fort level

**Garrison**:
The armies of a place's owner's side that are at the place. It isn't kept apart from them.
_Avoid_: Guard, defenders, holding force

**Faction**:
A people or power with its own leader and disposition, such as Gondor, Mordor or the Ents.
_Avoid_: Nation, kingdom, team, player

**Leader**:
The member of a faction whose state drives its disposition, through their pull, and its conduct, named in scenario data. They stay the leader while they're alive and in Middle-earth, even captured, dominated, corrupted or given up in despair. Killed or gone, they're succeeded by the next in the faction's line of succession. Not an army leader.
_Avoid_: Ruler, commander, king, head

**Line of succession**:
The members of a faction who take over its leadership, in order, once the leader is killed or leaves Middle-earth. Those in line who are killed or gone are skipped, and a faction with no one left in line has no leader.
_Avoid_: Heirs, chain of command, succession order

**Pull**:
The daily move a faction's leader gives its disposition, at the end of each day, toward the side they're in play for: while they're active, the side the faction started on, or for a faction that started neutral, the side it's on now; the side they switched to once corrupted; and their dominator's while dominated. So a faction swayed off its side comes back once its leader is free, and a faction that was won is held on the side it joined. A captured leader, a leader who has given up, the active leader of a faction that started neutral and is neutral still, and a faction with no leader pull nowhere, and a fixed faction never moves. The rate is scenario data.
_Avoid_: Drag, drift, leader effect, influence

**Side**:
Good or evil: the two allegiances whose survival decides a run. A faction joins one when its disposition reaches +60 or −60, and stays on it until its disposition comes back inside ±30. Its members, armies and places are on its side as it is now, and sides are open to see.
_Avoid_: Team, alliance, alignment

**Neutral**:
A faction or character currently on neither side: their disposition hasn't reached ±60, or has come back inside ±30 since it last did.
_Avoid_: Unaligned, independent

**Disposition**:
How far a faction or factionless character leans towards good or evil, from −100 to +100. It can move during a run, and their side follows it.
_Avoid_: Loyalty, alignment, attitude, reputation

**Fixed**:
Said of a faction's disposition that nothing in a run can move, as marked in scenario data.
_Avoid_: Locked, frozen, unswayable, immovable

**Cares**:
The places a faction cares about, such as its land or its forests, listed in scenario data. A side it isn't on harming one of them, by an army standing, fighting or capturing there, sways the faction away from that side.
_Avoid_: Interests, homeland, territory, holdings

**Harm**:
What an army of a side does to a place a faction cares about by standing there at the end of a day, fighting a battle there or capturing it. Each side that harms one of the faction's places moves its disposition away from that side, once per place each day, by the scenario's harm shift. Only a side the faction isn't on harms it, and neutral armies harm no one.
_Avoid_: Damage, ravaging, despoiling, threat

**Sway**:
To move a faction's disposition towards a side, either through an envoy winning persuasion contests with it or through events. A fixed disposition can't be swayed.
_Avoid_: Recruit, convince, convert

**Sway phase**:
The part of the end of each day in which dispositions move by what the day brought, in a fixed order: harm first, then the envoys' persuasion contests, then each leader's pull. It comes after the day's battles, anchors, incidents, captures and successions and before the end conditions, and a change of side it brings takes effect from the next day. An anchor's shift is the one move outside it.
_Avoid_: Diplomacy phase, sway step, disposition update

**Envoy**:
A character striving to sway a faction: they make for wherever its leader is, and each day they stand there, argue for their side in a persuasion contest. A faction with no leader can't be reached by envoys, and a neutral envoy argues for no side.
_Avoid_: Diplomat, ambassador, emissary

**Resistance**:
How hard a faction is to sway, from 1 to 10 like a rating: what an envoy's persuasion is set against at the leader's place when no one of the side opposed to the envoy is there to argue back.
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
Will broken, so the character has switched to the other side from the one they were on then, and is in play for it, whatever their faction does later.
_Avoid_: Turned, fallen, evil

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
Tied in existence to an item, so that destroying the item brings down the character or faction bound to it.
_Avoid_: Linked, dependent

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
A company falling upon a company of the other side that it has spotted and wants to take on, such as one it hunts, settled by prowess contests: each character at risk escapes, is subdued or is killed.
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
Hostile armies fighting at one place, one round per day, until one side breaks.
_Avoid_: Combat, engagement, fight

**Round**:
One day of a battle.
_Avoid_: Turn, phase

**Siege**:
A battle at a fortified place that lasts several days.
_Avoid_: Assault (one round of a siege)

**Overrun**:
A hostile army falling on a company whose side has no army at the place, putting its characters at risk unless it slips away.
_Avoid_: Ambush, massacre, sweep

**Retreat**:
An army whose morale broke in a battle leaving it along a route to an adjacent place with no hostile army, preferring one its side owns.
_Avoid_: Withdrawal, fall back, flee

**Rout**:
An army whose morale broke with nowhere to retreat to, or fell below the rout threshold, leaving the run for good.
_Avoid_: Flight, scatter, disband

### Endings

**Ending rule**:
The rule that a run ends once one side has no active characters and its last stand has passed.
_Avoid_: Win condition, game over

**Last stand**:
The window after a side has lost its last active character, during which any change that gives it an active character again revives it.
_Avoid_: Grace period, overtime

**Stall rule**:
The rule that a run in which no character changes state for a long stretch ends as undecided.
_Avoid_: Timeout, stalemate

**Turning point**:
An event that decides the war's course without ending the run, such as the Ring's destruction.
_Avoid_: Ending, victory

**End condition**:
An extra way a scenario can end a run, on top of the ending rule.
_Avoid_: Win condition, exit condition
