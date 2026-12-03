# Sides are scenario data: any number of them, with hostility between them that can change

A scenario declares its sides, any number of them, and which sides are hostile to which. An anchor (and later an incident) can make two sides hostile or end their hostility during a run. Everything that read "the opposite side" reads hostility instead: armies fight, sight and capture from hostile sides, captives walk free when their captors' side is no longer hostile to theirs, companions part when their sides become hostile, and an envoy's rival is a character of a side hostile to the envoy's. Neutral stays as "on no side".

Each faction, and each character outside a faction, holds a **disposition toward each side**, from −100 to +100. It joins the side it favours most once that disposition reaches +60, and falls back to neutral when its disposition toward its own side comes back inside +30. A move toward a side raises the disposition toward it and lowers it, by the same amount, toward every side hostile to it; a move away does the reverse. With two sides hostile to each other this is exactly the single disposition the engine had (toward good is d, toward evil is −d), so a scenario with two sides can still write a disposition as one number.

Corruption goes to a side named by what corrupted the character, not to "the other side": an item that can corrupt, through its drain, its claim or being worn, names one, and so does an anchor that corrupts a character or lowers a will. The ending rule generalises: any side left with no active characters gets its last stand, the last side still standing wins the verdict, and if every side falls it's a draw.

The fixed `Good | Evil | Neutral` couldn't hold the wars the engine is meant to run ([ADR-0008](0008-whole-world-scenarios-for-any-setting.md)). Most of the Wheel of Time's wars are fought among the Light's own factions, and our own world has the same shape in small: Isengard and Mordor are both on the evil side and still rivals.

## Considered Options

- **Keep good and evil, and add rivalries between factions of one side as a special case**: rejected. It hard-codes one setting's moral axis into the engine, and the special case would grow into a hostility relation anyway.
- **Hostility between factions, with no sides at all**: rejected. A side is what swaying moves a faction toward, what the ending rule counts and what a reader of the chronicle follows. A matrix of factions would make every one of those a question about many pairs.
- **Independent dispositions per side, with no coupling**: rejected. Harm by Isengard would lower Fangorn's disposition toward Isengard without raising it toward the Free Peoples, so the felling would never push the Ents into the war, and the two-side case would no longer reduce to today's rules.

## Consequences

- The three slices' golden runs and tuned shares must not move: the two-side case is exact, so any difference is a bug.
- Hidden allegiance (a character or faction whose true side differs from the one others see, as the Black Ajah's) is a planned extension, not built now. A character's side stays a fact. What others know of it can later become a belief, as [ADR-0002](0002-utility-ai-on-faction-beliefs.md)'s amendment on sides already foresees.
- A new side forming in the middle of a run, as one who claims the Ring might become a rival Dark Lord, waits for a scenario that needs it.
- The viewer's faction panel shows each faction's leaning across many sides, not one bar from evil to good.
