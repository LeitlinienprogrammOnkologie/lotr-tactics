# 02: A run ticks through the Shire calendar and prints its chronicle

**What to build:** The CLI runs a minimal scenario, which is pure data (design §2), for a given seed. The run starts on the scenario's start date and advances one tick per day on the Shire Reckoning calendar: twelve 30-day months plus the extra days. It stops when a date end condition fires, and prints a dated chronicle whose entries come from templates in data.

**Blocked by:** 01

**Status:** ready-for-agent

- [ ] A scenario file sets the calendar, the start date (23 September 3018) and a date end condition (30 October 3018). The engine contains no Middle-earth content (ADR-0005).
- [ ] Tests show ticks crossing month and year boundaries correctly on the Shire calendar, including the extra days.
- [ ] The chronicle opens with a start entry and closes with an entry naming the end condition that fired. Both come from data templates with date slots.
- [ ] A golden-run test pins the chronicle for this scenario and a fixed seed.
- [ ] Two runs with the same scenario and seed produce byte-identical chronicles.
