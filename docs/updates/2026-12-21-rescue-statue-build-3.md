# Rescue Statue: Progress Update, December 21 (third test version)

## What changed since the second test version

Your playtest found three things. Two are fixed in this version.

- **The bill asked for 5000 silver instead of 500.** That was our bug. When a colonist is told to carve something, the game counts silver by volume (a coin is a tenth of a unit), so our "500 silver" turned into 5000 coins to gather. The statue's bill now counts each item as written: **500 stone blocks, 500 silver, 50 jade**.
- **A packed-up statue could be sold.** A black-market trader mod (through its trader core) switched every building to "sellable" during its trades and forced the game's "can sell" check to yes. Our checks now always say no for the statue, run after other mods' checks, and a statue is removed from a trade ship's stock. Tests simulate both tricks.
- **Recharge looked about 4x faster than planned.** This isn't a bug in the statue: the way it counts and shows time hasn't changed. The jade "per charge" figure went from 18 hours to 9 hours, which matches your day-length mod being set to 4x instead of 2x. We asked you in a question whether you changed it. Nothing to fix unless you say otherwise.

## What we tested

The full suite passes on this version, including new tests for the bill (500 silver, 500 stone blocks, 50 jade) and for the trader trick. Two separate reviews, one for correctness and one for safety, found nothing that needed fixing. The game loads with no errors from the mod.

## What we'd like you to look at

- The bill: **Make rescue statue** should ask for 500 silver, not 5000.
- Check 4 again: the statue shouldn't be sold or offered by any trader, including the black-market one.
- Anything from your list you haven't tried yet (9, 10, 12 to 17).

Not tested yet: **Combat Extended**.
