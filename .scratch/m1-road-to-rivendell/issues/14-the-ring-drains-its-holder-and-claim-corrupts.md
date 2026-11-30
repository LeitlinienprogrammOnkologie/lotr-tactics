# 14: The Ring drains its holder, and a claim corrupts

**What to build:** Characters gain the will and hope pools (design §5). Items get effects defined in data, starting with two. Drain lowers the holder's will each day. Claim means a holder whose will reaches zero claims the item, becomes corrupted, and switches side.

**Blocked by:** 13

**Status:** ready-for-agent

- [ ] Pools run from 0 to 100. Drain rates and the claim threshold are part of the Ring's data, not code (ADR-0005).
- [ ] A holder whose will reaches zero becomes corrupted and switches side, and refuses to hand over the item they've claimed.
- [ ] The chronicle notes a holder's will failing and the claim.
- [ ] Tests with a fast drain show the claim happening. With the scenario's default rate, it doesn't happen within the milestone's span.
