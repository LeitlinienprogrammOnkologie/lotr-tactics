# 12: The viewer shows dispositions, leaders and domination

**What to build:** The run snapshot and the viewer show the new politics (spec, "Run snapshot and viewer").

- **Snapshot**: it gains each faction's disposition and leader, and each dominated character's dominator.
- **Faction panel**: each faction's disposition on a bar marked at ±30 and ±60, its side and its leader.
- **Character card and Cast list**: they say "dominated by …" for a dominated character.
- **Turning points**: a change of side, a domination ending and a succession are turning points. The watch slows for them, they get cards over the map, and the anchor stop treats them like other turning points.
- **Map colours**: those that already follow side follow it as it changes.

**Blocked by:** 02, 05

**Status:** ready-for-agent

- [ ] The snapshot's new fields serialise to JSON through the source-generated context, as the existing ones do. The tick-1 snapshot goldens are regenerated for the new fields, and nothing else in them changes.
- [ ] The faction panel and the "dominated by" text show on a scenario whose dispositions move. Until ticket 13, that's a synthetic or test scenario. On Helm's Deep and the road to Rivendell they show fixed values, with nothing else changed.
- [ ] The disposition bar's logic gets `node --test` tests: the position for a disposition and which threshold zone it's in.
- [ ] The three new kinds of entry are turning points in the pacing, with tests alongside `pacing.test.ts`.
- [ ] `npm run typecheck`, `npm test` and `npm run smoke` pass.
- [ ] The web README describes the faction panel and domination.

## Comments
