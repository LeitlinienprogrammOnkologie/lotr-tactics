# Portrait prompts

Prompts for generating one portrait for each character in the scenarios. There are 27 portraits: 15 for the road to Rivendell, 10 for Helm's Deep and 2 for Rohan and the Ents, whose other characters already have theirs (a character keeps the same id, and so the same portrait, in every scenario). Save each as it comes from the generator in `web/portraits/<character id>.png` (or .jpg or .webp), which git ignores. `npm run portraits` (also part of `npm run dev`) scales it to the 512×512 JPEG the map uses, in `web/src/map/portraits/`.

## How to use them

- **Every prompt can be pasted as it stands.** Each one starts with the character's face and ends with the shared style block below. Generate square images at 1024×1024 or larger; `npm run portraits` scales them down to 512×512.
- **The prompts never name the character.** Names like "Gandalf" pull most models towards the film designs, which we can't use. The descriptions come from the books. Where the books are silent, the gap is filled with an invented detail, which a note under the heading points out.
- **One face per character.** Image models fall back on one default face. To prevent that, every prompt opens with concrete features: face shape, nose, jaw, eyes, skin, hair and marks. Pose, camera angle and light also differ from character to character. If two portraits still come out alike, regenerate the later one and move its most distinctive features even earlier in the prompt.
- **Style references copy faces too.** Only the medium should be shared: the painting technique and the palette. If you give the bot a reference image, use it as a style reference at low weight, such as `--sw 50` in Midjourney. Never use one character as a character reference for another.
- **Elves must not read as humans.** If Glorfindel or Legolas comes out looking like a handsome man, add "inhuman" and "elf" again and put the ears and eyes first.
- **Treebeard is neither a man nor a tree.** If he comes out as a bearded man in bark armour, or as a tree with a face carved in its trunk, put the long head with no neck, the bark-like hide and the eyes first.
- **Nazgûl:** each is a hooded wraith in a black cloak, with only darkness inside the hood. They're told apart by silhouette, the cloak's condition, gear, pose and setting, so keep those words if you shorten a prompt.
- **Negative prompt**, for tools that take one, such as Stable Diffusion:

  ```
  photo, photorealistic, 3d render, CGI, anime, cartoon, chibi, film still, movie costume, actor likeness, same face, generic handsome face, text, letters, watermark, signature, border, frame, multiple people, extra fingers, deformed hands, modern clothing
  ```

  For the Nazgûl, add `visible face, skull, human face`.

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
