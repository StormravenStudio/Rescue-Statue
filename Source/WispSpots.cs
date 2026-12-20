using System;
using UnityEngine;

namespace RescueStatue
{
    /// <summary>
    /// Where the charge wisps hang (FR-030). Five spots at the outer branch tips, numbered left to
    /// right: 0 far left, 1 upper left, 2 top centre, 3 upper right, 4 far right. The same five spots
    /// work at every upgrade stage because the tree and ring keep their shape.
    /// </summary>
    public static class WispSpots
    {
        public const int SpotCount = 5;

        public const int FarLeft = 0;
        public const int UpperLeft = 1;
        public const int TopCentre = 2;
        public const int UpperRight = 3;
        public const int FarRight = 4;

        /// <summary>The approved fill order: the spots for 0 to 5 ready charges. Symmetrical at every count.</summary>
        private static readonly int[][] Order =
        {
            new int[0],
            new[] { TopCentre },
            new[] { UpperLeft, UpperRight },
            new[] { UpperLeft, TopCentre, UpperRight },
            new[] { FarLeft, UpperLeft, UpperRight, FarRight },
            new[] { FarLeft, UpperLeft, TopCentre, UpperRight, FarRight },
        };

        /// <summary>
        /// Each spot's centre as a fraction of the statue picture's draw size, from the picture's
        /// centre (x to the right, y up; z in world space). Read off the 512 px picture.
        /// </summary>
        private static readonly Vector2[] Offsets =
        {
            new Vector2(-0.406f, 0.086f),
            new Vector2(-0.281f, 0.320f),
            new Vector2(0f, 0.290f),
            new Vector2(0.281f, 0.320f),
            new Vector2(0.406f, 0.086f),
        };

        /// <summary>
        /// The spot numbers for a count of ready charges. Below 0 gives none; above 5 gives the
        /// 5-spot result. The shared table row, not a copy (it is read every frame): callers must not change it.
        /// </summary>
        public static int[] SpotsFor(int readyCharges)
        {
            int n = readyCharges < 0 ? 0 : (readyCharges > SpotCount ? SpotCount : readyCharges);
            return Order[n];
        }

        /// <summary>The offset of a spot from the picture's centre, as a fraction of the draw size.</summary>
        public static Vector2 OffsetOf(int spot)
        {
            if (spot < 0 || spot >= SpotCount)
            {
                throw new ArgumentOutOfRangeException(nameof(spot));
            }

            return Offsets[spot];
        }
    }
}
