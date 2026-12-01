# 04: The core's own exponentials, logarithms and cosines

**What to build:** The core computes `exp`, `log` and `cos` in its own code, so a run gives the same result natively and in WebAssembly ([ADR-0004](../../../docs/adr/0004-deterministic-headless-core.md), amendment of December 2026). The runtime's maths library may differ in the last bit between platforms. That's rare, but a draw compared against a probability that differs in the last bit can flip, and the chronicle then diverges from there. Today they're used in `ContestCurve` (the logistic curve) and in `KeyedRandom`'s normal (Box–Muller) and exponential draws. `Math.Sqrt` is exactly rounded by IEEE 754, and `decimal` and integer arithmetic agree everywhere, so they stay.

**Blocked by:** none

**Status:** ready-for-agent

- [ ] The core has its own `Exp`, `Log` and `Cos`, written in plain `double` arithmetic with no calls into `Math` other than exactly rounded operations. Each is within 1 ulp of `Math`'s over the ranges the core uses, checked by tests on a dense grid of inputs and on the edges (0, 1, the smallest positive double, large arguments).
- [ ] `ContestCurve` and `KeyedRandom` use them.
- [ ] `BannedSymbols.txt` bans `Math.Exp`, `Math.Log`, `Math.Log2`, `Math.Log10`, `Math.Pow`, `Math.Sin`, `Math.Cos`, `Math.Tan`, the inverse and hyperbolic functions, and their `MathF` versions, with a message pointing to the core's own functions. The banned-call probe calls them and still fails to build.
- [ ] The golden runs and the target shares are unchanged, and the speed check passes. **If a golden run moves, stop and set this issue to `needs-info`:** re-pinning a golden run is the maintainer's call.
