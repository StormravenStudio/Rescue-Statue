# Rescue Statue — Product Requirements Document

**Status:** Approved by the customer on 2026-12-18.

_Draft, written 2026-12-18. Modelled on TattooMagic's docs/PRD.md. Product level only: what the player experiences and why. Technical decisions belong in the specs._

## 1. Summary

A tree-of-life statue (brown at first, turning silver, then gold-lined and jade-swirled as you upgrade it) that pulls your downed people to safety. When a colonist, slave or colony animal goes down anywhere on the map, the statue can teleport them to its base, either automatically when they're critically hurt, or when you pick them. It has limited charges that slowly recharge, and you can upgrade it with silver, gold and jade for more charges, faster recharging and a fancier look. It only moves them: a doctor still has to treat them. One per map. Target version and dependencies are listed in section 4.

## 2. Goals

- Turn "someone went down way out in the open" from a death sentence into a tense, recoverable moment.
- A prestige build: expensive, needs a skilled artist, and grows more beautiful as you invest in it.
- Limited enough (charges, cooldown, one per map, no healing) that raids still matter.

## 3. Non-Goals (v1)

- No healing. It only moves pawns.
- No rescuing prisoners, guests or enemies.
- No more than one statue per map.
- No research requirement.

## 4. Target Platform & Dependencies

| Item | Decision |
|---|---|
| RimWorld version | 1.7 only (studio policy) |
| Hard dependency | Harmony (the 1.7 version) |
| Soft dependency | _To confirm whether Combat Extended needs anything (we decide)_ |
| DLC dependency | None required. Slaves can be rescued when Ideology is active. |

## 5. Core Mechanic

### 5.1 Building it
- Available any time, no research.
- Made at the sculptor's table, like other sculptures, by a colonist with Artistic 7 or higher.
- Cost: 500 stone (any kind), 500 silver, 50 jade.
- Only one per map.

### 5.2 Who it saves
- Downed colonists, slaves and colony animals, anywhere on the map.
- Not prisoners, guests or enemies.
- Two toggle buttons on the statue let you turn **slaves** and **colony animals** on or off separately. Both start **on**. Colonists are always included.
- The toggles only affect **auto mode**: a pawn type that's toggled off is skipped there. In manual mode you can always pick any downed colonist, slave or colony animal, whatever the toggles say.

### 5.3 Auto and manual mode
- A toggle on the statue switches between the two modes.
- **Auto:** the statue rescues any eligible downed pawn at **10% health or less** by itself.
- **Manual:** click the statue, choose the ability, then click any eligible downed pawn, whatever their health.

### 5.4 The rescue
- The pawn is moved to a free space right around the statue's base.
- A flash where they appear, and a message saying who was saved.
- They arrive exactly as hurt as before: still bleeding, still needing a doctor.

### 5.5 Charges and cooldown
- Starts with **2 charges** and a **3-day** cooldown.
- Charges come back one at a time, one per cooldown period.

### 5.6 Upgrades and looks
- Three upgrades, in order. A colonist hauls the materials to the statue to install each one.
- Each upgrade adds +1 charge and takes ½ day off the cooldown.

| Stage | Upgrade cost | Charges | Cooldown | Look |
|---|---|---|---|---|
| Built | — | 2 | 3 days | Plain brown tree, like a normal tree |
| Silver upgrade | 500 silver | 3 | 2½ days | Plain silver tree |
| Gold upgrade | 200 gold | 4 | 2 days | Silver with gold lines |
| Jade upgrade | 200 jade | 5 | 1½ days | Silver with gold lines and green swirls |

## 6. Starter Content (v1)

The statue and its three upgrades, as in section 5.6. _Draft for review._

## 7. Compatibility

- Works with and without Ideology. Slaves are included only when they exist.
- _Combat Extended: to check that "downed" and health work the same way there (we decide)._

## 8. Success Criteria

- Loads cleanly with no errors in the dev console.
- Can be made at the sculptor's table only by a colonist with Artistic 7+, for the listed cost. A second statue can't be placed on the same map.
- Auto mode rescues eligible pawns at 10% health or less. Manual mode rescues any eligible downed pawn you click, anywhere on the map.
- Prisoners, guests and enemies can't be rescued.
- With the slave or animal toggle off, auto mode never rescues those pawns, but they can still be picked in manual mode. Colonists are always rescued in auto mode.
- Rescued pawns appear at the statue's base with a flash and a message, with no healing.
- Charges and cooldown follow the table in 5.6, and charges return one at a time.
- Each upgrade is installed by a colonist hauling the materials, and changes the statue's look as described.

## 9. Open Questions

- **"10% health":** what counts? We need a plain rule for "close to death" that matches what players see in game. We decide, and the customer confirms in the scenario review.
- **Several pawns downed at once in auto mode:** who gets the charges first? We assume the most critically hurt first.
- **No free space around the base:** we assume the nearest free spot. To confirm.
- **Mod options:** should charges, cooldown, the 10% threshold or the costs be adjustable, like the gacha machine's drop chances? Not asked yet. We'll ask the customer if we want it.
- **Statue destroyed or deconstructed:** do upgrades refund anything? We decide.

## 10. Out of Scope / Future Considerations

- 2026-12-18: Idea received and clarified with the customer. All gameplay questions answered, including upgrade costs and the tree-of-life look per level (see section 5).
- 2026-12-18: At sign-off the customer asked for toggle buttons on the statue to turn rescuing slaves and colony animals on or off (section 5.2).
- 2026-12-18: The customer changed the look of the un-upgraded statue to plain brown, like a normal tree. It turns silver with the silver upgrade (section 5.6).
- 2026-12-19: During building, the customer asked for a new look for the statue, and we approved it for the final art (before the playtest). It replaces the "Look" column in section 5.6. The tree has the same shape at every stage: exposed roots, bare branches with the leaves bunched toward the tips, a ring around the tree, and braided knotwork up the trunk. By stage: **Built** is a plain brown tree; **Silver upgrade** turns the trunk, roots and branches silver; **Gold upgrade** turns the knotwork gold; **Jade upgrade** turns the leaves green (instead of the green swirls).
