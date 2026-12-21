Feature: Rescue Statue
  Spec 001 (specs/001-rescue-statue/spec.md), approved by the customer with the scenario review
  of 2026-12-18. A 2x2 tree-of-life statue that moves downed colonists, slaves and colony animals
  to its base, never heals them, has limited charges that come back one at a time, and can be
  upgraded with silver, gold and jade.

  Scenario names start with the spec scenario they cover (US<story>-<scenario>, FR-<n>, or
  "Edge"). Filter a run per story with the tags @us1 to @us6, or @edge.

  One master test save (owner decision, 2026-12-18 21:11). The test map is defined in the test
  code: fixed seed, 200 by 200 map, temperate, no incidents, game paused, a pen in the south-west
  corner (10..30, 10..30) with the colony's starting colonists parked in it drafted, no colony
  animals, no other pawns, and the test area (70..170, 80..120) cleared to bare, unroofed soil.
  The test code builds that map once by itself and saves it as Pickle/Fixtures/rescue-statue-base.rws,
  stamped with a fingerprint of the definition. Nobody makes it by hand.

  Every scenario's Background:
  - makes sure the master is up to date: it is (re)built only when it is missing, its fingerprint
    no longer matches the definition, or it doesn't load cleanly after a game or mod update
    ("cleanly": no error, and no warning involving Rescue Statue; RimWorld's own and DLC
    warnings are ignored but listed in the test report, owner decision 2026-12-18 21:50);
  - loads it with Pickle's own fixture step (the master is never saved over; a scenario that
    saves writes its own new file);
  - checks the loaded map still matches the definition and quiets the game again;
  - places the statue. Then the scenario spawns what it needs.
  Each scenario starts from a fresh load of the same master, so scenarios don't depend on each
  other or on anything left by an earlier one. Scenarios that use it are tagged @master-save.

  How positions work:
  - The map is 200 by 200, so the statue sits near the middle of it.
  - The statue always stands with its root cell at (100, 100), rotation north, so its footprint
    is the four cells (100..101, 100..101).
  - Everything a scenario places is inside the cleared test area (70..170, 80..120). The starting
    colonists stay in their pen (10..30, 10..30), far outside it.
  - "N cells east of the statue" means the cell (101 + N, 100): N cells beyond the footprint's
    east edge. So "1 cell east" touches the statue, "2 cells east" is inside the 2-tile landing
    area that auto mode skips, and "3 cells east" is just outside it.
  - "next to the statue" means one of the 12 cells touching the footprint.

  How health works (owner decision 2026-12-18 23:13): the test helper can't push a pawn below
  about 8.3% health, so no scenario asks for an exact health under 10%.
  - "with health below 10%" means any value under 10%, whatever the helper reaches.
  - ", lower than "X"" means clearly lower than the already placed pawn X (by a margin), still
    under 10%. Scenarios that compare pawns chain these and assert on the order, never on numbers.
  - The exactly-at-the-line and above-the-line scenarios keep exact numbers (25%, 30%, 40%, 50%, 60%).
  Change request C2 (2026-12-19): the line is no longer a fixed 10%. It is the statue's "auto
  threshold", 25% by default, adjustable 5% to 50% per statue. The rule is unchanged: at or below
  the threshold is rescued, above is not (unless the bleed-out rule applies). "Below 10%" pawns
  are far under every allowed threshold (minimum 5% is below the helper's reach anyway: scenarios
  that need a pawn near a threshold of 5% to 15% use exact numbers of 10% or more), so those
  scenarios still hold at the default. Scenarios tagged @c2 are the C2 additions and changes;
  filter with -Filter c2.

  Change request C3 (2026-12-19): an upgrade is installed only when its materials are delivered AND
  its upgrade work is done (silver 150, gold 300, jade 450 in the game's displayed work units; raw
  9000 / 18000 / 27000). Scenarios tagged @c3 are the C3 additions and changes (the upgrade
  scenarios that used to install on delivery now also finish the work); filter with -Filter c3.
  Work numbers in the steps are displayed units; the steps multiply by 60 for the statue's raw work.

  How time works:
  - "the statue runs its auto check" calls the check that TickRare runs, once, right now.
  - "the statue is ticked for N ticks" calls only the statue's TickRare N/250 times (pawns don't
    tick, so nobody bleeds, heals, or wanders off). It calls TickRare directly and bypasses the
    game's tick scheduling; @real-ticks scenarios use the real loop instead.
  - "the game runs for N ticks" runs the whole game for N real ticks.

  Ideology: scenarios tagged @ideology need Ideology active; @no-ideology need it inactive.
  The first step of each says so and fails as a setup error in the wrong environment.
  The studio's test run always has Ideology on (its mod list is fixed), so the @ideology
  scenarios run every time and the one @no-ideology scenario is tagged @wip: it stays here,
  unchanged, as the statement of what must hold, and is checked by hand until a run without
  Ideology exists (manual check M11). It is never faked.

  Background:
    Given the master test save "rescue-statue-base" is up to date
    And the save "rescue-statue-base" is loaded
    And the loaded map matches the master test map definition
    And a finished rescue statue stands at (100, 100)

  # =============================================================================================
  # User Story 1 - Saving a downed colonist automatically
  # =============================================================================================

  @us1 @c2 @master-save
  Scenario: US1-1 - auto mode moves a colonist downed far away at or below the auto threshold (25% by default) next to the statue
    Given a downed colonist "Ana" lies 40 cells east of the statue with health below 10%
    When the statue runs its auto check
    Then "Ana" is next to the statue
    And "Ana" is still downed
    And the statue has 1 of 2 charges

  @us1 @master-save
  Scenario: US1-1 - the rescue happens within 5 seconds of game time without any help
    Given the colony's standing colonists are drafted
    And a downed colonist "Ana" lies 40 cells east of the statue with health below 10%
    When the game runs for 300 ticks
    Then "Ana" is next to the statue
    And the statue has 1 of 2 charges

  # The "N% health" step lands a pawn in the 1.5 points up to N%, so "25%" is at or just under the line.
  @us1 @c2 @master-save
  Scenario: US1-1 - exactly 25% health (the default auto threshold) counts as close to death
    Given a downed colonist "Ana" lies 40 cells east of the statue with 25% health
    When the statue runs its auto check
    Then "Ana" is next to the statue
    And the statue has 1 of 2 charges

  @us1 @c2 @master-save
  Scenario: US1-2 - a downed colonist above 25% is left alone, then rescued once they fall to 25% or less
    Given a downed colonist "Ana" lies 40 cells east of the statue with 30% health
    When the statue runs its auto check
    Then "Ana" has not moved
    And the statue has 2 of 2 charges
    When the health of "Ana" drops to 25%
    And the statue runs its auto check
    Then "Ana" is next to the statue
    And the statue has 1 of 2 charges

  @us1 @c2 @master-save
  Scenario: US1-2 - a colonist just above 25% (27%) is left alone
    Given a downed colonist "Ana" lies 40 cells east of the statue with 27% health
    When the statue runs its auto check
    Then "Ana" has not moved
    And the statue has 2 of 2 charges
    And no rescue message was posted

  @us1 @c2 @master-save
  Scenario: US1-2 - a colonist above 25% who is bleeding slowly is not rescued
    Given a downed colonist "Ana" lies 40 cells east of the statue with 40% health and bleeding slowly, more than 4 hours from death
    When the statue runs its auto check
    Then "Ana" has not moved
    And the statue has 2 of 2 charges

  @us1 @c2 @master-save
  Scenario: US1-7 - a colonist above 25% who will bleed to death within 2 hours is rescued
    Given a downed colonist "Ana" lies 40 cells east of the statue with 40% health and bleeding out in under 2 hours
    When the statue runs its auto check
    Then "Ana" is next to the statue
    And the statue has 1 of 2 charges

  @us1 @master-save
  Scenario: US1-3 - a rescue posts a positive message naming the pawn, and no letter
    Given a downed colonist "Ana" lies 40 cells east of the statue with health below 10%
    When the statue runs its auto check
    Then a rescue message naming "Ana" was posted
    And no letter was sent

  @us1 @master-save
  Scenario: US1-4 - a rescue never heals: wounds, bleeding, blood loss, needs and gear are unchanged
    Given a downed colonist "Ana" lies 40 cells east of the statue with health below 10%, bleeding and with blood loss
    And I note the condition of "Ana"
    When the statue runs its auto check
    Then "Ana" is next to the statue
    And the condition of "Ana" is unchanged
    And "Ana" is still downed
    And "Ana" is still bleeding

  @us1 @master-save
  Scenario: US1-5 - with no charges nothing happens, and the colonist is rescued when a charge comes back
    Given the statue's charges are set to 0
    And a downed colonist "Ana" lies 40 cells east of the statue with health below 10%
    When the statue runs its auto check
    Then "Ana" has not moved
    And no rescue message was posted
    When the statue is ticked for 180000 ticks
    Then "Ana" is next to the statue
    And the statue has 0 of 2 charges

  @us1 @master-save
  Scenario: US1-6 - with fewer charges than pawns, the lowest health is rescued first
    Given a downed colonist "Ana" lies 40 cells east of the statue with health below 10%
    And a downed colonist "Cal" lies 44 cells east of the statue with health below 10%, lower than "Ana"
    And a downed colonist "Bea" lies 42 cells east of the statue with health below 10%, lower than "Cal"
    When the statue runs its auto check
    Then "Bea" is next to the statue
    And "Cal" is next to the statue
    And "Ana" has not moved
    And the statue has 0 of 2 charges

  # =============================================================================================
  # User Story 1, change request C2 - the adjustable auto threshold (US1-8, US1-9, US1-10, FR-027)
  # The window's Cancel / OK is a screen; scenarios drive the statue's AutoThreshold property (the
  # same one the window's OK writes). The window itself is driven by the last scenario of this
  # block, and looked at by hand in manual check M12. Filter: -Filter "@c2"
  # =============================================================================================

  @us1 @c2 @master-save
  Scenario: US1-8 - a new statue in auto mode starts at 25% and shows the gauge button "Auto rescue below: 25%"
    Then the statue is in auto mode
    And the statue's auto threshold is 25%
    And the statue shows the auto rescue gauge button labelled "Auto rescue below: 25%"

  @us1 @c2 @master-save
  Scenario: US1-8 - in manual mode the gauge button is hidden, and it comes back (with the same value) in auto mode
    Given the statue's auto threshold is set to 15%
    When the statue is switched to manual mode
    Then the statue does not show the auto rescue gauge button
    And the statue's auto threshold is 15%
    When I press the statue's "Mode" button
    Then the statue is in auto mode
    And the statue shows the auto rescue gauge button labelled "Auto rescue below: 15%"

  @us1 @c2 @master-save
  Scenario: US1-8 - the gauge button's label follows the threshold
    Given the statue's auto threshold is set to 40%
    Then the statue shows the auto rescue gauge button labelled "Auto rescue below: 40%"
    Given the statue's auto threshold is set to 5%
    Then the statue shows the auto rescue gauge button labelled "Auto rescue below: 5%"

  @us1 @c2 @master-save
  Scenario: US1-9 - with the threshold at 15%, a colonist at 20% (not bleeding) is not rescued, and is once they fall to 15%
    Given the statue's auto threshold is set to 15%
    And a downed colonist "Ana" lies 40 cells east of the statue with 20% health
    When the statue runs its auto check
    Then "Ana" has not moved
    And the statue has 2 of 2 charges
    And no rescue message was posted
    When the health of "Ana" drops to 15%
    And the statue runs its auto check
    Then "Ana" is next to the statue
    And the statue has 1 of 2 charges

  @us1 @c2 @master-save
  Scenario: US1-9 - with the threshold at 40%, a colonist at 30% is rescued at the next check
    Given the statue's auto threshold is set to 40%
    And a downed colonist "Ana" lies 40 cells east of the statue with 30% health
    When the statue runs its auto check
    Then "Ana" is next to the statue
    And "Ana" is still downed
    And the statue has 1 of 2 charges

  @us1 @c2 @master-save
  Scenario: US1-9 - with the threshold at 40%, a colonist at 50% is still left alone
    Given the statue's auto threshold is set to 40%
    And a downed colonist "Ana" lies 40 cells east of the statue with 50% health
    When the statue runs its auto check
    Then "Ana" has not moved
    And the statue has 2 of 2 charges

  @us1 @c2 @master-save
  Scenario: US1-9 - at the lowest threshold (5%) a colonist just under 10% is left alone
    # "health below 10%" lands between about 8.3% and 10%, which is above 5%.
    Given the statue's auto threshold is set to 5%
    And a downed colonist "Ana" lies 40 cells east of the statue with health below 10%
    When the statue runs its auto check
    Then "Ana" has not moved
    And the statue has 2 of 2 charges

  @us1 @c2 @master-save
  Scenario: US1-9 - a lowered threshold does not switch off the bleed-out rule
    Given the statue's auto threshold is set to 15%
    And a downed colonist "Ana" lies 40 cells east of the statue with 40% health and bleeding out in under 2 hours
    When the statue runs its auto check
    Then "Ana" is next to the statue
    And the statue has 1 of 2 charges

  @us1 @c2 @master-save
  Scenario: US1-9 - with a higher threshold the lowest health is still rescued first
    Given the statue's auto threshold is set to 40%
    And a downed colonist "Ana" lies 40 cells east of the statue with 30% health
    And a downed colonist "Bea" lies 42 cells east of the statue with health below 10%
    And a downed colonist "Cal" lies 44 cells east of the statue with 20% health
    When the statue runs its auto check
    Then "Bea" is next to the statue
    And "Cal" is next to the statue
    And "Ana" has not moved
    And the statue has 0 of 2 charges

  @us1 @c2 @master-save
  Scenario: US1-9 - a value outside 5% to 50% is clamped to the nearest end
    Given the statue's auto threshold is set to 2%
    Then the statue's auto threshold is 5%
    And the statue shows the auto rescue gauge button labelled "Auto rescue below: 5%"
    Given the statue's auto threshold is set to 70%
    Then the statue's auto threshold is 50%
    And the statue shows the auto rescue gauge button labelled "Auto rescue below: 50%"
    Given the statue's auto threshold is set to 0%
    Then the statue's auto threshold is 5%
    Given the statue's auto threshold is set to 100%
    Then the statue's auto threshold is 50%
    Given the statue's auto threshold is set to 5%
    Then the statue's auto threshold is 5%
    Given the statue's auto threshold is set to 50%
    Then the statue's auto threshold is 50%

  @us1 @c2 @master-save
  Scenario: US1-9 - a threshold set above the top (70%) works as 50%: a colonist at 60% is left alone, one at 50% is rescued
    Given the statue's auto threshold is set to 70%
    And a downed colonist "Ana" lies 40 cells east of the statue with 60% health
    And a downed colonist "Bea" lies 42 cells east of the statue with 50% health
    When the statue runs its auto check
    Then "Ana" has not moved
    And "Bea" is next to the statue
    And the statue has 1 of 2 charges

  @us1 @c2 @master-save
  Scenario: US1-10 - the threshold is kept through saving and loading, with the rest of the statue's state
    Given the statue's auto threshold is set to 40%
    And the statue's charges are set to 1
    And the statue's animal toggle is turned off
    When I save and reload the game
    Then the statue's auto threshold is 40%
    And the statue shows the auto rescue gauge button labelled "Auto rescue below: 40%"
    And the statue has 1 of 2 charges
    And the statue is in auto mode
    And the statue's animal toggle is off
    And the master test save "rescue-statue-base" was not changed

  @us1 @c2 @master-save
  Scenario: US1-10 - the threshold is kept through packing the statue up and reinstalling it
    Given the statue's auto threshold is set to 15%
    When the statue is packed up
    And the packed-up statue is reinstalled at (100, 100)
    Then the statue's auto threshold is 15%
    And the statue shows the auto rescue gauge button labelled "Auto rescue below: 15%"

  @us1 @c2 @master-save
  Scenario: US1-10 - a statue from a save made before the change (no saved threshold) starts at 25%
    Given the statue's auto threshold is set to 40%
    When I save and reload the game with the statue's saved auto threshold removed
    Then the statue's auto threshold is 25%
    And the statue shows the auto rescue gauge button labelled "Auto rescue below: 25%"

  @us1 @c2 @master-save
  Scenario: US1-10 - the window's slider runs 5% to 50%, Cancel leaves the threshold as it was, OK applies it
    Given the statue's auto threshold is set to 30%
    When I open the statue's auto rescue window
    Then the auto rescue window's slider runs from 5% to 50%
    When I move the auto rescue window's slider to 45%
    And I press the auto rescue window's "Cancel" button
    Then the statue's auto threshold is 30%
    When I open the statue's auto rescue window
    And I move the auto rescue window's slider to 45%
    And I press the auto rescue window's "OK" button
    Then the statue's auto threshold is 45%

  # =============================================================================================
  # User Story 2 - Picking who to rescue by hand
  # =============================================================================================

  @us2 @master-save
  Scenario: US2-1 - manual mode rescues a downed colonist and a colony animal whatever their health
    Given the statue is switched to manual mode
    And a downed colonist "Ana" lies 40 cells east of the statue with 60% health
    And a downed colony-animal "Rex" lies 42 cells east of the statue with 60% health
    When I use the statue's Rescue button on "Ana"
    Then "Ana" is next to the statue
    And "Ana" is still downed
    And the statue has 1 of 2 charges
    When I use the statue's Rescue button on "Rex"
    Then "Rex" is next to the statue
    And the statue has 0 of 2 charges

  @us2 @ideology @master-save
  Scenario: US2-1 - manual mode rescues a downed slave whatever their health
    Given Ideology is active
    And the statue is switched to manual mode
    And a downed slave "Sol" lies 40 cells east of the statue with 60% health
    When I use the statue's Rescue button on "Sol"
    Then "Sol" is next to the statue
    And the statue has 1 of 2 charges

  @us2 @master-save
  Scenario: US2-2 - manual mode never rescues anyone by itself
    Given the colony's standing colonists are drafted
    And the statue is switched to manual mode
    And a downed colonist "Ana" lies 40 cells east of the statue with health below 10%
    When the statue runs its auto check
    And the game runs for 300 ticks
    Then "Ana" is not next to the statue
    And the statue has 2 of 2 charges
    And no rescue message was posted

  @us2 @master-save
  Scenario: US2-3 - with no charges the Rescue button is disabled and says when the next charge comes
    Given the statue is switched to manual mode
    And the statue's charges are set to 0
    And a downed colonist "Ana" lies 40 cells east of the statue with 60% health
    Then the statue shows the "Rescue" button
    And the statue's Rescue button is disabled, saying how long until the next charge
    And trying the statue's rescue on "Ana" fails
    And "Ana" has not moved

  @us2 @master-save
  Scenario: US2-4 - pawns that aren't eligible can't be picked as a rescue target
    Given the statue is switched to manual mode
    And a new colonist "Stan" stands 30 cells east of the statue
    And a downed prisoner "Pim" lies 40 cells east of the statue with 50% health
    And a downed guest "Gus" lies 42 cells east of the statue with 50% health
    And a downed enemy "Eno" lies 44 cells east of the statue with 50% health
    And a downed wild-animal "Wil" lies 46 cells east of the statue with 50% health
    And a downed colonist "Dee" lies 48 cells east of the statue with 50% health
    And "Dee" dies
    Then the statue's Rescue button can't target "Stan"
    And the statue's Rescue button can't target "Pim"
    And the statue's Rescue button can't target "Gus"
    And the statue's Rescue button can't target "Eno"
    And the statue's Rescue button can't target "Wil"
    And the statue's Rescue button can't target the corpse of "Dee"
    And the statue has 2 of 2 charges

  @us2 @master-save
  Scenario: US2-5 - the mode button switches between auto and manual and shows the active mode
    Then the statue is in auto mode
    And the statue's info shows "Mode: Auto"
    When I press the statue's "Mode" button
    Then the statue is in manual mode
    And the statue's info shows "Mode: Manual"
    When I press the statue's "Mode" button
    Then the statue is in auto mode
    And the statue's info shows "Mode: Auto"

  @us2 @master-save
  Scenario: US2-6 - in auto mode the Rescue button is not shown; in manual mode it is
    Then the statue does not show the "Rescue" button
    When the statue is switched to manual mode
    Then the statue shows the "Rescue" button

  # =============================================================================================
  # User Story 3 - Who can and can't be saved, and the slave and animal toggles
  # =============================================================================================

  @us3 @master-save
  Scenario: US3-1 - a new statue has both toggles on
    Then the statue's slave toggle is on
    And the statue's animal toggle is on
    And the statue shows the "Rescue animals" button

  @us3 @ideology @master-save
  Scenario: US3-1 - with Ideology, the slave toggle is shown and on
    Given Ideology is active
    Then the statue shows the "Rescue slaves" button
    And the statue's slave toggle is on

  @us3 @master-save
  Scenario: US3-2 - auto mode rescues a colony animal like a colonist
    Given a downed colony-animal "Rex" lies 40 cells east of the statue with health below 10%
    When the statue runs its auto check
    Then "Rex" is next to the statue
    And the statue has 1 of 2 charges
    And a rescue message naming "Rex" was posted

  @us3 @ideology @master-save
  Scenario: US3-2 - auto mode with both toggles on rescues a slave and a colony animal
    Given Ideology is active
    And a downed slave "Sol" lies 40 cells east of the statue with health below 10%
    And a downed colony-animal "Rex" lies 42 cells east of the statue with health below 10%
    When the statue runs its auto check
    Then "Sol" is next to the statue
    And "Rex" is next to the statue
    And the statue has 0 of 2 charges

  @us3 @ideology @master-save
  Scenario: US3-3 - with the slave toggle off, slaves are skipped and colonists and animals still rescued
    Given Ideology is active
    And I press the statue's "Rescue slaves" button
    And a downed colony-animal "Rex" lies 44 cells east of the statue with health below 10%
    And a downed colonist "Ana" lies 42 cells east of the statue with health below 10%, lower than "Rex"
    And a downed slave "Sol" lies 40 cells east of the statue with health below 10%, lower than "Ana"
    Then the statue's slave toggle is off
    When the statue runs its auto check
    Then "Sol" has not moved
    And "Ana" is next to the statue
    And "Rex" is next to the statue
    And the statue has 0 of 2 charges

  @us3 @master-save
  Scenario: US3-4 - with the animal toggle off, colony animals are skipped
    Given I press the statue's "Rescue animals" button
    And a downed colonist "Ana" lies 42 cells east of the statue with health below 10%
    And a downed colony-animal "Rex" lies 40 cells east of the statue with health below 10%, lower than "Ana"
    Then the statue's animal toggle is off
    When the statue runs its auto check
    Then "Rex" has not moved
    And "Ana" is next to the statue
    And the statue has 1 of 2 charges

  @us3 @master-save
  Scenario: US3-5 - colonists are rescued even with both toggles off
    Given the statue's slave toggle is turned off
    And the statue's animal toggle is turned off
    And a downed colonist "Ana" lies 40 cells east of the statue with health below 10%
    When the statue runs its auto check
    Then "Ana" is next to the statue
    And the statue has 1 of 2 charges

  @us3 @master-save
  Scenario: US3-6 - manual mode ignores the toggles for colony animals
    Given the statue's slave toggle is turned off
    And the statue's animal toggle is turned off
    And the statue is switched to manual mode
    And a downed colony-animal "Rex" lies 40 cells east of the statue with health below 10%
    When I use the statue's Rescue button on "Rex"
    Then "Rex" is next to the statue
    And the statue has 1 of 2 charges

  @us3 @ideology @master-save
  Scenario: US3-6 - manual mode ignores the toggles for slaves
    Given Ideology is active
    And the statue's slave toggle is turned off
    And the statue's animal toggle is turned off
    And the statue is switched to manual mode
    And a downed slave "Sol" lies 40 cells east of the statue with health below 10%
    When I use the statue's Rescue button on "Sol"
    Then "Sol" is next to the statue
    And the statue has 1 of 2 charges

  @us3 @master-save
  Scenario: US3-7 - auto mode never rescues prisoners, guests, enemies or wild animals
    Given a downed prisoner "Pim" lies 40 cells east of the statue with health below 10%
    And a downed guest "Gus" lies 42 cells east of the statue with health below 10%
    And a downed enemy "Eno" lies 44 cells east of the statue with health below 10%
    And a downed wild-animal "Wil" lies 46 cells east of the statue with health below 10%
    When the statue runs its auto check
    Then "Pim" has not moved
    And "Gus" has not moved
    And "Eno" has not moved
    And "Wil" has not moved
    And the statue has 2 of 2 charges
    And no rescue message was posted

  @us3 @master-save
  Scenario: US3-7 - manual mode can't target or rescue prisoners, guests, enemies or wild animals
    Given the statue is switched to manual mode
    And a downed prisoner "Pim" lies 40 cells east of the statue with health below 10%
    And a downed guest "Gus" lies 42 cells east of the statue with health below 10%
    And a downed enemy "Eno" lies 44 cells east of the statue with health below 10%
    And a downed wild-animal "Wil" lies 46 cells east of the statue with health below 10%
    Then the statue's Rescue button can't target "Pim"
    And the statue's Rescue button can't target "Gus"
    And the statue's Rescue button can't target "Eno"
    And the statue's Rescue button can't target "Wil"
    And trying the statue's rescue on "Pim" fails
    And trying the statue's rescue on "Gus" fails
    And trying the statue's rescue on "Eno" fails
    And trying the statue's rescue on "Wil" fails
    And the statue has 2 of 2 charges

  # @wip: needs a run without Ideology, which the studio's fixed test mod list can't give.
  # Checked by hand instead (manual check M11). Do not remove the tag to make it "pass".
  @us3 @no-ideology @wip @master-save
  Scenario: US3-8 - without Ideology there is no slave toggle and colonists and animals are rescued
    Given Ideology is not active
    And a downed colonist "Ana" lies 40 cells east of the statue with health below 10%
    And a downed colony-animal "Rex" lies 42 cells east of the statue with health below 10%
    Then the statue does not show the "Rescue slaves" button
    And the statue shows the "Rescue animals" button
    When the statue runs its auto check
    Then "Ana" is next to the statue
    And "Rex" is next to the statue
    And the statue has 0 of 2 charges

  @us3 @master-save
  Scenario: US3-9 - auto mode skips pawns on anything that counts as a bed
    Given a downed colonist "Ana" has collapsed on a "SleepingSpot" 40 cells east of the statue with health below 10%
    And a downed colonist "Bea" lies in a "Bed" 42 cells east of the statue with health below 10%
    And a downed colonist "Cal" lies in a "HospitalBed" 44 cells east of the statue with health below 10%
    And a downed colony-animal "Rex" has collapsed on a "AnimalBed" 46 cells east of the statue with health below 10%
    And a downed colony-animal "Max" lies in a "AnimalSleepingSpot" 48 cells east of the statue with health below 10%
    When the statue runs its auto check
    Then "Ana" has not moved
    And "Bea" has not moved
    And "Cal" has not moved
    And "Rex" has not moved
    And "Max" has not moved
    And the statue has 2 of 2 charges

  @us3 @master-save
  Scenario: US3-9 - manual mode can still rescue pawns on a sleeping spot or an animal bed
    Given the statue is switched to manual mode
    And a downed colonist "Ana" has collapsed on a "SleepingSpot" 40 cells east of the statue with health below 10%
    And a downed colony-animal "Rex" has collapsed on a "AnimalBed" 42 cells east of the statue with health below 10%
    When I use the statue's Rescue button on "Ana"
    And I use the statue's Rescue button on "Rex"
    Then "Ana" is next to the statue
    And "Rex" is next to the statue
    And the statue has 0 of 2 charges

  # =============================================================================================
  # User Story 4 - Building the statue (the bill, cost and skill rules are in rescue-statue-defs.feature)
  # =============================================================================================

  @us4 @master-save
  Scenario: US4-2 - a colonist with Artistic 6 can't make the statue; one with Artistic 7 can
    Given a new colonist "Six" with Artistic 6 stands 30 cells east of the statue
    And a new colonist "Sev" with Artistic 7 stands 32 cells east of the statue
    Then "Six" can't make the rescue statue
    And "Sev" can make the rescue statue

  @us4 @master-save
  Scenario: US4-3 - a second new statue can't be placed on the same map
    Then placing a new rescue statue at (120, 100) is refused with the one-per-map message

  @us4 @master-save
  Scenario: US4-3 - a stored (packed-up) second statue can't be installed on the same map
    Given a packed-up second rescue statue lies at (120, 105)
    Then installing the packed-up second statue at (120, 100) is refused with the one-per-map message

  @us4 @edge @master-save
  Scenario: US4-3 - a statue waiting to be installed also blocks a second one
    Given the statue is packed up
    And an install blueprint for the packed-up statue is placed at (110, 100)
    Then placing a new rescue statue at (120, 100) is refused with the one-per-map message

  @us4 @edge @master-save
  Scenario: US4-3 - moving the one statue elsewhere on the same map is allowed
    Then moving the statue to (120, 100) is allowed

  @us4 @master-save
  Scenario: US4-5 - a newly finished statue has 2 charges, auto mode, both toggles on and the brown look
    Then the statue is at the "built" stage
    And the statue has 2 of 2 charges
    And the statue is in auto mode
    And the statue's slave toggle is on
    And the statue's animal toggle is on
    And the statue has no upgrade pending
    And the statue is drawn with the "RescueStatue_Brown" texture
    And the statue's info shows "Stage: Built"

  # ---------------------------------------------------------------------------------------------
  # C4 (FR-029, US4-6 and US4-7): the statue can't be sold to any trader and no trader stocks it.
  # "Can't be sold" uses the game's own check, TradeUtility.PlayerSellableNow, against a real
  # orbital trade ship and a real caravan-style trader. Every "can't be sold" step first proves the
  # trader is real by checking that a control item (Steel) IS sellable to it, so a broken trader
  # can't make the test pass. Filter: -Filter "@c4"
  # ---------------------------------------------------------------------------------------------
  @us4 @c4 @master-save
  Scenario: US4-6 - FR-029 - an installed statue (base stage) can't be sold to an orbital trader
    Then the statue is at the "built" stage
    And the statue can't be sold to the "orbital" trader

  @us4 @c4 @master-save
  Scenario: US4-6 - FR-029 - an installed statue (base stage) can't be sold to a caravan trader
    Then the statue can't be sold to the "caravan" trader

  @us4 @c4 @master-save
  Scenario: US4-6 - FR-029 - an installed jade statue can't be sold to an orbital trader
    Given the statue has been upgraded to "silver"
    And the statue has been upgraded to "gold"
    And the statue has been upgraded to "jade"
    Then the statue is at the "jade" stage
    And the statue can't be sold to the "orbital" trader
    And the statue can't be sold to the "caravan" trader

  @us4 @c4 @master-save
  Scenario: US4-6 - FR-029 - a packed-up statue can't be sold to an orbital trader
    Given the statue is packed up
    Then the packed-up statue can't be sold to the "orbital" trader

  @us4 @c4 @master-save
  Scenario: US4-6 - FR-029 - a packed-up statue can't be sold to a caravan trader
    Given the statue is packed up
    Then the packed-up statue can't be sold to the "caravan" trader

  @us4 @c4 @edge @master-save
  Scenario: US4-6 - FR-029 - a packed-up jade statue can't be sold to any trader
    Given the statue has been upgraded to "silver"
    And the statue has been upgraded to "gold"
    And the statue has been upgraded to "jade"
    And the statue is packed up
    Then the packed-up statue can't be sold to the "orbital" trader
    And the packed-up statue can't be sold to the "caravan" trader

  # ---- C4 regression: other mods that make the statue sellable (found in a playtest: a modded
  # black-market orbital trader bought a packed-up statue). We can't load that mod, so each
  # mechanism is simulated. Each step below sets the simulation up, runs the same "can't be
  # sold" check as above (including the Steel control), and removes the simulation in a finally
  # block, so a failing scenario can't leave the def or the patch behind for the next one.
  # Filter: -Filter "@c4" (or "@c4-compat" for just these).

  # Mechanism 1: another mod sets the statue def's tradeability to All while a trade runs.
  @us4 @c4 @c4-compat @master-save
  Scenario: FR-029 - another mod sets the statue's tradeability to All: the installed statue still can't be sold
    Then with another mod forcing the statue's tradeability to "All", the statue can't be sold to the "orbital" trader
    And with another mod forcing the statue's tradeability to "All", the statue can't be sold to the "caravan" trader

  @us4 @c4 @c4-compat @master-save
  Scenario: FR-029 - another mod sets the statue's tradeability to All: the packed-up statue still can't be sold
    Given the statue is packed up
    Then with another mod forcing the statue's tradeability to "All", the packed-up statue can't be sold to the "orbital" trader
    And with another mod forcing the statue's tradeability to "All", the packed-up statue can't be sold to the "caravan" trader

  @us4 @c4 @c4-compat @edge @master-save
  Scenario: FR-029 - another mod sets the statue's tradeability to All: a packed-up jade statue still can't be sold
    Given the statue has been upgraded to "silver"
    And the statue has been upgraded to "gold"
    And the statue has been upgraded to "jade"
    And the statue is packed up
    Then with another mod forcing the statue's tradeability to "All", the packed-up statue can't be sold to the "orbital" trader
    And with another mod forcing the statue's tradeability to "All", the packed-up statue can't be sold to the "caravan" trader

  # Mechanism 2: another mod's postfix on TradeUtility.PlayerSellableNow forces true.
  @us4 @c4 @c4-compat @master-save
  Scenario: FR-029 - another mod's PlayerSellableNow postfix says yes to everything: the installed statue still can't be sold
    Then with another mod's postfix forcing PlayerSellableNow to true, the statue can't be sold to the "orbital" trader
    And with another mod's postfix forcing PlayerSellableNow to true, the statue can't be sold to the "caravan" trader

  @us4 @c4 @c4-compat @master-save
  Scenario: FR-029 - another mod's PlayerSellableNow postfix says yes to everything: the packed-up statue still can't be sold
    Given the statue is packed up
    Then with another mod's postfix forcing PlayerSellableNow to true, the packed-up statue can't be sold to the "orbital" trader
    And with another mod's postfix forcing PlayerSellableNow to true, the packed-up statue can't be sold to the "caravan" trader

  @us4 @c4 @c4-compat @edge @master-save
  Scenario: FR-029 - another mod's PlayerSellableNow postfix says yes to everything: a packed-up jade statue still can't be sold
    Given the statue has been upgraded to "silver"
    And the statue has been upgraded to "gold"
    And the statue has been upgraded to "jade"
    And the statue is packed up
    Then with another mod's postfix forcing PlayerSellableNow to true, the packed-up statue can't be sold to the "orbital" trader
    And with another mod's postfix forcing PlayerSellableNow to true, the packed-up statue can't be sold to the "caravan" trader

  # The point of the change: the value stays (the statue still counts toward colony wealth).
  @us4 @c4 @edge @master-save
  Scenario: FR-029 - the installed statue still has its market value and still counts toward the map's building wealth
    Then the statue's market value is above 0 silver
    And the map's building wealth includes the statue's market value

  # Packing up and reinstalling must keep working (the change only removes trading).
  @us4 @c4 @edge @master-save
  Scenario: FR-029 - a statue that can't be traded can still be packed up and reinstalled
    When the statue is packed up
    And the packed-up statue is reinstalled at (100, 100)
    Then the statue is at the "built" stage
    And the statue can't be sold to the "orbital" trader

  # Stock generated for real, many times, for every trader kind in the game (slow; the
  # deterministic version of this check is in rescue-statue-defs.feature).
  @us4 @c4 @slow @timeout:600 @master-save
  Scenario: US4-7 - FR-029 - generating the stock of every trader kind 20 times never produces a rescue statue
    Then generating the stock of every trader kind 20 times never produces a rescue statue

  @us4 @c4 @master-save
  Scenario: US4-7 - FR-029 - a generated orbital trade ship never stocks a rescue statue
    Then no orbital trade ship's generated stock contains a rescue statue

  # ---------------------------------------------------------------------------------------------
  # C1 (FR-030): one blue wisp per ready charge, drawn over the statue at the branch tips.
  # Pixels are not tested. The tests ask the statue which spots it draws wisps at, through a
  # read-only accessor that the drawing code itself uses (Building_RescueStatue.WispSpotIndices,
  # spot 0 = far left, 1 = upper left, 2 = top centre, 3 = upper right, 4 = far right; empty when
  # the statue is not spawned, e.g. packed up). Spots are named in the steps, in that order.
  # Fill order: 1 = top centre; 2 = upper left + upper right; 3 = top centre + upper left + upper
  # right; 4 = upper left, upper right, far left, far right; 5 = all. The pure fill-order table
  # is also checked without a save in rescue-statue-defs.feature. Looks and flicker: manual M28-M33.
  # Filter: -Filter "@c1"
  # ---------------------------------------------------------------------------------------------
  @us5 @c1 @master-save
  Scenario: FR-030 - built stage (2 charges): 0, 1 and 2 ready charges show 0, 1 and 2 wisps in the approved spots
    Then the statue has 2 of 2 charges
    And the statue shows 2 wisps
    And the statue's wisps are at "upper left, upper right"
    Given the statue's charges are set to 1
    Then the statue shows 1 wisps
    And the statue's wisps are at "top centre"
    Given the statue's charges are set to 0
    Then the statue shows no wisps

  @us5 @c1 @master-save
  Scenario: FR-030 - silver stage (3 charges): 0 to 3 ready charges show that many wisps in the approved spots
    Given the statue has been upgraded to "silver"
    Then the statue has 3 of 3 charges
    And the statue shows 3 wisps
    And the statue's wisps are at "top centre, upper left, upper right"
    Given the statue's charges are set to 2
    Then the statue's wisps are at "upper left, upper right"
    Given the statue's charges are set to 1
    Then the statue's wisps are at "top centre"
    Given the statue's charges are set to 0
    Then the statue shows no wisps

  @us5 @c1 @master-save
  Scenario: FR-030 - gold stage (4 charges): 0 to 4 ready charges show that many wisps in the approved spots
    Given the statue has been upgraded to "silver"
    And the statue has been upgraded to "gold"
    Then the statue has 4 of 4 charges
    And the statue shows 4 wisps
    And the statue's wisps are at "far left, upper left, upper right, far right"
    Given the statue's charges are set to 3
    Then the statue's wisps are at "top centre, upper left, upper right"
    Given the statue's charges are set to 2
    Then the statue's wisps are at "upper left, upper right"
    Given the statue's charges are set to 1
    Then the statue's wisps are at "top centre"
    Given the statue's charges are set to 0
    Then the statue shows no wisps

  @us5 @c1 @master-save
  Scenario: FR-030 - jade stage (5 charges): 0 to 5 ready charges show that many wisps in the approved spots
    Given the statue has been upgraded to "silver"
    And the statue has been upgraded to "gold"
    And the statue has been upgraded to "jade"
    Then the statue has 5 of 5 charges
    And the statue shows 5 wisps
    And the statue's wisps are at "far left, upper left, top centre, upper right, far right"
    Given the statue's charges are set to 4
    Then the statue's wisps are at "far left, upper left, upper right, far right"
    Given the statue's charges are set to 3
    Then the statue's wisps are at "top centre, upper left, upper right"
    Given the statue's charges are set to 2
    Then the statue's wisps are at "upper left, upper right"
    Given the statue's charges are set to 1
    Then the statue's wisps are at "top centre"
    Given the statue's charges are set to 0
    Then the statue shows no wisps

  # The same five spots at every stage: the same count gives the same spots at silver, gold and jade.
  @us5 @c1 @edge @master-save
  Scenario: FR-030 - the same ready-charge count uses the same spots at every upgrade stage
    Given the statue has been upgraded to "silver"
    Then the statue's wisps are at "top centre, upper left, upper right"
    Given the statue has been upgraded to "gold"
    And the statue's charges are set to 3
    Then the statue's wisps are at "top centre, upper left, upper right"
    Given the statue has been upgraded to "jade"
    And the statue's charges are set to 3
    Then the statue's wisps are at "top centre, upper left, upper right"

  # Used or locked charges show nothing: the wisp count is the ready count, never the maximum.
  @us5 @c1 @edge @master-save
  Scenario: FR-030 - a locked charge shows no wisp, so a built statue never shows more than 2
    Then the statue has 2 of 2 charges
    And the statue shows 2 wisps
    And the statue's wisps do not include "far left"
    And the statue's wisps do not include "far right"
    And the statue's wisps do not include "top centre"

  # --- the count follows the charges at once ---
  @us1 @us5 @c1 @master-save
  Scenario: FR-030 - after a rescue the wisp count drops by one, to the next spots in the order
    Given the statue has been upgraded to "silver"
    And the statue has been upgraded to "gold"
    And the statue has been upgraded to "jade"
    And a downed colonist "Ana" lies 40 cells east of the statue with health below 10%
    When the statue runs its auto check
    Then "Ana" is next to the statue
    And the statue has 4 of 5 charges
    And the statue shows 4 wisps
    And the statue's wisps are at "far left, upper left, upper right, far right"

  @us1 @us5 @c1 @master-save
  Scenario: FR-030 - the last charge spent leaves no wisps, and a statue with no charges rescues nobody and shows none
    Given the statue's charges are set to 1
    And a downed colonist "Ana" lies 40 cells east of the statue with health below 10%
    When the statue runs its auto check
    Then the statue has 0 of 2 charges
    And the statue shows no wisps
    Given a downed colonist "Bea" lies 41 cells east of the statue with health below 10%
    When the statue runs its auto check
    Then "Bea" has not moved
    And the statue shows no wisps

  @us5 @c1 @master-save
  Scenario: FR-030 - a recharge brings a wisp back, one at a time, in the approved order
    Given the statue's charges are set to 0
    Then the statue shows no wisps
    When the statue is ticked for 179750 ticks
    Then the statue shows no wisps
    When the statue is ticked for 250 ticks
    Then the statue has 1 of 2 charges
    And the statue's wisps are at "top centre"
    When the statue is ticked for 180000 ticks
    Then the statue has 2 of 2 charges
    And the statue's wisps are at "upper left, upper right"

  @us5 @us6 @c1 @master-save
  Scenario: FR-030 - an upgrade that unlocks a charge adds a wisp at once
    Given the statue's charges are set to 1
    Then the statue's wisps are at "top centre"
    When I press the statue's "Upgrade" button
    And 500 "Silver" is delivered to the statue
    Then the statue shows 1 wisps
    When the rest of the upgrade work is done
    Then the statue has 2 of 3 charges
    And the statue shows 2 wisps
    And the statue's wisps are at "upper left, upper right"

  @us5 @us6 @c1 @master-save
  Scenario: FR-030 - a part-done upgrade (materials and work not finished) changes no wisps
    Given the statue's charges are set to 1
    When I press the statue's "Upgrade" button
    And 500 "Silver" is delivered to the statue
    And 60 work is done on the statue's upgrade
    Then the statue is at the "built" stage
    And the statue shows 1 wisps
    And the statue's wisps are at "top centre"

  # --- survives save/load and packing up ---
  @us5 @c1 @master-save
  Scenario: FR-030 - saving and loading keeps the wisps for the ready charges
    Given the statue has been upgraded to "silver"
    And the statue has been upgraded to "gold"
    And the statue's charges are set to 3
    When I save and reload the game
    Then the statue has 3 of 4 charges
    And the statue shows 3 wisps
    And the statue's wisps are at "top centre, upper left, upper right"
    And the master test save "rescue-statue-base" was not changed

  @us5 @c1 @edge @master-save
  Scenario: FR-030 - saving and loading with no ready charges still shows none
    Given the statue's charges are set to 0
    When I save and reload the game
    Then the statue shows no wisps

  @us4 @us5 @c1 @master-save
  Scenario: FR-030 - a packed-up statue draws no wisps, and the reinstalled statue shows the wisps for its ready charges again
    Given the statue has been upgraded to "silver"
    And the statue's charges are set to 2
    When the statue is packed up
    Then the packed-up statue shows no wisps
    When the packed-up statue is reinstalled at (100, 100)
    Then the statue has 2 of 3 charges
    And the statue shows 2 wisps
    And the statue's wisps are at "upper left, upper right"

  @us4 @us5 @c1 @edge @master-save
  Scenario: FR-030 - a statue packed up with all its charges ready is reinstalled with all its wisps
    Given the statue has been upgraded to "silver"
    And the statue has been upgraded to "gold"
    And the statue has been upgraded to "jade"
    When the statue is packed up
    Then the packed-up statue shows no wisps
    When the packed-up statue is reinstalled at (100, 100)
    Then the statue shows 5 wisps
    And the statue's wisps are at "far left, upper left, top centre, upper right, far right"

  # --- drawing only: no logic change, no draw errors ---
  @us5 @c1 @edge @master-save
  Scenario: FR-030 - drawing the wisps many times changes no charge, cooldown or recharge progress and logs no error
    Given the statue has been upgraded to "silver"
    And the statue has been upgraded to "gold"
    And the statue's charges are set to 2
    And the statue is ticked for 90000 ticks
    When the statue is drawn 60 times without errors
    Then the statue has 2 of 4 charges
    And the statue's recharge progress is 90000 ticks
    And the statue's cooldown is 120000 ticks
    And the statue shows 2 wisps

  @us5 @c1 @edge @master-save
  Scenario: FR-030 - the statue draws without errors at every count from 0 to 5 ready charges
    Given the statue has been upgraded to "silver"
    And the statue has been upgraded to "gold"
    And the statue has been upgraded to "jade"
    Then the statue is drawn 5 times without errors
    Given the statue's charges are set to 3
    Then the statue is drawn 5 times without errors
    Given the statue's charges are set to 0
    Then the statue is drawn 5 times without errors

  # =============================================================================================
  # User Story 5 - Charges and recharging
  # =============================================================================================

  @us5 @master-save
  Scenario: US5-1 - a new statue shows 2 of 2 charges and a 3-day cooldown
    Then the statue has 2 of 2 charges
    And the statue's cooldown is 180000 ticks
    And the statue's info shows "Charges: 2 / 2"
    And the statue's info shows "3 days"

  @us5 @master-save
  Scenario: US5-2 - one charge comes back per full cooldown, one at a time
    Given the statue's charges are set to 0
    When the statue is ticked for 179750 ticks
    Then the statue has 0 of 2 charges
    When the statue is ticked for 250 ticks
    Then the statue has 1 of 2 charges
    And the statue's recharge progress is 0 ticks
    When the statue is ticked for 180000 ticks
    Then the statue has 2 of 2 charges

  @us5 @master-save
  Scenario: US5-3 - nothing builds up while the statue is full
    When the statue is ticked for 120000 ticks
    Then the statue has 2 of 2 charges
    And the statue's recharge progress is 0 ticks
    Given the statue's charges are set to 1
    When the statue is ticked for 179750 ticks
    Then the statue has 1 of 2 charges
    When the statue is ticked for 250 ticks
    Then the statue has 2 of 2 charges

  @us5 @master-save
  Scenario: US5-4 - below the maximum the statue shows the time until the next charge
    Then the statue's info does not show "Next charge in"
    Given the statue's charges are set to 1
    When the statue is ticked for 60000 ticks
    Then the statue's info shows "Charges: 1 / 2"
    And the statue's info shows "Next charge in"
    And the statue's info shows "2 days"

  @us5 @master-save
  Scenario: US5-5 - saving and loading keeps charges, recharge progress, mode, toggles, stage and the upgrade in progress
    Given the statue has been upgraded to "gold"
    And the statue's charges are set to 1
    And the statue is ticked for 90000 ticks
    And the statue is switched to manual mode
    And the statue's slave toggle is turned off
    And the statue's animal toggle is turned off
    And I press the statue's "Upgrade" button
    And 80 "Jade" is delivered to the statue
    When I save and reload the game
    Then the statue is at the "gold" stage
    And the statue has 1 of 4 charges
    And the statue's recharge progress is 90000 ticks
    And the statue is in manual mode
    And the statue's slave toggle is off
    And the statue's animal toggle is off
    And the statue has the "jade" upgrade pending
    And the statue still needs 120 "Jade"
    And the statue is drawn with the "RescueStatue_Gold" texture
    And the master test save "rescue-statue-base" was not changed

  # =============================================================================================
  # User Story 6 - Upgrading the statue
  # =============================================================================================

  @us6 @master-save
  Scenario: US6-1 - upgrades are offered only in order, and none after jade
    Then the statue's Upgrade button offers "500 silver"
    And the statue's Upgrade button does not mention "gold"
    And the statue's Upgrade button does not mention "jade"
    Given the statue has been upgraded to "silver"
    Then the statue's Upgrade button offers "200 gold"
    And the statue's Upgrade button does not mention "jade"
    Given the statue has been upgraded to "gold"
    Then the statue's Upgrade button offers "200 jade"
    Given the statue has been upgraded to "jade"
    Then the statue does not show the "Upgrade" button

  # C3 (2026-12-19): an upgrade installs when its materials are delivered AND its work is done.
  # "the rest of the upgrade work is done" finishes the pending upgrade's work in one go (the
  # statue's DoUpgradeWork(UpgradeWorkLeft)); the scenarios under "C3" below do it in pieces and by colonists.
  @us6 @c3 @master-save
  Scenario: US6-2 - the silver upgrade: 3 charges, 2.5-day cooldown, silver tree
    When I press the statue's "Upgrade" button
    Then the statue has the "silver" upgrade pending
    When 500 "Silver" is delivered to the statue
    And the rest of the upgrade work is done
    Then the statue is at the "silver" stage
    And the statue has no upgrade pending
    And the statue has 3 of 3 charges
    And the statue's cooldown is 150000 ticks
    And the statue is drawn with the "RescueStatue_Silver" texture

  @us6 @c3 @master-save
  Scenario: US6-3 - the gold upgrade: 4 charges, 2-day cooldown, silver with gold lines
    Given the statue has been upgraded to "silver"
    When I press the statue's "Upgrade" button
    And 200 "Gold" is delivered to the statue
    And the rest of the upgrade work is done
    Then the statue is at the "gold" stage
    And the statue has 4 of 4 charges
    And the statue's cooldown is 120000 ticks
    And the statue is drawn with the "RescueStatue_Gold" texture

  @us6 @c3 @master-save
  Scenario: US6-4 - the jade upgrade: 5 charges, 1.5-day cooldown, green swirls, nothing more offered
    Given the statue has been upgraded to "gold"
    When I press the statue's "Upgrade" button
    And 200 "Jade" is delivered to the statue
    And the rest of the upgrade work is done
    Then the statue is at the "jade" stage
    And the statue has 5 of 5 charges
    And the statue's cooldown is 90000 ticks
    And the statue is drawn with the "RescueStatue_Jade" texture
    And the statue does not show the "Upgrade" button

  # C3: Hal hauls the silver and then does the work, by himself. Construction skill 10 so the 150 work
  # (9000 raw) takes roughly 9000 ticks or less; the limit leaves room for the walk and the haul.
  @us6 @c3 @slow @timeout:900 @master-save
  Scenario: US6-2 - colonists haul the silver to the statue and do the work by themselves and the upgrade installs
    Given a new colonist "Hal" stands 5 cells east of the statue
    And "Hal" is set to do only the work "Hauling, Construction"
    And the Construction skill of "Hal" is set to 10
    And 500 "Silver" lie on the ground at (95, 108)
    When I press the statue's "Upgrade" button
    And I let the game run until the statue reaches the "silver" stage, at most 40000 ticks
    Then the statue is at the "silver" stage
    And the statue has 3 of 3 charges

  @us6 @master-save
  Scenario: US6-5 - a part-delivered upgrade shows what's still needed and can be cancelled
    When I press the statue's "Upgrade" button
    And 200 "Silver" is delivered to the statue
    Then the statue is at the "built" stage
    And the statue still needs 300 "Silver"
    And the statue's info shows "still needs 300 silver"
    And the statue shows the "Cancel upgrade" button
    When I press the statue's "Cancel upgrade" button
    Then the statue has no upgrade pending
    And the statue is at the "built" stage
    And 200 "Silver" lie on the ground near the statue's spot

  @us6 @c3 @master-save
  Scenario: US6-6 - an upgrade adds one charge right away as well as raising the maximum
    Given the statue's charges are set to 1
    When I press the statue's "Upgrade" button
    And 500 "Silver" is delivered to the statue
    And the rest of the upgrade work is done
    Then the statue has 2 of 3 charges

  @us6 @c3 @master-save
  Scenario: US6-7 - recharge time already passed counts towards the shorter cooldown
    Given the statue's charges are set to 0
    And the statue is ticked for 100000 ticks
    When I press the statue's "Upgrade" button
    And 500 "Silver" is delivered to the statue
    And the rest of the upgrade work is done
    Then the statue has 1 of 3 charges
    And the statue's recharge progress is 100000 ticks
    When the statue is ticked for 49750 ticks
    Then the statue has 1 of 3 charges
    When the statue is ticked for 250 ticks
    Then the statue has 2 of 3 charges

  @us6 @c3 @master-save
  Scenario: US6-7 - progress already past the new cooldown turns into a charge at the next tick
    Given the statue's charges are set to 1
    And the statue is ticked for 160000 ticks
    When I press the statue's "Upgrade" button
    And 500 "Silver" is delivered to the statue
    And the rest of the upgrade work is done
    Then the statue has 2 of 3 charges
    When the statue is ticked for 250 ticks
    Then the statue has 3 of 3 charges

  # =============================================================================================
  # User Story 6, change request C3 - upgrades need work (US6-8, US6-9, US6-10, FR-028)
  # Work is counted in the game's displayed units (150 silver, 300 gold, 450 jade); the steps turn it into
  # the raw numbers (x60) the statue holds. Filter: -Filter "@c3"
  # =============================================================================================

  @us6 @c3 @master-save
  Scenario: US6-8 - silver: delivering all the materials alone does not install the upgrade
    When I press the statue's "Upgrade" button
    And 500 "Silver" is delivered to the statue
    Then the statue has all the materials for its upgrade delivered
    And the statue still needs 0 "Silver"
    And the statue is at the "built" stage
    And the statue has the "silver" upgrade pending
    And the statue has 2 of 2 charges
    And the statue's cooldown is 180000 ticks
    And the statue is drawn with the "RescueStatue_Brown" texture
    And the statue's upgrade work done is 0 of 150
    And the statue holds 500 "Silver"
    And the statue's info shows "Silver upgrade: 0% of the work done"
    And the statue's info does not show "still needs"
    When the statue is ticked for 2500 ticks
    Then the statue is at the "built" stage
    And the statue has the "silver" upgrade pending

  @us6 @c3 @master-save
  Scenario: US6-8 - gold: delivering all the materials alone does not install the upgrade
    Given the statue has been upgraded to "silver"
    When I press the statue's "Upgrade" button
    And 200 "Gold" is delivered to the statue
    Then the statue is at the "silver" stage
    And the statue has the "gold" upgrade pending
    And the statue has 3 of 3 charges
    And the statue's cooldown is 150000 ticks
    And the statue is drawn with the "RescueStatue_Silver" texture
    And the statue's upgrade work done is 0 of 300
    And the statue's info shows "Gold upgrade: 0% of the work done"

  @us6 @c3 @master-save
  Scenario: US6-8 - jade: delivering all the materials alone does not install the upgrade
    Given the statue has been upgraded to "gold"
    When I press the statue's "Upgrade" button
    And 200 "Jade" is delivered to the statue
    Then the statue is at the "gold" stage
    And the statue has the "jade" upgrade pending
    And the statue has 4 of 4 charges
    And the statue's cooldown is 120000 ticks
    And the statue is drawn with the "RescueStatue_Gold" texture
    And the statue's upgrade work done is 0 of 450
    And the statue's info shows "Jade upgrade: 0% of the work done"

  @us6 @c3 @master-save
  Scenario: US6-8 - silver: work below 150 does not install it, reaching 150 does, in pieces
    Given the statue's charges are set to 1
    And I press the statue's "Upgrade" button
    And 500 "Silver" is delivered to the statue
    When 60 work is done on the statue's upgrade
    Then the statue's upgrade work done is 60 of 150
    And the statue's info shows "Silver upgrade: 40% of the work done"
    And the statue is at the "built" stage
    When 89 work is done on the statue's upgrade
    Then the statue's upgrade work done is 149 of 150
    And the statue is at the "built" stage
    And the statue has 1 of 2 charges
    And the statue holds 500 "Silver"
    When the statue is ticked for 500 ticks
    Then the statue is at the "built" stage
    When 1 work is done on the statue's upgrade
    Then the statue is at the "silver" stage
    And the statue has no upgrade pending
    And the statue has 2 of 3 charges
    And the statue's cooldown is 150000 ticks
    And the statue is drawn with the "RescueStatue_Silver" texture
    And the statue holds no delivered materials
    And the statue has no upgrade work done

  @us6 @c3 @master-save
  Scenario: US6-8 - gold: 299 work does not install it, 300 does
    Given the statue has been upgraded to "silver"
    And I press the statue's "Upgrade" button
    And 200 "Gold" is delivered to the statue
    When 299 work is done on the statue's upgrade
    Then the statue is at the "silver" stage
    And the statue's upgrade work done is 299 of 300
    When 1 work is done on the statue's upgrade
    Then the statue is at the "gold" stage
    And the statue has 4 of 4 charges
    And the statue's cooldown is 120000 ticks
    And the statue is drawn with the "RescueStatue_Gold" texture
    And the statue holds no delivered materials

  @us6 @c3 @master-save
  Scenario: US6-8 - jade: 449 work does not install it, 450 does
    Given the statue has been upgraded to "gold"
    And I press the statue's "Upgrade" button
    And 200 "Jade" is delivered to the statue
    When 449 work is done on the statue's upgrade
    Then the statue is at the "gold" stage
    And the statue's upgrade work done is 449 of 450
    When 1 work is done on the statue's upgrade
    Then the statue is at the "jade" stage
    And the statue has 5 of 5 charges
    And the statue's cooldown is 90000 ticks
    And the statue is drawn with the "RescueStatue_Jade" texture
    And the statue does not show the "Upgrade" button
    And the statue holds no delivered materials

  @us6 @c3 @master-save
  Scenario: US6-8 - work done beyond the amount in one go installs the upgrade once, and the leftover is not carried to the next one
    Given the statue has been upgraded to "silver"
    And I press the statue's "Upgrade" button
    And 200 "Gold" is delivered to the statue
    When 1000 work is done on the statue's upgrade
    Then the statue is at the "gold" stage
    And the statue has 4 of 4 charges
    And the statue has no upgrade pending
    And the statue has no upgrade work done
    When I press the statue's "Upgrade" button
    And 200 "Jade" is delivered to the statue
    Then the statue is at the "gold" stage
    And the statue's upgrade work done is 0 of 450

  @us6 @c3 @master-save
  Scenario: US6-8 - the statue knows when all the materials are in
    When I press the statue's "Upgrade" button
    And 200 "Silver" is delivered to the statue
    Then the statue does not have all the materials for its upgrade delivered
    When 300 "Silver" is delivered to the statue
    Then the statue has all the materials for its upgrade delivered

  @us6 @c3 @master-save
  Scenario: US6-8 - no work job is given before all the materials are delivered, one is given as soon as they are
    Given a new colonist "Hal" stands 5 cells east of the statue
    And "Hal" is set to do only the work "Construction"
    And I press the statue's "Upgrade" button
    And 200 "Silver" is delivered to the statue
    Then the upgrade work giver has no job for "Hal" at the statue
    When 300 "Silver" is delivered to the statue
    Then the upgrade work giver has a job for "Hal" at the statue

  @us6 @c3 @master-save
  Scenario: US6-8 - no work job when there is no upgrade pending
    Given a new colonist "Hal" stands 5 cells east of the statue
    And "Hal" is set to do only the work "Construction"
    Then the upgrade work giver has no job for "Hal" at the statue
    Given the statue has been upgraded to "silver"
    Then the upgrade work giver has no job for "Hal" at the statue

  @us6 @c3 @real-ticks @slow @timeout:900 @master-save
  Scenario: US6-8 - a colonist with Construction on goes to the statue and does the work, and gains Construction experience
    Given I press the statue's "Upgrade" button
    And 500 "Silver" is delivered to the statue
    And a new colonist "Hal" stands 5 cells east of the statue
    And "Hal" is set to do only the work "Construction"
    And the Construction skill of "Hal" is set to 10
    And I note the Construction experience of "Hal"
    When I let the game run until "Hal" is working on the statue's upgrade, at most 2000 ticks
    And the game runs for 600 ticks
    Then the statue's upgrade work done is at least 1 work
    And the statue is at the "built" stage
    When I let the game run until the statue reaches the "silver" stage, at most 40000 ticks
    Then the statue is at the "silver" stage
    And the statue has 3 of 3 charges
    And the statue holds no delivered materials
    And the Construction experience of "Hal" has grown

  @us6 @c3 @real-ticks @master-save
  Scenario: US6-8 - a colonist with Construction switched off does not do the upgrade work
    Given I press the statue's "Upgrade" button
    And 500 "Silver" is delivered to the statue
    And a new colonist "Hal" stands 5 cells east of the statue
    And "Hal" is set to do only the work "Hauling, Cleaning"
    When the game runs for 1500 ticks
    Then "Hal" is not working on the statue's upgrade
    And the statue's upgrade work done is 0 of 150
    And the statue is at the "built" stage

  @us6 @c3 @real-ticks @master-save
  Scenario: US6-8 - nobody works on an upgrade whose materials are not all delivered, even with Construction on
    Given I press the statue's "Upgrade" button
    And 200 "Silver" is delivered to the statue
    And a new colonist "Hal" stands 5 cells east of the statue
    And "Hal" is set to do only the work "Construction"
    When the game runs for 1500 ticks
    Then "Hal" is not working on the statue's upgrade
    And the statue's upgrade work done is 0 of 150
    And the statue still needs 300 "Silver"

  @us6 @c3 @real-ticks @master-save
  Scenario: US6-9 - the work done so far is kept when the colonist is interrupted
    Given a new colonist "Hal" stands 5 cells east of the statue
    And "Hal" is set to do only the work "Construction"
    And the Construction skill of "Hal" is set to 10
    And I press the statue's "Upgrade" button
    And 500 "Silver" is delivered to the statue
    And 60 work is done on the statue's upgrade
    When I let the game run until "Hal" is working on the statue's upgrade, at most 2000 ticks
    And the game runs for 300 ticks
    Then the statue's upgrade work done is at least 61 work
    When I note the statue's upgrade work done
    And the current job of "Hal" is interrupted
    Then the statue's upgrade work done is unchanged
    And the statue is at the "built" stage
    And the statue holds 500 "Silver"
    When the rest of the upgrade work is done
    Then the statue is at the "silver" stage

  @us6 @c3 @master-save
  Scenario: US6-9 - the work done so far is kept through saving and loading
    Given I press the statue's "Upgrade" button
    And 500 "Silver" is delivered to the statue
    And 60 work is done on the statue's upgrade
    When I save and reload the game
    Then the statue is at the "built" stage
    And the statue has the "silver" upgrade pending
    And the statue's upgrade work done is 60 of 150
    And the statue has all the materials for its upgrade delivered
    And the statue holds 500 "Silver"
    And the statue's info shows "Silver upgrade: 40% of the work done"
    And the master test save "rescue-statue-base" was not changed
    When 90 work is done on the statue's upgrade
    Then the statue is at the "silver" stage
    And the statue has 3 of 3 charges

  @us6 @c3 @master-save
  Scenario: US6-9 - the gold upgrade's partly done work is kept through saving and loading
    Given the statue has been upgraded to "silver"
    And I press the statue's "Upgrade" button
    And 200 "Gold" is delivered to the statue
    And 120 work is done on the statue's upgrade
    When I save and reload the game
    Then the statue is at the "silver" stage
    And the statue's upgrade work done is 120 of 300
    And the statue's info shows "Gold upgrade: 40% of the work done"

  @us6 @c3 @master-save
  Scenario: US6-9 - the work done so far is kept when the statue is packed up and reinstalled
    Given I press the statue's "Upgrade" button
    And 500 "Silver" is delivered to the statue
    And 60 work is done on the statue's upgrade
    When the statue is packed up
    And the packed-up statue is reinstalled at (100, 100)
    Then the statue is at the "built" stage
    And the statue has the "silver" upgrade pending
    And the statue's upgrade work done is 60 of 150
    And the statue holds 500 "Silver"
    When 90 work is done on the statue's upgrade
    Then the statue is at the "silver" stage

  @us6 @c3 @master-save
  Scenario: US6-9 - cancelling drops the materials next to the statue and loses the work done
    Given I press the statue's "Upgrade" button
    And 500 "Silver" is delivered to the statue
    And 60 work is done on the statue's upgrade
    When I press the statue's "Cancel upgrade" button
    Then the statue has no upgrade pending
    And the statue is at the "built" stage
    And 500 "Silver" lie on the ground near the statue's spot
    And the statue holds no delivered materials
    And the statue has no upgrade work done
    And the statue has 2 of 2 charges
    When I press the statue's "Upgrade" button
    And 500 "Silver" is delivered to the statue
    Then the statue's upgrade work done is 0 of 150
    And the statue is at the "built" stage

  @us6 @c3 @master-save
  Scenario: US6-9 - a statue from a save made before C3 (no saved work) starts at no work done
    Given I press the statue's "Upgrade" button
    And 500 "Silver" is delivered to the statue
    And 20 work is done on the statue's upgrade
    When I save and reload the game with the statue's saved upgrade work removed
    Then the statue has the "silver" upgrade pending
    And the statue has all the materials for its upgrade delivered
    And the statue holds 500 "Silver"
    And the statue has no upgrade work done
    And the statue is at the "built" stage

  @us6 @c3 @master-save
  Scenario: US6-10 - while an upgrade waits for work the statue still rescues, and spends and gets back charges
    Given I press the statue's "Upgrade" button
    And 500 "Silver" is delivered to the statue
    And a downed colonist "Ana" lies 40 cells east of the statue with health below 10%
    When the statue runs its auto check
    Then "Ana" is next to the statue
    And the statue has 1 of 2 charges
    And the statue has the "silver" upgrade pending
    When the statue is ticked for 180000 ticks
    Then the statue has 2 of 2 charges
    And the statue is at the "built" stage
    And the statue has the "silver" upgrade pending
    And the statue's upgrade work done is 0 of 150

  @us6 @c3 @master-save
  Scenario: US6-10 - while an upgrade waits for materials the statue still rescues
    Given I press the statue's "Upgrade" button
    And 200 "Silver" is delivered to the statue
    And a downed colonist "Ana" lies 40 cells east of the statue with health below 10%
    When the statue runs its auto check
    Then "Ana" is next to the statue
    And the statue has 1 of 2 charges
    And the statue still needs 300 "Silver"

  @us6 @c3 @master-save
  Scenario: US6-10 - a rescue in manual mode works while an upgrade has work done
    Given the statue is switched to manual mode
    And I press the statue's "Upgrade" button
    And 500 "Silver" is delivered to the statue
    And 60 work is done on the statue's upgrade
    And a downed colonist "Ana" lies 40 cells east of the statue with 60% health
    When I use the statue's Rescue button on "Ana"
    Then "Ana" is next to the statue
    And the statue has 1 of 2 charges
    And the statue's upgrade work done is 60 of 150

  @us6 @c3 @real-ticks @master-save
  Scenario: US6-10 - over real game ticks a statue holding all its materials and some work still rescues and recharges
    # All the materials inside is what makes the building an active IThingHolder holder (the playtest 1 bug).
    Given the colony's standing colonists are drafted
    And I press the statue's "Upgrade" button
    And 500 "Silver" is delivered to the statue
    And 60 work is done on the statue's upgrade
    And the statue's charges are set to 1
    And a downed colonist "Ana" lies 40 cells east of the statue with health below 10%
    When the game runs for 500 ticks
    Then "Ana" is next to the statue
    And the statue has 0 of 2 charges
    And the statue's recharge progress is between 250 and 500 ticks
    And the statue's upgrade work done is 60 of 150

  @us6 @c3 @master-save
  Scenario: US6-8 - in dev mode the statue offers a "finish upgrade work" button that installs the upgrade
    Given dev mode is switched on
    And I press the statue's "Upgrade" button
    And 500 "Silver" is delivered to the statue
    Then the statue shows the dev button "finish upgrade work"
    When I press the statue's dev button "finish upgrade work"
    Then the statue is at the "silver" stage
    And the statue has 3 of 3 charges
    And the statue holds no delivered materials

  @us6 @c3 @master-save
  Scenario: US6-8 - outside dev mode there is no "finish upgrade work" button
    Given dev mode is switched off
    And I press the statue's "Upgrade" button
    And 500 "Silver" is delivered to the statue
    Then the statue does not show the dev button "finish upgrade work"

  # =============================================================================================
  # Edge cases
  # =============================================================================================

  @edge @us1 @master-save
  Scenario: Edge - a rescued pawn who is still close to death is not rescued again
    Given a downed colonist "Ana" lies 40 cells east of the statue with health below 10%
    When the statue runs its auto check
    And the statue runs its auto check
    Then "Ana" is next to the statue
    And the statue has 1 of 2 charges

  @edge @us1 @master-save
  Scenario: Edge - auto mode skips pawns within 2 tiles of the statue, and rescues one 3 tiles away
    Given a downed colonist "Ana" lies 1 cells east of the statue with health below 10%
    And a downed colonist "Bea" lies 2 cells east of the statue with health below 10%
    And a downed colonist "Cal" lies 3 cells east of the statue with health below 10%
    When the statue runs its auto check
    Then "Ana" has not moved
    And "Bea" has not moved
    And "Cal" is next to the statue
    And the statue has 1 of 2 charges

  @edge @us2 @master-save
  Scenario: Edge - manual mode can still pick a pawn already within 2 tiles
    Given the statue is switched to manual mode
    And a downed colonist "Bea" lies 2 cells east of the statue with health below 10%
    When I use the statue's Rescue button on "Bea"
    Then "Bea" is next to the statue
    And the statue has 1 of 2 charges

  @edge @us1 @master-save
  Scenario: Edge - when every cell touching the statue is taken, the pawn lands on the nearest free reachable cell
    Given every cell touching the statue has a standing colony animal on it
    And a downed colonist "Ana" lies 40 cells east of the statue with health below 10%
    When the statue runs its auto check
    Then "Ana" lies on a free standable cell 2 cells from the statue
    And the statue has 1 of 2 charges

  @edge @us1 @master-save
  Scenario: Edge - a pawn never lands in a wall
    Given walls fill every cell touching the statue except (102, 100)
    And a downed colonist "Ana" lies 40 cells east of the statue with health below 10%
    When the statue runs its auto check
    Then "Ana" is at (102, 100)
    And the statue has 1 of 2 charges

  @edge @us1 @master-save
  Scenario: Edge - a statue walled in on every side rescues nobody and spends no charge
    Given walls fill every cell touching the statue
    And a downed colonist "Ana" lies 40 cells east of the statue with health below 10%
    When the statue runs its auto check
    Then "Ana" has not moved
    And the statue has 2 of 2 charges
    And no rescue message was posted

  @edge @us1 @master-save
  Scenario: Edge - a pawn being carried is not rescued until they are put down
    Given a new colonist "Bo" stands 30 cells east of the statue
    And a downed colonist "Ana" lies 31 cells east of the statue with health below 10%
    And "Bo" picks up "Ana"
    When the statue runs its auto check
    Then the statue has 2 of 2 charges
    And no rescue message was posted
    When "Bo" puts "Ana" down
    And the statue runs its auto check
    Then "Ana" is next to the statue
    And the statue has 1 of 2 charges

  @edge @us2 @master-save
  Scenario: Edge - a pawn being carried can't be rescued by hand either
    Given the statue is switched to manual mode
    And a new colonist "Bo" stands 30 cells east of the statue
    And a downed colonist "Ana" lies 31 cells east of the statue with health below 10%
    And "Bo" picks up "Ana"
    Then trying the statue's rescue on "Ana" fails
    And the statue has 2 of 2 charges

  @edge @us1 @master-save
  Scenario: Edge - a pawn who dies before the check is not moved and costs no charge
    Given a downed colonist "Ana" lies 40 cells east of the statue with health below 10%
    And "Ana" dies
    When the statue runs its auto check
    Then the corpse of "Ana" has not moved
    And the statue has 2 of 2 charges
    And no rescue message was posted

  @edge @us5 @master-save
  Scenario: Edge - a packed-up statue rescues nobody, its cooldown pauses, and reinstalling keeps its state
    Given the colony's standing colonists are drafted
    And the statue has been upgraded to "silver"
    And the statue's charges are set to 1
    And the statue is ticked for 30000 ticks
    And the statue's animal toggle is turned off
    And a downed colonist "Ana" lies 40 cells east of the statue with health below 10%
    When the statue is packed up
    And the game runs for 2500 ticks
    And the packed-up statue is reinstalled at (100, 100)
    Then "Ana" has not moved
    And the statue is at the "silver" stage
    And the statue has 1 of 3 charges
    And the statue's recharge progress is 30000 ticks
    And the statue is in auto mode
    And the statue's animal toggle is off
    And the statue's slave toggle is on
    # Ana heals while the pause runs and may end up just above 10%; she was eligible (below 10%) the whole pause, now lower her again
    When the health of "Ana" drops below 10%
    And the statue runs its auto check
    Then "Ana" is next to the statue
    And the statue has 0 of 3 charges

  @edge @us5 @us6 @fr-025 @master-save
  Scenario: Edge - packing up and reinstalling keeps the upgrade in progress and the materials delivered so far (FR-025)
    Given the statue has been upgraded to "silver"
    And I press the statue's "Upgrade" button
    And 50 "Gold" is delivered to the statue
    Then the statue has the "gold" upgrade pending
    And the statue still needs 150 "Gold"
    When the statue is packed up
    And the packed-up statue is reinstalled at (100, 100)
    Then the statue is at the "silver" stage
    And the statue has the "gold" upgrade pending
    And the statue still needs 150 "Gold"
    And the statue's info shows "still needs 150 gold"
    # nothing was dropped or lost along the way; cancelling hands back exactly the 50 delivered
    When I press the statue's "Cancel upgrade" button
    Then the statue has no upgrade pending
    And 50 "Gold" lie on the ground near the statue's spot

  @edge @us6 @master-save
  Scenario: Edge - deconstructing returns the normal share of the base cost and of installed upgrades
    Given the statue has been upgraded to "silver"
    When the statue is deconstructed
    Then the "Silver" left near the statue's spot is the deconstruct share of 1000

  @edge @us6 @master-save
  Scenario: Edge - materials delivered for an unfinished upgrade are dropped when the statue is destroyed
    Given the statue has been upgraded to "silver"
    And I press the statue's "Upgrade" button
    And 50 "Gold" is delivered to the statue
    When the statue is destroyed
    Then 50 "Gold" lie on the ground near the statue's spot

  @edge @us1 @master-save
  Scenario: Edge - every rescue lands the pawn on a standable cell inside the map
    Given a downed colonist "Ana" lies 40 cells east of the statue with health below 10%
    And a downed colonist "Ben" lies 42 cells east of the statue with health below 10%
    When the statue runs its auto check
    Then "Ana" lies on a free standable cell next to the statue
    And "Ben" lies on a free standable cell next to the statue

  @edge @us3 @master-save
  Scenario: Edge - a rescued colony animal lands on a standable cell inside the map
    Given a downed colony-animal "Rex" lies 42 cells east of the statue with health below 10%
    When the statue runs its auto check
    Then "Rex" lies on a free standable cell next to the statue

  # =============================================================================================
  # Real game ticks (playtest 1 bug, 2026-12-19)
  # In RimWorld 1.7 the game calls TickRare() on a rare-ticking building that is also an IThingHolder
  # only when two timing checks line up, so FR-007 (auto check every 250 ticks) and FR-019 (recharge)
  # never ran in a real game. Every scenario above that calls TickRare() directly ("the statue is
  # ticked for N ticks", "the statue runs its auto check") cannot see this. The scenarios below
  # drive the statue ONLY through the game's own tick loop ("the game runs for N ticks", which calls
  # Find.TickManager.DoSingleTick). They must FAIL on the code before the fix and pass after.
  # Filter: -Filter real-ticks   (or @playtest1-bug)
  #
  # 500 consecutive ticks always contain exactly two 250-tick intervals, whatever the statue's
  # thing ID, so the result does not depend on where the statue's own tick bucket falls.
  # Pawns do tick here (unlike "ticked for"): the colonists are drafted and the downed pawn is
  # 40 cells away, so nobody wanders to the statue by themselves.
  # =============================================================================================

  @real-ticks @playtest1-bug @us1 @fr-007 @c2 @master-save
  Scenario: Real ticks - FR-007 - auto mode rescues a far-away colonist below the auto threshold within 500 game ticks
    Given the colony's standing colonists are drafted
    And a downed colonist "Ana" lies 40 cells east of the statue with health below 10%
    When the game runs for 500 ticks
    Then "Ana" is next to the statue
    And "Ana" is still downed
    And the statue has 1 of 2 charges
    And a rescue message naming "Ana" was posted

  @real-ticks @us1 @fr-007 @c2 @master-save
  Scenario: Real ticks - FR-007 - at the default threshold a colonist at 20% is rescued within 500 game ticks
    Given the colony's standing colonists are drafted
    And a downed colonist "Ana" lies 40 cells east of the statue with 20% health
    When the game runs for 500 ticks
    Then "Ana" is next to the statue
    And the statue has 1 of 2 charges

  @real-ticks @us1 @fr-007 @c2 @master-save
  Scenario: Real ticks - FR-007 - with the threshold lowered to 15% a colonist at 20% is left alone over 500 game ticks
    Given the colony's standing colonists are drafted
    And the statue's auto threshold is set to 15%
    And a downed colonist "Ana" lies 40 cells east of the statue with 20% health
    When the game runs for 500 ticks
    Then "Ana" has not moved
    And the statue has 2 of 2 charges

  @real-ticks @playtest1-bug @us1 @fr-007 @master-save
  Scenario: Real ticks - FR-007 - the rescue is not a one-off: a second pawn downed later is rescued by a later check
    Given the colony's standing colonists are drafted
    And a downed colonist "Ana" lies 40 cells east of the statue with health below 10%
    When the game runs for 500 ticks
    Then "Ana" is next to the statue
    And the statue has 1 of 2 charges
    Given a downed colonist "Bea" lies 40 cells east of the statue with health below 10%
    When the game runs for 500 ticks
    Then "Bea" is next to the statue
    And the statue has 0 of 2 charges

  @real-ticks @playtest1-bug @us2 @fr-007 @master-save
  Scenario: Real ticks - FR-007 - manual mode still rescues nobody by itself over real ticks
    Given the colony's standing colonists are drafted
    And the statue is switched to manual mode
    And a downed colonist "Ana" lies 40 cells east of the statue with health below 10%
    When the game runs for 500 ticks
    Then "Ana" is not next to the statue
    And the statue has 2 of 2 charges
    And no rescue message was posted

  @real-ticks @playtest1-bug @us5 @fr-019 @master-save
  Scenario: Real ticks - FR-019 - recharge progress grows while the game runs and the statue is below its maximum
    Given the colony's standing colonists are drafted
    And the statue's charges are set to 1
    And the statue's recharge progress is 0 ticks
    When the game runs for 500 ticks
    Then the statue's recharge progress is between 250 and 500 ticks
    And the statue has 1 of 2 charges

  @real-ticks @playtest1-bug @us5 @fr-019 @master-save
  Scenario: Real ticks - FR-019 - recharge also runs from 0 charges and keeps counting over a longer run
    Given the colony's standing colonists are drafted
    And the statue's charges are set to 0
    When the game runs for 1000 ticks
    Then the statue's recharge progress is between 750 and 1000 ticks
    And the statue has 0 of 2 charges

  @real-ticks @playtest1-bug @us5 @fr-019 @master-save
  Scenario: Real ticks - FR-019 - nothing builds up over real ticks while the statue is full
    Given the colony's standing colonists are drafted
    When the game runs for 500 ticks
    Then the statue has 2 of 2 charges
    And the statue's recharge progress is 0 ticks

  @real-ticks @playtest1-bug @us5 @us6 @fr-019 @master-save
  Scenario: Real ticks - FR-019 - a statue holding part-delivered upgrade materials still recharges and rescues
    # Holding delivered materials is exactly what makes the building an active IThingHolder holder
    Given the colony's standing colonists are drafted
    And I press the statue's "Upgrade" button
    And 200 "Silver" is delivered to the statue
    And the statue's charges are set to 1
    And a downed colonist "Ana" lies 40 cells east of the statue with health below 10%
    When the game runs for 500 ticks
    Then "Ana" is next to the statue
    And the statue has 0 of 2 charges
    And the statue's recharge progress is between 250 and 500 ticks
    And the statue still needs 300 "Silver"
