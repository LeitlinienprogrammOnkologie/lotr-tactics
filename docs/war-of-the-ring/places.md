# The War of the Ring's places, for review

**Status:** reviewed by the user, who accepted every proposal in it as written on 4 December 2026 (milestone 5, ticket 20). Ticket 24 writes the recipe and the map from it.

142 places in 32 regions, 3 of them edge places (Harad, Umbar, Rhûn), joined by 218 routes, with 19 dated journeys that set the travel days. All 28 of the slices' places keep their ids. 96 places take their spot from a name in ME-GIS, and the other 46 are added by hand. It holds names and facts only, in our own words, and no coordinates (design §13).

**Reading it:** what the review decided comes first, then the places, with why each is there. The routes, journeys and lists after that are for looking things up.

## What the review decided

The user accepted each proposal as written, on 4 December 2026.

| # | Question | Decided, 4 December 2026 |
| --- | --- | --- |
| 1 | **May the terrain's name keep two paces apart?** | Yes. The slices' Rohan roads become `highway` and Fangorn's paths `entwood`, so walkers and riders keep their own paces and every slice route keeps its days exactly |
| 2 | **Do the Black Riders and Gandalf set the pace of the road from Isengard to the Shire?** | No, walking pace, 21.8 days to Sarn Ford, or the quickest way from Hobbiton to Rivendell would run by Tharbad. So Gandalf can't come from Rohan to Bree in time on his own, and the [cast](cast.md) sends him straight to Rivendell (its question 6) |
| 3 | **What about ways only some could take?** | Keep them all, since Appendix B's people use them, with boats only where the war has them: from Lórien to Amon Hen, from Umbar and Dol Amroth to the Anduin's mouths, and from there up to the Harlond. Tickets 26 and 27 check which armies take them |
| 4 | **Is the far north and west in?** | Yes, as ordinary places: the Grey Havens, the Tower Hills, Annúminas, Fornost and Mount Gundabad. Those who sail West leave from the Havens, and the northern Orcs need a home |
| 5 | **Is Khand a fourth edge place?** | No, Khand has no place of its own. Its men count with the Easterlings, and the [armies](armies.md) muster them at `rhun` |
| 6 | **One place or two?** | One: Bombadil's house is in `old-forest` (as in the slice), Parth Galen in `amon-hen`, Harrowdale in `dunharrow`, the East-gate in `bridge-of-khazad-dum`, the Stairs in `shelobs-lair`, Amon Dîn in `grey-wood`. Two: `mount-doom` and `sammath-naur`, so the last day is a step of its own, and `celebdil` apart from `moria` |
| 7 | **Are these layer names all right?** | Yes: `Dunfearan` for Dunland, since the layer's "Dunland" label sits in Hollin, `Dor Firnen` for the Undeeps, `Tol Brandir` for Amon Hen across the channel, and `Carach Angren`, Tolkien's own name for the Isenmouthe, though the layer counts it as the role-playing game's. No other place uses a name marked MERP |
| 8 | **Are places only needed after the Ring's fate in?** | Yes, Bywater and the Field of Cormallen, since the run plays on |

## How to read the tables

- **Placed** is the name in the ME-GIS place layer, spelled as the layer spells it ("Trollsahws", "Henneth Arnen"). "Off the road" means it isn't moved onto the nearest road. A place "by hand" lies at a fraction of the way along a road or a straight line between two other places, or where a road crosses a river. † is the one name the layer marks as MERP's.
- **Slice** says which of the slices has the place: M1 the Road to Rivendell, M2 Helm's Deep, M3 Rohan and the Ents. Their spots are the slices' own.
- **Appendix B** dates are the Shire's, in 3018 from June to December and in 3019 from January on.

## The places

### The Shire (`the-shire`)

| Id | Name | Placed | Slice | Why it's here |
| --- | --- | --- | --- | --- |
| `hobbiton` | Hobbiton | `Hobbiton` | M1 | Bag End, where the war's road begins. |
| `bywater` | Bywater | `Bywater` |  | Appendix B, November 3019: the last battle of the war, if Saruman ever gets there. |
| `michel-delving` | Michel Delving | `Michel Delving` |  | The Shire's chief town, with its Mayor, and the way west to the Havens. |
| `tuckborough` | Tuckborough | `Tuckborough` |  | The Thain, who leads the Shire's muster: the faction's seat. |
| `longbottom` | Longbottom | `Longbottom` |  | The Southfarthing, whose pipe-weed Saruman buys, on the way in from Sarn Ford. |
| `sarn-ford` | Sarn Ford | by hand: where the road `longbottom` to `tharbad` crosses the Baranduin |  | Appendix B, 22 September 3018: the Riders drive off the Rangers' guard here. |
| `frogmorton` | Frogmorton | `Frogmorton` | M1 | The East Road through the Eastfarthing. Appendix B names it in November 3019. |
| `woodhall` | Woodhall | by hand: 0.6 along the road `hobbiton` to `stock` | M1 | Gildor's Elves, one of the Road's new hinges. |
| `stock` | Stock | `Stock` | M1 | The lane to the ferry. |
| `bucklebury-ferry` | Bucklebury Ferry | by hand: where the road `stock` to `bucklebury` crosses the Baranduin | M1 | The way over the Brandywine that isn't the bridge. |
| `bucklebury` | Bucklebury | `Bucklebury` | M1 | The seat of Merry's people. |
| `crickhollow` | Crickhollow | by hand: 0.2 along the road `bucklebury-ferry` to `brandywine-bridge` | M1 | Frodo's pretended new home. The Riders raid it on 30 September. |
| `brandywine-bridge` | Brandywine Bridge | by hand: where the road `frogmorton` to `bree` crosses the Baranduin | M1 | The road out of the Shire. |

### The Old Forest and the Barrow-downs (`the-old-forest`)

| Id | Name | Placed | Slice | Why it's here |
| --- | --- | --- | --- | --- |
| `old-forest` | Old Forest | `Old Forest`, off the road | M1 | The forest with Tom Bombadil's house on its eastern edge, one of the Road's new hinges. |
| `barrow-downs` | Barrow-downs | `Barrow Downs`, off the road | M1 | Appendix B, 28 September: a Barrow-wight takes the hobbits. |

### Bree and the Lone-lands (`bree-and-the-lone-lands`)

| Id | Name | Placed | Slice | Why it's here |
| --- | --- | --- | --- | --- |
| `bree` | Bree | `Bree` | M1 | A faction's seat, and the decoy beds, one of the Road's new hinges. |
| `midgewater-marshes` | Midgewater Marshes | `Midgewater Marshes`, off the road | M1 | Strider's way off the road. |
| `weathertop` | Weathertop | `Weathertop` | M1 | Appendix B, 3 and 6 October: Gandalf, then Frodo, attacked here. |
| `last-bridge` | Last Bridge | by hand: where the road `weathertop` to `rivendell` crosses the Mitheithel | M1 | Appendix B's Bridge of Mitheithel, 11 and 13 October. |

### The lost North Kingdom (`the-north-kingdom`)

| Id | Name | Placed | Slice | Why it's here |
| --- | --- | --- | --- | --- |
| `fornost` | Fornost | `Fornost Erain` |  | The Dúnedain's ruined city on the North Road. |
| `annuminas` | Annúminas | `Annúminas` |  | Their older capital by Lake Evendim, and the way round the Shire by the north. |
| `ettenmoors` | Ettenmoors | `Ettenmoors`, off the road |  | Troll country. Gandalf's way from Weathertop to Rivendell in October. |

### Lindon (`lindon`)

| Id | Name | Placed | Slice | Why it's here |
| --- | --- | --- | --- | --- |
| `tower-hills` | Tower Hills | `Emyn Beriad` |  | The road from the Shire to the sea, and a palantír that only looks West. |
| `grey-havens` | Grey Havens | `Grey Havens` |  | Círdan's seat, and where those who sail West leave Middle-earth. |

### Rivendell and the Trollshaws (`rivendell-and-the-trollshaws`)

| Id | Name | Placed | Slice | Why it's here |
| --- | --- | --- | --- | --- |
| `the-angle` | The Angle | by hand: 0.3 along the straight way `trollshaws` to `tharbad` |  | The woods between Hoarwell and Loudwater where the Dúnedain live, by *The Peoples of Middle-earth*: that faction's seat. |
| `trollshaws` | Trollshaws | `Trollsahws`, off the road | M1 | Strider's way off the road to the Ford. |
| `ford-of-bruinen` | Ford of Bruinen | by hand: where the road `weathertop` to `rivendell` crosses the Bruinen | M1 | Appendix B, 20 October: the flood. |
| `rivendell` | Rivendell | `Rivendell` | M1 | Elrond's house: a faction's seat, and the Council. |

### Minhiriath and Dunland (`minhiriath-and-dunland`)

| Id | Name | Placed | Slice | Why it's here |
| --- | --- | --- | --- | --- |
| `andrath` | Andrath | `Andrath` |  | Where the Greenway passes between downs. The Witch-king's camp in *Unfinished Tales*. |
| `tharbad` | Tharbad | `Tharbad` |  | The ruined town at the Greyflood. Appendix B, 27 September: Gandalf crosses. Boromir lost his horse here. |
| `dunland` | Dunland | `Dunfearan` |  | The Dunlendings' seat, now a faction of its own. |
| `gap-of-rohan` | Gap of Rohan | by hand: 0.12 along the road `fords-of-isen` to `tharbad` |  | The way between the Misty and the White Mountains, which the Council weighs and refuses. |

### Eregion (`eregion`)

| Id | Name | Placed | Slice | Why it's here |
| --- | --- | --- | --- | --- |
| `hollin` | Hollin | by hand: 0.75 along the straight way `rivendell` to `moria` |  | Appendix B, 8 January 3019: the Company reaches it. Crows spy here and wolves hunt. |
| `ost-in-edhil` | Ost-in-Edhil | `Ost-in-Edhil` |  | The Elven-smiths' ruined city, where the old roads to Tharbad, Dunland and Moria meet. |

### The Misty Mountains (`the-misty-mountains`)

| Id | Name | Placed | Slice | Why it's here |
| --- | --- | --- | --- | --- |
| `high-pass` | High Pass | `High Pass`, off the road |  | The road from Rivendell to the Anduin, kept open by the Beornings. |
| `goblin-town` | Goblin-town | `Goblin Gate`, off the road |  | The Orcs under the High Pass. |
| `eagles-eyrie` | The Eagles' eyrie | by hand: 0.12 along the straight way `goblin-town` to `gundabad` |  | Gwaihir's home. Appendix B, 17 February 3019: he carries Gandalf to Lórien. |
| `gundabad` | Mount Gundabad | `Gundabad`, off the road |  | The northern Orcs' stronghold. |
| `caradhras` | Caradhras | `Caradhras`, off the road |  | Appendix B, 11 and 12 January: the snow on the Redhorn Gate. |
| `celebdil` | Celebdil | `Celebdil`, off the road |  | Appendix B, 23 and 25 January: Gandalf and the Balrog on its peak. It calls it Zirakzigil. |

### Khazad-dûm (`khazad-dum`)

| Id | Name | Placed | Slice | Why it's here |
| --- | --- | --- | --- | --- |
| `moria-west-gate` | West-gate of Moria | by hand: 0.85 along the straight way `ost-in-edhil` to `moria` |  | Appendix B, 13 January. The Watcher's lake. |
| `moria` | Moria | `Khazad Dûm`, off the road |  | The halls of Khazad-dûm. Appendix B, 14 January, and where Gollum is hiding on the start date. |
| `bridge-of-khazad-dum` | Bridge of Khazad-dûm | by hand: 0.7 along the straight way `moria` to `dimrill-dale` |  | Appendix B, 15 January, and the East-gate just beyond it. The Balrog. |
| `dimrill-dale` | Dimrill Dale | `Dimrill Dale`, off the road |  | The valley and the Mirrormere below the East-gate and the Redhorn Gate. |

### Lórien (`lorien`)

| Id | Name | Placed | Slice | Why it's here |
| --- | --- | --- | --- | --- |
| `nimrodel` | Nimrodel | `Lórien`, off the road |  | Appendix B, 15 January: the western eaves, where the Company spends the night. |
| `cerin-amroth` | Cerin Amroth | `Cerin Amroth`, off the road |  | The hill at Lórien's heart, between its northern border and the city. |
| `caras-galadhon` | Caras Galadhon | `Caras Galadhon`, off the road |  | Celeborn and Galadriel's city: a faction's seat. Appendix B, 17 January to 16 February. |
| `egladil` | Egladil | by hand: 0.3 along the straight way `caras-galadhon` to `field-of-celebrant` |  | The tongue of land where the Silverlode meets the Anduin. The boats leave from here on 16 February. |
| `field-of-celebrant` | Field of Celebrant | `Parth Celebrant`, off the road |  | The open land between Lórien and Rohan. |

### The Vales of Anduin (`vales-of-anduin`)

| Id | Name | Placed | Slice | Why it's here |
| --- | --- | --- | --- | --- |
| `old-ford` | Old Ford | by hand: 0.35 along the straight way `carrock` to `gladden-fields` |  | Where the old road from the High Pass to Mirkwood crosses the Anduin. |
| `carrock` | Carrock | `Carrock`, off the road |  | The great rock in the Anduin, and the ford the Beornings keep open. |
| `beorns-house` | Beorn's house | by hand: 0.4 along the straight way `carrock` to `forest-gate` |  | The Beornings' seat. Beorn's son Grimbeorn leads them in 3018. |
| `gladden-fields` | Gladden Fields | `Gladden Fields`, off the road |  | Where Isildur lost the Ring. Saruman's and Sauron's spies have searched it. |
| `lorien-east-bank` | East bank of Anduin | by hand: 0.28 along the straight way `cerin-amroth` to `dol-guldur` |  | The bank that faces Lórien: the three assaults of March 3019, and Celeborn's crossing afterwards. |

### Mirkwood (`mirkwood`)

| Id | Name | Placed | Slice | Why it's here |
| --- | --- | --- | --- | --- |
| `forest-gate` | Forest Gate | by hand: 0.35 along the straight way `carrock` to `elvenkings-halls` |  | The western end of the Elf-path to Thranduil's halls. |
| `elvenkings-halls` | The Elvenking's halls | `Halls of the Elven King` |  | Thranduil's seat, the Woodland Realm. Appendix B, 20 June 3018: the attack in which Gollum escaped. |
| `mirkwood-forest-road` | Old Forest Road in Mirkwood | by hand: 0.5 along the straight way `old-ford` to `mountains-of-mirkwood` |  | The road through the middle of the forest. |
| `mountains-of-mirkwood` | Mountains of Mirkwood | `Emyn-nu-Fuin`, off the road |  | Between Thranduil's country and Dol Guldur's. Appendix B, 15 March: the battle under the trees. |
| `rhosgobel` | Rhosgobel | `Rhosgobel` |  | Radagast's house, by the Woodmen's villages. |
| `narrows-of-the-forest` | Narrows of the Forest | by hand: 0.45 along the straight way `dol-guldur` to `mountains-of-mirkwood` |  | The waist of Mirkwood that Dol Guldur's armies pass going north. |
| `dol-guldur` | Dol Guldur | `Dol Guldur`, off the road |  | Sauron's second fortress, under the Nazgûl. Its armies attack Lórien and Thranduil. |

### The Lonely Mountain (`the-lonely-mountain`)

| Id | Name | Placed | Slice | Why it's here |
| --- | --- | --- | --- | --- |
| `esgaroth` | Esgaroth | `Esgaroth` |  | Lake-town, where the River Running and the Forest River meet. |
| `dale` | Dale | `Dale` |  | Brand's city: a faction's seat. Appendix B, 17 March: the battle of Dale. |
| `erebor` | Erebor | `Erebor` |  | Dáin's kingdom: a faction's seat, besieged from 17 March. |
| `iron-hills` | Iron Hills | `Iron Hills`, off the road |  | Dáin's people's older home, and the help it can send. |
| `redwater` | The Redwater | by hand: 0.08 along the straight way `iron-hills` to `rhun` |  | The River Carnen, which the Easterlings cross to drive Brand back to Dale. Appendix B tells it after the war's dates. |

### The Great River (`the-great-river`)

| Id | Name | Placed | Slice | Why it's here |
| --- | --- | --- | --- | --- |
| `undeeps` | The Undeeps | `Dor Firnen` |  | The shallows where an army can cross from the Brown Lands to the Wold: the likely way for the invasion of 11 March (Appendix B). |
| `sarn-gebir` | Sarn Gebir | `Sarn Gebir`, off the road |  | Appendix B, 23 February: the boats attacked at the rapids. |
| `argonath` | Argonath | `Argonath`, off the road |  | Appendix B, 25 February: the gate of Gondor's old north. |
| `amon-hen` | Amon Hen | `Tol Brandir`, off the road |  | Appendix B, 25 and 26 February: Parth Galen at its foot, and the Breaking of the Fellowship. |
| `rauros` | Rauros | `Rauros` |  | The falls, and the portage stair beside them. Boromir's boat goes over them. |

### The Emyn Muil (`the-emyn-muil`)

| Id | Name | Placed | Slice | Why it's here |
| --- | --- | --- | --- | --- |
| `emyn-muil` | Emyn Muil | `Emyn Muil`, off the road |  | The eastern hills. Appendix B, 26 to 29 February: Frodo and Sam in them, and Gollum caught. |
| `east-wall-of-rohan` | East Wall of Rohan | by hand: 0.15 along the straight way `amon-hen` to `edge-of-fangorn` |  | Appendix B's west-cliff, 27 February: the hills fall to the plains of Rohan. |

### The Dead Marshes (`the-dead-marshes`)

| Id | Name | Placed | Slice | Why it's here |
| --- | --- | --- | --- | --- |
| `dead-marshes` | Dead Marshes | `Dead Marshes`, off the road |  | Appendix B, 1 and 2 March. |
| `nindalf` | Nindalf | `Nindalf`, off the road |  | The Wetwang below Rauros, between the Emyn Muil and Anórien. |

### Dagorlad and the Brown Lands (`dagorlad-and-the-brown-lands`)

| Id | Name | Placed | Slice | Why it's here |
| --- | --- | --- | --- | --- |
| `brown-lands` | Brown Lands | by hand: 0.5 along the straight way `dol-guldur` to `dagorlad` |  | The bare land between Mirkwood and Mordor, which Sauron's messengers and armies cross. |
| `dagorlad` | Dagorlad | `Dagorlad`, off the road |  | The plain before the Black Gate, where the roads from the East come in. |
| `slag-hills` | Desolation of the Morannon | by hand: 0.75 along the straight way `dead-marshes` to `morannon` |  | Appendix B, 4 and 25 March: Frodo among the slag-mounds, and the last battle. |

### Rohan (`rohan`)

| Id | Name | Placed | Slice | Why it's here |
| --- | --- | --- | --- | --- |
| `edoras` | Edoras | `Edoras` | M2, M3 | Théoden's hall: a faction's seat. |
| `aldburg` | Aldburg | by hand: 0.3 along the road `edoras` to `halifirien` |  | Éomer's house in the Eastfold, by *Unfinished Tales*. Appendix B, 27 February: he rides from the Eastfold. |
| `entwade` | Entwade | by hand: 0.36 along the straight way `edoras` to `rauros` |  | The ford of the Entwash on the way to the Eastemnet and the Anduin. |
| `eastemnet` | Eastemnet | by hand: 0.5 along the straight way `amon-hen` to `edge-of-fangorn` |  | The eastern plains, where the three hunters chase the Orcs and Sauron's raiders steal black horses. |
| `wold` | Wold | `Wold`, off the road |  | The empty north of Rohan, the way to Lórien and the Undeeps. |

### The White Mountains (`the-white-mountains`)

| Id | Name | Placed | Slice | Why it's here |
| --- | --- | --- | --- | --- |
| `dunharrow` | Dunharrow | by hand: 0.25 along the straight way `edoras` to `erech` |  | Appendix B, 7 to 10 March: the refuge above Harrowdale, and the muster of Rohan below it. |
| `paths-of-the-dead` | Paths of the Dead | by hand: 0.5 along the straight way `dunharrow` to `erech` |  | Appendix B, 8 March: the way under the mountains. |

### The Westfold (`the-westfold`)

| Id | Name | Placed | Slice | Why it's here |
| --- | --- | --- | --- | --- |
| `westfold` | Westfold | by hand: 0.6 along the road `edoras` to `fords-of-isen` | M2, M3 | Erkenbrand's vale. |
| `helms-dike` | Helm's Dike | by hand: 0.4 along the road `westfold` to `helms-deep` | M2, M3 | The Hornburg's outer line. |
| `hornburg` | Hornburg | by hand: 0.8 along the road `helms-dike` to `helms-deep` | M2, M3 | Appendix B, 3 March: the battle. |
| `helms-deep` | Helm's Deep | `Helm's Deep` | M2, M3 | The gorge and the caves behind it. |
| `fords-of-isen` | Fords of Isen | `Fords of Isen` | M2, M3 | Appendix B: the Riders cross on 18 September, and the battles are on 25 February and 2 March. |

### The Wizard's Vale (`the-wizards-vale`)

| Id | Name | Placed | Slice | Why it's here |
| --- | --- | --- | --- | --- |
| `dol-baran` | Dol Baran | by hand: 0.6 along the road `fords-of-isen` to `nan-curunir` |  | Appendix B, 5 March: the camp where Pippin looks into the palantír. |
| `nan-curunir` | Nan Curunír | `Nan Curunír` | M2, M3 | Saruman's vale. |
| `isengard` | Isengard | `Isengard` | M2, M3 | Saruman's seat, with Orthanc. |

### Fangorn Forest (`fangorn-forest`)

| Id | Name | Placed | Slice | Why it's here |
| --- | --- | --- | --- | --- |
| `edge-of-fangorn` | Edge of Fangorn | `Fangorn`, off the road | M2, M3 | Appendix B, 28 February to 1 March: the Orcs destroyed, and Gandalf met again. |
| `wellinghall` | Wellinghall | `Wellinghall`, off the road |  | Treebeard's house, where he takes Merry and Pippin on 29 February: the faction's seat. |
| `derndingle` | Derndingle | `Derndingle`, off the road | M3 | The Entmoot. |
| `western-eaves` | Western Eaves of Fangorn | by hand: 0.75 along the straight way `derndingle` to `isengard` | M3 | Where Saruman's Orcs fell trees. |

### Anórien (`anorien`)

| Id | Name | Placed | Slice | Why it's here |
| --- | --- | --- | --- | --- |
| `halifirien` | Halifirien | `Halifirien` |  | The last beacon, in the Firien Wood on the border of Rohan and Gondor. |
| `min-rimmon` | Min-Rimmon | `Min-Rimmon` |  | Appendix B, 12 March: Théoden camps under it. |
| `druadan-forest` | Drúadan Forest | `Tiauar-in-Drúedain`, off the road |  | Appendix B, 13 March: the Wild Men's home, and the Stonewain Valley round the enemy. |
| `grey-wood` | Grey Wood | `Amon Dîn` |  | Appendix B, 14 March: the Rohirrim's last camp, beside the beacon of Amon Dîn. |
| `cair-andros` | Cair Andros | `Cair Andros` |  | Appendix B, 10 March: the island taken by an army from the Morannon. |

### Minas Tirith and the Pelennor (`the-pelennor`)

| Id | Name | Placed | Slice | Why it's here |
| --- | --- | --- | --- | --- |
| `minas-tirith` | Minas Tirith | `Minas Tirith`, off the road |  | Denethor's city: Gondor's seat. Besieged from 14 March. |
| `pelennor` | Pelennor Fields | by hand: 0.35 along the straight way `minas-tirith` to `osgiliath` |  | Appendix B, 13 and 15 March: the battle. |
| `causeway-forts` | Causeway Forts | by hand: 0.65 along the straight way `minas-tirith` to `osgiliath` |  | Appendix B, 12 March: Faramir falls back here, on the Rammas Echor. |
| `harlond` | Harlond | by hand: 0.35 along the straight way `minas-tirith` to `emyn-arnen` |  | The city's landings on the Anduin, where Aragorn comes ashore on 15 March. |
| `osgiliath` | Osgiliath | `Osgiliath` |  | Appendix B, 20 June 3018 and 11 March: the crossing Gondor and Mordor fight over. |

### Ithilien (`ithilien`)

| Id | Name | Placed | Slice | Why it's here |
| --- | --- | --- | --- | --- |
| `north-ithilien` | North Ithilien | by hand: 0.5 along the straight way `henneth-annun` to `slag-hills` |  | The road from the Black Gate. Appendix B, 23 March: the Host passes out of Ithilien. |
| `henneth-annun` | Henneth Annûn | `Henneth Arnen`, off the road |  | Appendix B, 7 and 8 March: Faramir's hidden refuge. |
| `cormallen` | Field of Cormallen | by hand: 0.6 along the straight way `cair-andros` to `henneth-annun` |  | Where the Host rests after the war, 8 April. |
| `cross-roads` | Cross-roads | by hand: 0.5 along the road `osgiliath` to `minas-morgul` |  | Appendix B, 10 March: where the Harad Road crosses the Morgul-road. |
| `emyn-arnen` | Emyn Arnen | `Emyn Arnen`, off the road |  | The hills across the river from the city. |
| `south-ithilien` | South Ithilien | by hand: 0.5 along the road `cross-roads` to `crossings-of-poros` |  | The Harad Road south, the way the Haradrim march. |
| `crossings-of-poros` | Crossings of Poros | `Haudh-in-Gwanûr` |  | The ford between Ithilien and South Gondor, where the Harad Road leaves Gondor. |

### Lebennin and Lossarnach (`lebennin-and-lossarnach`)

| Id | Name | Placed | Slice | Why it's here |
| --- | --- | --- | --- | --- |
| `lossarnach` | Lossarnach | `Lossanarch` |  | Forlong's valleys, the nearest of the southern fiefs. |
| `pelargir` | Pelargir | `Pelargir` |  | Appendix B, 13 March: Aragorn captures the fleet. |
| `linhir` | Linhir | `Linhir` |  | Appendix B, 11 March: the crossing into Lebennin. |
| `ethir-anduin` | Ethir Anduin | `Ethir Anduin`, off the road |  | The mouths of the Anduin, where the Corsairs' ships come in. |

### The Outlands of Gondor (`the-outlands`)

| Id | Name | Placed | Slice | Why it's here |
| --- | --- | --- | --- | --- |
| `erech` | Erech | `Erech` |  | Appendix B, 8 March: the Stone, and the Dead called to it. Duinhir's Blackroot Vale. |
| `tarlangs-neck` | Tarlang's Neck | `Tarlang` |  | The pass from the Blackroot Vale to Lamedon. |
| `calembel` | Calembel | `Calembel` |  | Appendix B, 9 March. Lamedon's town on the Ciril. |
| `ethring` | Ethring | `Ethring` |  | Appendix B, 10 March: the ford where Aragorn crosses the Ringló. |
| `dol-amroth` | Dol Amroth | `Dol Amroth` |  | Prince Imrahil's seat, the strongest of the fiefs. |
| `pinnath-gelin` | Pinnath Gelin | by hand: 0.28 along the straight way `anfalas` to `erech` |  | Hirluin's green hills. |
| `anfalas` | Anfalas | `Anfalas`, off the road |  | Golasgil's long coast, the westernmost fief, open to the Corsairs. |

### The Mountains of Shadow (`the-mountains-of-shadow`)

| Id | Name | Placed | Slice | Why it's here |
| --- | --- | --- | --- | --- |
| `minas-morgul` | Minas Morgul | `Minas Ithil` |  | The Witch-king's city. Appendix B, 10 and 19 March. |
| `shelobs-lair` | Shelob's Lair | by hand: 0.75 along the straight way `minas-morgul` to `cirith-ungol` |  | Appendix B, 11 and 12 March. |
| `cirith-ungol` | Tower of Cirith Ungol | `Cirith Ungol` |  | Appendix B, 13 to 15 March. |
| `morgai` | Morgai | by hand: 0.35 along the straight way `cirith-ungol` to `isenmouthe` |  | Appendix B, 15 and 16 March: the ridge Frodo and Sam follow north. |

### Mordor (`mordor`)

| Id | Name | Placed | Slice | Why it's here |
| --- | --- | --- | --- | --- |
| `morannon` | Morannon | `Morannon Gate` |  | The Black Gate. Appendix B, 5 and 25 March. |
| `udun` | Udûn | `Udûn` |  | The walled valley behind the Gate, full of troops. |
| `durthang` | Durthang | `Durthang`, off the road |  | Appendix B, 18 March: Orcs marching from here sweep Frodo and Sam along. |
| `isenmouthe` | Isenmouthe | `Carach Angren`† |  | Appendix B, 18 March: the way from Udûn into Gorgoroth. |
| `gorgoroth` | Plain of Gorgoroth | by hand: 0.5 along the straight way `isenmouthe` to `barad-dur` |  | The road to Barad-dûr. Appendix B, 19 to 22 March. |
| `mount-doom` | Mount Doom | `Mt Doom`, off the road |  | Appendix B, 24 March: its feet. |
| `sammath-naur` | Sammath Naur | by hand: 0.07 along the straight way `mount-doom` to `barad-dur` |  | Appendix B, 25 March: the one place where the Ring can be destroyed. |
| `barad-dur` | Barad-dûr | `Barad-dûr` |  | Sauron's seat. |
| `nurn` | Nurn | `Nurn`, off the road |  | The slave-worked fields that feed Mordor's armies. |

### The South (`the-south`)

| Id | Name | Placed | Slice | Why it's here |
| --- | --- | --- | --- | --- |
| `harondor` | South Gondor | `Harondor` |  | The empty land Gondor and Harad both claim, on the Harad Road. |
| `harad` | Harad (**edge place**) | `Haradwaith`, off the road |  | The Haradrim's homeland. |
| `umbar` | Umbar (**edge place**) | `Umbar` |  | The Corsairs' haven. |

### The East (`the-east`)

| Id | Name | Placed | Slice | Why it's here |
| --- | --- | --- | --- | --- |
| `rhun` | Rhûn (**edge place**) | `Sea of Rhun`, off the road |  | The Easterlings' homelands. |

## Every faction's seat

For the cast (ticket 21) and the armies (ticket 22) to start from. Which factions there are is theirs to say.

| Faction or people | Seat |
| --- | --- |
| The Shire | `tuckborough` (the Thain), `michel-delving` (the Mayor) |
| Bree | `bree` |
| The Dúnedain of the North | `the-angle` |
| Rivendell | `rivendell` |
| Lórien | `caras-galadhon` |
| The Woodland Realm | `elvenkings-halls` |
| Erebor | `erebor` |
| Dale | `dale` |
| Gondor | `minas-tirith`, with the fiefs at `dol-amroth`, `lossarnach`, `pelargir`, `ethring`, `calembel`, `erech`, `pinnath-gelin`, `anfalas` and `ethir-anduin` |
| Rohan | `edoras`, with the Eastfold at `aldburg` and the Westfold at `westfold` |
| Fangorn | `wellinghall` |
| Dunland | `dunland` |
| Isengard | `isengard` |
| Mordor | `barad-dur`, with `minas-morgul`, `morannon`, `cirith-ungol` and `dol-guldur` |
| Harad, Umbar and Rhûn | `harad`, `umbar` and `rhun` |
| Others | Lindon `grey-havens`, the Beornings `beorns-house`, Radagast and the Woodmen `rhosgobel`, the Wild Men `druadan-forest`, the Eagles `eagles-eyrie`, the Orcs of the mountains `moria`, `goblin-town` and `gundabad` |

## The routes

- **Id**: a route's id is `<from>-<to>`, in the order given. The slices' ids are unchanged, so Frodo's route preferences still fit.
- **Way**: "road" follows the layer's roads, "straight" goes straight across country. Some roads the books have are straight here, because the layer has no road there or one that goes far round, as between Minas Tirith and Osgiliath.
- **Danger** is how perilous the way itself is on the start date, and never changes: 0 safe, 1 quiet but empty, 2 wild or watched, 3 haunted or the enemy's, 4 places that kill. Armies come on top, through what factions know. The slices' values are kept. Only characters weigh it, armies don't.
- **Trial days** come from a trial import of this list, not from the final one. They're here so you can judge whether a way feels too quick or too slow. Where a dated journey goes, the days are Appendix B's.

| Terrain | Who set its pace |
| --- | --- |
| `road`, `lane`, `fields` | The hobbits, on foot. `road` is also the Greenway and the Old South Road down to the Gap of Rohan (question 2) |
| `forest`, `downs`, `marsh`, `hills` | The hobbits, with the Company in Lórien, the three hunters on the first day, and Frodo and Sam from Amon Hen to the Cross-roads |
| `moor` | The Company from Rivendell to Hollin, sixteen days by night. A terrain of its own, or it would slow every hill |
| `highway` | Riders and armies: the Westfold's, the Rohirrim, the Host of the West, Faramir and the Grey Company |
| `plains` | Gandalf's ride to Edoras and the three hunters, who come out almost the same |
| `entwood` | The Ents |
| `mountain` | The Company on Caradhras, and Théoden to Dunharrow |
| `underground` | Moria, the Paths of the Dead, Shelob's Lair |
| `river` | The Company's boats downstream, and the captured fleet upstream |
| `sea` | No dated voyage. A pace chosen so that Umbar is about six days from the Anduin's mouths |
| `waste` | Frodo and Sam in Mordor |

### Eriador: the Road slice's routes, unchanged

| From | To | Way | Terrain | Danger | Trial days |
| --- | --- | --- | --- | --- | --- |
| `hobbiton` | `frogmorton` | road | `road` | 0 | 1.9 |
| `frogmorton` | `brandywine-bridge` | road | `road` | 0 | 1.2 |
| `brandywine-bridge` | `bree` | road | `road` | 1 | 2.5 |
| `bree` | `weathertop` | road | `road` | 2 | 6.4 |
| `weathertop` | `last-bridge` | road | `road` | 2 | 7.0 |
| `last-bridge` | `ford-of-bruinen` | road | `road` | 2 | 6.9 |
| `ford-of-bruinen` | `rivendell` | road | `road` | 0 | 1.4 |
| `hobbiton` | `woodhall` | road | `lane` | 0 | 2.0 |
| `woodhall` | `stock` | road | `lane` | 0 | 1.3 |
| `frogmorton` | `stock` | road | `lane` | 0 | 1.7 |
| `stock` | `bucklebury-ferry` | road | `lane` | 0 | 0.7 |
| `bucklebury-ferry` | `bucklebury` | road | `lane` | 0 | 0.5 |
| `bucklebury-ferry` | `crickhollow` | road | `lane` | 0 | 0.1 |
| `bucklebury` | `crickhollow` | road | `lane` | 0 | 0.6 |
| `crickhollow` | `brandywine-bridge` | road | `lane` | 0 | 0.8 |
| `woodhall` | `bucklebury-ferry` | straight | `fields` | 0 | 0.9 |
| `crickhollow` | `old-forest` | straight | `forest` | 3 | 1.0 |
| `old-forest` | `barrow-downs` | straight | `forest` | 3 | 2.0 |
| `barrow-downs` | `bree` | straight | `downs` | 3 | 1.0 |
| `bree` | `midgewater-marshes` | straight | `forest` | 1 | 2.6 |
| `midgewater-marshes` | `weathertop` | straight | `marsh` | 2 | 4.4 |
| `last-bridge` | `trollshaws` | straight | `hills` | 2 | 4.0 |
| `trollshaws` | `ford-of-bruinen` | straight | `hills` | 2 | 3.0 |

### Rohan and Fangorn: the later slices' routes

| From | To | Way | Terrain | Danger | Trial days |
| --- | --- | --- | --- | --- | --- |
| `edge-of-fangorn` | `edoras` | straight | `plains` | 2 | 2.0 |
| `edoras` | `westfold` | road | `highway` | 1 | 1.7 |
| `westfold` | `helms-dike` | road | `highway` | 1 | 0.2 |
| `helms-dike` | `hornburg` | road | `highway` | 1 | 0.1 |
| `helms-dike` | `helms-deep` | road | `highway` | 1 | 0.2 |
| `hornburg` | `helms-deep` | road | `highway` | 0 | 0.1 |
| `westfold` | `fords-of-isen` | road | `highway` | 2 | 0.7 |
| `fords-of-isen` | `nan-curunir` | road | `highway` | 3 | 0.8 |
| `nan-curunir` | `isengard` | road | `highway` | 3 | 0.2 |
| `isengard` | `edge-of-fangorn` | straight | `plains` | 3 | 1.5 |
| `edge-of-fangorn` | `derndingle` | straight | `entwood` | 1 | 1.0 |
| `derndingle` | `western-eaves` | straight | `entwood` | 2 | 0.8 |
| `western-eaves` | `isengard` | straight | `entwood` | 3 | 0.2 |

### Eriador: new

| From | To | Way | Terrain | Danger | Trial days |
| --- | --- | --- | --- | --- | --- |
| `hobbiton` | `bywater` | road | `lane` | 0 | 0.5 |
| `bywater` | `frogmorton` | road | `road` | 0 | 1.4 |
| `bywater` | `tuckborough` | road | `lane` | 0 | 0.8 |
| `hobbiton` | `michel-delving` | road | `lane` | 0 | 3.2 |
| `tuckborough` | `longbottom` | straight | `lane` | 0 | 1.9 |
| `michel-delving` | `tower-hills` | road | `road` | 0 | 7.1 |
| `tower-hills` | `grey-havens` | road | `road` | 0 | 5.1 |
| `sarn-ford` | `longbottom` | road | `lane` | 1 | 3.8 |
| `longbottom` | `hobbiton` | road | `lane` | 0 | 4.3 |
| `tharbad` | `sarn-ford` | road | `road` | 2 | 8.8 |
| `sarn-ford` | `andrath` | straight | `downs` | 2 | 3.0 |
| `andrath` | `barrow-downs` | straight | `downs` | 3 | 0.9 |
| `bree` | `andrath` | road | `road` | 2 | 3.3 |
| `andrath` | `tharbad` | road | `road` | 2 | 9.1 |
| `bree` | `fornost` | straight | `road` | 2 | 5.8 |
| `fornost` | `annuminas` | straight | `hills` | 1 | 5.8 |
| `annuminas` | `hobbiton` | straight | `downs` | 0 | 3.2 |
| `weathertop` | `fornost` | straight | `hills` | 2 | 6.7 |
| `weathertop` | `ettenmoors` | straight | `hills` | 3 | 12.8 |
| `ettenmoors` | `rivendell` | straight | `hills` | 3 | 8.5 |
| `ettenmoors` | `trollshaws` | straight | `hills` | 3 | 7.0 |
| `last-bridge` | `the-angle` | straight | `hills` | 1 | 2.3 |
| `the-angle` | `rivendell` | straight | `hills` | 1 | 7.9 |
| `tharbad` | `the-angle` | straight | `downs` | 2 | 6.6 |
| `tharbad` | `ost-in-edhil` | road | `road` | 2 | 9.0 |
| `tharbad` | `dunland` | road | `road` | 2 | 10.4 |
| `gap-of-rohan` | `tharbad` | road | `road` | 2 | 12.5 |
| `fords-of-isen` | `gap-of-rohan` | road | `highway` | 2 | 0.5 |
| `gap-of-rohan` | `dunland` | road | `road` | 2 | 6.4 |
| `dunland` | `ost-in-edhil` | straight | `hills` | 2 | 2.5 |

### The Misty Mountains, Moria and Lórien

| From | To | Way | Terrain | Danger | Trial days |
| --- | --- | --- | --- | --- | --- |
| `rivendell` | `hollin` | straight | `moor` | 2 | 16.0 |
| `rivendell` | `high-pass` | straight | `mountain` | 2 | 9.0 |
| `high-pass` | `goblin-town` | straight | `mountain` | 4 | 1.2 |
| `high-pass` | `old-ford` | straight | `mountain` | 2 | 3.7 |
| `goblin-town` | `old-ford` | straight | `mountain` | 3 | 2.9 |
| `goblin-town` | `eagles-eyrie` | straight | `mountain` | 3 | 1.6 |
| `eagles-eyrie` | `carrock` | straight | `mountain` | 2 | 3.7 |
| `goblin-town` | `gundabad` | straight | `mountain` | 4 | 13.1 |
| `gundabad` | `ettenmoors` | straight | `mountain` | 4 | 11.1 |
| `gundabad` | `forest-gate` | straight | `downs` | 3 | 8.8 |
| `hollin` | `ost-in-edhil` | straight | `hills` | 2 | 8.2 |
| `hollin` | `caradhras` | straight | `mountain` | 3 | 3.0 |
| `caradhras` | `moria-west-gate` | straight | `mountain` | 3 | 2.0 |
| `hollin` | `moria-west-gate` | straight | `hills` | 2 | 3.0 |
| `ost-in-edhil` | `moria-west-gate` | straight | `hills` | 2 | 5.8 |
| `caradhras` | `dimrill-dale` | straight | `mountain` | 3 | 1.4 |
| `moria-west-gate` | `moria` | straight | `underground` | 4 | 1.0 |
| `moria` | `bridge-of-khazad-dum` | straight | `underground` | 4 | 0.3 |
| `moria` | `celebdil` | straight | `underground` | 4 | 0.7 |
| `bridge-of-khazad-dum` | `dimrill-dale` | straight | `underground` | 3 | 0.1 |
| `dimrill-dale` | `nimrodel` | straight | `highway` | 1 | 0.6 |
| `nimrodel` | `cerin-amroth` | straight | `forest` | 0 | 1.3 |
| `cerin-amroth` | `caras-galadhon` | straight | `forest` | 0 | 0.7 |
| `caras-galadhon` | `egladil` | straight | `forest` | 0 | 1.1 |
| `egladil` | `field-of-celebrant` | straight | `downs` | 1 | 1.6 |
| `field-of-celebrant` | `wold` | straight | `plains` | 1 | 1.0 |
| `field-of-celebrant` | `undeeps` | straight | `plains` | 2 | 0.6 |
| `field-of-celebrant` | `edge-of-fangorn` | straight | `downs` | 2 | 4.5 |

### The Vales of Anduin, Mirkwood and the Lonely Mountain

| From | To | Way | Terrain | Danger | Trial days |
| --- | --- | --- | --- | --- | --- |
| `old-ford` | `carrock` | straight | `downs` | 1 | 0.8 |
| `carrock` | `beorns-house` | straight | `downs` | 0 | 1.1 |
| `beorns-house` | `old-ford` | straight | `downs` | 1 | 1.8 |
| `beorns-house` | `forest-gate` | straight | `downs` | 1 | 1.7 |
| `old-ford` | `gladden-fields` | straight | `downs` | 2 | 1.6 |
| `gladden-fields` | `cerin-amroth` | straight | `downs` | 2 | 4.6 |
| `old-ford` | `rhosgobel` | straight | `downs` | 1 | 3.4 |
| `rhosgobel` | `lorien-east-bank` | straight | `downs` | 3 | 4.0 |
| `lorien-east-bank` | `dol-guldur` | straight | `downs` | 3 | 3.7 |
| `cerin-amroth` | `lorien-east-bank` | straight | `river` | 2 | 1.5 |
| `rhosgobel` | `dol-guldur` | straight | `forest` | 3 | 4.4 |
| `rhosgobel` | `mirkwood-forest-road` | straight | `forest` | 2 | 5.8 |
| `old-ford` | `mirkwood-forest-road` | straight | `forest` | 2 | 6.5 |
| `mirkwood-forest-road` | `esgaroth` | straight | `forest` | 2 | 10.0 |
| `mirkwood-forest-road` | `mountains-of-mirkwood` | straight | `forest` | 3 | 6.5 |
| `mountains-of-mirkwood` | `elvenkings-halls` | straight | `forest` | 3 | 5.9 |
| `narrows-of-the-forest` | `mountains-of-mirkwood` | straight | `forest` | 3 | 7.0 |
| `dol-guldur` | `narrows-of-the-forest` | straight | `forest` | 3 | 5.7 |
| `narrows-of-the-forest` | `mirkwood-forest-road` | straight | `forest` | 3 | 5.1 |
| `forest-gate` | `elvenkings-halls` | straight | `forest` | 2 | 8.3 |
| `elvenkings-halls` | `esgaroth` | straight | `forest` | 1 | 3.4 |
| `esgaroth` | `dale` | road | `road` | 0 | 4.1 |
| `dale` | `erebor` | road | `road` | 0 | 0.3 |
| `erebor` | `iron-hills` | straight | `downs` | 1 | 4.4 |
| `iron-hills` | `redwater` | straight | `downs` | 1 | 1.2 |
| `redwater` | `dale` | straight | `downs` | 1 | 5.1 |
| `redwater` | `rhun` | straight | `plains` | 2 | 5.8 |

### The Great River, the Emyn Muil and the Marshes

| From | To | Way | Terrain | Danger | Trial days |
| --- | --- | --- | --- | --- | --- |
| `egladil` | `undeeps` | straight | `river` | 2 | 3.0 |
| `undeeps` | `sarn-gebir` | straight | `river` | 2 | 5.0 |
| `sarn-gebir` | `argonath` | straight | `river` | 3 | 0.4 |
| `argonath` | `amon-hen` | straight | `river` | 1 | 1.6 |
| `amon-hen` | `rauros` | straight | `hills` | 2 | 0.6 |
| `wold` | `undeeps` | straight | `plains` | 2 | 0.9 |
| `undeeps` | `brown-lands` | straight | `downs` | 2 | 4.9 |
| `lorien-east-bank` | `undeeps` | straight | `downs` | 3 | 3.2 |
| `dol-guldur` | `brown-lands` | straight | `downs` | 3 | 4.1 |
| `brown-lands` | `dagorlad` | straight | `downs` | 3 | 4.1 |
| `brown-lands` | `emyn-muil` | straight | `downs` | 3 | 2.4 |
| `rhun` | `dagorlad` | straight | `plains` | 2 | 6.7 |
| `amon-hen` | `emyn-muil` | straight | `hills` | 3 | 4.0 |
| `emyn-muil` | `dead-marshes` | straight | `marsh` | 3 | 3.0 |
| `dead-marshes` | `slag-hills` | straight | `marsh` | 3 | 2.0 |
| `dead-marshes` | `dagorlad` | straight | `downs` | 3 | 2.0 |
| `dagorlad` | `slag-hills` | straight | `downs` | 3 | 1.4 |
| `dagorlad` | `morannon` | straight | `highway` | 4 | 0.7 |
| `slag-hills` | `morannon` | straight | `highway` | 4 | 0.3 |
| `amon-hen` | `east-wall-of-rohan` | straight | `hills` | 2 | 2.0 |
| `rauros` | `nindalf` | straight | `marsh` | 3 | 1.7 |
| `nindalf` | `north-ithilien` | straight | `marsh` | 3 | 4.2 |
| `rauros` | `entwade` | straight | `plains` | 2 | 2.5 |

### Rohan and the White Mountains: new

| From | To | Way | Terrain | Danger | Trial days |
| --- | --- | --- | --- | --- | --- |
| `edoras` | `aldburg` | road | `highway` | 0 | 0.6 |
| `aldburg` | `halifirien` | road | `highway` | 0 | 1.6 |
| `edoras` | `entwade` | straight | `plains` | 1 | 1.4 |
| `aldburg` | `entwade` | straight | `plains` | 1 | 0.7 |
| `entwade` | `eastemnet` | straight | `plains` | 1 | 1.3 |
| `east-wall-of-rohan` | `eastemnet` | straight | `plains` | 1 | 1.2 |
| `eastemnet` | `edge-of-fangorn` | straight | `plains` | 2 | 1.8 |
| `eastemnet` | `wold` | straight | `plains` | 1 | 0.5 |
| `wold` | `edge-of-fangorn` | straight | `plains` | 2 | 1.6 |
| `edge-of-fangorn` | `wellinghall` | straight | `entwood` | 1 | 1.2 |
| `wellinghall` | `derndingle` | straight | `entwood` | 1 | 0.3 |
| `fords-of-isen` | `dol-baran` | road | `highway` | 2 | 0.5 |
| `dol-baran` | `nan-curunir` | road | `highway` | 3 | 0.3 |
| `edoras` | `dunharrow` | straight | `highway` | 0 | 0.2 |
| `hornburg` | `dunharrow` | straight | `mountain` | 1 | 4.0 |
| `dunharrow` | `paths-of-the-dead` | straight | `underground` | 4 | 0.5 |
| `paths-of-the-dead` | `erech` | straight | `underground` | 4 | 0.5 |

### Gondor

| From | To | Way | Terrain | Danger | Trial days |
| --- | --- | --- | --- | --- | --- |
| `halifirien` | `min-rimmon` | road | `highway` | 1 | 0.6 |
| `min-rimmon` | `druadan-forest` | straight | `highway` | 1 | 1.0 |
| `druadan-forest` | `grey-wood` | straight | `highway` | 1 | 1.0 |
| `min-rimmon` | `grey-wood` | road | `highway` | 1 | 1.8 |
| `grey-wood` | `pelennor` | straight | `highway` | 1 | 1.0 |
| `grey-wood` | `cair-andros` | straight | `highway` | 2 | 0.5 |
| `minas-tirith` | `pelennor` | straight | `highway` | 0 | 0.4 |
| `pelennor` | `causeway-forts` | straight | `highway` | 1 | 0.3 |
| `causeway-forts` | `osgiliath` | straight | `highway` | 2 | 0.4 |
| `pelennor` | `harlond` | straight | `highway` | 0 | 0.2 |
| `minas-tirith` | `lossarnach` | straight | `highway` | 0 | 0.4 |
| `lossarnach` | `pelargir` | road | `highway` | 0 | 2.2 |
| `pelargir` | `linhir` | road | `highway` | 0 | 2.0 |
| `linhir` | `ethring` | road | `highway` | 0 | 1.0 |
| `ethring` | `calembel` | road | `highway` | 0 | 1.0 |
| `calembel` | `tarlangs-neck` | road | `highway` | 1 | 0.6 |
| `tarlangs-neck` | `erech` | road | `highway` | 1 | 0.4 |
| `linhir` | `dol-amroth` | road | `highway` | 0 | 3.8 |
| `dol-amroth` | `pinnath-gelin` | straight | `highway` | 0 | 1.9 |
| `pinnath-gelin` | `anfalas` | straight | `highway` | 0 | 1.1 |
| `dol-amroth` | `anfalas` | straight | `highway` | 0 | 2.4 |
| `pinnath-gelin` | `erech` | straight | `hills` | 1 | 9.6 |
| `ethir-anduin` | `pelargir` | straight | `river` | 1 | 3.6 |
| `pelargir` | `harlond` | straight | `river` | 1 | 3.0 |
| `ethir-anduin` | `dol-amroth` | straight | `sea` | 1 | 2.5 |

### Ithilien and the South

| From | To | Way | Terrain | Danger | Trial days |
| --- | --- | --- | --- | --- | --- |
| `osgiliath` | `cross-roads` | road | `highway` | 3 | 0.4 |
| `cross-roads` | `minas-morgul` | road | `highway` | 4 | 0.5 |
| `cross-roads` | `henneth-annun` | straight | `forest` | 3 | 3.0 |
| `henneth-annun` | `cormallen` | straight | `highway` | 2 | 0.2 |
| `cormallen` | `cair-andros` | straight | `highway` | 2 | 0.3 |
| `henneth-annun` | `north-ithilien` | straight | `forest` | 3 | 1.9 |
| `henneth-annun` | `slag-hills` | straight | `forest` | 3 | 3.0 |
| `cross-roads` | `north-ithilien` | straight | `highway` | 4 | 4.5 |
| `north-ithilien` | `slag-hills` | straight | `highway` | 4 | 1.0 |
| `osgiliath` | `emyn-arnen` | straight | `hills` | 2 | 1.9 |
| `emyn-arnen` | `south-ithilien` | straight | `hills` | 2 | 2.8 |
| `cross-roads` | `south-ithilien` | road | `highway` | 3 | 1.9 |
| `south-ithilien` | `crossings-of-poros` | road | `highway` | 3 | 1.9 |
| `crossings-of-poros` | `harondor` | straight | `highway` | 3 | 1.4 |
| `harondor` | `harad` | straight | `highway` | 2 | 4.7 |
| `harad` | `umbar` | straight | `highway` | 1 | 2.7 |
| `umbar` | `ethir-anduin` | straight | `sea` | 2 | 6.2 |

### Mordor

| From | To | Way | Terrain | Danger | Trial days |
| --- | --- | --- | --- | --- | --- |
| `minas-morgul` | `shelobs-lair` | straight | `mountain` | 4 | 1.5 |
| `shelobs-lair` | `cirith-ungol` | straight | `underground` | 4 | 1.0 |
| `minas-morgul` | `cirith-ungol` | road | `highway` | 4 | 0.4 |
| `cirith-ungol` | `morgai` | straight | `waste` | 3 | 2.0 |
| `morgai` | `isenmouthe` | straight | `waste` | 4 | 2.0 |
| `morgai` | `durthang` | straight | `waste` | 3 | 5.7 |
| `durthang` | `isenmouthe` | straight | `highway` | 4 | 0.8 |
| `morannon` | `udun` | road | `highway` | 4 | 0.7 |
| `udun` | `isenmouthe` | road | `highway` | 4 | 0.4 |
| `isenmouthe` | `gorgoroth` | straight | `waste` | 4 | 4.0 |
| `gorgoroth` | `barad-dur` | straight | `waste` | 4 | 3.4 |
| `gorgoroth` | `mount-doom` | straight | `waste` | 3 | 2.0 |
| `mount-doom` | `sammath-naur` | straight | `waste` | 3 | 1.0 |
| `barad-dur` | `sammath-naur` | straight | `highway` | 4 | 0.6 |
| `barad-dur` | `nurn` | straight | `highway` | 3 | 2.7 |

### What that comes to

The quickest way by the trial days, whatever its danger, to see whether the whole feels right.

| From | To | Days | By way of |
| --- | --- | --- | --- |
| Hobbiton | Rivendell | 27.3 | Frogmorton, Bree, Last Bridge |
| Rivendell | Caras Galadhon | 19.6 | High Pass, Old Ford, Gladden Fields, Cerin Amroth |
| Amon Hen | Sammath Naur | 15.9 | Rauros, Nindalf, North Ithilien, Desolation of the Morannon, Morannon, Udûn, Isenmouthe, Plain of Gorgoroth, Mount Doom |
| Rivendell | Minas Tirith | 31.2 | Old Ford, Caras Galadhon, Wold, Aldburg, Grey Wood |
| Bree | Isengard | 25.0 | Andrath, Gap of Rohan, Dol Baran |
| Edoras | Minas Tirith | 6.0 | Aldburg, Min-Rimmon, Pelennor Fields |
| Edoras | Pelargir | 6.2 | Paths of the Dead, Tarlang's Neck, Ethring |
| Minas Morgul | Minas Tirith | 2.0 | Osgiliath, Pelennor Fields |
| Barad-dûr | Minas Tirith | 13.8 | Isenmouthe, Minas Morgul, Causeway Forts |
| Dol Guldur | Caras Galadhon | 5.9 | East bank of Anduin, Cerin Amroth |
| Dol Guldur | The Elvenking's halls | 18.6 | Narrows of the Forest, Mountains of Mirkwood |
| Rhûn | Dale | 10.9 | The Redwater |
| Harad | Minas Tirith | 11.4 | South Gondor, South Ithilien, Osgiliath, Pelennor Fields |
| Umbar | Pelargir | 9.8 | Ethir Anduin |
| Dol Amroth | Minas Tirith | 8.4 | Linhir, Pelargir, Lossarnach |
| Rivendell | Erebor | 32.3 | High Pass, Beorn's house, The Elvenking's halls, Dale |
| Caras Galadhon | Edoras | 6.8 | Field of Celebrant, Eastemnet, Aldburg |
| Minas Morgul | Rivendell | 32.4 | Osgiliath, Min-Rimmon, Eastemnet, Egladil, Old Ford |

The Company's own way to Lórien, by Hollin, Caradhras and Moria, takes 25.0 days, and the High Pass is quicker. So the Company will need route preferences, as Frodo has on the Road. Frodo and Sam will too, because the Morgul pass is quicker than Shelob's Lair, and nothing yet stops them at the Black Gate.

## The dated journeys

The repo has no copy of the books. The dates are from memory, checked against the Valarguild's copy of Appendix B's [Great Years](https://valarguild.org/tolkien/encyc/events/timeline/Great_Years.htm), and they agree. Linhir on 11 March, which this list first couldn't find there by name, is there too, as ticket 24 found. If a date looks wrong to you, the book wins.

The import takes them in this order. A route an earlier journey has set keeps its days, so the slices' seven come first and unchanged. Travellers set out at the start of the first date and arrive by the end of each later one, and stops without a date are on the way. The trial import accepts all of them, so each arrives on its dates. It also keeps every slice route's days, and no new way is quicker than a slice's own between any two of its places.

| # | Who | Stops | Source |
| --- | --- | --- | --- |
| 1 | Frodo, Sam and Pippin, then Merry and Strider | `hobbiton` (23 September 3018) → `woodhall` (24 September 3018) → `bucklebury-ferry` → `crickhollow` (25 September 3018) → `old-forest` (26 September 3018) → `barrow-downs` (28 September 3018) → `bree` (29 September 3018) → `midgewater-marshes` → `weathertop` (6 October 3018) → `last-bridge` (13 October 3018) → `trollshaws` → `ford-of-bruinen` (20 October 3018) → `rivendell` | The Road slice's. Appendix B, 23, 26, 28 and 29 September, 6, 13 and 20 October. Woodhall and Crickhollow are dated by the story. |
| 2 | Gandalf, Aragorn, Legolas and Gimli | `edge-of-fangorn` (1 March 3019) → `edoras` (2 March 3019) | The Fangorn slice's. Appendix B, 1 and 2 March. |
| 3 | Isengard's host | `isengard` (2 March 3019) → `nan-curunir` → `fords-of-isen` → `westfold` → `helms-dike` → `hornburg` (3 March 3019) | The Fangorn slice's. Appendix B, 2 and 3 March. |
| 4 | Théoden's riders | `edoras` (2 March 3019) → `westfold` → `helms-dike` → `hornburg` (3 March 3019) | The Fangorn slice's. Appendix B, 2 and 3 March. |
| 5 | Théoden and Gandalf (a check) | `hornburg` (4 March 3019) → `helms-dike` → `westfold` → `fords-of-isen` → `nan-curunir` → `isengard` (5 March 3019) | The Fangorn slice's. Appendix B, 4 and 5 March. |
| 6 | The Ents | `derndingle` (2 March 3019) → `western-eaves` → `isengard` (2 March 3019) | The Fangorn slice's. Appendix B, 2 March. |
| 7 | Éomer riding home (a check) | `edge-of-fangorn` (30 February 3019) → `edoras` (1 March 3019) | The Fangorn slice's. Appendix B, 30 February. That he's home on 1 March is from the story. |
| 8 | The Company of the Ring, to Lórien | `rivendell` (25 December 3018) → `hollin` (8 January 3019) → `caradhras` (11 January 3019) → `moria-west-gate` (13 January 3019) → `moria` (14 January 3019) → `bridge-of-khazad-dum` → `dimrill-dale` → `nimrodel` (15 January 3019) → `cerin-amroth` → `caras-galadhon` (17 January 3019) | Appendix B: leaves at dusk on 25 December, then 8, 11 and 12, 13, 14, 15 and 17 January. |
| 9 | The Company of the Ring, down the Anduin | `egladil` (16 February 3019) → `undeeps` → `sarn-gebir` (23 February 3019) → `argonath` → `amon-hen` (25 February 3019) | Appendix B, 16, 23 and 25 February. A journey of its own, so that the month in Lórien isn't travel. |
| 10 | Aragorn, Legolas and Gimli, after the Orcs | `amon-hen` (26 February 3019) → `east-wall-of-rohan` (27 February 3019) → `eastemnet` → `edge-of-fangorn` (30 February 3019) | Appendix B: sets out on the evening of 26 February, at the west-cliff at sunrise on the 27th, meets Éomer on the 30th. |
| 11 | The Rohirrim, to the Pelennor | `dunharrow` (10 March 3019) → `edoras` → `aldburg` → `halifirien` → `min-rimmon` (12 March 3019) → `druadan-forest` (13 March 3019) → `grey-wood` (14 March 3019) → `pelennor` (15 March 3019) | Appendix B, 10, 12, 13, 14 and 15 March. |
| 12 | The Host of the West, to Morgul Vale | `minas-tirith` (18 March 3019) → `pelennor` → `causeway-forts` → `osgiliath` → `cross-roads` → `minas-morgul` (19 March 3019) | Appendix B, 18 and 19 March. |
| 13 | The Host of the West, to the Black Gate | `minas-morgul` (19 March 3019) → `cross-roads` → `north-ithilien` (23 March 3019) → `slag-hills` (24 March 3019) | Appendix B: out of Ithilien on 23 March, camped in the Desolation on the 24th. |
| 14 | Frodo and Sam, to Cirith Ungol | `amon-hen` (26 February 3019) → `emyn-muil` (29 February 3019) → `dead-marshes` (2 March 3019) → `slag-hills` (4 March 3019) → `henneth-annun` (7 March 3019) → `cross-roads` (10 March 3019) → `minas-morgul` → `shelobs-lair` (12 March 3019) → `cirith-ungol` (13 March 3019) | Appendix B, 26 and 29 February, 2, 4, 7, 10, 12 and 13 March. The day in hiding before the Black Gate (the 5th) is folded into the way to Henneth Annûn. |
| 15 | Frodo and Sam, to Sammath Naur | `cirith-ungol` (15 March 3019) → `morgai` (16 March 3019) → `isenmouthe` (18 March 3019) → `gorgoroth` (22 March 3019) → `mount-doom` (24 March 3019) → `sammath-naur` (25 March 3019) | Appendix B, 15, 16, 18, 22, 24 and 25 March. A journey of its own, so that Frodo's captivity isn't travel. |
| 16 | Faramir, back to the city | `henneth-annun` (9 March 3019) → `cormallen` → `cair-andros` → `grey-wood` → `pelennor` (10 March 3019) | Appendix B: leaves on 9 March, rescued outside the gates on the 10th. The way by Cair Andros is from the story, and the stop at the Grey Wood stands for the road down its west bank. |
| 17 | Théoden, by the mountains | `hornburg` (6 March 3019) → `dunharrow` (9 March 3019) | Appendix B, 6 and 9 March. |
| 18 | The Grey Company | `dunharrow` (8 March 3019) → `paths-of-the-dead` → `erech` (8 March 3019) → `tarlangs-neck` → `calembel` (9 March 3019) → `ethring` (10 March 3019) → `linhir` (11 March 3019) → `pelargir` (13 March 3019) | Appendix B: daybreak to midnight on 8 March, then 9, 10, 11 and 13 March. |
| 19 | The captured fleet | `pelargir` (13 March 3019) → `harlond` (15 March 3019) | Appendix B: takes the fleet on 13 March, at the battle on the 15th. |

### Left uncalibrated, with the reason

These are kept in the recipe so that no one adds them later without knowing why. They set and check nothing.

| Who | From and to | Reason |
| --- | --- | --- |
| Gríma | `edoras` (2 March 3019) → `isengard` (5 March 3019) | Already uncalibrated in the Fangorn slice: nothing says why he took three days, or which way he rode. |
| The Black Riders | `fords-of-isen` (18 September 3018) → `sarn-ford` (22 September 3018) → `hobbiton` (23 September 3018) | At their pace the road by Sarn Ford and Tharbad would be the quickest from Hobbiton to Rivendell (question 2). They're past it on the start date. |
| Gandalf on Shadowfax, north and east | `fords-of-isen` (24 September 3018) → `tharbad` (27 September 3018) → `sarn-ford` (28 September 3018) → `hobbiton` (29 September 3018) → `bree` (30 September 3018) → `weathertop` (3 October 3018) | The same road, as fast as the Riders, and then the East Road, whose pace the hobbits set on foot. |
| Gandalf by the Ettenmoors | `weathertop` (4 October 3018) → `ettenmoors` → `rivendell` (18 October 3018) | His fifteen days would make the Ettenmoors the quickest way from Weathertop to Rivendell, by a third of a day, and draw everyone off the East Road. |
| Glorfindel | `rivendell` (9 October 3018) → `last-bridge` (11 October 3018) | The hobbits' road again, on Asfaloth. |
| Gandalf and Pippin on Shadowfax | `dol-baran` (5 March 3019) → `minas-tirith` (9 March 3019) | The Rohirrim's ride sets this road, and no ordinary horse keeps up with Shadowfax. |
| Éomer's éored, after the Orcs | `aldburg` (27 February 3019) → `edge-of-fangorn` (28 February 3019) | He rode a night and a day without rest. The hunters' days, over the same plains, already match the riders' pace of the slices. |
| The Orcs with Merry and Pippin | `amon-hen` (26 February 3019) → `edge-of-fangorn` (28 February 3019) | The hunters' ground, run day and night. An army's march pace is where that belongs. |
| The Grey Company, to Dunharrow | `hornburg` (6 March 3019) → `dunharrow` (7 March 3019) | They went by Edoras, and the slices' two days from the Hornburg to Edoras leave none for the rest. |
| Gandalf and the Balrog | `bridge-of-khazad-dum` (15 January 3019) → `celebdil` (23 January 3019) | A fall and a pursuit through the deeps, not a journey. An anchor's to tell. |
| Boromir | `minas-tirith` (4 July 3018) → `rivendell` (24 October 3018) | He lost his way and his horse, and it starts before the scenario does. |
| Shagrat | `cirith-ungol` (14 March 3019) → `barad-dur` (17 March 3019) | Appendix B dates only his arrival, and he was wounded. |
| The journeys after the war | Various | The ride to Théoden's burial, Arwen's journey to the city and the hobbits' way home were slow on purpose. |

So Gandalf and Glorfindel can't keep the books' dates on this map by riding. An anchor has to bring them in time, or the dates slip (question 2).

**Where the map's recipe departs from this table** (ticket 24):

- The last row is three journeys there, each with its stops and dates from Appendix B and a reason of its own, as "slow on purpose" fits only the funeral:
  - Arwen's, from Rivendell by Lórien and Edoras to the city, 1 May to 1 Lithe 3019. Her company halted a week in Lórien and two days at Edoras, and took fifteen days from Edoras to the city, which the Rohirrim ride in six.
  - Théoden's funeral escort, from Minas Tirith to Edoras, 19 July to 7 August.
  - Gandalf and the hobbits, from Rivendell to Bywater, 5 October to 2 November. On ponies they were slower than walkers from the Ford to Bree, with a halt there, and quicker from Bree to the Bridge.
- Gríma's row is the Fangorn slice's journey as it is, with its travellers, events and reason, rather than the shorter words above.
- Two reasons are a little longer: the Black Riders' names "places.md, question 2", and Glorfindel's adds that Asfaloth outpaces any walker.
- Appendix B dates only the attack on Weathertop, on 3 October, not Gandalf leaving it on the 4th, which the recipe's event says.
- Every journey in the recipe, calibrated or not, names the source of its dates in its `source`, as the import requires (milestone 5's whole-branch review). For the dated journeys it is the Source column above, in fewer words.

## Appendix B's names that go by another name here

I found no other place it names for 3018 and 3019, up to the battle of Bywater, that isn't in the list under its own name.

| In Appendix B | Here |
| --- | --- |
| Bag End, the Gaffer's | `hobbiton` |
| The Greenway | `andrath`, and the routes from `bree` to `tharbad` |
| Tom Bombadil's house | `old-forest` |
| The Greyflood, crossed by Gandalf | `tharbad` |
| The Bridge of Mitheithel | `last-bridge` |
| Orthanc | `isengard` |
| The attack on Thranduil | `elvenkings-halls` |
| Hall Twenty-one | `moria` |
| Zirakzigil | `celebdil` |
| Parth Galen | `amon-hen` |
| The west-cliff | `east-wall-of-rohan` |
| The Eastfold | `aldburg` |
| The invasion of eastern Rohan from the north | `undeeps`, then `wold` and `eastemnet` |
| The slag-mounds, the Desolation of the Morannon, the Slag-hills | `slag-hills` |
| Harrowdale | `dunharrow` |
| The Morgul-road, Morgul Vale | `cross-roads`, `minas-morgul` |
| The Ringló, crossed by Aragorn | `ethring` |
| Lebennin | `linhir`, `pelargir` |
| Anórien | the region `anorien` |
| The gates of the city | `pelennor`, `minas-tirith` |
| The road from Durthang to Udûn | the route `durthang` to `isenmouthe` |
| The road to the Barad-dûr | `gorgoroth` |
| The Cracks of Doom | `sammath-naur` |
| The battle under the trees in Mirkwood | `mountains-of-mirkwood`. Where it was is a guess |
| The River Carnen | `redwater` |

## Left out on purpose

- **More of the Shire**: the villages off the hobbits' road, such as Whitfurrows, Scary and Michel Delving's neighbours. Nothing happens there in the war. Woodhall and Tuckborough lie close together but aren't joined, so the hobbits' way east stays the slice's.
- **Archet, Combe and Staddle**: Bree stands for Bree-land. A second way to the Midgewater Marshes would change the Road.
- **Four of the seven beacons**: Calenhad, Erelas, Nardol and Eilenach. Halifirien, Min-Rimmon and the Grey Wood (Amon Dîn) are enough for the Rohirrim's ride. The message itself is an anchor's.
- **Carn Dûm and Angmar, Lond Daer, Edhellond, Tolfalas, the Grey Mountains, the Withered Heath**: empty in 3018.
- **The Blue Mountains' Dwarves, the Lossoth, Dorwinion**: no part in the war.
- **A way down the Anduin between Rauros and Osgiliath**: the falls and the marsh. Only Boromir's boat goes that way.
- **The Morgul road across Gorgoroth to the Barad-dûr, and a straight way from Cirith Ungol to Mount Doom**: with either, Frodo's quickest way would no longer be the books', by the Isenmouthe.
- **A hill way from Isengard to Dunland, and a ferry from Pelargir to the Harad Road**: each drew armies and companies off the ways the books have.
- **Ways through the White Mountains**, other than the Paths of the Dead, and through the Ephel Dúath, other than Cirith Ungol, the Morgul pass beside it and the Black Gate.
- **The Forsaken Inn, the Stonewain Valley, the Firien Wood and the Rammas Echor's north gate**: part of a route or of the place beside them.
