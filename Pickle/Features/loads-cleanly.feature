Feature: Rescue Statue loads cleanly
  The first check after any change: the mod loads on RimWorld 1.7 after Harmony, its defs,
  text and stage textures exist, and the game logged no errors or warnings on the way up
  (spec SC-001, FR-026).

  The studio's test run has a fixed mod list with Ideology (and every other DLC) on, so these
  scenarios check the "with Ideology" half of SC-001. The "without Ideology" half is checked by
  hand (manual check M12) until a run without Ideology exists.

  These scenarios need no save: they run at the main menu.

  @smoke
  Scenario: the mod loads after Harmony
    Then mod "daraynlb.rescuestatue" is loaded
    And mod "daraynlb.rescuestatue" loads after "brrainz.harmony"

  @smoke
  Scenario: the statue, its bill and its hauling job exist as defs
    Then def "RescueStatue" exists
    And def "Make_RescueStatue" exists
    And def "RescueStatue_HaulUpgradeMaterials" exists

  @smoke
  Scenario: the four stage looks have textures
    Then the texture "Things/Building/RescueStatue/RescueStatue_Brown" exists
    And the texture "Things/Building/RescueStatue/RescueStatue_Silver" exists
    And the texture "Things/Building/RescueStatue/RescueStatue_Gold" exists
    And the texture "Things/Building/RescueStatue/RescueStatue_Jade" exists

  @smoke
  Scenario: every player-facing text key exists
    Then the text key "RescueStatue_Rescued" exists
    And the text key "RescueStatue_UpgradeInstalled" exists
    And the text key "RescueStatue_OnePerMap" exists
    And the text key "RescueStatue_NoCharges" exists
    And the text key "RescueStatue_Stage_Built" exists
    And the text key "RescueStatue_Stage_Silver" exists
    And the text key "RescueStatue_Stage_Gold" exists
    And the text key "RescueStatue_Stage_Jade" exists
    And the text key "RescueStatue_Mode_Auto" exists
    And the text key "RescueStatue_Mode_Manual" exists
    And the text key "RescueStatue_Command_Mode" exists
    And the text key "RescueStatue_Command_ModeDesc" exists
    And the text key "RescueStatue_Command_Rescue" exists
    And the text key "RescueStatue_Command_RescueDesc" exists
    And the text key "RescueStatue_Command_ToggleSlaves" exists
    And the text key "RescueStatue_Command_ToggleSlavesDesc" exists
    And the text key "RescueStatue_Command_ToggleAnimals" exists
    And the text key "RescueStatue_Command_ToggleAnimalsDesc" exists
    And the text key "RescueStatue_Command_Upgrade" exists
    And the text key "RescueStatue_Command_UpgradeDesc" exists
    And the text key "RescueStatue_Command_CancelUpgrade" exists
    And the text key "RescueStatue_Command_CancelUpgradeDesc" exists
    And the text key "RescueStatue_Inspect_Stage" exists
    And the text key "RescueStatue_Inspect_Charges" exists
    And the text key "RescueStatue_Inspect_NextCharge" exists
    And the text key "RescueStatue_Inspect_Cooldown" exists
    And the text key "RescueStatue_Inspect_Mode" exists
    And the text key "RescueStatue_Inspect_UpgradeNeeds" exists

  # SC-001 asks for zero errors AND zero warnings.
  @smoke
  Scenario: the game starts without errors or warnings
    Then no errors were logged while the game started
    And no warnings were logged while the game started
