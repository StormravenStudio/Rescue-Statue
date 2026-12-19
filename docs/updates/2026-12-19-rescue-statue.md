# Rescue Statue: Progress Update, December 19

## What we're building

You wanted a way to get downed colonists out of danger before they bleed out on the far side of the map. Rescue Statue adds a tree-of-life statue, one per map, that teleports your downed people to its base. It only moves them: a doctor still has to treat them.

The first version is built and tested on RimWorld 1.7. What it does:

- **Auto mode** (the default): the statue checks the map every few seconds and rescues anyone at **10% health or less**, or anyone who would bleed to death within about 2 in-game hours. The lowest health goes first.
- **Manual mode**: the statue's **Rescue** button lets you pick any downed colonist, slave or colony animal, whatever their health and even if they're in a bed.
- **Who it saves**: colonists always; slaves (with Ideology) and colony animals each have their own on/off button for auto mode. Prisoners, guests, enemies, wild animals and mechanoids are never moved.
- **Charges**: 2 charges at the start, coming back one at a time every 3 days.
- **Upgrades**: silver (500), then gold (200), then jade (200). Your colonists carry the materials to the statue. Each upgrade adds a charge, gives you one straight away, and shortens the recharge by half a day, up to 5 charges every 1.5 days.
- **Building it**: made at the sculptor's table by a colonist with Artistic 7 or more, for 500 of any stone, 500 silver and 50 jade. No research needed.
- **The rescue itself**: a flash where they land next to the statue, and a message naming who was saved. Click the message to jump to them.

## What we tested today

Every result came from a real running game, with automated tests that set up a test map, place the statue and pawns, and check what happens. The final run before we merged the work had 78 tests: **77 passed, none failed**, and 1 is checked by hand (see below). The game loaded with no errors and no warnings from the mod.

- **Auto rescue (18 tests).** A colonist at under 10% health far from the statue was moved next to it and one charge was used. A colonist at exactly 10% was rescued, one just above it wasn't. A colonist bleeding out fast was rescued before reaching 10%. With two downed colonists, the lower health went first. With no charges left, nobody was moved. If the statue is walled in, nobody is moved and no charge is spent.
- **Manual mode (9 tests).** The Rescue button only shows in manual mode, lists the downed pawns, and moves the one you pick. It's greyed out with no charges. The mode button switches between auto and manual.
- **Building it (10 tests).** Only one statue per map, counting blueprints and half-built ones too. Artistic 6 can't make it, Artistic 7 can. A new statue starts with 2 charges in auto mode.
- **Who it saves (14 tests).** Auto mode skips anyone already in any kind of bed or sleeping spot, or already next to the statue. Prisoners, guests, enemies, wild animals and mechanoids were never moved. Turning off the slave or animal button stopped auto mode taking them, while manual mode could still pick them.
- **Charges (8 tests).** Charges come back one at a time. The statue's info shows its stage, charges, time to the next charge and mode. Everything survived a save and reload, and packing the statue up and putting it back down.
- **Upgrades (15 tests).** Ordering, cancelling, colonists really hauling the materials, the extra charge and shorter recharge on finishing, the look changing per stage, materials dropped if the statue is destroyed mid-upgrade and refunded if you deconstruct it.
- **Edge cases (17 tests)** and **clean loading (6 tests).**

We also had the code checked by two separate reviews, one for correctness and one for safety. Both approved it.

## Issues we found (and fixed)

None of these reached players: the mod hasn't been published yet.

- **A packed-up statue kept recharging.** It now pauses while it's packed up and carries on when you put it back down.
- **An upgrade could swallow extra materials.** If colonists brought more than the cost, the extra was used up. Now it uses exactly the cost and drops the rest.
- **A small text problem**: one line of the statue's info had the wrong capital letters.
- **A startup warning** about the button icons loading too late. Fixed.

Most of the other problems we hit were in our own test setup, not the mod, and are fixed.

## Decisions you made

1. Who it saves: colonists, slaves and colony animals, never prisoners, guests or enemies. Manual mode can pick any of them.
2. Three upgrades (silver, gold, jade), each +1 charge and half a day off the recharge.
3. Charges come back one at a time.
4. It only moves people; it doesn't heal them.
5. Available from the start, very expensive, made at the sculptor's table with Artistic 7. A flash where they land and a message naming who was saved.
6. Upgrade costs: gold 200, jade 200, carried by a colonist. Silver stayed at 500.
7. A tree-of-life statue whose look changes with each upgrade.
8. Separate on/off buttons for slaves and colony animals, for auto mode only.
9. The un-upgraded statue is a plain brown tree.
10. The five points from the scenario review, all confirmed, including that "bed" means anything that counts as a bed.
11. The new look (December 18): exposed roots, bare branches with leaves near the tips, a ring around the tree, and knotwork up the trunk. Brown at first, then a silver trunk, roots and branches, then gold knotwork, then green leaves at the last stage.

## Where this leaves Rescue Statue

Everything works and is tested.

**The art is done (added later on December 19).** The statue now has its final look, the tree you described on December 18: exposed roots, bare branches with leaves near the tips, a ring around the tree and braided knotwork up the trunk. It's a plain brown tree at first, the trunk, roots and branches turn silver with the silver upgrade, the knotwork turns gold with the gold upgrade, and the leaves turn green with the jade upgrade. The pictures were made with an AI image generator and then sized and cleaned up for the game. The game still loads with no errors or warnings. The statue's buttons still use simple stand-in icons.

A test version is ready for you to try: see the playtest instructions.

Things the automated tests can't check, which we'll ask you to look at in the playtest:

- The flash and sound where a rescued pawn lands.
- The look of the statue at each stage, and how the buttons look.
- A colonist actually taking the statue's bill at the sculptor's table.
- A statue in a second colony.
- Playing without Ideology: no slave button, everything else works.
- Adding the mod to an existing save.
- No slowdown during a big raid.

Not tested yet: **Combat Extended**. We still need to check that it treats "downed" and health the same way.
