# 04: Fortifications and sieges

**What to build:** Defending a fortified place is worth something. Armies of the owner's side at a place with fortifications take fewer casualties, by a factor that grows with the fortifications. So a battle at a fortified place lasts several days, and the chronicle calls it a siege (spec, "Battles"). A siege isn't a separate mechanism: it's a battle at a fortified place.

**Blocked by:** 02

**Status:** ready-for-agent

- [ ] The defenders, meaning armies of the place owner's side, lose fewer troops a round the higher the place's fortifications. The fortifications factor is read from the `battles` section.
- [ ] The same two armies hold out longer at a fortified place than at an open one, over a range of seeds, and a strong enough fortress lets a smaller army beat a larger one.
- [ ] A battle that begins at a place with fortifications above zero gets a siege-begins chronicle entry instead of the battle-begins one.
- [ ] Open places (fortifications 0) behave exactly as in ticket 02.
