# 02: A run ticks through the Shire calendar and prints its chronicle

**What to build:** The CLI runs a minimal scenario, which is pure data (design §2), for a given seed. The run starts on the scenario's start date and advances one tick per day on the Shire Reckoning calendar: twelve 30-day months plus the extra days. It stops when a date end condition fires, and prints a dated chronicle whose entries come from templates in data.

**Blocked by:** 01

**Status:** done

- [x] A scenario file sets the calendar, the start date (23 September 3018) and a date end condition (30 October 3018). The engine contains no Middle-earth content (ADR-0005).
- [x] Tests show ticks crossing month and year boundaries correctly on the Shire calendar, including the extra days.
- [x] The chronicle opens with a start entry and closes with an entry naming the end condition that fired. Both come from data templates with date slots.
- [x] A golden-run test pins the chronicle for this scenario and a fixed seed.
- [x] Two runs with the same scenario and seed produce byte-identical chronicles.

## Comments

**Done (agent):**

- Data: `data/calendars/shire-reckoning.json` holds the calendar: twelve 30-day months under the modern names Appendix B uses, the extra days 2 Yule, 1 Lithe, Mid-year's Day, Overlithe (leap years only), 2 Lithe and 1 Yule, and leap years every 4 years except every 100. `data/scenarios/road-to-rivendell.json` references the calendar by a path relative to itself, and sets the start date, a `start` template and a `date` end condition `out-of-time` on 30 October 3018. Dates in data are written the way the calendar prints them: `23 September 3018`, `Mid-year's Day 3018`.
- Core: `Calendars` (`Calendar`, `CalendarDate`, `CalendarPeriod`, `LeapYearRule`), `Chronicles` (`Chronicle`, `ChronicleEntry`, `ChronicleTemplate`, `ChronicleSlots`), `Scenarios` (`Scenario`, `EndCondition`/`DateEndCondition`, `ScenarioFile`, `CalendarFile`, `ScenarioException`) and `Runs` (`Run`). Loading rejects unknown properties, template slots that aren't available, dates that aren't on the calendar, and calendars a run couldn't tick through. Each error names the file and where in it the problem is.
- Ticks: tick 0 is the start date. End conditions are checked at the end of every tick, in the order the scenario lists them, and the first that holds ends the run with its own template. A date condition holds once the run's date has reached it, so this run's last tick is 37, on 30 October.
- CLI: `lotr-tactics run <scenario.json> [--seed <n>]`, with the seed defaulting to 1. It prints only the chronicle, one entry per line, each ending in `\n`. A scenario that can't be loaded exits with 1, and malformed arguments exit with 2.
- Tests: the golden run is `tests/LotrTactics.Tests/GoldenRuns/road-to-rivendell.seed-1.txt`, which equals the CLI's output for seed 1. `EngineContentTests` checks every string literal and identifier compiled into the core against a list of Middle-earth and Shire-calendar names, and splits camelCase so that a name like `ShireCalendar` is caught too.
- Not done yet: chronicle entries don't record which factions know about them (ticket 09), and the seed isn't drawn on until something in a run is random.
