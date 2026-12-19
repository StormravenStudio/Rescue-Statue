using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using RimWorks.Pickle;
using RimWorld;
using Verse;
using static RescueStatue.Steps.CommonSteps;

namespace RescueStatue.Steps
{
    /// <summary>How a test pawn bleeds.</summary>
    internal enum TestBleeding
    {
        /// <summary>Not bleeding at all.</summary>
        None,

        /// <summary>Bleeding so the game's estimate says death in under 2 hours (5000 ticks).</summary>
        OutUnderTwoHours,

        /// <summary>Bleeding slowly: more than 4 hours (10000 ticks) from death.</summary>
        Slowly,

        /// <summary>An untreated bleeding wound plus blood loss.</summary>
        WithBloodLoss,
    }

    /// <summary>
    /// Makes test pawns and sets their health with vanilla hediffs only. Main thread only.
    ///
    /// Overall health (SummaryHealthPercent) can't be set directly, so <see cref="BringHealthTo"/>
    /// measures it while adding treated (non-bleeding) injuries, one per body part, sizing each by
    /// a binary search so health lands in [X - 1.5, X] percent. It keeps the total injury severity
    /// under the game's lethal damage threshold and never injures the head, neck or anything with
    /// a vital organ in it, so the pawn can't die. If injuries alone can't get low enough, it also
    /// tries removing limbs (kept only when that lowers health without bleeding), then injures
    /// again. Anaesthetic keeps every test pawn downed whatever their health.
    /// </summary>
    internal static class TestPawns
    {
        private const float HealthWindow = 0.015f;
        private const float Margin = 0.001f;
        private const float LethalBudgetFraction = 0.97f;
        private const float PartHealthKept = 1.5f;
        private const int SearchSteps = 24;

        private static readonly HashSet<string> VitalTags = new HashSet<string>(StringComparer.Ordinal)
        {
            "ConsciousnessSource", "BloodPumpingSource", "BreathingSource", "BreathingPathway",
            "BloodFiltrationKidney", "BloodFiltrationLiver", "BloodFiltrationSource", "MetabolismSource",
            "EatingSource", "EatingPathway", "TalkingSource", "TalkingPathway", "SightSource", "HearingSource",
        };

        private static readonly HashSet<string> LimbTags = new HashSet<string>(StringComparer.Ordinal)
        {
            "ManipulationLimbCore", "MovingLimbCore",
        };

        /// <summary>Injury defs tried in order; a part gets one it doesn't already have, so a new
        /// injury never merges into an old one.</summary>
        private static readonly string[] InjuryDefNames = { "Bruise", "Crush", "Scratch", "Stab", "Cut", "Burn" };

        // ====================================================================================
        // Making pawns
        // ====================================================================================

        /// <summary>
        /// Generates and spawns a pawn of a test type at the cell. Types: colonist, slave,
        /// colony-animal, prisoner, guest (non-hostile visitor), enemy, wild-animal.
        /// </summary>
        public static Pawn Spawn(PickleContext ctx, string type, Map map, IntVec3 cell)
        {
            ctx.Require(cell.InBounds(map) && cell.Standable(map), $"cell {DescribeCell(cell)} is not standable");
            ctx.Require(cell.GetFirstPawn(map) == null, $"cell {DescribeCell(cell)} already holds {DescribePawn(cell.GetFirstPawn(map))}");

            string kind = type.ToLowerInvariant();
            Pawn pawn;
            switch (kind)
            {
                case "colonist":
                    // One who can do Construction, Hauling and Cleaning (a backstory can rule them out).
                    pawn = null;
                    for (int attempt = 0; attempt < 30 && pawn == null; attempt++)
                    {
                        Pawn candidate = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, Faction.OfPlayer);
                        if (candidate.WorkTypeIsDisabled(WorkTypeDefOf.Construction)
                            || candidate.WorkTypeIsDisabled(WorkTypeDefOf.Hauling)
                            || candidate.WorkTypeIsDisabled(WorkTypeDefOf.Cleaning))
                        {
                            Find.WorldPawns.PassToWorld(candidate, RimWorld.Planet.PawnDiscardDecideMode.Discard);
                            continue;
                        }

                        pawn = candidate;
                    }

                    ctx.Require(pawn != null, "could not generate a colonist who can do Construction, Hauling and Cleaning");
                    break;
                case "slave":
                    ctx.Require(ModsConfig.IdeologyActive, "a slave needs Ideology active");
                    pawn = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, Faction.OfPlayer);
                    break;
                case "colony-animal":
                    pawn = PawnGenerator.GeneratePawn(AnimalKind(ctx, "Husky"), Faction.OfPlayer);
                    break;
                case "prisoner":
                case "enemy":
                {
                    Faction enemy = Find.FactionManager.RandomEnemyFaction(allowNonHumanlike: false);
                    ctx.Require(enemy != null, "the test world has no humanlike enemy faction");
                    pawn = PawnGenerator.GeneratePawn(enemy.def.basicMemberKind ?? PawnKindDefOf.Villager, enemy);
                    break;
                }
                case "guest":
                {
                    Faction friendly = Find.FactionManager.RandomNonHostileFaction(allowNonHumanlike: false);
                    ctx.Require(friendly != null, "the test world has no humanlike non-hostile faction");
                    pawn = PawnGenerator.GeneratePawn(friendly.def.basicMemberKind ?? PawnKindDefOf.Villager, friendly);
                    break;
                }
                case "wild-animal":
                    pawn = PawnGenerator.GeneratePawn(AnimalKind(ctx, "Muffalo"), null);
                    break;
                default:
                    ctx.Require(false, $"unknown pawn type \"{type}\"; use colonist, slave, colony-animal, prisoner, guest, enemy or wild-animal");
                    return null;
            }

            GenSpawn.Spawn(pawn, cell, map);

            if (kind == "slave")
            {
                pawn.guest.SetGuestStatus(Faction.OfPlayer, GuestStatus.Slave);
                ctx.Require(pawn.IsSlaveOfColony, $"{DescribePawn(pawn)} did not become a slave of the colony");
            }
            else if (kind == "prisoner")
            {
                pawn.guest.SetGuestStatus(Faction.OfPlayer, GuestStatus.Prisoner);
                ctx.Require(pawn.IsPrisonerOfColony, $"{DescribePawn(pawn)} did not become a prisoner of the colony");
            }

            return pawn;
        }

        private static PawnKindDef AnimalKind(PickleContext ctx, string defName)
        {
            PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(defName);
            ctx.Require(kind != null && kind.RaceProps.Animal, $"animal kind \"{defName}\" is not loaded");
            return kind;
        }

        // ====================================================================================
        // Downing a pawn at a given health
        // ====================================================================================

        /// <summary>
        /// Clears the pawn's injuries, then makes them downed, bleeding as asked, with overall health
        /// in [percent - 1.5, percent]. Fails the setup (ctx.Require) when that can't be done.
        /// </summary>
        public static void MakeDowned(PickleContext ctx, Pawn pawn, int percent, TestBleeding bleeding)
            => MakeDowned(ctx, pawn, bleeding, () =>
            {
                ctx.Require(percent > 0 && percent <= 100, $"health {percent}% is not between 1 and 100");
                BringHealthTo(ctx, pawn, percent);
            });

        /// <summary>Same, but with health below 10% (optionally 0.5 points under a reference pawn).</summary>
        public static void MakeDownedBelowTen(PickleContext ctx, Pawn pawn, TestBleeding bleeding, Pawn reference, string referenceName)
            => MakeDowned(ctx, pawn, bleeding, () => BringHealthBelowTen(ctx, pawn, reference, referenceName));

        private static void MakeDowned(PickleContext ctx, Pawn pawn, TestBleeding bleeding, Action lowerHealth)
        {
            ClearInjuries(pawn);
            AddAnesthetic(pawn);

            switch (bleeding)
            {
                case TestBleeding.OutUnderTwoHours:
                    SetBloodLoss(pawn, 0.92f);
                    AddBleedingUntil(ctx, pawn, ticks => ticks < 4000, "bleeding out in under 2 hours");
                    break;
                case TestBleeding.Slowly:
                    AddUntendedCut(ctx, pawn, 1f);
                    break;
                case TestBleeding.WithBloodLoss:
                    SetBloodLoss(pawn, 0.3f);
                    AddUntendedCut(ctx, pawn, 3f);
                    break;
            }

            lowerHealth();

            ctx.Require(!pawn.Dead, $"the test pawn died while being set up: {DescribeHediffs(pawn)}");
            ctx.Require(pawn.Downed, $"{DescribePawn(pawn)} is not downed after setup: {DescribeHediffs(pawn)}");

            float bleedRate = pawn.health.hediffSet.BleedRateTotal;
            int ticksToDeath = HealthUtility.TicksUntilDeathDueToBloodLoss(pawn);
            switch (bleeding)
            {
                case TestBleeding.None:
                    ctx.Require(bleedRate <= 0f, $"{DescribePawn(pawn)} should not bleed but bleeds {bleedRate:0.###}/day: {DescribeHediffs(pawn)}");
                    break;
                case TestBleeding.OutUnderTwoHours:
                    ctx.Require(bleedRate > 0f && ticksToDeath < 5000, $"{DescribePawn(pawn)} should bleed out in under 5000 ticks; bleeds {bleedRate:0.###}/day, death in {ticksToDeath} ticks");
                    break;
                case TestBleeding.Slowly:
                    ctx.Require(bleedRate > 0f && ticksToDeath > 10000, $"{DescribePawn(pawn)} should bleed slowly (over 10000 ticks from death); bleeds {bleedRate:0.###}/day, death in {ticksToDeath} ticks");
                    break;
                case TestBleeding.WithBloodLoss:
                    ctx.Require(bleedRate > 0f && pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.BloodLoss) != null,
                        $"{DescribePawn(pawn)} should be bleeding with blood loss: {DescribeHediffs(pawn)}");
                    break;
            }
        }

        /// <summary>
        /// Lowers overall health to [percent - 1.5, percent] with treated injuries (and, if those
        /// can't get low enough, removed limbs). Health only goes down: a pawn already lower fails.
        /// </summary>
        public static void BringHealthTo(PickleContext ctx, Pawn pawn, int percent)
        {
            float target = percent / 100f;
            float lower = target - HealthWindow;
            BringHealthToRange(ctx, pawn, target, lower, lower, $"{percent}%");
        }

        /// <summary>Lowest health the "below 10%" steps accept (the helper's floor is about 8.3%).</summary>
        private const float BelowTenFloor = 0.05f;

        /// <summary>
        /// Brings health below 10%, aiming at the top of the range (about 9.7 to 9.9%). When
        /// <paramref name="reference"/> is given, ends at least 0.5 percentage points below that
        /// pawn's current health. Fails the setup when it can't.
        /// </summary>
        public static void BringHealthBelowTen(PickleContext ctx, Pawn pawn, Pawn reference, string referenceName)
        {
            float target = 0.0995f;
            if (reference != null)
            {
                float refHealth = Health(reference);
                target = Math.Min(target, refHealth - 0.0052f);
                ctx.Require(target > BelowTenFloor, $"\"{referenceName}\" is at {refHealth:P2}, too low to put another pawn 0.5 percentage points below");
            }

            float aim = Math.Max(BelowTenFloor, target - 0.002f);
            BringHealthToRange(ctx, pawn, target, Math.Max(BelowTenFloor, target - HealthWindow), aim,
                reference != null ? $"below 10% and 0.5 points lower than \"{referenceName}\" ({Health(reference):P2})" : "below 10%");
        }

        private static void BringHealthToRange(PickleContext ctx, Pawn pawn, float target, float lower, float aim, string label)
        {
            float start = Health(pawn);
            if (start <= target)
            {
                ctx.Require(start >= lower, $"{DescribePawn(pawn)} is already below {label} health and health can't be raised by this step");
                return;
            }

            var added = new List<Hediff>();
            InjureDownTo(pawn, target, aim, added);

            // Injuries alone could not get low enough: take the injuries back off, remove one limb,
            // injure again, and repeat with one more limb each time until health is in the window.
            while (Health(pawn) > target && !pawn.Dead)
            {
                RemoveAll(pawn, added);
                if (!RemoveOneLimb(pawn, lower))
                {
                    InjureDownTo(pawn, target, aim, added);
                    break;
                }

                InjureDownTo(pawn, target, aim, added);
            }

            float end = Health(pawn);
            ctx.Require(!pawn.Dead, $"the test pawn died while their health was lowered: {DescribeHediffs(pawn)}");
            ctx.Require(end <= target + 0.00001f && end >= lower - 0.00001f,
                $"could not bring {pawn.LabelShort} to {label} health without killing them: reached {end:P2} "
                + $"(injury severity {InjurySeverity(pawn):0.#} of a lethal {LethalThreshold(pawn):0.#}); hediffs: {DescribeHediffs(pawn)}");
        }

        private static void InjureDownTo(Pawn pawn, float target, float lower, List<Hediff> added)
        {
            foreach (BodyPartRecord part in InjuryParts(pawn))
            {
                if (Health(pawn) <= target)
                {
                    return;
                }

                HediffDef def = InjuryDefFor(pawn, part);
                if (def == null)
                {
                    continue;
                }

                float room = Math.Min(pawn.health.hediffSet.GetPartHealth(part) - PartHealthKept, LethalThreshold(pawn) * LethalBudgetFraction - InjurySeverity(pawn));
                if (room < 0.5f)
                {
                    continue;
                }

                // Whole room first: often enough, and never below the window.
                Hediff trial = AddTendedInjury(pawn, part, def, room);
                if (trial == null)
                {
                    continue;
                }

                if (Health(pawn) >= lower + Margin)
                {
                    added.Add(trial);
                    continue;
                }

                // Too much: find the largest severity that stays inside the window.
                pawn.health.RemoveHediff(trial);
                float lo = 0f;
                float hi = room;
                for (int i = 0; i < SearchSteps; i++)
                {
                    float mid = (lo + hi) / 2f;
                    Hediff probe = AddTendedInjury(pawn, part, def, mid);
                    if (probe == null)
                    {
                        break;
                    }

                    bool tooLow = Health(pawn) < lower + Margin;
                    pawn.health.RemoveHediff(probe);
                    if (tooLow)
                    {
                        hi = mid;
                    }
                    else
                    {
                        lo = mid;
                    }
                }

                if (lo > 0.01f)
                {
                    Hediff kept = AddTendedInjury(pawn, part, def, lo);
                    if (kept != null)
                    {
                        added.Add(kept);
                    }
                }
            }
        }

        /// <summary>Removes the first part, whole limbs before their bones (shallowest first, then
        /// biggest), whose loss lowers health, stays inside the window and adds no bleeding. Returns
        /// false when no part does.</summary>
        private static bool RemoveOneLimb(Pawn pawn, float lower)
        {
            foreach (BodyPartRecord part in LimbCandidates(pawn))
            {
                // As made first; then a fresh, treated wound in case only fresh losses count.
                if (TryRemoveLimb(pawn, part, lower, fresh: false) || TryRemoveLimb(pawn, part, lower, fresh: true))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Parts under a limb root (a direct child of the core part carrying a limb tag)
        /// that are present, hold no vital organ and carry no hediff, shallowest first.</summary>
        private static List<BodyPartRecord> LimbCandidates(Pawn pawn)
        {
            BodyPartRecord core = pawn.RaceProps.body.corePart;
            var found = new List<BodyPartRecord>();
            if (core.parts != null)
            {
                foreach (BodyPartRecord root in core.parts)
                {
                    if (SubtreeHasTag(root, LimbTags) && !SubtreeHasVital(root))
                    {
                        Collect(root, found);
                    }
                }
            }

            return found
                .Where(p => PartUsable(pawn, p) && !SubtreeHasHediffs(pawn, p))
                .OrderBy(Depth)
                .ThenByDescending(p => p.def.GetMaxHealth(pawn))
                .ToList();
        }

        private static void Collect(BodyPartRecord part, List<BodyPartRecord> into)
        {
            into.Add(part);
            if (part.parts != null)
            {
                foreach (BodyPartRecord child in part.parts)
                {
                    Collect(child, into);
                }
            }
        }

        private static int Depth(BodyPartRecord part)
        {
            int depth = 0;
            for (BodyPartRecord p = part.parent; p != null; p = p.parent)
            {
                depth++;
            }

            return depth;
        }

        private static bool SubtreeHasTag(BodyPartRecord part, HashSet<string> tags)
        {
            if (part.def.tags != null && part.def.tags.Any(t => tags.Contains(t.defName)))
            {
                return true;
            }

            return part.parts != null && part.parts.Any(c => SubtreeHasTag(c, tags));
        }

        /// <summary>True when neither the part nor any part above it is missing, so a hediff can go
        /// on it without the game logging "Tried to add health diff to missing part".</summary>
        private static bool PartUsable(Pawn pawn, BodyPartRecord part)
        {
            for (BodyPartRecord p = part; p != null; p = p.parent)
            {
                foreach (Hediff h in pawn.health.hediffSet.hediffs)
                {
                    if (h is Hediff_MissingPart && h.Part == p)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private static void RemoveAll(Pawn pawn, List<Hediff> hediffs)
        {
            foreach (Hediff h in hediffs)
            {
                if (pawn.health.hediffSet.hediffs.Contains(h))
                {
                    pawn.health.RemoveHediff(h);
                }
            }

            hediffs.Clear();
        }

        /// <summary>Removes the limb and keeps that only if it lowered health, stayed at or above
        /// the window's bottom and added no bleeding. Returns whether it was kept.</summary>
        private static bool TryRemoveLimb(Pawn pawn, BodyPartRecord part, float lower, bool fresh)
        {
            if (!PartUsable(pawn, part))
            {
                return false;
            }

            float before = Health(pawn);
            float bleedBefore = pawn.health.hediffSet.BleedRateTotal;
            var missing = (Hediff_MissingPart)HediffMaker.MakeHediff(HediffDefOf.MissingBodyPart, pawn, part);
            missing.lastInjury = HediffDefOf.Cut;
            missing.IsFresh = fresh;
            pawn.health.AddHediff(missing, part);
            if (pawn.Dead)
            {
                return false;
            }

            Hediff_MissingPart added = pawn.health.hediffSet.hediffs.OfType<Hediff_MissingPart>().FirstOrDefault(h => h.Part == part);
            if (added == null)
            {
                return false;
            }

            if (added.TendableNow())
            {
                added.Tended(1f, 1f);
            }

            float after = Health(pawn);
            bool keep = after < before - 0.0001f && after >= lower + Margin && pawn.health.hediffSet.BleedRateTotal <= bleedBefore + 0.00001f;
            if (!keep)
            {
                pawn.health.RemoveHediff(added);
            }

            return keep;
        }

        // ====================================================================================
        // Bleeding
        // ====================================================================================

        private static void SetBloodLoss(Pawn pawn, float severity)
        {
            Hediff bloodLoss = HediffMaker.MakeHediff(HediffDefOf.BloodLoss, pawn);
            bloodLoss.Severity = severity;
            pawn.health.AddHediff(bloodLoss);
        }

        /// <summary>One untreated cut of the given severity on the biggest limb that can take it.</summary>
        private static void AddUntendedCut(PickleContext ctx, Pawn pawn, float severity)
        {
            foreach (BodyPartRecord part in InjuryParts(pawn))
            {
                if (pawn.health.hediffSet.GetPartHealth(part) - PartHealthKept > severity && AddInjury(pawn, part, HediffDefOf.Cut, severity) != null)
                {
                    return;
                }
            }

            ctx.Require(false, $"no body part of {DescribePawn(pawn)} could take a cut of severity {severity}");
        }

        /// <summary>Adds untreated cuts, growing each one, until <paramref name="done"/> accepts the
        /// game's ticks-until-death estimate.</summary>
        private static void AddBleedingUntil(PickleContext ctx, Pawn pawn, Func<int, bool> done, string what)
        {
            // Cuts use at most half the lethal budget, so the health step still has room to work.
            float[] sizes = { 2f, 4f, 6f, 8f, 11f, 14f, 18f, 22f, 26f, 30f, 35f };
            foreach (BodyPartRecord part in InjuryParts(pawn))
            {
                float biggestThatFits = 0f;
                foreach (float size in sizes)
                {
                    if (pawn.health.hediffSet.GetPartHealth(part) - PartHealthKept <= size || InjurySeverity(pawn) + size > LethalThreshold(pawn) * 0.5f)
                    {
                        break;
                    }

                    Hediff cut = AddInjury(pawn, part, HediffDefOf.Cut, size);
                    if (cut == null)
                    {
                        break;
                    }

                    if (done(HealthUtility.TicksUntilDeathDueToBloodLoss(pawn)))
                    {
                        return;
                    }

                    pawn.health.RemoveHediff(cut);
                    biggestThatFits = size;
                }

                // Not enough from this part alone: keep its biggest cut and add the next part's on top.
                if (biggestThatFits > 0f)
                {
                    AddInjury(pawn, part, HediffDefOf.Cut, biggestThatFits);
                    if (done(HealthUtility.TicksUntilDeathDueToBloodLoss(pawn)))
                    {
                        return;
                    }
                }
            }

            ctx.Require(false, $"could not make {DescribePawn(pawn)} {what}: bleeds {pawn.health.hediffSet.BleedRateTotal:0.###}/day, "
                + $"death in {HealthUtility.TicksUntilDeathDueToBloodLoss(pawn)} ticks; hediffs: {DescribeHediffs(pawn)}");
        }

        // ====================================================================================
        // Hediff helpers
        // ====================================================================================

        private static void ClearInjuries(Pawn pawn)
        {
            foreach (Hediff h in pawn.health.hediffSet.hediffs.ToList())
            {
                if (h is Hediff_Injury || h is Hediff_MissingPart || h.def == HediffDefOf.BloodLoss)
                {
                    if (pawn.health.hediffSet.hediffs.Contains(h))
                    {
                        pawn.health.RemoveHediff(h);
                    }
                }
            }
        }

        private static void AddAnesthetic(Pawn pawn)
        {
            Hediff anesthetic = HediffMaker.MakeHediff(HediffDefOf.Anesthetic, pawn);
            anesthetic.Severity = 1f;
            pawn.health.AddHediff(anesthetic);
        }

        private static Hediff AddTendedInjury(Pawn pawn, BodyPartRecord part, HediffDef def, float severity)
        {
            Hediff h = AddInjury(pawn, part, def, severity);
            if (h != null && h.TendableNow())
            {
                h.Tended(1f, 1f);
            }

            return h;
        }

        /// <summary>Adds one injury and returns it, or null when the game merged or refused it.</summary>
        private static Hediff AddInjury(Pawn pawn, BodyPartRecord part, HediffDef def, float severity)
        {
            if (part != null && !PartUsable(pawn, part))
            {
                return null;
            }

            Hediff h = HediffMaker.MakeHediff(def, pawn, part);
            h.Severity = severity;
            pawn.health.AddHediff(h, part);
            return pawn.health.hediffSet.hediffs.Contains(h) ? h : null;
        }

        private static HediffDef InjuryDefFor(Pawn pawn, BodyPartRecord part)
        {
            foreach (string name in InjuryDefNames)
            {
                HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail(name);
                if (def != null && !pawn.health.hediffSet.hediffs.Any(h => h.Part == part && h.def == def))
                {
                    return def;
                }
            }

            return null;
        }

        /// <summary>Outside parts that are safe to injure: the core part (torso or body) and limbs
        /// with no vital organ in them, biggest first.</summary>
        private static List<BodyPartRecord> InjuryParts(Pawn pawn)
        {
            BodyPartRecord core = pawn.RaceProps.body.corePart;
            return pawn.health.hediffSet.GetNotMissingParts(BodyPartHeight.Undefined, BodyPartDepth.Outside)
                .Where(p => (p == core || !SubtreeHasVital(p)) && PartUsable(pawn, p))
                .OrderByDescending(p => pawn.health.hediffSet.GetPartHealth(p))
                .ToList();
        }

        private static bool SubtreeHasVital(BodyPartRecord part)
        {
            if (part.def.tags != null && part.def.tags.Any(t => VitalTags.Contains(t.defName)))
            {
                return true;
            }

            return part.parts != null && part.parts.Any(SubtreeHasVital);
        }

        private static bool SubtreeHasHediffs(Pawn pawn, BodyPartRecord part)
        {
            if (pawn.health.hediffSet.hediffs.Any(h => h.Part == part))
            {
                return true;
            }

            return part.parts != null && part.parts.Any(child => SubtreeHasHediffs(pawn, child));
        }

        public static float Health(Pawn pawn)
        {
            pawn.health.summaryHealth.Notify_HealthChanged();
            return pawn.health.summaryHealth.SummaryHealthPercent;
        }

        private static float InjurySeverity(Pawn pawn)
        {
            float total = 0f;
            foreach (Hediff h in pawn.health.hediffSet.hediffs)
            {
                if (h is Hediff_Injury)
                {
                    total += h.Severity;
                }
            }

            return total;
        }

        private static float LethalThreshold(Pawn pawn) => pawn.health.LethalDamageThreshold;

        public static string DescribeHediffs(Pawn pawn)
        {
            List<Hediff> list = pawn.health?.hediffSet?.hediffs;
            if (list == null || list.Count == 0)
            {
                return "none";
            }

            var sb = new StringBuilder();
            foreach (Hediff h in list)
            {
                if (sb.Length > 0)
                {
                    sb.Append("; ");
                }

                sb.Append($"{h.def.defName} on {h.Part?.Label ?? "whole body"} sev {h.Severity:0.##}{(h.IsTended() ? " tended" : "")}{(h.BleedRate > 0f ? $" bleeding {h.BleedRate:0.##}/day" : "")}");
            }

            return sb.ToString();
        }
    }
}
