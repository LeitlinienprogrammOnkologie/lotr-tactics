# Portrait prompts

Prompts for generating one portrait for each character in the scenarios. There are 77 portraits: 15 for the road to Rivendell, 10 for Helm's Deep, 2 for Rohan and the Ents and 50 for the War of the Ring. The later scenarios' other characters already have theirs (a character keeps the same id, and so the same portrait, in every scenario). The War also has an alternative prompt for `black-rider-1`, whom it names Khamûl. Save each as it comes from the generator in `web/portraits/<character id>.png` (or .jpg or .webp), which git ignores. `npm run portraits` (also part of `npm run dev`) scales it to the 512×512 JPEG the map uses, in `web/src/map/portraits/`.

## How to use them

- **Every prompt can be pasted as it stands.** Each one starts with the character's face and ends with the shared style block below. Generate square images at 1024×1024 or larger; `npm run portraits` scales them down to 512×512.
- **The prompts never name the character.** Names like "Gandalf" pull most models towards the film designs, which we can't use. The descriptions come from the books. Where the books are silent, the gap is filled with an invented detail, which a note under the heading points out.
- **One face per character.** Image models fall back on one default face. To prevent that, every prompt opens with concrete features: face shape, nose, jaw, eyes, skin, hair and marks. Pose, camera angle and light also differ from character to character. If two portraits still come out alike, regenerate the later one and move its most distinctive features even earlier in the prompt.
- **Style references copy faces too.** Only the medium should be shared: the painting technique and the palette. If you give the bot a reference image, use it as a style reference at low weight, such as `--sw 50` in Midjourney. Never use one character as a character reference for another, unless a note says so (Aragorn from Strider, Elrohir from his twin Elladan).
- **Elves must not read as humans.** If an elf comes out looking like a handsome man or woman, add "inhuman" and "elf" again and put the ears and eyes first. Imrahil is the other way round: a man with elven blood, whose ears stay round.
- **Treebeard is neither a man nor a tree.** If he comes out as a bearded man in bark armour, or as a tree with a face carved in its trunk, put the long head with no neck, the bark-like hide and the eyes first. Quickbeam the same way: put his slender, swaying height, his young-bark skin and his grey-green hair first.
- **Nazgûl:** each is a hooded wraith in a black cloak, with only darkness inside the hood. They're told apart by silhouette, the cloak's condition, gear, pose and setting, so keep those words if you shorten a prompt.
- **Orcs** (Uglúk, Shagrat, Grishnákh) are neither men in make-up nor the films' orcs. If one comes out as either, put the build, the fangs and the long arms first.
- **Beasts and monsters are not men.** Sauron, Durin's Bane, Gwaihir, Gollum, Shelob, the Watcher in the Water and Old Man Willow each open by saying what they are and what they're not, so keep those words first. Sauron and Durin's Bane have no clear form in the books, and their notes say which depiction was chosen.
- **The Dead are grey mist and shadow.** If the King of the Dead or the Barrow-wight comes out as a skeleton, a zombie or a green ghost, put the mist or the shadow and the cold eyes first.
- **Negative prompt**, for tools that take one, such as Stable Diffusion:

  ```
  photo, photorealistic, 3d render, CGI, anime, cartoon, chibi, film still, movie costume, actor likeness, same face, generic handsome face, text, letters, watermark, signature, border, frame, multiple people, extra fingers, deformed hands, modern clothing
  ```

  For the Nazgûl, add `visible face, skull, human face`. For the orcs, add `human, face paint, green skin`. For Sauron, Durin's Bane, Gwaihir, Shelob, the Watcher in the Water and Old Man Willow, add `human face, humanoid, person, woman`, and for Sauron `helmet, armour, spikes` as well. For the King of the Dead and the Barrow-wight, add `skeleton, skull, zombie, rotting flesh`, and for the King of the Dead `green glow` as well.

### Shared style block

Every prompt below ends with this:

> Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.

---

## The road to Rivendell (late September – October 3018)

### `frodo` — Frodo

> The books give the cleft chin, the bright eye and his being fairer than most hobbits. The rest is invented.

```
Square head-and-shoulders portrait of a hobbit who is fifty but looks thirty-three. A narrow oval face with fine, delicate features for a hobbit, a pale complexion, a small straight nose, a distinct cleft in his chin, large clear grey eyes, dark brown curls falling over his brow, slightly pointed ears, clean-shaven. A weary, haunted look behind a gentle face. A dark green hooded travel cloak; a thin silver chain vanishes under his collar. Three-quarter view, gazing past the viewer into the distance; warm firelight from the side. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

### `sam` — Sam

> Invented, apart from his being a gardener and stout.

```
Square head-and-shoulders portrait of a stout hobbit gardener in his late thirties. A broad, round, ruddy face with heavy cheeks, a short snub nose, small deep-set brown eyes under thick straight eyebrows, a wide stubborn mouth, a strong neck, short sandy-brown curls, slightly pointed ears, clean-shaven, sun-browned skin with a few freckles. A suspicious, protective frown. A heavy pack strap over his shoulder with a battered cooking pan tied to it, a brown cloak. Facing the viewer squarely, chin lowered; plain daylight. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

### `merry` — Merry

> Invented: the books don't describe his face, hair or clothes.

```
Square head-and-shoulders portrait of a confident hobbit gentleman in his mid-thirties from a riverside country of hedges and ferries. A squarish face with a strong straight nose, sharp hazel eyes, a lopsided knowing smile, a firm chin, wavy auburn-brown hair swept to one side, slightly pointed ears, clean-shaven, lightly tanned skin. A russet hooded cloak over a well-made blue waistcoat, a coil of rope over his shoulder. Chin raised, looking to the left as if checking the road ahead; cool morning light. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

### `pippin` — Pippin

> Invented: the books don't describe his face, hair or clothes.

```
Square head-and-shoulders portrait of the youngest of a group of hobbits, barely grown up. A soft round face with full cheeks, a button nose, a band of freckles across nose and cheeks, big round sky-blue eyes, a wide gap-toothed grin, a tousled mop of ginger-chestnut curls, slightly pointed ears, clean-shaven. A mustard-yellow waistcoat, a grey-green cloak, a half-eaten apple held up near his face. Head tilted, looking straight at the viewer with mischief; bright warm afternoon light. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

### `strider` — Strider

> The books give the shaggy dark hair flecked with grey, the pale stern face, the keen grey eyes, the green cloak and the pipe. The rest is invented, and Aragorn keeps the same features.

```
Square head-and-shoulders portrait of a weather-beaten wandering ranger who looks about forty. A long, gaunt, angular face with hollow cheeks, a prominent high-bridged hawk nose, a pale stern complexion lined by wind, deep-set keen grey eyes, a ragged short dark beard, shaggy dark hair flecked with grey hanging to his jaw. The hood of a heavy travel-stained dark green cloak half shadows his face; a long-stemmed pipe in his hand, a thin curl of smoke. Seated in the shadows of a firelit inn, seen from slightly below, lit only by low firelight from one side. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

### `glorfindel` — Glorfindel

> Elven, not human: long pointed ears, large luminous eyes, a faint light from within. The books give the golden hair and the white light.

```
Square head-and-shoulders portrait of an ancient elf-lord, unmistakably not human. Long, elegantly pointed elf ears rising through his hair; very large, luminous, almond-shaped eyes of pale gold with starlight in them, ancient beyond reckoning; high sharp cheekbones, a narrow fine jaw, a long straight nose, flawless ageless skin that glows faintly from within; long shining golden hair streaming in the wind. White and pale-gold garments, a white mantle. A white radiance shines through him as through a thin veil, brightest at his brow. Serene, fearless, otherworldly majesty. Front view, looking directly at the viewer; light radiating from the figure itself. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

### `witch-king` — The Witch-king

> The only Nazgûl with a crown.

```
Square head-and-shoulders portrait of the lord of nine undead wraiths: a towering figure in a vast black hooded mantle that pools and billows like smoke. Inside the deep hood there is no face at all, only darkness, with two pinpoints of cold pale light where eyes should be. A tall crown of tarnished steel with sharp spikes sits upon the hood, floating over a head unseen. A mailed hand raises a long thin knife whose blade glows faintly, cold and pale. Looming over the viewer, seen from below; cold pale light against deep shadow. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

### The eight Black Riders

> In the books, apart from their leader, the riders aren't told apart. Each prompt invents a trace of the king he once was, and a silhouette, pose and setting of his own.

#### `black-rider-1` — The first Black Rider

```
Square head-and-shoulders portrait of an undead wraith in a black hooded cloak, once a lord of a proud sea-kingdom of tall men. A tall, narrow, rigidly upright silhouette; a high, sharply peaked hood with crisp heavy folds; the cloak still rich, edged with faded silver thread. Inside the hood no face, only darkness. A thin tarnished silver circlet rings the outside of the hood. A black-gloved hand holds the hilt of a long straight sword against his chest. Haughty and motionless, staring down at the viewer; a pale moonlit sky behind him, cold silver moonlight. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

#### `black-rider-2` — The second Black Rider

```
Square head-and-shoulders portrait of an undead wraith in a black hooded cloak, once a king of the far eastern plains. A broad, low, hunched silhouette leaning forward like a hunter; a wide, rounded hood. Under the open cloak, old lacquered scale armour in dull black and oxblood, its plates cracked; a long tassel of braided black horsehair hangs from his shoulder. Inside the hood no face, only darkness, with a faint cold glint of eyes low in the shadow. A curved sabre held across his body. Seen from the side, creeping along a dark hedge-lined lane at dusk; dim grey-violet light. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

#### `black-rider-3` — The third Black Rider

```
Square head-and-shoulders portrait of an undead wraith in black, once a king of a hot southern land. Instead of a plain hood, his head is wound in layers of black cloth like a desert headdress, with a black veil hanging where a face should be; behind the veil, only darkness. Corroded gold chains and a tarnished gold collar plate lie on his black cloak, catching a dull gleam. A black-gloved hand rests on the hilt of a broad curved dagger. Very still, proud and cruel. Dry autumn grass and a low red sunset behind him; ember-red rim light. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

#### `black-rider-4` — The fourth Black Rider

```
Square head-and-shoulders portrait of an undead wraith in a black hooded cloak, once a sea-lord and admiral of a great island realm. The cloak is sodden and heavy, crusted white with old salt, its edges shredded into long ragged strips like a torn sail, dripping water. A corroded bronze brooch shaped like a ship's prow pins it at the breast. Inside the dripping hood no face, only darkness. Turned half away, as if watching a distant shore. River mist and the dark shape of a ferry landing behind; cold blue-grey mist light. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

#### `black-rider-5` — The fifth Black Rider

```
Square head-and-shoulders portrait of an undead wraith in a black hooded cloak, once a chieftain-king of wild northern hills. A massive, hulking silhouette; a shaggy black mantle trimmed with matted black fur over the hooded cloak, torn and clawed at the edges. A thick twisted bronze torc, green with age, around the neck of the hood. Inside the hood no face, only darkness, with two faint cold sparks of eyes. A heavy crude iron war-axe on his shoulder. Lunging aggressively toward the viewer; a bare windswept hilltop at night with a few stars, cold starlight. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

#### `black-rider-6` — The sixth Black Rider

```
Square head-and-shoulders portrait of an undead wraith in a black hooded cloak, once a sorcerer-priest who ruled a desert city. A smooth, deep, cowl-like hood falling in many layered folds like a monk's habit; long severe robes. A heavy iron chain of office across his chest with a round iron disc etched with worn, unreadable sigils. Inside the cowl no face, only darkness. Thin hands in black gauntlets with long pointed iron fingertips pressed together before him. Perfectly symmetrical front view, utterly still; a thin curl of grey smoke beside him, sickly pale green-grey light. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

#### `black-rider-7` — The seventh Black Rider

```
Square head-and-shoulders portrait of an undead wraith in a black hooded cloak, once a warrior-king who conquered with the sword. The cloak is battle-torn, slashed and patched, a broken arrow shaft still caught in its folds. Under the hood the dented, split rim of an ancient iron helm and a rusted mail coif frame only darkness where a face should be. A notched, heavy broadsword held upright before him, both mailed hands on the pommel. Brutal and impatient; a burning farmstead glowing far behind him, orange firelight on his outline. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

#### `black-rider-8` — The eighth Black Rider

```
Square head-and-shoulders portrait of an undead wraith in a black hooded cloak, once a young prince taken before he ever ruled. A slight, slender silhouette, smaller than the others; a loose, soft hood slipping back a little, yet still no face within, only darkness. Long, thin, pale skeletal fingers clutch the edge of the hood. In profile, head tilted and craned forward, sniffing the air like a hound on a scent. Dark woods with tree trunks and fallen leaves; faint cold moonlight through the trees. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

---

## Helm's Deep (early March 3019)

### `aragorn` — Aragorn

> The same man as Strider, with the same face, now coming into his kingship. If your bot supports it, use the Strider portrait as a character reference for this one only.

```
Square head-and-shoulders portrait of a tall, lordly man who looks about forty. A long, gaunt, angular face with hollow cheeks, a prominent high-bridged hawk nose, a pale stern complexion lined by wind, deep-set keen grey eyes, a short neatly trimmed dark beard, dark hair flecked with grey swept back from a high brow. A grey elven cloak clasped at the shoulder by a silver eagle brooch holding a clear green stone; a shirt of mail; the plain hilt of a long sword over his shoulder. Grave, resolute, kingly. Three-quarter view facing right, cold grey dawn light on his face. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

### `legolas` — Legolas

> Elven, not human. Invented: the books never describe his face or hair. Dark braided hair and green eyes keep him apart from Glorfindel and from the film.

```
Square head-and-shoulders portrait of a woodland elf, unmistakably not human. Long, slender, leaf-shaped pointed ears; very large, slightly upswept almond eyes of bright leaf-green that catch the light like a cat's; a narrow heart-shaped face, high angular cheekbones, a small pointed chin, flawless ageless pale skin with a faint inner glow; long dark brown hair with thin braids at the temples, a few small leaves woven in. Light, merry, faintly smiling, yet watchful. A grey-green elven cloak with a silver leaf-shaped brooch, a green and brown tunic, a longbow stave over his shoulder. Head turned sharply in profile as if hearing something far away; dappled green forest light. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

### `gimli` — Gimli

> Invented, apart from the axe and the mail.

```
Square head-and-shoulders portrait of a stocky dwarf warrior from a mountain kingdom. A broad, flat, weathered ruddy face, a large bulbous nose, a heavy jutting brow ridge, deep-set fierce black eyes under thick bristling brows, a long thick dark-brown beard in two heavy braids bound with bronze rings, a short thick neck, a steel cap with a nose guard. A shirt of fine ring-mail under a grey elven cloak, the haft of a broad axe over his shoulder. Proud, stubborn, fierce, warm-eyed. Low camera angle, facing the viewer head-on; warm lantern light. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

### `theoden` — Théoden

> The books give the braided white hair, the long white beard and the gold circlet with a white gem. The face is invented.

```
Square head-and-shoulders portrait of an old king, over seventy, of a fair-haired nation of horsemen, newly risen from a long sickness of the spirit. A long, gaunt, aristocratic face, deeply lined, sunken cheeks, high cheekbones, a long thin aquiline nose, piercing pale blue eyes rekindled under heavy white brows, age spots at the temples; long white hair in thick braids, a long white beard. A thin gold circlet set with a single white gem on his brow; a green cloak over mail, a white horse embroidered on green at his shoulder. Grieving yet defiant. Front view, upright and regal; golden late-afternoon light. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

### `eomer` — Éomer

> The books give his height, his youth, his fierceness and the white horsetail crest. The face is invented.

```
Square head-and-shoulders portrait of a fierce young marshal of horsemen, about twenty-seven. A broad, square, heavy-jawed face, a strong straight nose, intense blue eyes, a flushed ruddy complexion, a short reddish-blond beard, thick flaxen hair braided at the sides and spilling from under his helm, a small fresh cut on one cheekbone. A steel helm with a long white horsetail crest streaming behind, a bright shirt of mail, a green cloak. Mouth open in a battle shout. Three-quarter view from slightly below, the wind in his crest; stormy grey light. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

### `gamling` — Gamling

> Invented: the books say only that he is old.

```
Square head-and-shoulders portrait of an old but hale captain of horsemen, in his sixties. A craggy, leathery, deeply weathered face, a broken crooked nose, narrowed squinting eyes in a web of crow's feet, bushy grey brows, a grey beard split into two long braids, long grey hair tied back, a missing tooth showing in a wry half-smile. A dented steel helm and well-worn mail, a faded green cloak beaded with rain. Calm, steadfast, unshakable. Three-quarter view to the left, standing a night watch on a wall; cold wet torchlight. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

### `hama` — Háma

> Invented: the books describe only his office and his loyalty.

```
Square head-and-shoulders portrait of the doorwarden of a golden hall, captain of a king's guard, in his forties. A lean, long face, thin tight lips, narrow watchful pale green eyes, a pale old scar cutting through one eyebrow, a close-cropped fair beard, straight fair hair going grey, cut short at the neck. A polished steel helm, mail, a green cloak with a gold-embroidered border, a hand on the hilt of his sword. Dutiful, guarded, quietly brave. Perfectly upright front view, as if standing guard at a carved wooden door; warm golden hall light. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

### `erkenbrand` — Erkenbrand

> Invented: the books describe only his rank and his rescue at dawn.

```
Square head-and-shoulders portrait of a great lord of the western valleys of a nation of horsemen, master of a mountain fortress, in his fifties. A broad, heavy, weather-bronzed face, a wide flat nose, heavy-lidded hard grey eyes, a thick neck, a long drooping dark-blond moustache going grey with no beard, a deep battle scar across the chin, long greying hair. A heavy steel helm, battle-scarred mail, a dark green cloak. Grim and unbowed. Three-quarter view to the right, as if riding down from the hills; first light of dawn behind him. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

### `gandalf` — Gandalf

> As Gandalf the White, after his return. The books give the white hair and beard and the long bushy eyebrows. A grey cloak over white robes, and no tall pointed hat, which keeps him apart from the film's Gandalf the Grey.

```
Square head-and-shoulders portrait of an ancient wizard returned from death. A very old, deeply creased face, a long hooked nose, deep-set piercing eyes under enormous long bushy white eyebrows that jut out like eaves, laugh lines at the corners of the eyes, a stern mouth with hidden mirth; long white hair and a long white beard. Gleaming white robes, a worn grey cloak thrown over them, a white staff. A faint white radiance about his head. Three-quarter view, eyes turned sharply on the viewer; bright white light. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

### `saruman` — Saruman

> The books give the long face, the high forehead, the dark eyes, the beard with black about the lips and ears, and the robes of many colours. The rest is invented.

```
Square head-and-shoulders portrait of a tall, ancient wizard who has turned to treachery. A long narrow face, a high domed forehead, smooth pale skin oddly unlined for his age, deep dark unreadable eyes, thin lips, a long sharp nose; white hair and a long, well-groomed white beard with strands of black still showing about the lips and ears. Robes that look white but shimmer with changing colours like oil on water. A tall staff. A grave, kindly-seeming, persuasive expression with something cold beneath. Front view, slightly from below, as if speaking from a high balcony; cool light. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

---

## Rohan and the Ents (30 February – early March 3019)

> Everyone else in this scenario already has a portrait: Merry and Pippin from the road to Rivendell, and the rest from Helm's Deep.

### `treebeard` — Treebeard

> The books give his great height, the tall head with hardly any neck, the hide like grey and green bark, the long face, the sweeping grey beard that is twiggy at the roots and mossy at the ends, and the deep brown eyes lit with green. The rest is invented.

```
Square head-and-shoulders portrait of an ancient giant herdsman of the forest, unmistakably neither a man nor a tree but something of both. A tall, long head set on his shoulders with hardly any neck; a long, solemn, deeply furrowed face; a broad knobbly nose like a burr on an old trunk; a hide that may be skin or bark, smooth and brown about the cheeks, ridged and grey-green elsewhere and spotted with pale lichen; a great sweeping grey beard, bushy and twig-like near the face, thinning into soft moss at its ends. Very deep, slow brown eyes with a green light in them, patient and searching, full of long memory, with a glint of dry humour. Seen from far below, as if by someone very small, his face bent down out of the boughs in thought; green-gold sunlight falling through leaves. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

### `grima` — Gríma

> The books give the wizened frame, the pale, clever face and the heavy-lidded eyes, and his seat on the steps below the king's chair. The rest is invented: the thin beard, the brown hair and the plum robe keep him apart from the film's.

```
Square head-and-shoulders portrait of a king's counsellor who secretly serves another master, a wizened, shrunken man in late middle age. A narrow, pinched face with a pale, waxy complexion that seldom sees the sun, a high clever forehead, a long thin slightly hooked nose, hollow cheeks, a small tight mouth with thin lips, a thin grey-streaked beard trimmed close along the jaw, sparse ash-brown hair combed flat over the crown. Heavy-lidded, half-closed eyes of a pale washed-out hazel, sly and watchful. A dark plum-coloured robe trimmed with dull fur, a heavy gold chain of office, ink-stained fingers at his chin. Hunched forward and seated low, as if on the steps below a throne, glancing sideways and up at the viewer; dim smoky hall light from a single torch, a cold rim of light on his cheek. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

---

## The War of the Ring (from 23 September 3018)

> The 26 characters who also appear in a slice keep their portrait: the four hobbits, Aragorn, Glorfindel, Legolas, Gimli, Treebeard, Théoden, Éomer, Erkenbrand, Gamling, Háma, Saruman, Gríma, Gandalf, the Witch-king and the eight Black Riders (Khamûl has an alternative under Mordor). The other 50 follow, by faction in the order of the [cast](war-of-the-ring/cast.md).

### The Shire

#### `paladin-took` — Paladin Took

> Invented: the books give only his office as Thain and his stand in the Tookland against Saruman's ruffians. His son Pippin's button nose, freckles and blue eyes give him a family likeness.

```
Square head-and-shoulders portrait of the elderly head of a great old hobbit family, chief of his small country's muster, about eighty-five but hale. A broad, heavy, weathered face with soft jowls, a small button nose, faded freckles across his cheeks, round pale-blue eyes under bushy grizzled brows, thick grizzled curls that were once ginger, slightly pointed ears, clean-shaven. A long dark-green coat with brass buttons, a knitted brown scarf, a short hunting bow held upright in one hand. Stubborn, shrewd and unafraid, lips pressed tight. Standing at a wooden gate in a tall hedge, chin up, three-quarter view to the left; the pale low sun of a frosty autumn morning, his breath faintly misting. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

### The Dúnedain of the North

#### `halbarad` — Halbarad

> The books give the grey cloak, the Rangers' silver brooch shaped like a rayed star and the furled standard he carried to Aragorn. The rest is invented.

```
Square head-and-shoulders portrait of a grim ranger of a hidden northern people of tall men, kinsman of their chieftain, in his fifties. A broad, square, heavy-boned face, a nose once broken and set slightly crooked, deep-set storm-grey eyes, wind-darkened skin with deep lines across the brow, a thick dark beard cut short and streaked with grey, dark hair cropped close. A dark-grey hooded cloak with the hood thrown back, a silver brooch shaped like a rayed star at his left shoulder, mail beneath. He holds a tall staff bearing a dark banner furled tight and tied with many cords. Loyal and stern, with a shadow of foreboding. Front view from slightly below, rain beading on his face; wet grey dusk over a wide empty moor. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

### Rivendell

#### `elrond` — Elrond

> Elven, not human. The books give the ageless face that carries long memory, the dark hair, the silver circlet, the grey eyes with starlight in them, the look of both an old king and a warrior in his strength, and his ring, gold with a great blue stone. The rest is invented, and Arwen and his sons share his brow and eyes.

```
Square head-and-shoulders portrait of a great elf-lord and loremaster, unmistakably not human. Long pointed elf ears; very large, luminous grey eyes with starlight in them; a long oval face with a broad, smooth, high brow, level dark brows, a straight fine nose, a wide firm mouth and a strong square chin; flawless skin of no age at all, yet heavy with the memory of long ages of joy and grief; dark hair, nearly black, falling past his shoulders, a thin silver circlet on his brow. Robes of deep midnight blue with silver thread at the collar. One hand raised near his chin, on one finger a gold ring with a great blue stone. The dignity of an ancient king with the vigour of a warrior at his height. Seated in a tall carved chair, seen from slightly below; soft golden lamplight in a hall at evening. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

#### `elladan` — Elladan

> Elven, not human. The twins are so alike that few can tell them apart, so Elladan and Elrohir have one face, with their father's brow and grey eyes. The books give the dark hair, the grey eyes, the bright mail and the silver-grey cloaks. The rest is invented, and gear, pose, light and mood tell them apart: Elladan is the still one, with a spear, by moonlight.

```
Square head-and-shoulders portrait of a young-seeming elf warrior, son of an elf-lord, unmistakably not human. Long pointed elf ears; very large, luminous grey eyes with a cold starlit gleam; a lean, long face with a broad smooth brow, high sharp cheekbones, faintly hollow cheeks, level dark brows, a straight fine nose and a firm narrow jaw; flawless ageless pale skin; long dark hair worn loose, held back from his brow by a thin silver clasp. Bright, close-fitting mail under a silver-grey cloak, the shaft of a long ash-wood spear held upright beside his face. Grim, still and patient, a hunter waiting. Three-quarter view to the left, eyes turned on the viewer; cold blue moonlight falling through bare trees. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

#### `elrohir` — Elrohir

> Elladan's twin, with the same face, told apart by the bow, the braid, the light on snow and his anger. If your bot supports it, use the Elladan portrait as a character reference for this one only.

```
Square head-and-shoulders portrait of a young-seeming elf warrior, son of an elf-lord, unmistakably not human. Long pointed elf ears; very large, luminous grey eyes with a cold starlit gleam; a lean, long face with a broad smooth brow, high sharp cheekbones, faintly hollow cheeks, level dark brows, a straight fine nose and a firm narrow jaw; flawless ageless pale skin; long dark hair drawn back tight in a single warrior's braid. Bright, close-fitting mail under a silver-grey cloak thrown back over one shoulder, a curved elven longbow held across his chest with an arrow on the string. A flash of fierce, barely held anger, nostrils flared. Three-quarter view to the right, seen from slightly above; harsh white winter sunlight glaring off snow. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

#### `arwen` — Arwen

> Elven, not human. The books give her likeness to her father, the dark hair, the grey eyes with starlight in them, the clear, flawless face, the cap of silver lace set with small white gems, the plain soft grey gown and the girdle of silver leaves. The rest is invented. The lace cap and the plain grey gown keep her apart from the film's.

```
Square head-and-shoulders portrait of a young-seeming elf-princess of great age, unmistakably not human. Long, delicate pointed elf ears; very large, luminous grey eyes with points of starlight in them; her father's oval face made finer and gentler, with the same broad smooth brow, level dark brows and straight fine nose, a small firm chin, a clear, flawless pale face; long dark hair with no trace of grey, under a close cap of fine silver lace netted with tiny glittering white gems. A plain soft grey gown, a girdle of small silver leaves at her waist. Queenly, thoughtful and knowing, with a quiet sorrow. Head turned in three-quarter view to the left, looking past the viewer; on an open balcony in deep blue twilight, a single bright evening star behind her. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

#### `bilbo` — Bilbo

> Invented, apart from his great age, which shows now that he has given up the Ring, and his writing in Rivendell.

```
Square head-and-shoulders portrait of a very old hobbit, past a hundred and twenty, whose years have caught up with him at last. A small, round, deeply wrinkled face like a winter apple, soft sagging cheeks, a short broad upturned nose, bright dark-brown eyes full of mischief in nests of wrinkles, a few wispy white curls on a mostly bald crown, slightly pointed ears, clean-shaven. A loose soft grey coat of elvish make over an old faded yellow waistcoat with brass buttons, a quill pen in his ink-stained fingers. Fond and absent-minded, yet suddenly sharp. Seen from slightly above, looking up from a desk piled with papers and maps; soft grey daylight from a tall window. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

#### `gildor` — Gildor Inglorion

> Elven, not human. Invented: the books say only that he is of the house of Finrod and an exile who wanders. He isn't in the films.

```
Square head-and-shoulders portrait of a wandering high elf, an exile far from his home over the sea, unmistakably not human. Long, swept-back pointed elf ears; very large, luminous almond eyes of deep violet-blue like the sky just after sunset; a wide, open face with a broad brow, round high cheekbones, a short straight nose, a wide quiet mouth and a faint dusting of freckles across the cheekbones; flawless ageless skin with a soft inner shimmer; long dark copper-red hair tied loosely at the nape. A grey-green hooded travel cloak with the hood pushed back, a slender silver chain at his throat. Grave and courteous, faintly amused, with an ancient sadness. In profile, face tilted up toward the sky; cool starlight through dark beech leaves at night, a faint shimmer on his hair. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

### Lindon

#### `cirdan` — Círdan

> Elven, not human. The books give his great height, his age, his long grey beard and his star-bright eyes: an elf with a beard and signs of age, which sets him apart from every other elf here. The rest is invented.

```
Square head-and-shoulders portrait of the most ancient of elves, a lord of shipwrights at the edge of the sea, unmistakably not human. Long pointed elf ears rising through grey hair; very large, luminous sea-grey eyes, star-bright and piercing, the only young thing in his face; a very long, narrow face, grey and ancient, fine lines at the eyes and across the high brow, a long thin nose, and, rarely for an elf, a long flowing grey beard; long straight grey hair. A sea-grey mantle with a silver clasp shaped like a small ship, a plain grey robe beneath. Calm, patient and far-seeing. Very tall, looking down at the viewer from above; pale silver light of sea mist over a harbour in early morning, the faint shapes of white ships behind. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

### Lórien

#### `galadriel` — Galadriel

> Elven, not human. The books give her height, the deep gold hair, the white garments, the grave, ageless face whose years show only deep in her eyes, and her ring with its white stone. The rest is invented: the braided, darker gold hair and the light rising from the water below keep her apart from the film's.

```
Square head-and-shoulders portrait of the mightiest elf-queen of a hidden golden wood, very tall, unmistakably not human. Long pointed elf ears; very large, luminous deep grey-green eyes like still forest pools, holding unfathomable memory; a long, strong face with a high broad brow, a strong straight nose, wide cheekbones and a full mouth set gravely; flawless ageless skin; heavy hair of deep, dark gold, braided and wound about her head like a crown, long strands falling loose. A plain white gown. On one hand, raised to her breast, a ring gleaming gold and silver at once, with a small white stone that twinkles like a star. Grave and beautiful, kind and terrible at once. Bending her head to look down at the viewer, as if over a basin of water; her face lit from below by rippling silver light reflected off the water, a starlit night behind. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

#### `celeborn` — Celeborn

> Elven, not human. The books give his height, his long, bright silver hair, the grave, ageless face and the white he wears in Lórien. The rest is invented, and the mail and spear are for his crossing of Anduin to throw down Dol Guldur.

```
Square head-and-shoulders portrait of an ancient elf-lord, lord of a hidden golden wood, very tall, unmistakably not human. Long pointed elf ears; very large, luminous pale silver-grey eyes, keen and profound; a lean, long-jawed face, a high-bridged, slightly aquiline nose, deep-set eyes under straight silver brows, high cheekbones, a thin firm mouth; flawless ageless skin; long, straight, shining silver hair falling far down his back. A white surcoat over fine silver-grey mail, a white cloak, the long shaft of a spear over his shoulder. Wise, reserved and stern. Three-quarter view to the right, standing at a river's edge; the pale silver light of a cloudy dawn over wide grey water. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

### The Woodland Realm

#### `thranduil` — Thranduil

> Elven, not human. The books give the golden hair, the crown of berries and red leaves he wears in autumn and the staff of carved oak. The rest is invented: the dark honey-gold hair cut at the shoulders and the low wreath keep him apart from the film's.

```
Square head-and-shoulders portrait of the king of the wood-elves of a great dark forest, unmistakably not human. Long, sharply pointed elf ears; very large, luminous hazel eyes flecked with gold, heavy-lidded and proud; a broad face with wide cheekbones, a strong arched nose, a square jaw, full lips and thick dark-gold brows; flawless ageless skin; dark honey-gold hair cut at the shoulders, crowned with a low wreath of red rowan berries and red autumn leaves. A robe of deep forest green and russet under a brown-gold mantle, a tall staff of carved oak in his hand. Proud and wary, generous to friends and hard on strangers. Seated, front view, chin lifted; warm flickering torchlight in a vast cavern hall of carved stone pillars. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

### The Beornings

#### `grimbeorn` — Grimbeorn

> Invented: the books give only his name, that he is old, and that he rules many sturdy men who keep the passes safe from orcs and wolves. His great size and once-black hair and beard come from his father Beorn in *The Hobbit*.

```
Square head-and-shoulders portrait of a huge old chieftain of a folk of bear-like men who guard the mountain passes, said to take a bear's shape like his father before him. A massive head and a broad, heavy face, a wide flat nose, small fierce dark-brown eyes deep under a heavy shelf of brow, a thick beard and wild mane of black hair gone iron-grey, a great bull neck, enormous bare shoulders and arms corded with muscle, a rough undyed woollen tunic, a bearskin over one shoulder. Gruff, wary and unsmiling, with a bear's stillness. Front view, seen from below as if he towers over the viewer; clear cold light of a high mountain pass under a pale sky. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

### Erebor

#### `dain` — Dáin Ironfoot

> Invented, apart from his great age and his death before the Gate of Erebor. A white beard keeps him apart from the film's red-bearded Dáin. Thorin Stonehelm shares his features.

```
Square head-and-shoulders portrait of a very old dwarf-king, past two hundred and fifty years and still mighty. A long, heavy-boned face lined deep like weathered stone, a long straight nose like a ridge of rock, deep-set steel-grey eyes under jutting white brows, a great snow-white beard forked in two and bound with iron rings, white hair drawn back. An ancient iron crown set with dark red stones, a heavy coat of old mail, shoulder-plates of blackened steel, the haft of a great two-handed mattock resting against his shoulder. Stern, unbending, weary but unafraid. Front view, seated, both hands folded on the haft; deep red glow of a forge below and to one side. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

#### `thorin-stonehelm` — Thorin Stonehelm

> Invented, apart from his being Dáin's son and heir. The stone-grey helm nods to his name. He has his father's features, younger and unlined.

```
Square head-and-shoulders portrait of a dwarf lord in his prime, heir to a mountain kingdom. His father's long, heavy-boned face, long straight nose like a ridge of rock and deep-set steel-grey eyes, but unlined and harder; a short square-cut black beard, black hair in one thick braid down his back. A smooth, plain helm of stone-grey steel with broad cheek-guards, close-linked mail, a dark-blue cloak with a heavy silver clasp. Resolute and guarded, jaw set. Three-quarter view to the left, chin lowered, looking up from under the helm's brim; cold blue-white lamplight in a vast hall of carved stone. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

### Dale

#### `brand` — King Brand

> Invented: the books give only his descent from Bard the Bowman, his rule over Dale and his death in the battle there. His son Bard II shares his features.

```
Square head-and-shoulders portrait of an ageing king of a rebuilt town of men beneath a lonely mountain, in his sixties. A long, horse-like face with a long jaw, a high bony nose, deep-set dark eyes under heavy black brows gone grey, a careworn furrow between the brows, a short grey beard, long iron-grey hair. A plain gold circlet, a heavy fur-lined mantle of deep blue over mail. Dignified, dutiful and tired. Three-quarter view to the right, standing on a town wall; the low gold of a winter sunset across a frozen lake, a few snowflakes falling. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

#### `bard` — Bard II

> Invented: the books give only his name, his father and his reign after the war. He has his father's features, and the black-fletched arrows recall the black arrow of his forebear, Bard the Bowman.

```
Square head-and-shoulders portrait of a king's son and archer of a town of men in the north, about thirty. His father's long jaw, high bony nose and deep-set dark eyes in a leaner, younger face, heavy black brows, black hair cut short, a short black beard, a thin white scar along his jaw. A leather jerkin over mail, a grey-blue cloak, a longbow of black yew over his shoulder and a quiver of black-fletched arrows. Steady and watchful, his eyes narrowed like an archer's. In profile, looking far off across the water; the cold blue light just before dawn on a town wall, mist on a lake below. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

### Fangorn

#### `quickbeam` — Quickbeam

> Neither a man nor a tree. The books give his height and youth among the Ents, the smooth, shining skin, the reddish lips, the grey-green hair, his swaying like a slender tree and his love of rowans. The rest is invented.

```
Square head-and-shoulders portrait of a young forest giant, a herdsman of trees, unmistakably neither a man nor a tree but something of both. Very tall and slender, a long smooth oval face on a long, supple neck, his whole height leaning and swaying like a sapling in a breeze; smooth, glossy grey-brown skin like the bark of a young rowan; quick, bright hazel-green eyes; reddish lips; long hair of fine grey-green twigs and narrow leaves, small clusters of red rowan berries caught in it. Quick and lively, eager to speak, with grief for felled trees behind his eyes. Head tilted sideways and bent down toward the viewer; warm red-gold autumn light among rowan trees heavy with berries. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

### Rohan

#### `theodred` — Théodred

> Invented: the books give only his rank and his death at the Fords of Isen. He has his father Théoden's long face, thin high nose and pale blue eyes.

```
Square head-and-shoulders portrait of the only son of an old king of horsemen, a marshal in his prime, about forty. His father's long face, high cheekbones and long thin aquiline nose, but fuller and weathered by years in the saddle; pale blue eyes; long golden hair in a single thick braid down his back; a short golden beard. Bare-headed, rain running down his face, a dented steel helm under his arm, mail, a sodden green cloak. Weary, steadfast and grave. Three-quarter view to the left, looking back over his shoulder toward a river; grey rain light at a wide stony ford. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

#### `eowyn` — Éowyn

> The books give her height and slenderness, the long golden hair, the white robe with a silver girdle and her grave, stern look. The rest is invented, with her brother Éomer's blue eyes and straight nose. The silver fillet and her cold, proud stillness keep her apart from the film's.

```
Square head-and-shoulders portrait of a king's niece of a fair-haired nation of horsemen, about twenty-four, tall and slender. A long, slender face with high cheekbones, a strong straight nose, a firm chin, intense blue eyes with a cold light in them, a fair complexion; very long golden hair falling loose down her back, held back from her brow by a thin silver fillet. A white robe with a silver girdle. Grave and proud, steel beneath her stillness, a hidden despair. Standing very straight beside a carved pillar, chin raised, eyes turned aside from the viewer; cold white light from a high open doorway, a chill wind lifting her hair. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

#### `elfhelm` — Elfhelm

> Invented: the books give only his rank and the riders he leads at the Fords of Isen and on the Pelennor.

```
Square head-and-shoulders portrait of a marshal of horsemen in his late forties, a cautious, clever captain. A lean, fox-like face, a sharp narrow nose, quick amber-brown eyes, sandy-red hair cut short at the neck, a close-trimmed red beard, freckled, weathered skin, a small white scar at the corner of his mouth. A plain steel cap, a coat of leather and mail, a dark green cloak, a spear-shaft at his shoulder. Alert and calculating, listening. In profile, leaning forward as if peering between trees; the faint grey light before dawn in a dark pine forest. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

#### `grimbold` — Grimbold

> Invented: the books give only his commands, of Théodred's men at the Fords of Isen and of a wing on the Pelennor.

```
Square head-and-shoulders portrait of a big, plain-spoken captain of horsemen from the western valleys, in his fifties. A wide, flat-cheeked, weather-reddened face, a blunt snub nose, small bright pale-blue eyes under straw-coloured brows, a huge bushy straw-coloured beard, long hair in one thick plait, a pale burn scar down one side of his neck. A round steel helm with a nose bar, scale mail, a green cloak. Blunt, hearty and loyal, a broad fierce grin. Front view at eye level; windy noon light, scudding clouds, spray from rushing water behind him. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

#### `dunhere` — Dúnhere

> Invented: the books give only that he is lord of Harrowdale and leads its men.

```
Square head-and-shoulders portrait of the lord of a high mountain valley in a nation of horsemen, in his late fifties. A gaunt, hollow-eyed face, a long chin, a long narrow nose, deep-set dark grey eyes, wind-chapped cheeks, a grey-blond beard trimmed to a point, long greying hair tied back with a leather thong. A fur-collared green cloak over mail, a long hunting spear. Quiet, dour and steadfast. Three-quarter view to the left, looking up at the cliffs above; cold blue mountain shadow, the last red sunlight on the peaks behind him. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

### The Drúedain

#### `ghan-buri-ghan` — Ghân-buri-Ghân

> The books give the squat, gnarled shape like an old stone, the thin beard like moss on a lumpy chin, the short legs and thick arms, the grass about his waist and his likeness to the old stone figures of his people. The rest is invented. He isn't in the films.

```
Square head-and-shoulders portrait of the headman of a strange, ancient woodland people, squat and thick-set, not like other men. A big, round, lumpy head; a face rough and pitted like a weathered boulder, a heavy overhanging brow, a broad flat nose, small deep-set dark eyes that glint with shrewdness, wide thick lips, a few wisps of beard like dead moss on a knobbly chin; brown-grey leathery skin; short, thick limbs and fat round arms. Bare-chested, a girdle of woven grass, a string of carved wooden beads. Wary, wise and blunt. Crouched low, peering up at the viewer with his head on one side; deep green gloom of an old forest, one shaft of grey light. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

### Gondor

#### `denethor` — Denethor

> The books give the proud, fine-boned face, the ivory skin, the long curved nose, the deep dark eyes and the white rod tipped with gold, and Pippin sees Aragorn in him more than Boromir. The rest is invented, and the globe in his lap is the seeing-stone he keeps secret. His sons share his brow and nose.

```
Square head-and-shoulders portrait of the old ruling steward of a great stone city of the south, almost ninety yet unbowed. A long, proud face with fine strong bones, smooth ivory-pale skin, a long nose with a proud curve, deep-set dark eyes, a high brow, a thin hard mouth, clean-shaven, iron-grey hair cut short. Black robes with a high collar edged in silver, a white staff of office tipped with gold across his knees, and in his lap, half hidden by his long hands, a dark glass globe with a faint ember of red fire deep inside. Proud, shrewd, bitter and despairing. Seated, head bent, eyes raised suddenly to the viewer; cold pale shafts of light from high windows in a bare stone hall, a dull red glint on his hands. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

#### `boromir` — Boromir

> The books give the handsome, noble face, the dark hair cut at the shoulders, the grey eyes, the proud, stern look, the rich fur-lined cloak stained by travel, the silver collar with one white stone and the great horn with its silver. The rest is invented: dark hair and no beard keep him apart from the film's.

```
Square head-and-shoulders portrait of a tall, strong captain of a great southern city, about forty, heir to its ruling steward. A handsome, noble face with a high brow, a high-bridged nose with a slight curve, wide strong cheekbones, a proud full mouth and a strong chin, clean-shaven; grey eyes under dark brows; dark hair cut level at the shoulders. A rich tunic of deep blue-black and a fur-lined cloak, mud-stained and worn from months on the road, a silver collar with one white gem, a great war-horn banded with silver at its ends hanging from a baldric. Proud, stern and confident, with restless ambition. Three-quarter view to the right, chin raised; clear bright morning sunlight on an open porch. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

#### `faramir` — Faramir

> The books give his likeness to his brother, his grave and gentle bearing and the green and brown of the Rangers of Ithilien. The rest is invented: his brother's dark hair and a clean-shaven face keep him apart from the film's.

```
Square head-and-shoulders portrait of a ranger-captain of a great southern city, about thirty-five, younger brother of its heir. A thinner, finer face than his father's or brother's, with the same high brow and a gentler version of the long curved nose; thoughtful grey eyes; dark hair to the collar, clean-shaven. A green hood thrown back, a jerkin of mottled green and brown, green gauntlets, a longbow over his shoulder. Grave, gentle and wise, with a captain's quiet command. Three-quarter view to the left, half turned toward the viewer; red-gold sunset light pouring through a falling veil of water behind him, in a chamber hewn in the rock. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

#### `imrahil` — Imrahil

> The books give his elven blood, which Legolas sees in him, and the ship and silver swan of his house, and his men are dark-haired and grey-eyed. The rest is invented, and his ears stay round: he is a man.

```
Square head-and-shoulders portrait of a prince of a coastal city of tall men, in his fifties, a man with a trace of elven blood in his line. A long, finely boned face of unusual beauty, younger-looking than his years, a high clear brow, a straight narrow nose, very bright sea-grey eyes, dark hair with grey at the temples worn to the shoulders, a short dark beard trimmed close; round human ears. Bright steel armour, a sea-blue mantle, a silver swan with spread wings on his breast. Courteous, calm and valiant. Three-quarter view to the right, the sea wind in his hair; bright sunlight glittering off waves. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

#### `forlong` — Forlong

> The books give his age, his great girth and the battle-axes his men carry. The rest is invented.

```
Square head-and-shoulders portrait of an old, enormously fat lord of a land of flowering vales, still mighty in his old age. A massive round face with heavy chins, a fleshy red nose, small twinkling black eyes almost lost in the fat of his cheeks, a bristling grey moustache and short grey beard, grey hair cropped short. A steel breastplate straining over his bulk, a brown cloak, the head of a great battle-axe resting on his shoulder. Jovial, bluff and fearless. Front view, chin raised, laughing; hazy warm late-afternoon light among flowering orchard trees. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

#### `dervorin` — Dervorin

> Invented: the books give only that he is the son of the lord of the Ringló Vale and leads its men.

```
Square head-and-shoulders portrait of a lord's son from a green river valley of a great southern realm, about twenty-five, earnest and untried. A long, narrow, youthful face, a long thin nose, wide-set brown eyes, a wide mouth, curly black hair, a sparse first beard along the jaw, olive skin. A leather jerkin set with steel plates, a dark-green cloak, a spear. Eager and anxious to prove himself. Seen from slightly above, looking up and to the right; pale early-morning mist rising over a river ford. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

#### `duinhir` — Duinhir

> Invented: the books give only his height, his two sons and the bowmen he leads out of the Blackroot Vale.

```
Square head-and-shoulders portrait of a tall lord of a dark mountain valley, leader of its bowmen, in his fifties. A long, dark, weather-darkened face, a long straight nose, black brows that meet above it, deep black eyes, high gaunt cheekbones, black hair streaked with grey and braided at the back, a short black beard. A hooded cloak of dark green and black, a leather bracer on his forearm, a great longbow taller than a man. Silent, hard and proud. In profile, facing left, an arrow held loosely near his cheek; deep shadow of a dark valley, one thin shaft of light falling across his face. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

#### `golasgil` — Golasgil

> Invented: the books give only that he is lord of Anfalas, by the sea, and leads its men to the City.

```
Square head-and-shoulders portrait of the lord of a long coastal land of beaches and dunes, in his sixties. A wide, triangular face, broad at the cheekbones and narrowing to a small pointed chin, sun-browned and salt-weathered, a short upturned nose, pale grey-blue eyes in deep creases from squinting into the glare, a short white beard, close-cropped white hair, large ears. A plain steel cap, a quilted coat, a sea-green cloak pinned with a bronze brooch. Practical, patient and a little weary. Front view, turned slightly to the left, the wind tugging at his cloak; low evening sun over a long empty beach. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

#### `hirluin` — Hirluin

> The books give his name, Hirluin the Fair, and his green-clad men from the Green Hills. The rest is invented.

```
Square head-and-shoulders portrait of a young lord of a country of green hills near the sea, strikingly handsome, about thirty. An open, finely made face, a straight nose, wide-set clear hazel eyes, a ready warm smile, clean-shaven, wavy light-brown hair to his shoulders, a few freckles. A green cloak and a green surcoat over bright mail, a sprig of white flowers pinned at his breast. Gallant, cheerful and generous. Three-quarter view to the right, slightly from below; fresh, clear spring morning light on green hills. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

#### `angbor` — Angbor

> Invented: the books give only his lordship of Lamedon and his standing his ground, alone of his men, when the Dead came.

```
Square head-and-shoulders portrait of a fearless lord of a southern hill country, in his fifties, a man who stands his ground alone. A square, granite-hard face, a heavy brow, a nose broken flat, steady dark eyes that do not blink, a short iron-grey beard, a bald crown with grey hair at the sides. Battered plate and mail, a dark-red cloak, a drawn sword held upright before him. Grim and unshaken. Front view at eye level, facing the viewer squarely; darkness all around, his face lit by a cold, pale grey ghost-light coming toward him. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

### The Dead of Dunharrow

#### `king-of-the-dead` — The King of the Dead

> Not a living man. The books give little: the Dead are a grey host, faint as mist, men of the mountains who broke their oath to Isildur. The rest is invented: grey mist rather than green light, and no skull, keep him apart from the film's.

```
Square head-and-shoulders portrait of the ghost of an ancient mountain king who broke his oath, not a skeleton, a zombie or a glowing green spectre: a tall, grey, half-transparent shape like mist given form, his edges fraying into the dark. A long, gaunt, bearded face of a people of the mountains from before the kingdoms, faint and fading as if seen through fog, hollow eyes with two pale points of light far back in them; a heavy crown of dark, rough-hammered bronze, a ragged mantle of mist, the broken shaft of an old spear. Ancient despair and a cold, waiting pride. Looming over the viewer, seen from below; a starless black night, the only light his own cold grey pallor, a great round black stone half buried in a hill behind him. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

### Isengard

#### `ugluk` — Uglúk

> An orc, not a man. The books give a big black orc of a breed made for strength, and the white hand and white S-rune his breed bears on shield and helm. The rest is invented: no white hand painted on his face, which keeps him apart from the film's.

```
Square head-and-shoulders portrait of a brutal orc-captain of a large breed made for strength, not a man and not a green monster. Big and black-skinned, a broad, flat, brutish face, a wide lipless mouth full of uneven yellow fangs, a flat splayed nose, small fierce yellow eyes deep under a thick ridged brow, coarse black hair, a thick neck, huge shoulders and long arms. An iron helm with a rune like an S in white metal on its front, a black shield bearing a small white hand, a short, wide-bladed sword. Domineering and contemptuous, shouting orders. Three-quarter view to the left, leaning forward; flat grey light of an overcast day on open grassland. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

### Mordor

#### `sauron` — Sauron

> Not a man. In 3018 the books show him only as the Eye: lidless, rimmed with fire, cat-yellow, with a black slit for a pupil. Gollum speaks of the Black Hand with four fingers, and the *Letters* give him a man's shape of more than human size. This portrait joins them, and has no armour or spiked helm, which keeps him apart from the film's.

```
Square head-and-shoulders portrait of a dark lord of terrible power, not a man in armour and not a hooded wraith: a shape of more than human size whose face cannot be made out, lost in a black haze that shimmers like the air above a furnace. Out of the haze stare two great lidless eyes rimmed with fire, glazed cat-yellow, each with a black slit of a pupil that opens onto emptiness. A black hand raised before him with only four fingers, the stump of the fifth plain, heat rippling around it. No helm, no crown, no armour, no spikes. Patient, watchful, immeasurable malice. Front view, very close, the eyes fixed on the viewer; the only light the fire rimming the eyes and a deep red glow far below in the dark. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

#### `black-rider-1` — Khamûl

> In the War, the first Black Rider is named: Khamûl the Easterling, who held Dol Guldur. A portrait belongs to an id and is shared by every scenario, so his is the road to Rivendell's, whose prompt was written before he was named and shows a lord of a sea-kingdom. To give him an Easterling's look, regenerate it from this alternative; it then replaces him in every scenario.

```
Square head-and-shoulders portrait of an undead wraith in a black hooded cloak, once a king of the far east, second only to the lord of the wraiths. A tall, gaunt silhouette stooping low from the saddle toward the viewer; a long, deep hood whose lining is faded indigo silk stitched with tarnished gold in angular eastern patterns; the cloak clasped high at the throat with a carved clasp of black horn. Inside the hood no face, only darkness. A black-gauntleted hand rests on the saddle-bow. Bending down as if to question someone at a small round door; warm yellow lamplight spilling from the doorway below lights the inside of the hood and finds nothing there, the dusk sky deep blue behind him. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

#### `mouth-of-sauron` — The Mouth of Sauron

> The books give the black robes, the tall black helm, his being a living man of the Black Númenóreans and not a wraith, and his mocking laughter. The face is invented: a whole human face with a thin, mocking mouth keeps him apart from the film's.

```
Square head-and-shoulders portrait of the herald and lieutenant of a dark tower, a living man of an ancient fallen race of sea-kings, very tall, who has served evil so long he has forgotten his own name. A long, gaunt face pale as tallow, high hollow cheekbones, a long thin nose, a wide thin-lipped mouth curled in a mocking smile, cold heavy-lidded dark eyes full of contempt, clean-shaven. Black robes, a tall black helm with long cheek-plates framing his face, a ring of black iron on a long white finger. Insolent and sneering, about to laugh. Seen from below as if he sits on a horse, looking down his nose at the viewer; ash-grey air and a dull red glow behind a great black gate. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

#### `gothmog` — Gothmog

> Invented: the books give only his rank as lieutenant of Morgul. What he is isn't told: here he's a man, which keeps him apart from the film's orc.

```
Square head-and-shoulders portrait of the grim lieutenant of a haunted city of the dead moon, captain of its host, a man hardened by long service to the undead. A heavy, square, sallow face, a shaven skull, a broad flattened nose, small pale colourless eyes, a wide thin cruel mouth, a black beard in a single tight braid, old pale scars across both cheeks. Black plate armour, a black surcoat bearing the badge of a white moon marred by a skull-like face, a heavy mace on his shoulder. Cold, efficient and merciless. In profile, facing right, head turned slightly toward the viewer; sickly pale greenish-white light from a city's walls behind him. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

#### `shagrat` — Shagrat

> An orc, not a man. The books give his size and his arms, so long they touch the ground when he runs bent over. The rest is invented.

```
Square head-and-shoulders portrait of the orc-captain of a watchtower on a high pass, big and powerful, not a man and not a green monster. A coarse, heavy face with a jutting, fanged lower jaw, a squashed broad nose, bloodshot yellow eyes, ragged pointed ears, leathery grey-brown skin seamed with old wounds, a fresh gash on his brow; hunched, massive shoulders and very long arms. Crude black mail, a black leather jerkin with a red eye painted on it, a bundle clutched under one arm. Cunning, savage and wary. Crouched as if running, glancing back over his shoulder, seen from above on a narrow stone stair; red torchlight flaring on the steps. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

#### `grishnakh` — Grishnákh

> An orc, not a man. The books give the short, crooked legs, the broad body and the arms that hang nearly to the ground. The rest is invented.

```
Square head-and-shoulders portrait of a sly orc of a dark land, not a man and not a green monster: short, bandy-legged and very broad, with arms so long his knuckles nearly brush the ground. A narrow, wrinkled, sallow face, a flat nose with flared nostrils, large greedy yellow-green eyes, long pointed fangs, pointed ears, a few lank black hairs on a mottled scalp. A leather jerkin with a red eye badge, a long knife. Sly and greedy, whispering. Hunched close and leaning in toward the viewer, long fingers reaching out; the darkness of a night camp, faint cold starlight glinting on his eyes and teeth. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

### In no faction

#### `radagast` — Radagast

> The books give his brown, his love of birds and beasts and his skill with shapes and colours. The rest is invented: a calm, dignified wanderer, with no nest in his hair and nothing comic about him, keeps him apart from the film's.

```
Square head-and-shoulders portrait of an old wizard who lives among birds and beasts, shy, gentle and at home in the woods. A small, round, nut-brown face weathered like bark, deeply wrinkled, a short broad nose, bright dark eyes as quick as a bird's, shaggy brown eyebrows, a short rough brown beard streaked with grey, unkempt brown hair beneath a soft hood. A hooded robe of many browns whose edges seem to shift into the greens and russets of leaves; a plain staff of rough wood. A small brown thrush perched on his shoulder. Gentle, curious, a little distracted. Head bowed slightly, eyes raised to the viewer; soft green woodland light after rain, dappled and dripping. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

#### `tom-bombadil` — Tom Bombadil

> The books give his size, between a hobbit's and a man's, the battered tall hat with its long blue feather, the blue coat, the long brown beard, the bright blue eyes and the red, laughing face. The rest is invented. He isn't in the films.

```
Square head-and-shoulders portrait of a merry, ageless master of an old forest, stout and broad, larger and heavier than a hobbit yet shorter than a tall man. A round, ruddy, apple-red face crinkled all over with laughter lines, a snub nose, sparkling bright blue eyes, a long curly brown beard, brown hair poking out under an old, crumpled, steeple-crowned hat sporting one long blue feather. A bright blue coat. Utterly carefree, head thrown back, laughing in the middle of a song. Front view, slightly from below; warm yellow candlelight in a low, cosy room, rain streaming down a window behind him. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

#### `gwaihir` — Gwaihir

> A bird, not a man. Invented: the books give only that he is the swiftest and among the greatest of the eagles of the north. Slate-grey and bronze plumage silvered with age keeps him apart from the film's golden eagles.

```
Square head-and-shoulders portrait of a giant eagle, lord of the great eagles of the northern mountains, a true bird and not a person: no human features, no clothing, no rider. A huge proud head, a great hooked beak of dark horn-gold, fierce golden-amber eyes beneath a jutting brow of feathers, plumage of dark slate-grey and bronze, the ruff of his neck and shoulders silvered with age, a few feathers ragged from old battles, the leading edge of vast wings. Wind tearing at his feathers. Proud, fierce, ancient and wise. In profile, his head turned so that one great eye regards the viewer; flying high above a sea of cloud at night, pale moonlight on his feathers. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

#### `gollum` — Gollum

> Not a man. The books give the starved, thin body, the long hands and flat feet and the large pale eyes that shine in the dark, and *The Hobbit* makes him dark all over. The rest is invented: the dark skin and green-lit eyes keep him apart from the film's pale creature.

```
Square head-and-shoulders portrait of a wretched, starved creature that was once of a small riverside folk, twisted by centuries of hiding in the dark, not a man, an elf or a goblin. A small, thin, bony head, nearly hairless; enormous pale eyes, round as lamps, glowing with a faint green light; a wide lipless mouth with a few sharp teeth; dark, slick skin clinging to the skull and to sinewy, starved shoulders; long thin hands with flat fingers gripping the edge of a stone pillar beside his face. Hungry, cunning and miserable, whispering to himself. Peering round the pillar, low, from below the viewer's eye; near-total darkness of a vast underground hall, his eyes the brightest thing, a faint glint on wet stone. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

#### `durins-bane` — Durin's Bane

> Not a man. The books give a shape something like a man's but greater, wrapped in shadow and fire, with terror going before it, a mane that blazes up, a sword of flame and a whip of many lashes, and they leave it open whether its wings are real or only shadow. Here they're shadow, and there are no horns, which keeps it apart from the film's.

```
Square head-and-shoulders portrait of an ancient demon of shadow and flame, not a man and not a horned devil: a vast dark form in something like a man's shape, but far larger, wrapped in a moving cloud of darkness. Its head and shoulders are a mass of black shadow with no clear features and no horns, only two eyes glowing like coals; behind its head a streaming mane bursts into flame; darkness spreads out from its shoulders like enormous wings made of shadow and smoke, not of skin or feathers. In one hand a long blade of flame, in the other a whip of many burning lashes. Overwhelming dread and power. Seen from far below, as if from the end of a narrow stone bridge over an abyss; red and orange light from its own fire, smoke and black depths around it. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

#### `shelob` — Shelob

> A spider, not a person. The books give the horns on her head, the clustered eyes, the huge swollen body, black with bruise-coloured blotches, the pale glowing belly, the bristles like steel and the long legs with great joints. The rest is invented. The horns and blotches keep her apart from the film's plain giant spider.

```
Square head-and-shoulders portrait of an enormous, ancient spider-like monster, a beast and not a person: no human face, no woman's body. A head thrust forward on a short, thin neck, crowned with great horns; clusters of many eyes like glittering windows, catching the light; huge curved fangs dripping venom; behind, a vast swollen body, black and mottled with sickly bruise-coloured blotches, its belly pale and faintly glowing; legs with great knuckled joints rising high above her back, bristling with hairs like iron needles. Old, patient, endlessly hungry malice. Front view, very close, filling the frame, her eyes on the viewer; cold white starlight shining at her from the viewer's side, grey ropes of web and the black of a tunnel around her. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

#### `watcher-in-the-water` — The Watcher in the Water

> Nothing like a man. The books give only its arms: many, long and sinuous, pale green, wet and glowing, with fingers at their ends. Nothing more of it is seen, so the portrait shows the arms rising from the black pool, with no head or eye, which keeps it apart from the film's.

```
Square head-and-shoulders portrait of a nameless monster of a dark, stagnant lake, nothing human about it and no face at all: not a squid, an octopus or a sea serpent with a head or an eye. All that is seen is a mass of long, sinuous arms rising out of black still water, glistening, sickly pale green and giving off a faint glow, each ending in groping, curling fingers; the water heaves and boils where its hidden body lies beneath. Silent, cold, searching malice. Seen from the water's edge, the arms rising up and over the viewer; a starless night, the arms' own pale glow reflected on the black water, two tall dead holly trees and a sheer cliff behind. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

#### `old-man-willow` — Old Man Willow

> A tree, not a man or an Ent. The books give a huge, hoary old willow with a gnarled trunk split by wide cracks that open and close, and long branches that reach like arms. It has no face, so the portrait finds only a hint of one in the cracks and knots.

```
Square head-and-shoulders portrait of a vast, ancient, malicious willow tree, wholly a tree and not a walking tree-giant, a man or a monster: no arms, legs, beard or carved face. A huge, hoary, grey-green trunk, gnarled and twisted, split by wide dark cracks that seem to gape and close slowly like mouths; knots and hollows above them like heavy, half-shut eyes, so that a sleepy, cruel face can only just be imagined in the bark; long drooping branches reaching down like grasping arms, ending in thin twigs like fingers; narrow grey-green leaves drifting down. Drowsy, patient, full of hatred. Front view, looming over the viewer from a riverbank; hazy, drowsy gold-green afternoon light, motes and falling leaves in the air, a slow brown river at its roots. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```

#### `barrow-wight` — The Barrow-wight

> Not a living man. The books give a tall dark shape against the stars, two cold eyes with a pale, distant light in them, a grip colder than iron, a long arm that creeps along on its fingers and a pale greenish light in the barrow. The rest is invented, like the grave-gold it wears.

```
Square head-and-shoulders portrait of an evil spirit that haunts an ancient grave, not a skeleton, a zombie, a rotting corpse or a hooded wraith in a cloak: a tall shape of darkness like a shadow given height, its edges blurring into the dark of the tomb. Where a face should be, only deeper shadow, with two very cold eyes holding a pale, far-off light. One long thin arm of shadow reaches forward, its hand creeping along the stone on its fingers like a spider. Old grave-gold hangs on the darkness: a thin gold circlet, gold chains, dull gems. Hungry and cold, chanting under its breath. Bending over the viewer from above, as if over a sleeper laid on a stone slab; a faint, pale greenish light in a low stone chamber. Painted fantasy book illustration in gouache and oil on textured paper, visible brushwork, muted earthy palette, dark softly mottled background. Original character design, not resembling any actor or film. No text, no border.
```
