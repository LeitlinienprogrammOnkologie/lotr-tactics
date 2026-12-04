# 31: What a withdrawal returns

**Part:** 5B

**What to build:** The share of a hinge's points that a withdrawal returns after the day they were placed is scenario data, as ADR-0010 has every number of Fate's, and not a half written into the engine (spec, the open question on the half that a withdrawal returns, whose proposal the user accepted on 4 December 2026; design §3).

**Blocked by:** None, can start immediately

**Status:** ready-for-agent

- [ ] `fate.odds` needs `"withdrawal": { "returns": 0.5 }`: the share, from 0 to 1, that comes back of the points placed on an earlier day, rounded down over all of them together. The loader checks it, and its errors name the field.
- [ ] `OddsPrice` uses it, and points placed that day still come back in full.
- [ ] The snapshot's `fate.odds` carries it, and the panel's line on the price and the CLI's usage read it instead of repeating the half.
- [ ] The Ember War gains the line, and its golden runs don't change.
- [ ] Design §3 says so, and the spec's open question becomes a decided entry. ADR-0010 stays as it is, since it already says the number is data.
- [ ] The slices have no such rule, and their golden runs, target shares and speed checks, and the browser's golden-run check, pass unchanged.
