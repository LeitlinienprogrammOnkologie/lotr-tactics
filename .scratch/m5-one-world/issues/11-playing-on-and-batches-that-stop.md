# 11: Playing on, and batches that stop at the verdict

**Part:** 5A

**What to build:** Batches stop at the verdict, and the viewer can play on after a verdict and after an ending (P7; spec, "Verdicts").

**Blocked by:** 10

**Status:** ready-for-agent

- [ ] `batch` stops each run at its verdict unless asked for the aftermath. Its report gains a verdicts table when the scenario has verdicts, and is unchanged otherwise.
- [ ] After its ending a run stays ended for the CLI. On request it can be simulated further, with no ending checked again and Fate closed. A run played on stays a pure function of its inputs.
- [ ] The viewer shows the verdict as a turning point with a card, plays on, and offers to play on after the ending.
- [ ] `npm test` covers the card and the offer, and the smoke check plays the Ember War past its verdict.
- [ ] The slices' golden runs, target shares and speed checks, and the browser's golden-run check, pass unchanged.
