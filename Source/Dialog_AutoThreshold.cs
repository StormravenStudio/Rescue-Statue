using UnityEngine;
using Verse;

namespace RescueStatue
{
    /// <summary>
    /// The small window behind the gauge button: shows the value, a slider in whole percents between
    /// the def's limits, and Cancel / OK. OK sets the statue's auto threshold, Cancel leaves it.
    /// </summary>
    public class Dialog_AutoThreshold : Window
    {
        private readonly Building_RescueStatue statue;
        private int percent;

        public Dialog_AutoThreshold(Building_RescueStatue statue)
        {
            this.statue = statue;
            percent = Mathf.Clamp(statue.AutoThresholdPercent, MinPercent, MaxPercent);
            forcePause = true;
            doCloseX = true;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = true;
        }

        public override Vector2 InitialSize => new Vector2(360f, 190f);

        /// <summary>Lowest percent the slider offers.</summary>
        public int MinPercent => Mathf.RoundToInt(statue.AutoThresholdMin * 100f);

        /// <summary>Highest percent the slider offers.</summary>
        public int MaxPercent => Mathf.RoundToInt(statue.AutoThresholdMax * 100f);

        /// <summary>The slider's current value, in whole percents.</summary>
        public int Percent
        {
            get => percent;
            set => percent = Mathf.Clamp(value, MinPercent, MaxPercent);
        }

        /// <summary>What OK does: applies the slider's value to the statue and closes the window.</summary>
        public void Confirm()
        {
            statue.AutoThreshold = percent / 100f;
            Close();
        }

        /// <summary>What Cancel does: leaves the statue as it was and closes the window.</summary>
        public void Cancel()
        {
            Close();
        }

        public override void DoWindowContents(Rect inRect)
        {
            Text.Font = GameFont.Small;
            var title = new Rect(inRect.x, inRect.y, inRect.width, 30f);
            Widgets.Label(title, "RescueStatue_Command_AutoThreshold".Translate(percent + "%"));

            var slider = new Rect(inRect.x, inRect.y + 40f, inRect.width, 30f);
            percent = Mathf.RoundToInt(Widgets.HorizontalSlider(slider, percent, MinPercent, MaxPercent, roundTo: 1f));
            percent = Mathf.Clamp(percent, MinPercent, MaxPercent);

            float buttonY = inRect.yMax - 35f;
            float half = inRect.width / 2f - 5f;
            if (Widgets.ButtonText(new Rect(inRect.x, buttonY, half, 35f), "CancelButton".Translate()))
            {
                Cancel();
            }

            if (Widgets.ButtonText(new Rect(inRect.x + half + 10f, buttonY, half, 35f), "OK".Translate()))
            {
                Confirm();
            }
        }
    }
}
