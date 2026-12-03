# Incidents, for review

Incidents are small, non-canonical events drawn at random for a company or an army where it stands or travels (design §4.1). They only nudge a run, and Fate can't act on them ([ADR-0007](adr/0007-incidents-are-outside-fate-and-change-no-state.md)). They are colour, so like the anchors in [m1-anchors.md](m1-anchors.md) and [m2-anchors.md](m2-anchors.md), they are listed here for review (design §13). Each map has one file, `data/incidents/<map>.json`, that every scenario on that map shares.

There are 98 in all. The road to Rivendell has 52 place incidents across its 17 places and 9 common ones. The Westfold has 30 place incidents across its 9 places and 7 common ones. Every place has at least three. Bree, the Hornburg, the Fords of Isen and Isengard have four, because those are where the most comes and goes.

## How to read the list

Each item gives:

- **The name and id**, as in the file.
- **Who can meet it.** "Good companies" means a company with a member who acts on the good side. An army only meets incidents for armies.
- **Where.** A place incident happens to a company or army on a day it comes to that place, stopping there or passing through, and only once per run, whoever meets it first. One that waits at a place meets none of that place's incidents. A common incident can happen at any place, on any route, or both, and on a route only on the terrains it lists. It happens to each company or army at most once per run, and after it happens nobody meets it for the cooldown.
- **The effects**, from the light set: hope or will, part of a day lost, a company given away to the other side, news of the nearest foe, or an army's strength or morale. An incident never takes a pool below 1, an army below a strength of 1, or morale below the break threshold.
- **The weight**: how likely the incident is to be the one drawn, against the others that fit. Most are 1.
- **The entry it writes**, quoted as a template. `{date}`, `{subject}` (the company's or army's name), `{place}`, `{from}` and `{to}` are filled in by the run. `{character}` is the member an effect picked.

How often incidents happen, the daily chance and the cooldown, is set in each scenario's `incidents` section. The road to Rivendell and Helm's Deep name these files, with a daily chance of 0.3 and a cooldown of 5 days, so a company or army meets about two incidents a week ([m1-tuning.md](m1-tuning.md#incidents), [m2-tuning.md](m2-tuning.md#incidents)). Rohan and the Ents shares the Westfold's file but names none, so it has no incidents.

## Choices to check

- **Who meets what.** The road to Rivendell has no armies, so all its incidents are for companies. On it, the good side gets comfort and hardship on the road. The riders get frightened folk, barred doors and ferries poled away. In the Westfold the king's, Gamling's and Erkenbrand's companies march with their armies, so most of its incidents are for armies. Rohan's armies gain or lose heart and strength; Isengard's get plunder, quarrels, desertions and fresh levies.
- **No anchor is repeated.** Nothing here sends news of riders to Crickhollow, joins anyone at Bree, wounds anyone at Weathertop, brings help to the Last Bridge, raises the river at the Ford, or touches the Fords battle, Gandalf's errand, the Huorns, the dawn rescue or the storming of the Hornburg. Book scenes are left out too: there's no Bombadil, no barrow-wight, no stone trolls and no Farmer Maggot.
- **Giving a good company away is rare.** A sighting sets hunters on it, so the two place incidents that give a good company away have weight 0.5, and the common one, campfire smoke, which can come back every few days on any route, has weight 0.1. The ones that give the riders away have weight 1, since they only tell the Free Peoples where the riders are.
- **Changed in tuning (ticket 07), for your review.** Two incidents of the road to Rivendell changed once incidents were switched on. *Campfire smoke* went from weight 0.5 to 0.1: at 0.5 it alone raised the share of runs that lose the Ring by about six points. *Blistered feet* no longer costs part of a day, only hope, its entry no longer says the day's walking ends early, and it happens only on a route, where there is walking to do (it was "anywhere", so Glorfindel got blisters resting in Rivendell). With its delay, which could strike the hobbits every few days, lowering Weathertop kept the Ring safer by less than the two points milestone 1's targets ask (1.8 points over seeds 1 to 1,000, 1.3 on average over 5,000 seeds, against 3.0 and 2.2 without incidents); now it does so by 2.4 and 2.0. Taking out every other delay of the good side moved it far less. See [m1-tuning.md](m1-tuning.md#incidents).
- **Changed after your first review (2 December 2026).** Three problems you asked to have fixed: place incidents went mostly to companies standing still all day (4.7 per run, against 1.8 to companies on the move), so now they go only to a company or army on a day it comes to the place; the same common incident often came to the same company again (blisters or fine weather twice for the hobbits in more than half the runs), so now each comes to a subject at most once; and 37 entries made a company's name the subject of a plural verb ("Glorfindel are made welcome"), so they are reworded, with three more: two that assumed a night's stay now read as well for a company passing through, and one whose verb sat next to the name. `IncidentContentTests` now checks that no entry a company can meet puts its name where a verb would agree with it.
- **News reads true either way.** When an incident tells a company or army where the nearest foe is, its entry is written whether or not anyone is in reach, so each one says "any foe", "if anyone" or the like.
- **One member, named alone.** An incident that picks one member names only that member, never the company too, so a company of one, such as Strider, isn't named twice.
- **No verb agrees with a company's name.** A company can be one character, such as Strider, Glorfindel or Saruman, or several, such as Frodo and his companions, so a company's name is never the subject of a verb: "Rain … soaks {subject} to the skin", not "{subject} trudge on". Helm's Deep's own entries are written the same way ("{place} is reached by {company}"). Army names are all plural or collective, so army-only incidents may still begin with the army.
- **Standing companies.** Strider waits at Bree and Glorfindel at Rivendell from the first day. Since place incidents go only to those who come to a place, they no longer spend Bree's and Rivendell's before the hobbits arrive. While they wait they meet only common incidents for places, each once, so they go quiet after a while.

[IncidentContentTests](../tests/LotrTactics.Tests/Incidents/IncidentContentTests.cs) checks that every place has at least three place incidents that someone in its scenario could meet, and that every template fills. [IncidentReviewListTests](../tests/LotrTactics.Tests/Incidents/IncidentReviewListTests.cs) checks that this list names every incident in the order the files give them, with its weight and entry. If you change the files, change this list with them.

## The road to Rivendell (`tests/LotrTactics.Tests/Fixtures/road-to-rivendell/incidents/road-to-rivendell.json`)

### Hobbiton

- **A farewell basket** (`hobbiton-farewell-basket`). Good companies. Hope +5 for every member who acts. Weight 1.
  > {date}: Neighbours in {place} send {subject} off with a basket of apples and a round of good wishes.
- **A talkative neighbour** (`hobbiton-talkative-neighbour`). Good companies. Gives the company away: every faction of the other side gains a sighting of it. Weight 0.5.
  > {date}: A talkative neighbour in {place} tells all who will listen which road was taken by {subject}, and the tale goes further than anyone meant.
- **Barred doors** (`hobbiton-barred-doors`). Evil companies. Costs it a quarter of its next day's travel. Weight 1.
  > {date}: Every dog in {place} howls at {subject}, and the hobbits bar their round doors, so asking after anyone takes them the morning.

### Frogmorton

- **A fire at the inn** (`frogmorton-inn-fire`). Good companies. Hope +4 for every member who acts. Weight 1.
  > {date}: A hot supper by the fire of the inn at {place} puts fresh heart into {subject}.
- **A carter's news** (`frogmorton-carter`). Companies of either side. Its factions learn where the nearest foe within 2 travel days is, if there is one. Weight 1.
  > {date}: At {place} a carter just in from the east tells {subject} what he saw of strangers on the road, for whatever it is worth.
- **A curious shirriff** (`frogmorton-shirriff`). Good companies. Costs it a quarter of its next day's travel. Weight 1.
  > {date}: A shirriff at {place} questions {subject} closely about where they are going and why, and the questions take up the morning.

### Woodhall

- **Quiet lanes** (`woodhall-quiet-lanes`). Good companies. Will +3 for every member who acts. Weight 1.
  > {date}: The quiet lanes and green woods about {place} ease the minds of {subject}.
- **A fox at dusk** (`woodhall-fox`). Good companies. Hope +4 for one member who acts, drawn at random. Weight 1.
  > {date}: Near {place}, {character} watches a fox slip through the bracken at dusk, and laughs for the first time in days.
- **A woodcutter's word** (`woodhall-woodcutter`). Companies of either side. Its factions learn where the nearest foe within 1.5 travel days is, if there is one. Weight 1.
  > {date}: A woodcutter near {place} tells {subject} who else has passed under the trees of late, if anyone has.

### Stock

- **Good beer** (`stock-good-beer`). Good companies. Hope +5 for every member who acts; costs it a quarter of its next day's travel. Weight 1.
  > {date}: The beer at the inn in {place} is as good as folk say, and it keeps {subject} there longer than it should.
- **Mist off the Marish** (`stock-marsh-mist`). Companies of either side. Costs it a quarter of its next day's travel. Weight 1.
  > {date}: A mist rising off the wet fields around {place} keeps {subject} waiting for it to lift before going on.
- **The miller's boy** (`stock-millers-boy`). Good companies. Its factions learn where the nearest foe within 2 travel days is, if there is one. Weight 1.
  > {date}: The miller's boy at {place} has news for {subject} of any strangers on the lanes, and is glad to share it.

### Bucklebury Ferry

- **The ferry on the far bank** (`ferry-far-bank`). Good companies. Costs it a quarter of its next day's travel. Weight 1.
  > {date}: The ferry at {place} is tied up on the far bank, and it is a long wait on the landing for {subject} before it comes back.
- **Mist on the river** (`ferry-river-mist`). Good companies. Hope −3 for every member who acts. Weight 1.
  > {date}: Cold mist hangs over the river at {place}, and to {subject} the Shire seems to fall away behind.
- **The ferry poled away** (`ferry-poled-away`). Evil companies. Costs it half of its next day's travel. Weight 1.
  > {date}: At {place} the ferry is poled out into the stream at the sight of {subject}, who are left on the bank to find another way over.

### Bucklebury

- **A welcome at the hall** (`bucklebury-hall-welcome`). Good companies. Hope +5 for every member who acts. Weight 1.
  > {date}: The folk of the great hall at {place} give {subject} a meal and a bed, and ask no awkward questions.
- **Lamps at every door** (`bucklebury-lamps-lit`). Evil companies. Gives the company away: every faction of the other side gains a sighting of it. Weight 1.
  > {date}: Lamps are lit at every door in {place} at the sight of {subject}, and word of them runs far along the river.
- **A kindly host** (`bucklebury-kindly-host`). Good companies. Will +4 for one member who acts, drawn at random. Weight 1.
  > {date}: At {place}, a kindly old host sits up late talking with {character}, who sets out the next day the steadier for it.

### Crickhollow

- **A quiet night** (`crickhollow-quiet-night`). Good companies. Will +3 for every member who acts. Weight 1.
  > {date}: A quiet hour behind closed doors at {place} lets {subject} rest at last.
- **Rustling by the hedge** (`crickhollow-hedge-rustling`). Good companies. Hope −4 for every member who acts. Weight 1.
  > {date}: Something rustles along the great hedge at {place}, keeping close to {subject}, and what made it is never seen.
- **Winding lanes** (`crickhollow-winding-lanes`). Evil companies. Costs it a quarter of its next day's travel. Weight 1.
  > {date}: The lanes around {place} wind between high hedges and dead ends, and finding the way through them costs {subject} time.

### Brandywine Bridge

- **Slow gatekeepers** (`bridge-gatekeepers`). Good companies. Costs it a quarter of its next day's travel. Weight 1.
  > {date}: The gatekeepers at {place} take their time questioning {subject} about who they are and where they are going.
- **News at the bridge** (`bridge-travellers-news`). Companies of either side. Its factions learn where the nearest foe within 2 travel days is, if there is one. Weight 1.
  > {date}: Travellers waiting at {place} trade news with {subject} of who has crossed the river lately.
- **A last look back** (`bridge-last-look`). Good companies. Hope −4 for one member who acts, drawn at random. Weight 1.
  > {date}: At {place}, {character} looks back at the Shire for a long time before crossing the river.

### Old Forest

- **Shifting paths** (`forest-shifting-paths`). Companies of either side. Costs it half of its next day's travel. Weight 1.
  > {date}: The paths in {place} seem to turn of their own accord, and lead {subject} in circles for half the day.
- **Leaning trees** (`forest-leaning-trees`). Good companies. Hope −5 for every member who acts. Weight 1.
  > {date}: The trees of {place} creak and lean over {subject}, and every shadow seems to watch.
- **A sunlit glade** (`forest-sunlit-glade`). Good companies. Hope +5 for every member who acts. Weight 1.
  > {date}: Deep in {place}, a sunlit glade where the trees stand back gives {subject} a glad rest.

### Barrow-downs

- **A cold wind** (`downs-cold-wind`). Good companies. Hope −4 for every member who acts. Weight 1.
  > {date}: A cold wind blows over {place}, and nothing keeps it from chilling {subject} to the bone.
- **Lost among the mounds** (`downs-lost-among-mounds`). Companies of either side. Costs it a quarter of its next day's travel. Weight 1.
  > {date}: The grave-mounds of {place} all look alike, and it takes {subject} a while to find the way among them.
- **A high crest** (`downs-high-crest`). Companies of either side. Its factions learn where the nearest foe within 3 travel days is, if there is one. Weight 1.
  > {date}: A high crest on {place} gives {subject} a long view over the country, to watch for anyone else on the move.

### Bree

- **Talk in the common room** (`bree-common-room-talk`). Good companies. Gives the company away: every faction of the other side gains a sighting of it. Weight 0.5.
  > {date}: Talk in the common room at {place} turns to {subject}, and by nightfall half the village knows who they are.
- **A pedlar's tale** (`bree-pedlar`). Companies of either side. Its factions learn where the nearest foe within 3 travel days is, if there is one. Weight 1.
  > {date}: Over a pint at the inn in {place}, a pedlar tells {subject} of everyone he passed on the roads, if he passed anyone at all.
- **Soft beds** (`bree-soft-beds`). Good companies. Hope +5 for every member who acts. Weight 1.
  > {date}: Soft beds and a good breakfast at the inn in {place} set {subject} up for the road.
- **Shutters closing** (`bree-shutters`). Evil companies. Costs it a quarter of its next day's travel. Weight 1.
  > {date}: At the coming of {subject}, shutters bang closed all along the street in {place}, and nobody will open.

### Midgewater Marshes

- **Midges** (`marshes-midges`). Good companies. Hope −5 for every member who acts. Weight 1.
  > {date}: Midges rise in clouds from the reeds of {place} and give {subject} no rest.
- **Deep bog** (`marshes-deep-bog`). Companies of either side. Costs it half of its next day's travel. Weight 1.
  > {date}: Deep bog in {place} catches {subject}, and getting free of it takes half the day.
- **A dry hummock** (`marshes-dry-hummock`). Good companies. Hope +4 for every member who acts. Weight 1.
  > {date}: A dry hummock in {place}, out of the wind, gives {subject} the best rest in days.

### Weathertop

- **A far view** (`weathertop-far-view`). Good companies. Its factions learn where the nearest foe within 4 travel days is, if there is one. Weight 1.
  > {date}: The crown of {place} gives {subject} a view for miles, to watch the land below for anyone moving on it.
- **A storm on the hill** (`weathertop-storm`). Evil companies. Costs it a quarter of its next day's travel. Weight 1.
  > {date}: A storm keeps {subject} among the broken stones of {place} before they can ride on.
- **A spring on the slope** (`weathertop-spring`). Good companies. Hope +4 for one member who acts, drawn at random. Weight 1.
  > {date}: On the slopes of {place}, {character} finds a spring of clean, cold water and drinks deep.

### Last Bridge

- **High water** (`last-bridge-high-water`). Companies of either side. Costs it a quarter of its next day's travel. Weight 1.
  > {date}: The river runs high and loud under {place}, and the worst of the rain keeps {subject} waiting before going on.
- **Empty land ahead** (`last-bridge-empty-land`). Good companies. Hope −4 for every member who acts. Weight 1.
  > {date}: Beyond {place} the land grows wilder and emptier, and home seems very far away to {subject}.
- **A lone fisher** (`last-bridge-fisher`). Companies of either side. Its factions learn where the nearest foe within 3 travel days is, if there is one. Weight 1.
  > {date}: A lone fisher under {place} tells {subject} who, if anyone, has crossed in the last few days.

### Trollshaws

- **Cold rain in the hills** (`trollshaws-cold-rain`). Companies of either side. Costs it half of its next day's travel. Weight 1.
  > {date}: Cold rain sets in over {place}, and the dripping trees make slow going for {subject}.
- **A ruined tower** (`trollshaws-ruined-tower`). Good companies. Its factions learn where the nearest foe within 2 travel days is, if there is one. Weight 1.
  > {date}: An old ruined tower in {place} gives {subject} a lookout across the hills, for anyone on their track.
- **Short rations** (`trollshaws-short-rations`). Good companies. Hope −5 for every member who acts. Weight 1.
  > {date}: Food runs short in {place}, and there is only a meagre supper for {subject}.

### Ford of Bruinen

- **Cold water** (`ford-cold-water`). Companies of either side. Costs it a quarter of its next day's travel. Weight 1.
  > {date}: The water at {place} is cold and quick, and finding the shallows takes {subject} time.
- **Distant singing** (`ford-distant-singing`). Good companies. Hope +5 for every member who acts. Weight 1.
  > {date}: Faint singing drifts down to {subject} from the valley beyond {place}, and lifts their hearts.
- **Searching the banks** (`ford-searching-the-banks`). Evil companies. Its factions learn where the nearest foe within 2 travel days is, if there is one. Weight 1.
  > {date}: The banks at {place} are searched by {subject} for any sign of who has crossed before them.

### Rivendell

- **Rest in the valley** (`rivendell-rest`). Good companies. Will +5 for every member who acts. Weight 1.
  > {date}: Rest and quiet in {place} heal some of what the road has worn away in {subject}.
- **Scouts come home** (`rivendell-scouts`). Good companies. Its factions learn where the nearest foe within 4 travel days is, if there is one. Weight 1.
  > {date}: Scouts coming back to {place} tell {subject} what they have seen in the wild lands, if anything.
- **A long supper** (`rivendell-long-supper`). Good companies. Hope +5 for every member who acts. Weight 1.
  > {date}: There is music and a long supper in the hall at {place}, and a welcome at it for {subject}.

### Common incidents

- **Rain on the road** (`rain-on-the-road`). Companies of either side, on a route (road or lane). Costs it a quarter of its next day's travel. Weight 2.
  > {date}: Rain sets in on the way from {from} to {to}, and soaks {subject} to the skin.
- **Fine weather** (`fine-weather`). Good companies, on a route. Hope +3 for every member who acts. Weight 1.
  > {date}: The sun comes out on the way from {from} to {to}, and the walking is easier for {subject}.
- **Blistered feet** (`blistered-feet`). Good companies, on a route. Hope −3 for one member who acts, drawn at random. Weight 1.
  > {date}: Blisters trouble {character}, and every mile of the day's walking is a misery.
- **Under dark trees** (`dark-trees`). Good companies, on a route (forest). Hope −4 for every member who acts. Weight 1.
  > {date}: The way from {from} to {to} runs under dark trees, where every sound makes {subject} start.
- **Campfire smoke** (`campfire-smoke`). Good companies, on a route. Gives the company away: every faction of the other side gains a sighting of it. Weight 0.1.
  > {date}: Smoke from the campfire of {subject} between {from} and {to} rises high in the still air, for anyone to see.
- **A passing traveller** (`passing-traveller`). Companies of either side, anywhere. Its factions learn where the nearest foe within 2 travel days is, if there is one. Weight 1.
  > {date}: A passing traveller has a word to spare for {subject} about who else is abroad, if anyone.
- **Bad dreams** (`bad-dreams`). Good companies, at a place. Will −3 for one member who acts, drawn at random. Weight 1.
  > {date}: At {place}, bad dreams trouble {character} all night.
- **A lame horse** (`lame-horse`). Evil companies, on a route. Costs it a quarter of its next day's travel. Weight 1.
  > {date}: A horse of {subject} goes lame between {from} and {to}, and they lose time.
- **Folk flee** (`folk-flee`). Evil companies, at a place. Gives the company away: every faction of the other side gains a sighting of it. Weight 1.
  > {date}: Folk at {place} flee at the sight of {subject}, and word of them spreads fast.

## The Westfold (`tests/LotrTactics.Tests/Fixtures/helms-deep/incidents/westfold.json`)

### Edge of Fangorn

- **A creaking night** (`fangorn-creaking-night`). Evil armies. Morale −5. Weight 1.
  > {date}: {subject} camp under the eaves at {place}, and the creaking of the trees all night unsettles the ranks.
- **Gone for firewood** (`fangorn-firewood`). Armies of either side. Strength −1%. Weight 1.
  > {date}: A few of {subject} go in among the trees at {place} for firewood, and do not come back.
- **A heavy silence** (`fangorn-heavy-silence`). Companies of either side. Hope −4 for every member who acts. Weight 1.
  > {date}: The silence under the trees at {place} weighs on {subject}.

### Edoras

- **Cheering crowds** (`edoras-cheering-crowds`). Good armies. Morale +6. Weight 1.
  > {date}: The people of {place} line the road to cheer {subject}, and spirits rise in the ranks.
- **Outriders return** (`edoras-outriders`). Good companies or armies. Its factions learn where the nearest foe within 3 travel days is, if there is one. Weight 1.
  > {date}: Outriders come back to {place} and tell {subject} what they have seen on the roads west, if anything.
- **Latecomers from the farms** (`edoras-latecomers`). Good armies. Strength +2%. Weight 1.
  > {date}: Latecomers from the farms around {place} ride in to join {subject}.

### Westfold

- **A farmer's warning** (`westfold-farmers-warning`). Good companies or armies. Its factions learn where the nearest foe within 2 travel days is, if there is one. Weight 1.
  > {date}: A farmer driving his cattle towards the hills warns {subject} of any foe he has seen on the move in {place}.
- **Empty farmsteads** (`westfold-empty-farms`). Good armies. Morale −5. Weight 1.
  > {date}: {subject} pass burned and empty farmsteads across {place}, and the sight weighs on the ranks.
- **Plunder** (`westfold-plunder`). Evil armies. Costs it a quarter of its next day's travel. Weight 1.
  > {date}: {subject} scatter through the empty farms of {place} to plunder them, and lose time gathering again.

### Helm's Dike

- **The ditch deepened** (`dike-deepened`). Good armies. Morale +4. Weight 1.
  > {date}: {subject} work late to clear and deepen the ditch at {place}, and feel the better for having done something.
- **Slumped earth** (`dike-slumped-earth`). Armies of either side. Costs it a quarter of its next day's travel. Weight 1.
  > {date}: The old earthwork at {place} has slumped in places, and {subject} lose time getting over the ditch.
- **A false alarm** (`dike-false-alarm`). Good armies. Morale −4. Weight 1.
  > {date}: A false alarm along {place} in the dark has {subject} standing to arms half the night.

### Hornburg

- **Full stores** (`hornburg-full-stores`). Good armies. Morale +5. Weight 1.
  > {date}: {subject} find the cisterns of {place} full and its storerooms stocked, and settle in with better heart.
- **A crumbling wall** (`hornburg-crumbling-wall`). Good armies. Strength −1%. Weight 1.
  > {date}: A stretch of old wall at {place} gives way under {subject}, and some are hurt in the fall.
- **Lookouts on the tower** (`hornburg-lookouts`). Good companies or armies. Its factions learn where the nearest foe within 2 travel days is, if there is one. Weight 1.
  > {date}: From the tower of {place}, lookouts search the valley for any foe of {subject} on the move.
- **The sheer rock** (`hornburg-sheer-rock`). Evil armies. Morale −4. Weight 1.
  > {date}: {subject} look up at the sheer rock and high walls of {place}, and some lose their stomach for the fight.

### Helm's Deep

- **The sheltering folk** (`deep-sheltering-folk`). Good armies. Morale +4. Weight 1.
  > {date}: The folk sheltering in the caves of {place} bring food and water to {subject}, and the ranks take heart.
- **A narrow gorge** (`deep-narrow-gorge`). Armies of either side. Costs it a quarter of its next day's travel. Weight 1.
  > {date}: The gorge of {place} is so narrow that {subject} can only move through it slowly, a few abreast.
- **A cold stream** (`deep-cold-stream`). Companies of either side. Hope +3 for every member who acts. Weight 1.
  > {date}: A drink from the cold stream running down {place} does {subject} good.

### Fords of Isen

- **High water at the fords** (`fords-high-water`). Companies or armies of either side. Costs it a quarter of its next day's travel. Weight 1.
  > {date}: The river runs high at {place}, and keeps {subject} waiting for the water to fall before crossing.
- **Deserters in the night** (`fords-deserters`). Evil armies. Strength −2%. Weight 1.
  > {date}: Some of {subject} slip away from the camp at {place} in the night and make for home.
- **The old mounds** (`fords-old-mounds`). Good armies. Morale +4. Weight 1.
  > {date}: {subject} pass the grassy mounds of earlier fighting at {place}, and grow grim and resolved.
- **Scouts over the river** (`fords-scouts`). Good companies or armies. Its factions learn where the nearest foe within 2 travel days is, if there is one. Weight 1.
  > {date}: Scouts sent across the river at {place} tell {subject} of any foe they have found.

### Nan Curunír

- **Thick smoke** (`vale-thick-smoke`). Armies of either side. Costs it a quarter of its next day's travel. Weight 1.
  > {date}: Smoke from the pits of {place} hangs so thick that {subject} lose their way for a time.
- **Grumbling in the ranks** (`vale-grumbling`). Evil armies. Morale −3. Weight 1.
  > {date}: The overseers of {place} drive {subject} hard down the vale, and the ranks grumble.
- **Fresh levies** (`vale-fresh-levies`). Evil armies. Strength +2%. Weight 1.
  > {date}: More fighters come up out of the pits of {place} to join {subject}.

### Isengard

- **New weapons** (`isengard-new-weapons`). Evil armies. Morale +5. Weight 1.
  > {date}: New weapons from the forges of {place} are handed out among {subject}, and they march the prouder for it.
- **A quarrel over rations** (`isengard-quarrel`). Evil armies. Costs it a quarter of its next day's travel. Weight 1.
  > {date}: A quarrel over rations breaks out among {subject} at {place}, and they march late.
- **Watchers on the tower** (`isengard-tower-watch`). Evil companies or armies. Its factions learn where the nearest foe within 4 travel days is, if there is one. Weight 1.
  > {date}: Watchers high on the tower at {place} send {subject} word of whatever moves on the plains, if they see anything.
- **The high chambers** (`isengard-high-chambers`). Evil companies. Will +3 for every member who acts. Weight 1.
  > {date}: Time in the high chambers at {place} leaves {subject} surer of their designs.

### Common incidents

- **Wind on the plain** (`wind-on-the-plain`). Companies or armies of either side, on a route (plains). Costs it a quarter of its next day's travel. Weight 1.
  > {date}: A hard wind blows across the open plain between {from} and {to}, and holds {subject} back.
- **Mud on the road** (`mud-on-the-road`). Companies or armies of either side, on a route (road). Costs it a quarter of its next day's travel. Weight 1.
  > {date}: Rain turns the road from {from} to {to} to mud, and slows {subject} to a slog.
- **Stragglers** (`stragglers`). Armies of either side, on a route. Strength −1%. Weight 1.
  > {date}: Stragglers fall behind {subject} on the way from {from} to {to}, and are left behind.
- **A marching song** (`marching-song`). Good armies, on a route. Morale +4. Weight 1.
  > {date}: {subject} sing on the march from {from} to {to}, and the ranks are the bolder for it.
- **Riders ahead** (`riders-ahead`). Good companies or armies, anywhere. Its factions learn where the nearest foe within 2 travel days is, if there is one. Weight 1.
  > {date}: Riders sent ahead of {subject} come back with word of any foe in sight.
- **Wolf-riders range ahead** (`wolf-riders-range`). Evil armies, anywhere. Its factions learn where the nearest foe within 3 travel days is, if there is one. Weight 1.
  > {date}: Wolf-riders range ahead of {subject} and bring back news of any foe they come upon.
- **A cold camp** (`cold-camp`). Companies of either side, at a place. Hope −3 for every member who acts. Weight 1.
  > {date}: A cold night at {place} leaves {subject} stiff and cheerless.
