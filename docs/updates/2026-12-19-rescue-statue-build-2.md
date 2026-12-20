# Rescue Statue: Progress Update, December 19 (second test version)

## What changed since the first test version

You asked for four changes while playtesting, and we agreed to all four. They are built, tested and in the second test version.

- **Glowing wisps show the ready charges.** A blue will-o'-the-wisp (a teardrop of blue flame with a bright core and a soft glow) hangs at the tip of a branch for each charge that is ready. Nothing shows for used or locked charges. They fill in the symmetrical order you confirmed: 1 = top centre; 2 = upper left and upper right; 3 = top centre plus those two; 4 = upper left, upper right, far left and far right; 5 = all five. They flicker gently.
- **Auto mode steps in sooner.** The statue now rescues anyone at or below **25%** health (it was 10%). As you asked, it's adjustable: in auto mode the statue has a gauge button, "Auto rescue below: N%", that opens a small window with a slider from 5% to 50% and Cancel / OK. Each statue keeps its own value. The bleed-out rule (anyone who would bleed to death within about 2 hours) stays as it was. Statues from an older save start at 25%.
- **Upgrades take work.** Once the materials are delivered, a colonist doing Construction work upgrades the statue: **150** work for silver, **300** for gold, **450** for jade. The statue keeps rescuing and recharging while it waits. The work done so far is kept if the colonist is interrupted, you save and load, or you pack the statue up. Cancelling drops the delivered materials next to the statue. In dev mode there's a button to finish the work at once.
- **The statue can't be sold.** No trader (visitors, caravans, trade ships, or a settlement you visit) will buy it, and none will sell one. It still counts toward colony wealth. Side effect: it can't be offered as a gift through the trade window either.

Also: the **Rescue animals** (paw print) and **Rescue slaves** (silhouette) button icons you approved are in this version.

## About the auto-mode miss and the "1.5 days" recharge

- **The two colonists auto mode didn't rescue.** We couldn't reproduce it in the plain game: auto mode rescued as specified. The 13% colonist wasn't due yet under the bleed-out rule. We did make the statue sturdier: it now does its own work first and checks each pawn on its own, so an error from another mod on the building or from one odd pawn can't stop the whole check. If it happens again, please send your mod list and log.
- **Recharge shown as 1.5 days.** We think your game runs a day-length mod (such as Longer Days at 2x), which shows times in longer days while the statue counts standard 3-day charges. Tell us if that's right, and whether you'd like the recharge to follow the longer day.

## What we tested

Every result came from a real running game. The full suite was **162 passed, 0 failed, 1 skipped** (the skipped one needs the Ideology DLC, which the test setup doesn't have). The game loads with no errors and no warnings from the mod. Two separate reviews, one for correctness and one for safety, found nothing left to fix; a few small follow-ups are listed on the pull request.

## What we'd like you to look at

- The wisps in the game: how they look at each stage, and that the statue picture still shows underneath.
- The gauge button and its window.
- A colonist actually doing the upgrade work (and how long it takes).
- Trying to sell or buy it.
- The button icons in game.

The art was made with an AI image generator, then sized and cleaned up for the game.

Not tested yet: **Combat Extended**.
