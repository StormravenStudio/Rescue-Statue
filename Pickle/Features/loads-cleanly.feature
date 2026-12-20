Feature: Rescue Statue loads cleanly
  The first check after any change: the mod loads on RimWorld 1.7 after Harmony, its defs,
  text and stage textures exist, and the game logged no errors, and no warnings involving
  Rescue Statue, on the way up (spec SC-001, FR-026).

  Log rule (owner decision, 2026-12-18 21:50): every error fails. A warning fails when its
  message or stack trace involves Rescue Statue (its namespace, including the test steps', its
  package ID, its folder or files, or any of its defs). RimWorld's own and DLC warnings that
  don't involve the mod are ignored, but listed with a count in the test report so they stay
  visible. Nothing about Rescue Statue is relaxed by this.

  The studio's test run has a fixed mod list with Ideology (and every other DLC) on, so these
  scenarios check the "with Ideology" half of SC-001. The "without Ideology" half is checked by
  hand (manual check M12) until a run without Ideology exists.

  These scenarios need no save: they run at the main menu.

  This file checks only what exists once the foundation phase is built, so it can pass from
  T014 on. The upgrade hauling job's def (RescueStatue_HaulUpgradeMaterials) only arrives with
  User Story 6 (T046), so its check lives in rescue-statue-defs.feature, tagged @us6, and runs
  from T050 on. Once US6 is built, the def is added back here as well.

  @smoke
  Scenario: the mod loads after Harmony
    Then mod "daraynlb.rescuestatue" is loaded
    And mod "daraynlb.rescuestatue" loads after "brrainz.harmony"

  @smoke
  Scenario: the statue and its bill exist as defs
    Then def "RescueStatue" exists
    And def "Make_RescueStatue" exists
    And def "RescueStatue_HaulUpgradeMaterials" exists
    And def "RescueStatue_DoUpgradeWork" exists

  @smoke
  Scenario: the four stage looks have textures
    Then the texture "Things/Building/RescueStatue/RescueStatue_Brown" exists
    And the texture "Things/Building/RescueStatue/RescueStatue_Silver" exists
    And the texture "Things/Building/RescueStatue/RescueStatue_Gold" exists
    And the texture "Things/Building/RescueStatue/RescueStatue_Jade" exists

  # C1 (FR-030): the charge wisp's one picture.
  @smoke @c1
  Scenario: the charge wisp has its texture
    Then the texture "Things/Building/RescueStatue/RescueStatue_Wisp" exists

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
    And the text key "RescueStatue_Inspect_UpgradeWork" exists

  # SC-001 asks for zero errors and zero warnings. Under the 21:50 owner decision, warnings
  # count only when they involve Rescue Statue; any error still fails. Vanilla and DLC warnings
  # are attached to the report, not hidden.
  @smoke
  Scenario: the game starts without errors, and without warnings involving Rescue Statue
    Then no errors were logged while the game started
    And no warnings involving Rescue Statue were logged while the game started
