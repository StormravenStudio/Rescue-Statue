using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using RimWorks.Pickle;
using RimWorld;
using Verse;

namespace RescueStatue.Steps
{
    /// <summary>One pawn a scenario made, under its test name. The name is never set on the pawn.</summary>
    internal sealed class TestPawn
    {
        public string Name;
        public Pawn Pawn;
        public int Id;

        /// <summary>Where the pawn was put (or last put down), for "has not moved".</summary>
        public IntVec3 Origin;
    }

    /// <summary>
    /// Per-scenario state shared by every step class: the statue, the named pawns, noted conditions
    /// and the letter count when the statue was placed. Pickle makes a new context per scenario, so
    /// nothing leaks from one scenario to the next.
    /// </summary>
    internal sealed class TestState
    {
        private static readonly ConditionalWeakTable<PickleContext, TestState> States = new ConditionalWeakTable<PickleContext, TestState>();

        public Building_RescueStatue Statue;
        public int StatueId = -1;
        public IntVec3 StatueCell = IntVec3.Invalid;
        public int LetterCountAtStart;

        /// <summary>The statue's minified form while it is packed up, and a packed-up second statue.</summary>
        public MinifiedThing StatueMinified;
        public MinifiedThing SecondStatueMinified;

        /// <summary>The master test save and its last-write time as the Background found them, for
        /// "the master test save ... was not changed".</summary>
        public string MasterRwsPath;
        public DateTime? MasterWriteTimeUtc;

        public readonly Dictionary<string, TestPawn> Pawns = new Dictionary<string, TestPawn>(StringComparer.OrdinalIgnoreCase);
        public readonly Dictionary<string, string> Conditions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Safe off the main thread: touches only our own objects.</summary>
        public static TestState Of(PickleContext ctx) => States.GetValue(ctx, _ => new TestState());
    }

    /// <summary>One message the game was asked to show.</summary>
    internal sealed class RecordedMessage
    {
        public string Text;
        public MessageTypeDef Def;
        public LookTargets LookTargets;
        public int Tick;
    }

    /// <summary>
    /// Records every top-left message the game is asked to show, through a Harmony postfix on
    /// Messages.Message(Message, bool), which every other overload ends up in. Lives only in the
    /// steps DLL; the mod itself has no patches. Main thread only.
    /// </summary>
    internal static class MessageRecorder
    {
        private const string HarmonyId = "rescuestatue.pickle-steps";
        private static bool patched;
        private static readonly List<RecordedMessage> Recorded = new List<RecordedMessage>();

        public static IReadOnlyList<RecordedMessage> Messages => Recorded;

        /// <summary>Applies the patch once per process and clears what was recorded so far.</summary>
        public static void StartFresh()
        {
            if (!patched)
            {
                var original = AccessTools.Method(typeof(Messages), nameof(Verse.Messages.Message), new[] { typeof(Message), typeof(bool) });
                if (original == null)
                {
                    throw new InvalidOperationException("Messages.Message(Message, bool) was not found; the message recorder can't be installed");
                }

                new Harmony(HarmonyId).Patch(original, postfix: new HarmonyMethod(typeof(MessageRecorder), nameof(Postfix)));
                patched = true;
            }

            Recorded.Clear();
        }

        private static void Postfix(Message __0)
        {
            if (__0 == null)
            {
                return;
            }

            Recorded.Add(new RecordedMessage
            {
                Text = __0.text,
                Def = __0.def,
                LookTargets = __0.lookTargets,
                Tick = Find.TickManager?.TicksGame ?? 0,
            });
        }
    }
}
