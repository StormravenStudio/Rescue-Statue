# Contract: Defs

These shapes are what the C# reads and what other modders (or a later options feature) can
patch. Def names are fixed once released.

## ThingDef `RescueStatue`

```xml
<ThingDef ParentName="SculptureBase">
  <defName>RescueStatue</defName>
  <label>rescue statue</label>
  <description>(player-facing, written by the developer from the PRD: tree of life, pulls downed people to its base, never heals, one per map)</description>
  <thingClass>RescueStatue.Building_RescueStatue</thingClass>
  <size>(2,2)</size>
  <tickerType>Rare</tickerType>
  <graphicData>
    <graphicClass>Graphic_Single</graphicClass>
    <texPath>Things/Building/RescueStatue/RescueStatue_Brown</texPath>  <!-- fallback/icon; runtime uses the stage table -->
    <drawSize>(2.6,2.6)</drawSize>
  </graphicData>
  <stuffCategories Inherit="False"><li>Stony</li></stuffCategories>
  <costStuffCount>500</costStuffCount>
  <costList><Silver>500</Silver><Jade>50</Jade></costList>
  <statBases>… MaxHitPoints, Mass, Beauty, WorkToMake: developer's call, at least the vanilla grand-sculpture level …</statBases>
  <recipeMaker>
    <skillRequirements><Artistic>7</Artistic></skillRequirements>
    <!-- no researchPrerequisite -->
  </recipeMaker>
  <building><paintable>false</paintable></building>
  <thingSetMakerTags Inherit="False" />
  <tradeTags Inherit="False" />
  <tradeability>None</tradeability>  <!-- C4 / FR-029: not sellable to or stocked by any trader; market value unchanged -->
  <comps Inherit="False">  <!-- CompQuality, CompProperties_Art, CompProperties_MeditationFocus (copied from ArtBuildingBase); no Styleable -->
  </comps>
  <placeWorkers>
    <li>RescueStatue.PlaceWorker_OnePerMap</li>
  </placeWorkers>
  <modExtensions>
    <li Class="RescueStatue.RescueStatueExtension">
      <healthThreshold>0.10</healthThreshold>
      <bleedOutHoursThreshold>2</bleedOutHoursThreshold>
      <autoSkipRadius>2</autoSkipRadius>
      <stages>
        <li><labelKey>RescueStatue_Stage_Built</labelKey><maxCharges>2</maxCharges><cooldownDays>3</cooldownDays><texPath>Things/Building/RescueStatue/RescueStatue_Brown</texPath></li>
        <li><labelKey>RescueStatue_Stage_Silver</labelKey><maxCharges>3</maxCharges><cooldownDays>2.5</cooldownDays><upgradeCost><Silver>500</Silver></upgradeCost><texPath>Things/Building/RescueStatue/RescueStatue_Silver</texPath></li>
        <li><labelKey>RescueStatue_Stage_Gold</labelKey><maxCharges>4</maxCharges><cooldownDays>2</cooldownDays><upgradeCost><Gold>200</Gold></upgradeCost><texPath>Things/Building/RescueStatue/RescueStatue_Gold</texPath></li>
        <li><labelKey>RescueStatue_Stage_Jade</labelKey><maxCharges>5</maxCharges><cooldownDays>1.5</cooldownDays><upgradeCost><Jade>200</Jade></upgradeCost><texPath>Things/Building/RescueStatue/RescueStatue_Jade</texPath></li>
      </stages>
    </li>
  </modExtensions>
</ThingDef>
```

Rules:
- The inherited `placeWorkers` entry (`PlaceWorker_MeditationOffsetBuildingsNear`) stays. Ours is added to it.
- If `stuffCategories Inherit="False"` doesn't work on that list in 1.7, check the
  inherited Metallic/Woody aren't allowed (the cost must be stone).
- No DLC-only defs are referenced, so the def loads with Core only (SC-001).

## WorkGiverDef `RescueStatue_HaulUpgradeMaterials`

```xml
<WorkGiverDef>
  <defName>RescueStatue_HaulUpgradeMaterials</defName>
  <label>haul materials to the rescue statue</label>
  <giverClass>RescueStatue.WorkGiver_HaulToRescueStatue</giverClass>
  <workType>Hauling</workType>
  <verb>haul</verb>
  <gerund>hauling materials to</gerund>
  <priorityInType>…developer's call, near other container hauling…</priorityInType>
  <requiredCapacities><li>Manipulation</li></requiredCapacities>
</WorkGiverDef>
```

The job it gives out is vanilla `HaulToContainer` (research R9). There's no new JobDef unless
the R9 fallback is needed (`RescueStatue_HaulToStatue`, driver `JobDriver_HaulToRescueStatue`).
