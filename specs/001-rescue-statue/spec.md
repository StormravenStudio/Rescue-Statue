# Feature Specification: Rescue Statue

**Feature Branch**: `001-rescue-statue`

**Created**: 2026-12-18

**Status**: Draft

**Input**: User description: "Rescue Statue, the whole v1 mod. Source of truth: docs/PRD.md (Status: Approved by the customer on 2026-12-18). A tree-of-life statue, made at the sculptor's table by an Artistic 7+ colonist for 500 stone, 500 silver and 50 jade, one per map, that teleports downed colonists, slaves and colony animals anywhere on the map to its base: automatically at or below the auto threshold (25% by default) (auto mode, with on/off toggles for slaves and colony animals), or any eligible downed pawn the player picks (manual mode, toggles ignored). It only moves them, never heals. 2 charges and a 3-day cooldown, charges return one at a time; three upgrades in order (500 silver, 200 gold, 200 jade), each hauled to the statue by a colonist, each adding +1 charge, taking half a day off the cooldown and changing the look (brown tree, silver tree, silver with gold lines, silver with gold lines and green swirls)."

## Clarifications

### Session 2026-12-18

Unattended clarify run. The PRD (section 9) leaves these points for us to decide, so the dev side answered them. None needed the customer's answer before planning. The ones marked **(scenario review)** go to the customer to confirm in step 3.

- Q: What counts as "10% health or less" for auto mode, given that a pawn bleeding out can die while their overall health still looks high? → A: A pawn is "close to death" when their overall health (the figure on the pawn's Health tab) is 10% or less, **or** the game says they will bleed to death in under 2 in-game hours. **(scenario review)**
- Q: How big is the statue, and where exactly does a rescued pawn land? → A: The statue is 2×2, like a large sculpture. The pawn lands on a random free, standable spot touching the statue. If there isn't one, they land on the nearest free, standable spot that can be walked to from the statue. The "landing area" that auto mode skips is anywhere within 2 tiles of the statue. **(scenario review: size)**
- Q: Can the rescue ability also be used while the statue is in auto mode? → A: No. The ability appears only in manual mode, as the PRD describes; in auto mode the statue decides by itself. **(scenario review)**
- Q: What kind of message and flash does a rescue show? → A: A normal (positive) message at the top-left of the screen, "<pawn> was pulled to safety by the Rescue Statue.", which jumps to the pawn when clicked. There's no letter in the letter stack. The flash is a short glow effect and sound on the spot where the pawn appears, with nothing where they vanished from.
- Q: How do we make "no noticeable slowdown" testable? → A: The auto check runs at most once every 250 game ticks (about 4 seconds at normal speed) and only looks at the colony's own downed pawns on that map. Manual mode and a statue with no charges do no per-check work beyond the recharge timer.

### Scenario review 2026-12-18

The customer reviewed the plain-language list of what the mod will do and confirmed all five points marked **(scenario review)**, with no changes to the scenarios:

1. Auto mode steps in at 10% health or less, or when a pawn would bleed to death within 2 in-game hours: **confirmed**.
2. The statue is 2×2, and rescued pawns land on a free spot next to it: **confirmed**.
3. The rescue ability only shows in manual mode: **confirmed**.
4. A pawn being carried is not rescued until they are put down: **confirmed**.
5. Auto mode skips pawns already in a bed or already by the statue; manual mode can still pick pawns in beds: **confirmed**, and the customer added that "bed" means **anything that counts as a bed**: beds, hospital beds, sleeping spots, and animal beds and animal sleeping spots. Recorded in FR-009, the edge cases and User Story 3, scenario 9.

### Owner decision 2026-12-18 21:50 (testing)

- Q: FR-026 and SC-001 say "no errors or warnings". Does a warning RimWorld or a DLC logs on its own count (for example Ideology's "A hidden ritual precept was missing, adding: Funeral (no corpse)" when loading the test save)? → A: No. These requirements are about Rescue Statue. Any error fails, and so does any warning whose message or stack trace involves Rescue Statue (its code, defs, package ID or files). Other vanilla and DLC warnings are ignored but listed in the test report. Details: qa-report.md, "Log rule".

### Owner decision 2026-12-18 23:13 (testing)

- Q: The test helper can't bring a pawn below about 8.3% health (all limbs gone, vital parts can't be removed), so tests that ask for exactly 8%, 7%, 6%, 5% or 4% fail in setup. What do the tests check instead? → A: The rule is still "10% health or less is rescued, above is not"; nothing in the requirements changes. Tests for "below the line" use any value under 10% that the helper reaches (about 8.3% at the lowest), with no exact targets. Scenarios that compare pawns (lowest health first, US1 scenario 6) use relative health: one pawn clearly lower than another, both under 10%, and assert on the order, not the numbers. The scenarios for exactly 10% and above 10% (30%, 40%, 50%, 60%) keep their exact numbers. This is not a weakening: both sides of the 10% line are still tested. Details: qa-report.md, "Health in tests".

### Playtest 1 bug 2026-12-19 (second playtest build)

- Q: In the playtest, auto mode didn't rescue two badly hurt colonists (10% and bleeding out in seconds; 13%, 2 hours) with 2/2 charges, while manual mode worked. Why? → A: Not reproduced in the plain game. New regression scenarios (tag `@real-ticks`) drive the statue through the game's own tick loop rather than calling `TickRare()` directly, and auto mode rescues as specified. Colonist B was above 10% and, by the bleed-out rule, not yet due (at 2× Longer Days her "2 hours" is 4 standard hours). Colonist A should have been rescued. The likely causes are in her mod setup: the statue's work ran *after* `base.TickRare()`, so an exception from another mod's component on the building (she has a quality-upgrade mod that adds a button to it) would stop every auto check and recharge, and RimWorld reports such an exception only once. Also, one unusual modded-race pawn that throws in the check would stop the whole check. Fix (no requirement change): the statue does its own 250-tick work first, and the auto check checks each pawn on its own, logs one warning naming a pawn it can't check, and goes on with the rest. Her mod list and log are requested to confirm (questions.md).
- Q: The statue's info showed "Recharge time: 1.5 days" at Built (FR-018 says 3 days) and 18 hours at Jade (1.5 days). Why? → A: Not a bug in the statue. The customer's game most likely runs the Longer Days mod at 2×, which makes a day twice as long but deliberately keeps weapon and ability cooldowns at real play time. The statue counts 3 standard days (180,000 ticks), which the game then shows as 1.5 of her longer days. Both readings are exactly half the table, which fits. Whether the recharge should follow a longer day is a question for the customer (questions.md); until she answers, the cooldown stays as specified (standard days).

### Change request C2 2026-12-19 (second playtest build)

- Q: The customer asked (playtest, 2026-12-19 13:13 and 13:15) for auto mode to step in below 25% instead of 10%, "so injured pawns are able to get out of combat with time to spare". The owner suggested making it adjustable, and she asked for it as a button on the statue like one she knows from another mod (a gauge button that opens a small window with the value, a slider, and Cancel / OK). How does it work? → A: FR-027. In auto mode the statue has a gauge button, "Auto rescue below: N%". It opens a window with a slider from 5% to 50% and Cancel / OK. It starts at 25%, and each statue keeps its own value (she confirmed these defaults at 13:27). The owner approved it on 2026-12-19 13:32 ("change C2 now"). The "at or below" rule, the bleed-out rule (under 2 in-game hours), the lowest-health-first order and everything else in auto mode stay as they were. Every acceptance scenario that said "10% health or less" now says "at or below the auto threshold (25% by default)". The earlier answers above (scenario review, Owner decision 23:13) are kept as history: their 10% line is now the threshold. Tests: the "exactly at the line" and "just above the line" checks move from 10% to the 25% default, and new scenarios cover the button, a changed value (lower and higher), clamping to 5-50%, and keeping the value through save/load and packing up. Statues from a save made before the change start at 25%.
- Q: Is the button shown in manual mode? → A: No (our call, like the Rescue button that only shows in manual mode). The threshold only matters in auto mode, so the button appears only there. The value is kept while in manual mode.

### Change request C3 2026-12-19 (second playtest build)

- Q: The customer asked (playtest, 2026-12-19 13:33) for upgrades to take work instead of being installed the moment the materials arrive: "base to level 1 (silver), 150 work … level 1 to level 2 (gold) 300 work … Goes up by 150 work every upgrade level." How does it work? → A: FR-028. Once all of an upgrade's materials have been delivered, a colonist doing **Construction** work goes to the statue and does the upgrade work: 150 for silver, 300 for gold, 450 for jade. When the work is done the upgrade is installed exactly as before (FR-023). The statue keeps rescuing and recharging while it waits for and gets the work. The customer confirmed both defaults (Construction, and the statue keeps working) at 13:35; the owner approved it at 13:35 ("change C3 now").
- Q: What does "150 work" mean in game terms? → A: Our call. It is the number the game shows as "work" for building things (the game's displayed work amount, which is the raw amount divided by 60). So the def holds 9,000 / 18,000 / 27,000, like vanilla's `WorkToBuild`, and the game shows 150 / 300 / 450. A raw 150 would take a colonist about 2 seconds, which would still feel instant. Work goes at the same speed as finishing a vanilla construction (the colonist's Construction Speed), so a colonist at speed 100% needs roughly 2, 4 and 6 in-game hours. The colonist gains Construction experience as when building.
- Q: Smaller decisions → A: Our calls, none changes what she approved. Any colonist with Construction switched on can do it (no minimum skill, as with most buildings). The work can't start until every material is delivered. Work done so far is kept if the colonist is interrupted, when the game is saved and loaded, and when the statue is packed up and reinstalled. Cancelling the upgrade drops the delivered materials next to the statue (as before) and the work done is lost. The materials are used up only when the work is finished. While the work is pending, the statue's info shows how far along it is. Dev mode gets a "finish upgrade work" button so testers can skip it.

### Change request C4 2026-12-19 (second playtest build)

- Q: The customer asked (playtest, 2026-12-19 13:33) to stop the statue from being an easy way to make money, because its market value is very high (about 64,000 silver at jade): "let's make it unable to sell and no trader will sell it to you." What exactly does that cover? → A: FR-029. Every kind of trader: visitors and trade caravans, orbital trade ships, and selling from your own caravan at another settlement. The statue never shows up in a trader's stock either. This holds at every upgrade stage and when the statue is packed up. Its market value and everything else about it stay as they are, so it still counts toward colony wealth. The customer confirmed "every kind of trader" at 13:35; the owner approved it at 13:35 ("change C4 now").
- Q: How is it done? → A: Our call. The game's own setting for this: the statue's def says it can't be traded at all (`tradeability` None). The game then leaves it out of every trade window and every trader's stock, including traders added by other mods that use the game's normal trading. It already had no trade tags (no vanilla trader stocks it on purpose); this also stops traders that pick their stock by category. Side effect: the statue can't be offered as a gift through the trade window either, because that window is where gifts are given. Building it at the sculptor's table, installing, packing up and carrying it in a caravan don't change.
### Change request C1 2026-12-19 (second playtest build)

- Q: The customer asked (playtest, 2026-12-19 12:56) for glowing lights in the tree's branches that show the ready charges. What exactly? → A: FR-030. One blue will-o'-the-wisp (teardrop of blue flame, bright core, soft glow) per charge that is ready to use, drawn over the statue's picture at the five outer branch tips (far left, upper left, top centre, upper right, far right). Nothing shows for used charges or charges not yet unlocked. Plain blue at every upgrade stage (she chose blue, 13:03). The same five spots work at all four stages because the tree and ring keep their shape. The wisp flickers gently. The customer approved the look (art round 4, 13:43) and confirmed the fill order, which is symmetrical at every count: 1 = top centre; 2 = upper left and upper right; 3 = top centre, upper left and upper right; 4 = upper left, upper right, far left and far right; 5 = all five. The owner approved building it (13:11). It adds drawing only: rescue, recharge and upgrade logic do not change.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Saving a downed colonist automatically (Priority: P1)

A player has built the Rescue Statue in their base and left it in auto mode. During a raid, a colonist goes down far out in a field and is close to death. Without the player doing anything, the statue spends a charge and the colonist appears next to the statue with a flash, and a message says who was saved. The colonist is exactly as hurt as before, still bleeding, and a doctor has to treat them.

**Why this priority**: This is the heart of the mod: turning "someone went down way out in the open" into a recoverable moment. A statue that only does this is already worth building.

**Independent Test**: Place a finished statue with charges available in auto mode, down a colonist far from it and bring their health to the auto threshold (25% by default) or below, wait for the statue's next check, and confirm the colonist is now next to the statue, unhealed, with one charge spent and a message shown.

**Acceptance Scenarios**:

1. **Given** a finished statue in auto mode with at least one charge, **When** a colonist anywhere on the same map is downed with health at or below the auto threshold (25% by default), **Then** within a few seconds of game time the colonist is moved to a free spot next to the statue's base and the statue has one charge fewer.
2. **Given** a downed colonist whose health is above the auto threshold and who is not about to bleed to death, **When** the statue is in auto mode, **Then** the statue does not rescue them, and does so as soon as their health falls to the auto threshold or below while still downed (if a charge is left).
7. **Given** a downed colonist whose overall health is above the auto threshold but who will bleed to death in under 2 in-game hours by the game's estimate, **When** the statue is in auto mode with a charge, **Then** the colonist is rescued at the next check.
3. **Given** a rescue has just happened, **When** the pawn arrives, **Then** a flash is shown where they appear and a message names the pawn who was saved.
4. **Given** a rescued pawn had wounds, bleeding and blood loss before the rescue, **When** they arrive at the statue, **Then** their wounds, bleeding, blood loss, other conditions, needs and equipment are exactly the same as before, and they are still downed.
5. **Given** the statue has no charges left, **When** a colonist goes down at or below the auto threshold (25% by default), **Then** nothing happens until a charge comes back; if the colonist is still downed and eligible then, they are rescued.
6. **Given** two or more eligible pawns are downed at or below the auto threshold (25% by default) at the same check, **When** the statue has fewer charges than there are pawns, **Then** the pawns with the lowest health are rescued first, one charge each, until the charges run out.
8. *(C2)* **Given** a new statue in auto mode, **When** the player looks at its buttons, **Then** there is a gauge button reading "Auto rescue below: 25%"; clicking it opens a window with the value, a slider from 5% to 50%, and Cancel / OK. In manual mode the button isn't shown.
9. *(C2)* **Given** the player sets the auto threshold to 15% and presses OK, **When** a colonist is downed at 20% health and not about to bleed to death, **Then** the statue does not rescue them; **and given** the threshold is set to 40%, a colonist downed at 30% is rescued at the next check.
10. *(C2)* **Given** the player moves the slider and presses Cancel, **Then** the threshold stays as it was. **Given** a statue with its threshold changed, **When** the game is saved and loaded, or the statue is packed up and reinstalled, **Then** it keeps its threshold; a second statue on another map keeps its own.

---

### User Story 2 - Picking who to rescue by hand (Priority: P1)

The player switches the statue to manual mode. When someone goes down, the player clicks the statue, chooses its rescue ability and clicks the downed pawn anywhere on the map, whatever their health. The pawn is moved to the statue in the same way as an automatic rescue.

**Why this priority**: Equally core in the approved PRD; it gives players control over when to spend scarce charges.

**Independent Test**: Put the statue in manual mode with a charge, down a colonist at high health far away, use the rescue ability on them, and confirm they arrive next to the statue and a charge is spent. Confirm auto rescues do not happen in manual mode.

**Acceptance Scenarios**:

1. **Given** a statue in manual mode with at least one charge, **When** the player chooses the rescue ability and clicks a downed colonist, slave or colony animal anywhere on the map, **Then** that pawn is rescued whatever their health, and one charge is spent.
2. **Given** a statue in manual mode, **When** an eligible pawn goes down at or below the auto threshold (25% by default), **Then** the statue does not rescue them by itself.
3. **Given** a statue with no charges, **When** the player looks at the rescue ability, **Then** it can't be used and says why (no charges, and how long until the next one).
4. **Given** the player is choosing a target, **When** they point at a pawn that isn't eligible (standing up, a prisoner, guest, enemy, wild animal or corpse), **Then** that pawn can't be chosen.
5. **Given** the statue is in manual mode, **When** the player clicks the mode toggle, **Then** it switches to auto mode (and back again on the next click), and the toggle shows which mode is active.
6. **Given** the statue is in auto mode, **When** the player selects it, **Then** the rescue ability is not shown.

---

### User Story 3 - Who can and can't be saved, and the slave and animal toggles (Priority: P2)

The statue only saves the colony's own people: colonists, slaves and colony animals. Two toggles on the statue let the player stop auto mode from spending charges on slaves or on colony animals. Manual mode ignores the toggles.

**Why this priority**: Needed for the rules the customer approved, including the customer's sign-off request for the toggles, but stories 1 and 2 already deliver value with colonists alone.

**Independent Test**: With each pawn type downed at low health, check which ones auto mode rescues with each toggle on and off, and that manual mode can pick slaves and colony animals with both toggles off.

**Acceptance Scenarios**:

1. **Given** a new statue, **When** the player looks at its toggles, **Then** the slave toggle and the colony animal toggle are both on.
2. **Given** auto mode with both toggles on, **When** a slave (Ideology) or a colony animal is downed at or below the auto threshold (25% by default), **Then** they are rescued like a colonist.
3. **Given** auto mode with the slave toggle off, **When** a slave is downed at or below the auto threshold (25% by default), **Then** the statue does not rescue them, and still rescues colonists and (if that toggle is on) colony animals.
4. **Given** auto mode with the colony animal toggle off, **When** a colony animal is downed at or below the auto threshold (25% by default), **Then** the statue does not rescue it.
5. **Given** both toggles are off, **When** a colonist is downed at or below the auto threshold (25% by default) in auto mode, **Then** the colonist is still rescued: colonists can't be toggled off.
6. **Given** manual mode with both toggles off, **When** the player targets a downed slave or colony animal, **Then** the rescue works.
7. **Given** a downed prisoner, guest, enemy, or wild animal on the map, **When** the statue is in either mode, **Then** it never rescues them and they can't be targeted.
8. **Given** Ideology is not active, **When** the player looks at the statue, **Then** the slave toggle is not shown, and the statue works normally for colonists and colony animals.
9. **Given** auto mode with a charge, **When** a colonist is downed at or below the auto threshold (25% by default) lying in a sleeping spot, or a colony animal is downed at or below the auto threshold (25% by default) lying in an animal bed or animal sleeping spot, **Then** the statue does not rescue them; **and when** the statue is in manual mode, the player can still target and rescue them.

---

### User Story 4 - Building the statue (Priority: P1)

The player orders the statue at the sculptor's table, like other sculptures. Only a colonist with Artistic 7 or higher can make it, for 500 stone blocks of any kind, 500 silver and 50 jade. No research is needed. Once made, it is placed like any sculpture, and only one can stand on a map.

**Why this priority**: Without it there is no statue in a normal game. It is listed after the rescue stories only because those are what the player cares about; it is part of the minimum product.

**Independent Test**: Check the sculptor's table offers the statue with no research, with the listed cost and skill requirement; make one; place it; try to place a second on the same map.

**Acceptance Scenarios**:

1. **Given** a new colony with no research done and a sculptor's table, **When** the player opens the table's bills, **Then** the Rescue Statue can be ordered, costing 500 stone blocks (any kind), 500 silver and 50 jade.
2. **Given** a bill for the statue, **When** only colonists with Artistic below 7 are available, **Then** none of them will make it; a colonist with Artistic 7 or higher will.
3. **Given** a finished statue standing on a map, **When** the player tries to place another one (a new one or a stored one) on the same map, **Then** placement is refused with a message saying only one is allowed per map.
4. **Given** a statue on one map, **When** the player places another statue on a different map (for example a second colony), **Then** it is allowed.
5. **Given** the statue is placed, **When** it is first finished, **Then** it has its full 2 charges, is in auto mode, both toggles are on, and it shows the plain brown tree look.
6. *(C4)* **Given** a statue the colony owns (installed at any upgrade stage, or packed up), **When** the player trades with any trader (a visiting trader or caravan, an orbital trade ship, or their own caravan at another settlement), **Then** the statue is not offered for sale in the trade window.
7. *(C4)* **Given** any trader in the game, **When** its stock is generated, **Then** it never includes a rescue statue.

---

### User Story 5 - Charges and recharging (Priority: P2)

The statue has a small number of charges that come back slowly, one at a time. The player can see how many charges are left and how long until the next one.

**Why this priority**: The limit that keeps raids dangerous; needed for balance, but rescues work without it being visible.

**Independent Test**: Spend charges, advance game time, and confirm one charge returns per cooldown period up to the maximum, with the statue's info showing the count and time remaining.

**Acceptance Scenarios**:

1. **Given** a new (un-upgraded) statue, **When** the player selects it, **Then** it shows 2 of 2 charges and a 3-day cooldown.
2. **Given** a statue below its maximum charges, **When** one full cooldown period of game time passes, **Then** exactly one charge comes back, and the next charge starts its own cooldown if still below the maximum.
3. **Given** a statue at maximum charges, **When** time passes, **Then** nothing builds up: the cooldown only runs while the statue is below its maximum.
4. **Given** a statue below maximum, **When** the player selects it, **Then** it shows the time left until the next charge.
5. **Given** a statue with spent charges and partial recharge progress, **When** the game is saved and loaded, **Then** charges, recharge progress, mode, toggles and upgrade level are exactly as before.

---

### User Story 6 - Upgrading the statue (Priority: P2)

The player can upgrade the statue three times, in order: silver, then gold, then jade. Choosing an upgrade asks colonists to haul the materials to the statue; when they've all been delivered, a colonist does the upgrade work (150, 300, then 450; change request C3) and the upgrade is installed. Each upgrade adds a charge, shortens the cooldown by half a day and makes the tree fancier.

**Why this priority**: The prestige side of the mod. The statue is fully useful without upgrades.

**Independent Test**: Order each upgrade in turn, let colonists haul the materials, and confirm charges, cooldown and look change as in the table.

**Acceptance Scenarios**:

1. **Given** an un-upgraded statue, **When** the player selects it, **Then** only the silver upgrade (500 silver) is offered; gold and jade are not available yet.
2. **Given** the player has ordered the silver upgrade, **When** colonists haul all 500 silver to the statue and a colonist does the upgrade work (scenario 8), **Then** the upgrade is installed: maximum charges become 3, the cooldown becomes 2½ days, and the statue looks like a plain silver tree.
3. **Given** the silver upgrade is installed, **When** the player orders the gold upgrade (200 gold) and it is delivered and worked, **Then** maximum charges become 4, the cooldown 2 days, and the look silver with gold lines.
4. **Given** the gold upgrade is installed, **When** the player orders the jade upgrade (200 jade) and it is delivered and worked, **Then** maximum charges become 5, the cooldown 1½ days, and the look silver with gold lines and green swirls. No further upgrade is offered.
5. **Given** an upgrade is ordered but not all materials are delivered, **When** the player looks at the statue, **Then** it shows what is still needed, and the player can cancel the upgrade; materials already delivered are dropped next to the statue.
6. **Given** an upgrade has just been installed, **When** the player checks the charges, **Then** the statue has gained one extra charge right away (as well as the higher maximum).
7. **Given** the statue is in the middle of a recharge, **When** an upgrade with a shorter cooldown is installed, **Then** the time already passed is kept and counts towards the new, shorter cooldown.
8. *(C3)* **Given** all the materials for an upgrade have been delivered, **When** no colonist has done the upgrade work yet, **Then** the upgrade is not installed (stage, charges and look are unchanged), the statue's info shows the work still to do, and a colonist with Construction switched on goes to the statue and does it. **When** the work is finished (150 for silver, 300 for gold, 450 for jade), **Then** the upgrade is installed as in scenarios 2-4 and 6-7.
9. *(C3)* **Given** an upgrade's work is partly done, **When** the colonist is interrupted, the game is saved and loaded, or the statue is packed up and reinstalled, **Then** the work done so far is kept; **When** the player cancels the upgrade instead, **Then** the materials are dropped next to the statue and the work done is lost.
10. *(C3)* **Given** an upgrade is waiting for materials or work, **When** a colonist goes down far away, **Then** the statue rescues and recharges as normal.

---

### Edge Cases

- **No free space around the base**: the pawn lands on the nearest free, standable spot that can be walked to from the statue. It never lands inside a wall, on an impassable tile or off the map. If no such spot can be found at all, the rescue doesn't happen and no charge is spent.
- **Pawn is being carried** (by an enemy, a friendly or anyone else) or is inside something (a bed is fine; a transport pod, cryptosleep casket or caravan is not): only pawns lying on the map count. A pawn being carried is not eligible until they are put down. *(Confirmed in the scenario review.)*
- **Pawn dies** before the statue's check: corpses are never rescued and no charge is spent.
- **Pawn is already next to the statue**: they are still eligible (the rule is "downed and close to death"), but a pawn already within the statue's landing area (within 2 tiles of it) is skipped by auto mode so it doesn't waste a charge moving them a step.
- **Pawn in a bed** being treated or resting: auto mode skips pawns lying in anything that counts as a bed (beds, hospital beds, sleeping spots, animal beds and animal sleeping spots), so it never drags a patient out of the hospital. Manual mode can still pick them.
- **Same pawn twice**: a rescued pawn who is still at or below the auto threshold is next to the statue, so auto mode won't rescue them again (see above).
- **Statue is unfinished, being moved or minified**: it rescues nobody and the cooldown doesn't run while it's packed up. Reinstalling it keeps its charges, upgrades, mode and toggles.
- **Statue destroyed or deconstructed**: deconstructing returns materials the way any building does in the game, including the share of any installed upgrades' materials; a destroyed statue returns nothing extra. *(We decide; see Assumptions.)*
- **Statue on a different map from the downed pawn**: no rescue. Each statue only covers its own map.
- **Mental breaks**: a downed pawn having a mental state is still eligible if otherwise eligible; the rescue doesn't change their mental state.
- **Mod added to an existing save**: works; the statue simply becomes available to build.

## Requirements *(mandatory)*

### Functional Requirements

**Building**

- **FR-001**: The statue MUST be craftable at the sculptor's table with no research, by a colonist with Artistic 7 or higher, for 500 stone blocks (any kind), 500 silver and 50 jade.
- **FR-002**: Only one statue MAY stand on each map. Placing a second one (new or reinstalled) on the same map MUST be refused with a clear message. Different maps each allow one.
- **FR-003**: A newly finished statue MUST start with full charges (2), auto mode, both toggles on, and the brown tree look.
- **FR-030** *(C1, 2026-12-19)*: The installed statue MUST draw one blue wisp per ready charge (0 to the number of unlocked charges, at most 5) at the branch-tip spots in the fill order given in the Clarifications for C1, and nothing for used or locked charges. The count MUST follow the ready charges at once after a rescue, a recharge, an upgrade that unlocks a charge, saving and loading, and reinstalling. A packed-up (minified) statue draws none. The wisps flicker gently and MUST NOT change any rescue, charge or upgrade behaviour.
- **FR-029** *(C4, 2026-12-19)*: The statue MUST NOT be sellable to any trader (visitors, trade caravans, orbital trade ships, or from the player's caravan at another settlement), installed at any stage or packed up, and no trader's stock MAY ever include one. Its market value does not change.

**Eligibility**

- **FR-004**: A pawn MUST be eligible for rescue only if it is downed, alive, lying on the statue's map (not carried or inside a container), and is a colonist, a slave of the colony, or an animal belonging to the colony.
- **FR-005**: Prisoners, guests, enemies, wild animals, other factions' pawns and corpses MUST never be rescued or targetable.
- **FR-006**: The slave toggle MUST only be shown when Ideology is active. With Ideology inactive, the statue MUST work normally.

**Auto mode**

- **FR-007**: In auto mode the statue MUST, once every 250 game ticks (about 4 seconds at normal speed), rescue each eligible pawn who is close to death, one charge each, lowest overall health first, while it has charges. "Close to death" means overall health (as on the pawn's Health tab) at or below the statue's auto threshold (FR-027; 25% by default), **or** less than 2 in-game hours until death from bleeding by the game's own estimate. *(Changed 2026-12-19 by change request C2: was a fixed 10%.)*
- **FR-027** *(C2, 2026-12-19)*: In auto mode the statue MUST show a gauge button, "Auto rescue below: N%", that opens a small window showing the current value, with a slider from 5% to 50% in steps of 1% and Cancel / OK buttons. OK sets the statue's auto threshold, Cancel leaves it unchanged. A new statue starts at 25%, and so does a statue from a save made before this setting existed. Each statue keeps its own value. The button is hidden in manual mode, where the threshold doesn't apply. The bleed-out rule does not change. The default and the limits live in the def's XML.
- **FR-008**: In auto mode, slaves MUST be skipped when the slave toggle is off, and colony animals MUST be skipped when the animal toggle is off. Colonists MUST always be included.
- **FR-009**: Auto mode MUST skip pawns already within the statue's landing area (within 2 tiles of the statue) and pawns lying in anything the game counts as a bed (beds, hospital beds, sleeping spots, animal beds and animal sleeping spots). Manual mode MUST still allow targeting them.

**Manual mode**

- **FR-010**: In manual mode, and only in manual mode, the statue MUST offer a rescue ability that lets the player click any eligible pawn anywhere on the map, whatever their health and whatever the toggles say.
- **FR-011**: In manual mode the statue MUST NOT rescue anyone by itself.
- **FR-012**: When the statue has no charges, the rescue ability MUST be disabled and say why, including the time until the next charge.
- **FR-013**: A toggle on the statue MUST switch between auto and manual mode and show the current mode.

**The rescue**

- **FR-014**: A rescue MUST move the pawn to a random free, standable spot touching the statue's 2×2 footprint. If there isn't one, it MUST use the nearest free, standable spot that can be walked to from the statue. It MUST never place the pawn in a wall, on an impassable spot or off the map.
- **FR-015**: A rescue MUST NOT change the pawn's health in any way: wounds, bleeding, blood loss, diseases and other conditions, needs, equipment and downed state stay as they were.
- **FR-016**: Each rescue MUST play a short glow effect and sound on the spot where the pawn appears (nothing where they vanished from), and show a positive top-left message naming the pawn ("<pawn> was pulled to safety by the Rescue Statue.") that jumps to the pawn when clicked. No letter is sent.
- **FR-017**: A charge MUST be spent only when the pawn was actually moved.

**Charges and cooldown**

- **FR-018**: Charges and cooldown MUST follow this table:

  | Stage | Max charges | Cooldown per charge |
  |---|---|---|
  | Built | 2 | 3 days |
  | Silver upgrade | 3 | 2½ days |
  | Gold upgrade | 4 | 2 days |
  | Jade upgrade | 5 | 1½ days |

- **FR-019**: Charges MUST come back one at a time, one per cooldown period of in-game time, and only while the statue is below its maximum.
- **FR-020**: Selecting the statue MUST show current and maximum charges and, when below maximum, the time until the next charge.

**Upgrades and looks**

- **FR-021**: The statue MUST offer three upgrades, only in order: silver (500 silver), gold (200 gold), jade (200 jade).
- **FR-022**: Ordering an upgrade MUST have colonists haul its materials to the statue; the upgrade MUST be installed only when all of them have been delivered and its upgrade work is done (FR-028, C3). The player MUST be able to see what is still needed and to cancel; cancelling drops delivered materials next to the statue.
- **FR-028** *(C3, 2026-12-19)*: Once every material of the pending upgrade is delivered, the upgrade MUST NOT be installed until a colonist doing Construction work has done its upgrade work: 150 for silver, 300 for gold, 450 for jade, in the game's displayed work units (9,000 / 18,000 / 27,000 raw, in the def's XML). Work MUST go at the colonist's Construction Speed, as finishing a vanilla construction does, and give Construction experience. Work done MUST be kept through interruptions, saving and loading, and packing up; cancelling drops the materials and loses the work. The materials MUST be used up only when the work is finished. The statue's info MUST show the work progress while it is pending, and the statue MUST keep rescuing and recharging meanwhile. *(Changes FR-022, which installed the upgrade on delivery.)*
- **FR-023**: Installing an upgrade MUST raise the maximum by one, add one charge right away, and switch to the shorter cooldown while keeping recharge time already passed.
- **FR-024**: The statue MUST show a different look per stage: plain brown tree (built), plain silver tree (silver), silver with gold lines (gold), silver with gold lines and green swirls (jade).

**Saving and loading**

- **FR-025**: Charges, recharge progress, upgrade level, upgrade in progress (and materials delivered and upgrade work done so far, FR-028), mode, toggles and the auto threshold (FR-027) MUST survive saving and loading, and minifying and reinstalling the statue.
- **FR-026**: The mod MUST load with no errors or warnings in the dev console, with and without Ideology, and MUST work when added to an existing save.

### Key Entities

- **Rescue Statue**: a sculpture-like building, one per map. Holds its upgrade stage (built, silver, gold, jade), current charges, recharge progress, mode (auto or manual), slave toggle, animal toggle, and any upgrade in progress with the materials delivered so far. Its quality works like any sculpture's (beauty) and does not change charges or cooldown.
- **Upgrade stage**: one of four, in order. Each sets the maximum charges, the cooldown per charge, the cost to reach it and the look.
- **Eligible pawn**: a downed, living colonist, colony slave or colony animal lying on the statue's map.
- **Rescue**: one move of one eligible pawn to the statue, costing one charge, with a flash and a message.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: The mod loads with zero errors and zero warnings in the dev console, with and without Ideology.
- **SC-002**: In auto mode, an eligible pawn at or below the auto threshold (25% by default) is rescued within 5 seconds of game time (at normal speed) of meeting the conditions, whenever a charge is available, in 100% of test runs.
- **SC-003**: In 100% of test runs, a rescued pawn's health conditions before and after the rescue are identical.
- **SC-004**: Prisoners, guests, enemies and wild animals are rescued 0 times across all tests, in both modes.
- **SC-005**: With a toggle off, auto mode rescues 0 pawns of that type; manual mode can still rescue them.
- **SC-006**: Charges and cooldown match the table in FR-018 at every stage, and exactly one charge returns per cooldown period.
- **SC-007**: A second statue can be placed on the same map 0 times.
- **SC-008**: After a save and load, every piece of statue state listed in FR-025 is unchanged.
- **SC-009**: The statue keeps the colony's frame rate steady: the auto check runs at most once every 250 game ticks and only looks at the colony's own downed pawns on that map. Manual mode and a statue with no charges do no per-check work beyond the recharge timer. A manual check confirms there's no visible slowdown in a normal-size colony.

## Assumptions

These fill the gaps the PRD (section 9) left to us. Items marked **(scenario review)** were confirmed by the customer in the scenario review on 2026-12-18 (see Clarifications).

- **"10% health" (scenario review; the 10% became the adjustable auto threshold, 25% by default, in C2 on 2026-12-19)**: overall health as shown on the pawn's Health tab, 10% or less, **or** the game's "bleeding out: death in …" estimate is under 2 in-game hours. Without the second part, a pawn dying mostly from blood loss could die before the first figure reaches 10%. See Clarifications.
- **Statue size (scenario review)**: 2×2, like a large sculpture.
- **Rescue ability only in manual mode (scenario review)**: as the PRD describes; auto mode has no button.
- **Several pawns at once**: lowest overall health is rescued first (PRD's assumption).
- **No free space**: nearest free, standable spot (PRD's assumption). If none at all, no rescue and no charge spent.
- **Carried pawns (scenario review)**: a pawn being carried (for example by a kidnapper) is not on the ground and is not rescued until dropped. Rescuing pawns out of a kidnapper's arms would be a bigger feature.
- **Pawns in beds and pawns already at the statue (scenario review)**: auto mode skips them so it never wastes a charge or pulls a patient out of the hospital. "Bed" means anything that counts as a bed, including sleeping spots and animal beds (the customer's addition). Manual mode can still pick pawns in beds.
- **Upgrade grants a charge**: "+1 charge" means a higher maximum and one extra charge right away.
- **Cooldown change on upgrade**: recharge time already passed carries over to the new, shorter cooldown.
- **Refunds (we decide)**: deconstructing the statue returns materials at the game's normal deconstruction rate, counting installed upgrades' materials as part of its cost. A destroyed statue returns what any destroyed building does.
- **Mod options**: none in v1. The numbers live in the mod's data files so they're easy to change later; we'll ask the customer only if they want in-game options.
- **"500 stone (any kind)"** means 500 stone blocks of one stone type, which affects the statue's beauty and hit points like other sculptures but not its look, which is set by the upgrade stage.
- **Quality**: the statue gets a quality like any sculpture; it only affects beauty.
- **Auto checks** happen every 250 game ticks (about 4 seconds at normal speed) rather than every moment, to keep the game fast. 5 seconds is the most a pawn waits.
- **Days** are in-game days.
- **Combat Extended**: to be checked during planning that "downed" and overall health behave the same there (PRD section 7). Not required for v1 to work.
- **Art**: the four looks are original textures made for this mod.
- **Dependencies**: Harmony is required; Ideology is optional; no other DLC needed.
