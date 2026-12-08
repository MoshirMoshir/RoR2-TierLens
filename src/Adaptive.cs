using System;
using RoR2;

namespace TierLens
{
    internal enum GradeMode { Adaptive, Static }

    // How an item's value holds up as you stack it, for adaptive mode.
    // Strong: keeps scaling. Normal: some falloff. Weak: diminishing returns.
    // Once: the first copy is what counts. Crit: normal, but worthless once you have 100% crit chance.
    internal enum Stacking { Normal, Strong, Weak, Once, Crit }

    // The grade to show for one item right now.
    internal struct Rating
    {
        public Grade Base;  // from the grade lists
        public Grade Shown; // after adaptive adjustments (same as Base in static mode)
        public float Score; // continuous value behind Shown, used to pick the best option
        public int Held;

        public static readonly Rating None = new Rating { Base = Grade.None, Shown = Grade.None, Score = -1f };

        public static Rating Static(Grade grade) =>
            new Rating { Base = grade, Shown = grade, Score = Adaptive.Value(grade) };
    }

    // Adaptive mode: every copy you already hold lowers the item's score by its stacking falloff,
    // so a fresh good item beats another copy of one you have. Score = grade value / (1 + falloff * held).
    internal static class Adaptive
    {
        // S = 5 ... D = 1.
        public static float Value(Grade grade) => grade == Grade.None ? -1f : (int)grade + 1;

        public static Grade FromScore(float score) =>
            score >= 4.5f ? Grade.S : score >= 3.5f ? Grade.A : score >= 2.5f ? Grade.B : score >= 1.5f ? Grade.C : Grade.D;

        private static float Falloff(Stacking kind)
        {
            switch (kind)
            {
                case Stacking.Strong: return 0.05f;
                case Stacking.Weak: return 0.25f;
                default: return 0.1f;
            }
        }

        public static Rating Rate(Grade baseGrade, Stacking kind, int held, CharacterBody body)
        {
            bool critCapped = kind == Stacking.Crit && body && body.crit >= 100f; // every hit already crits
            float score = Score(baseGrade, kind, held, critCapped);
            return new Rating { Base = baseGrade, Shown = FromScore(score), Score = score, Held = held };
        }

        // Kept free of game types so tools/SelfCheck.cs can test it.
        public static float Score(Grade baseGrade, Stacking kind, int held, bool critCapped)
        {
            if (critCapped) return Value(Grade.D);
            if (held <= 0) return Value(baseGrade);
            return kind == Stacking.Once ? Value(Grade.D) : Value(baseGrade) / (1f + Falloff(kind) * held);
        }

        public static bool TryParseStacking(string text, out Stacking kind)
        {
            foreach (Stacking value in Enum.GetValues(typeof(Stacking)))
                if (value.ToString().Equals(text.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    kind = value;
                    return true;
                }
            kind = Stacking.Normal;
            return false;
        }
    }
}
