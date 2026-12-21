Feature: Rescue Statue - building rules and stage table (no save needed)
  The parts of spec 001 that live in the mod's data and can be checked at the main menu,
  without a loaded colony: the sculptor's table bill, its cost and skill, the statue's size,
  the charges, cooldown and cost of each stage (FR-001, FR-018, FR-021, User Story 4), and the
  upgrade hauling job's def (User Story 6).
  The same rules are also checked on a live statue in rescue-statue.feature.

  The custom steps here are implemented by T056 (Pickle/Steps/DefSteps.cs). What each step must
  check, exactly, is in specs/001-rescue-statue/qa-report.md, "Defs (no save)". A def name in
  quotes that doesn't exist is a setup error, never a pass, so a typo can't make a "can't" step
  pass.

  # ---------------------------------------------------------------------------------------------
  # User Story 4 - Building the statue (FR-001)
  # ---------------------------------------------------------------------------------------------
  @us4 @no-fixture
  Scenario: US4-1 - the sculptor's table offers the statue with no research
    Then the sculptor's table offers a bill for the rescue statue
    And the rescue statue bill needs no research

  # "Any kind" of stone block: whatever stone blocks the loaded mods have. Wood, steel and silver
  # are refused as the statue's material (silver is still part of the fixed cost).
  @us4 @no-fixture
  Scenario: US4-1 - the statue costs 500 stone blocks of any kind, 500 silver and 50 jade
    Then the rescue statue costs 500 stone blocks of any kind, 500 silver and 50 jade
    And the rescue statue can be made from "BlocksGranite"
    And the rescue statue can be made from "BlocksMarble"
    And the rescue statue can be made from "BlocksLimestone"
    And the rescue statue can't be made from "WoodLog"
    And the rescue statue can't be made from "Steel"
    And the rescue statue can't be made from "Silver"

  @us4 @no-fixture
  Scenario: US4-2 - the bill needs Artistic 7
    Then the rescue statue bill needs Artistic 7

  # ---------------------------------------------------------------------------------------------
  # Regression (playtest bug): the bill asked for 5000 silver. The statue's costList says 500 Silver,
  # but the implied RecipeDef counted ingredients by volume, and silver (smallVolume, 0.1 per unit)
  # turned 500 into 5000. The fix gives every bill that makes the statue the flat ingredient value
  # getter, so each ingredient counts per item. These check what the bill really asks colonists to
  # gather (CountRequiredOfFor) and what the bill list shows, not only the ThingDef's costList.
  # Filter: -Filter "@bill-cost"
  # ---------------------------------------------------------------------------------------------
  @us4 @bill-cost @no-fixture
  Scenario: US4-1 - the bill needs exactly 500 silver, 50 jade and 500 stone blocks to be gathered, not 5000 silver
    Then the rescue statue bill needs 500 "Silver" to be gathered
    And the rescue statue bill needs 50 "Jade" to be gathered
    And the rescue statue bill needs 500 "BlocksGranite" to be gathered
    And the rescue statue bill needs 500 "BlocksMarble" to be gathered
    And the rescue statue bill counts its ingredients per item

  @us4 @bill-cost @no-fixture
  Scenario: US4-1 - the bill list shows 500 silver, not 5000
    Then the rescue statue bill shows 500 "Silver" as the amount needed
    And the rescue statue bill shows 50 "Jade" as the amount needed
    And the rescue statue bill does not show 5000 "Silver" anywhere in its ingredients

  @us4 @no-fixture
  Scenario: the statue is 2 by 2, like a large sculpture
    Then the rescue statue is 2 by 2

  # ---------------------------------------------------------------------------------------------
  # C4 (FR-029, US4-6 and US4-7) - the statue can't be traded, and no trader stocks it.
  # The def says "tradeability None" (neither the player nor a trader can trade it); its market
  # value is not touched (it still counts toward colony wealth). The live checks (an installed or
  # packed-up statue against real traders) are in rescue-statue.feature, tagged @c4.
  # Filter: -Filter "@c4"
  # ---------------------------------------------------------------------------------------------
  @us4 @c4 @no-fixture
  Scenario: US4-6 - FR-029 - the statue's def says neither the player nor a trader can trade it
    Then the rescue statue can't be traded by the player or by any trader

  @us4 @c4 @no-fixture
  Scenario: FR-029 - the market value is not changed to zero, so the statue still counts toward wealth
    Then the rescue statue still has a market value above 0 silver

  # Deterministic stock check: every TraderKindDef in the loaded game (vanilla, DLC and other mods).
  # Generators that throw with no game loaded (vanilla StockGenerator_Tomes does, for any def) are
  # skipped and listed in the report when a control def throws the same way; the live 20x stock
  # scenario in rescue-statue.feature covers them in a real game. A throw only for the statue, or any
  # generator saying yes to it, still fails. See qa-report.md, "C4".
  @us4 @c4 @no-fixture
  Scenario: US4-7 - FR-029 - no trader kind in the game will trade or stock the rescue statue
    Then no trader kind in the game will trade the rescue statue

  # ---------------------------------------------------------------------------------------------
  # FR-018 / FR-021 - stage table as approved
  # Stage names map to the stage table in order: built = 0, silver = 1, gold = 2, jade = 3.
  # ---------------------------------------------------------------------------------------------
  @us5 @us6 @no-fixture
  Scenario: FR-018 - each stage has the approved charges and cooldown
    Then stage "built" of the rescue statue has 2 charges and a "3" day cooldown
    And stage "silver" of the rescue statue has 3 charges and a "2.5" day cooldown
    And stage "gold" of the rescue statue has 4 charges and a "2" day cooldown
    And stage "jade" of the rescue statue has 5 charges and a "1.5" day cooldown

  # Three upgrades, so four stages in all: the built statue plus silver, gold and jade.
  @us6 @no-fixture
  Scenario: FR-021 - there are exactly three upgrades, each costing the approved material
    Then the rescue statue has 4 stages
    And stage "silver" of the rescue statue costs 500 "Silver" to reach
    And stage "gold" of the rescue statue costs 200 "Gold" to reach
    And stage "jade" of the rescue statue costs 200 "Jade" to reach

  # ---------------------------------------------------------------------------------------------
  # C3 (FR-028) - the work each upgrade needs: 150 / 300 / 450 as the game shows it, 9000 / 18000 /
  # 27000 raw in the def (shown value = raw / 60). The statue's own base stage needs no work.
  # ---------------------------------------------------------------------------------------------
  @us6 @c3 @no-fixture
  Scenario: FR-028 - each upgrade needs the approved work, 150, 300 and 450 as shown, 9000, 18000 and 27000 raw
    Then stage "silver" of the rescue statue needs 9000 raw work to install, shown in the game as 150
    And stage "gold" of the rescue statue needs 18000 raw work to install, shown in the game as 300
    And stage "jade" of the rescue statue needs 27000 raw work to install, shown in the game as 450

  @us6 @c3 @no-fixture
  Scenario: FR-028 - the work goes up by 150 with every upgrade level
    Then each upgrade of the rescue statue needs 150 more displayed work than the one before

  @us6 @c3 @no-fixture
  Scenario: FR-028 - the upgrade work job and its work giver exist, for Construction work
    Then def "RescueStatue_DoUpgradeWork" exists
    And the rescue statue's upgrade work giver is for Construction work and needs Manipulation

  # ---------------------------------------------------------------------------------------------
  # C1 (FR-030) - the wisp fill order, as a pure table (no save). The same function the statue's
  # drawing uses (WispSpots.SpotsFor(readyCharges)) is asked for each count. Spots in left-to-right
  # order: far left, upper left, top centre, upper right, far right. Filter: -Filter "@c1"
  # ---------------------------------------------------------------------------------------------
  @us5 @c1 @no-fixture
  Scenario: FR-030 - the wisp fill order for 0 to 5 ready charges is the approved one
    Then the wisp spots for 0 ready charges are ""
    And the wisp spots for 1 ready charges are "top centre"
    And the wisp spots for 2 ready charges are "upper left, upper right"
    And the wisp spots for 3 ready charges are "top centre, upper left, upper right"
    And the wisp spots for 4 ready charges are "far left, upper left, upper right, far right"
    And the wisp spots for 5 ready charges are "far left, upper left, top centre, upper right, far right"

  @us5 @c1 @edge @no-fixture
  Scenario: FR-030 - every fill order step is symmetrical, and there are never more wisps than the 5 spots
    Then the wisp spots for every count from 0 to 5 are symmetrical left to right
    And the wisp spots for 6 ready charges are the same as for 5

  # ---------------------------------------------------------------------------------------------
  # User Story 6 - Upgrading the statue (FR-022): the hauling job's def
  # Moved here from loads-cleanly.feature: the def only exists once T046 is built, so this runs
  # with the US6 scenarios (T050), not with T014. Pickle's stock step, nothing to implement.
  # ---------------------------------------------------------------------------------------------
  @us6 @no-fixture
  Scenario: US6 - the upgrade hauling job exists as a def
    Then def "RescueStatue_HaulUpgradeMaterials" exists
