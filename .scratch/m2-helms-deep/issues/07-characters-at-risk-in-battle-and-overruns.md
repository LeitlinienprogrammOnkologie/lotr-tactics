# 07: Characters at risk in battle, and overruns

**What to build:** Battles put characters at risk, as encounters do (spec, "Battles"; design §9). Each day, every active character at a battle whose side has an army there makes a risk contest of their prowess against a battle danger, scaled by the enemy's strength advantage. Losing it, a second contest decides whether they're subdued (taken by the enemy) or killed. A company of a side with no army at a place where a hostile army stands is overrun: its members face the same risk unless the company first slips away with a stealth contest against the army.

**Blocked by:** 06

**Status:** ready-for-agent

- [ ] An outmatched character at a battle is mostly taken alive or killed over a range of seeds, while a strong character facing a weak enemy nearly always comes through. State changes are recorded and the chronicle has the killed and taken entries.
- [ ] A character takes at most one risk contest a day, and a character in a battle that day takes part in no encounter.
- [ ] A subdued character becomes a captive of the enemy side, and the existing escape contests apply to them.
- [ ] A company with no army of its side at a place where a hostile army stands is overrun unless it slips away. A stealthy company mostly slips away, and a clumsy one mostly doesn't.
- [ ] The battle danger is read from the `battles` section and validated.
- [ ] Losing characters this way feeds the ending rule and last stands as any other change of state does.
