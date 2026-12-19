Feature: Rescue Statue - building rules and stage table (no save needed)
  The parts of spec 001 that live in the mod's data and can be checked at the main menu,
  without a loaded colony: the sculptor's table bill, its cost and skill, the statue's size,
  and the charges, cooldown and cost of each stage (FR-001, FR-018, FR-021).
  The same rules are also checked on a live statue in rescue-statue.feature.

  # ---------------------------------------------------------------------------------------------
  # User Story 4 - Building the statue
  # ---------------------------------------------------------------------------------------------
  @us4 @no-fixture
  Scenario: US4-1 - the sculptor's table offers the statue with no research
    Then the sculptor's table offers a bill for the rescue statue
    And the rescue statue bill needs no research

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

  @us4 @no-fixture
  Scenario: the statue is 2 by 2, like a large sculpture
    Then the rescue statue is 2 by 2

  # ---------------------------------------------------------------------------------------------
  # FR-018 / FR-021 - stage table as approved
  # ---------------------------------------------------------------------------------------------
  @us5 @us6 @no-fixture
  Scenario: FR-018 - each stage has the approved charges and cooldown
    Then stage "built" of the rescue statue has 2 charges and a "3" day cooldown
    And stage "silver" of the rescue statue has 3 charges and a "2.5" day cooldown
    And stage "gold" of the rescue statue has 4 charges and a "2" day cooldown
    And stage "jade" of the rescue statue has 5 charges and a "1.5" day cooldown

  @us6 @no-fixture
  Scenario: FR-021 - each upgrade costs the approved material
    Then stage "silver" of the rescue statue costs 500 "Silver" to reach
    And stage "gold" of the rescue statue costs 200 "Gold" to reach
    And stage "jade" of the rescue statue costs 200 "Jade" to reach
