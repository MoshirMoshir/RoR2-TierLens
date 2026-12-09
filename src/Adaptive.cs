using System;
using System.Collections.Generic;
using System.Globalization;

namespace TierLens
{
    internal enum GradeMode { Adaptive, Static }

    // What an item gives ("crit 10") and what it scales off ("wants crit"), from the [Roles] section.
    // Only the first thing an item gives is scored; the rest just count toward what you hold.
    internal sealed class ItemRoles
    {
        public readonly List<RoleGive> Gives = new List<RoleGive>();
        public readonly List<RoleNeed> Needs = new List<RoleNeed>();
    }

    internal struct RoleGive
    {
        public string Role;
        public string Kind;  // "debuff:burn" -> Kind "burn"; null means the item itself
        public float Amount; // per copy
        public bool Once;    // only the first copy gives it
    }

    internal struct RoleNeed
    {
        public string Role;
        public bool Scales; // "scales": worthless without the role, no limit on how far it rises. "wants": milder, at most one grade up.
    }

    internal enum RoleLimit { Uncapped, Cap, Enough }

    // How a role's value holds up as you collect it, from the [Rules] section.
    internal sealed class RoleRule
    {
        public RoleLimit Limit = RoleLimit.Uncapped;
        public float Value;      // the cap, or how many is enough
        public float Full = 3f;  // amount at which items that want this role reach full strength
        public float Base;       // amount the survivor has without items
        public bool Distinct;    // count different items rather than copies (Death Mark counts debuff types)

        public static readonly RoleRule Default = new RoleRule();
    }

    // What the player holds, per role: summed amounts and the number of different kinds (by default each item
    // is its own kind; "debuff:burn" makes Gasoline and Kjaro's Band one burn, as Death Mark sees it).
    internal sealed class Holdings
    {
        private readonly Dictionary<string, float> amounts = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, HashSet<string>> kinds = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);

        // kind: null for amounts that are no item of their own (the survivor's base crit).
        public void Add(string role, float amount, string kind)
        {
            amounts.TryGetValue(role, out float a);
            amounts[role] = a + amount;
            if (kind == null) return;
            if (!kinds.TryGetValue(role, out HashSet<string> set))
                kinds[role] = set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            set.Add(kind);
        }

        public float Amount(string role) => amounts.TryGetValue(role, out float a) ? a : 0f;
        public int Items(string role) => kinds.TryGetValue(role, out HashSet<string> set) ? set.Count : 0;
    }

    // The grade to show for one item right now.
    internal struct Rating
    {
        public Grade Base;    // from the grade lists
        public Grade Shown;   // after adaptive adjustments (same as Base in static mode)
        public float Score;   // continuous value behind Shown, used to pick the best option
        public string Reason; // the biggest adaptive effect, for tooltips; null when there is none
        public int Held;      // copies already held (adaptive mode only)
        public int Rank;      // place in the built-in rank order; breaks ties in the best pick (lower is better)
        public float Step;    // what one copy adds relative to having none of it ([Stacking]); see Adaptive.PickScore

        public static readonly Rating None = new Rating { Base = Grade.None, Shown = Grade.None, Score = -1f };

        public static Rating Static(Grade grade) =>
            new Rating { Base = grade, Shown = grade, Score = Adaptive.Value(grade) };
    }

    // Adaptive mode: an item keeps its list grade unless what you hold changes what it adds.
    // - cap: a stat with a hard limit (crit chance); the item is worth the part of its gain still below the cap.
    // - enough: a role that stops paying off (extra jumps, block chance); value falls once you hold that many.
    // - wants / scales: an item that multiplies something else (Laser Scope on crit) is weak until you have it, and rises with it.
    // There is no balancing between stats: lacking a stat never raises an item, so nothing pushes you toward health.
    internal static class Adaptive
    {
        // Strength of an item that needs a role, from none of it (s = 0) to full (s = 1).
        private const float WantsMin = 0.7f, WantsRange = 0.5f;
        private const float ScalesMin = 0.4f, ScalesRange = 1.0f;
        private const float AlreadyHave = 0.2f; // an item whose only effect you already have

        // Score for choosing the best option of a menu. Copies of one item add to each other, while different
        // items multiply (Crowbar x Watch x Focus Crystal), so each copy you hold shrinks what the next one adds
        // relative to what you have: with n copies of an item worth 'step' each (Crowbar +75% = 0.75), the next adds
        // step / (1 + step * n), i.e. 1 / (1 + step * n) of what the first did. A new item multiplies with everything.
        // The shown grade doesn't include this: only the choice between stacking and something new does.
        // n counts copies of this item only, not other items feeding the same stat (Mocha and Syringe both add
        // attack speed). Counting per stat would need every item's stat amounts in [Roles] for a small gain;
        // the case that matters, piling copies of one item, is covered.
        public const float DefaultStackStep = 0.15f; // a typical +15% item (Syringe)
        public static float PickScore(Rating rating) => rating.Score / (1f + rating.Step * rating.Held);

        // The option to mark in a picker menu: the highest pick score, or with lowest the lowest (the scrapper,
        // where options are items you hold and the marker points at the one to give up). Ties go to the better
        // list grade, then the better built-in rank (survivor key items are -1); for lowest, the reverse.
        // -1 when fewer than two options are rated.
        public static int BestOf(Rating[] ratings, bool lowest = false)
        {
            int best = -1, rated = 0;
            for (int i = 0; i < ratings.Length; i++)
            {
                if (ratings[i].Shown == Grade.None) continue;
                rated++;
                if (best < 0 || (lowest ? Better(ratings[best], ratings[i]) : Better(ratings[i], ratings[best]))) best = i;
            }
            return rated >= 2 ? best : -1;
        }

        // Strictly better as a pick; equal options are never better than each other, so the first one stays.
        private static bool Better(Rating a, Rating b)
        {
            float sa = PickScore(a), sb = PickScore(b);
            if (sa != sb) return sa > sb;
            if (a.Base != b.Base) return a.Base > b.Base;
            return a.Rank < b.Rank;
        }

        // S = 5 ... D = 1.
        public static float Value(Grade grade) => grade == Grade.None ? -1f : (int)grade + 1;

        public static Grade FromScore(float score) =>
            score >= 4.5f ? Grade.S : score >= 3.5f ? Grade.A : score >= 2.5f ? Grade.B : score >= 1.5f ? Grade.C : Grade.D;

        // heldThis: copies of this item you already hold. copyValue: what each copy after the first adds,
        // relative to the first ([Copies]; 1 for items that scale linearly). stackStep: see PickScore. Kept free of game types so
        // tools/SelfCheck.cs can test it.
        public static Rating Rate(Grade baseGrade, ItemRoles roles, Func<string, RoleRule> ruleOf, Holdings held, int heldThis,
            float copyValue = 1f, float stackStep = DefaultStackStep)
        {
            float value = Value(baseGrade);
            if (baseGrade == Grade.None) return Rating.Static(baseGrade);
            if (roles == null) roles = new ItemRoles();

            float factor = 1f;
            string reason = null;
            float strongest = 0f; // the effect furthest from 1 explains the grade

            // Another copy of an item whose first copy brings the whole effect (Ukulele's chance and damage)
            // and later ones only a part (+2 targets) is worth that part.
            if (heldThis > 0 && copyValue != 1f)
            {
                factor *= copyValue;
                Track(copyValue, string.Format(CultureInfo.InvariantCulture, "another copy adds {0:0}% of the first", copyValue * 100f),
                    ref strongest, ref reason);
            }

            if (roles.Gives.Count > 0)
            {
                RoleGive give = roles.Gives[0];
                float gain = give.Once && heldThis > 0 ? 0f : give.Amount;
                RoleRule rule = ruleOf(give.Role);
                float have = held.Amount(give.Role) + rule.Base;
                float f = 1f;
                string why = null;
                if (gain <= 0f)
                {
                    f = AlreadyHave;
                    why = "you already have its " + give.Role;
                }
                else if (rule.Limit == RoleLimit.Cap)
                {
                    f = Clamp01((rule.Value - have) / gain);
                    why = string.Format(CultureInfo.InvariantCulture, "{0} {1:0} of {2:0} cap", give.Role, have, rule.Value);
                }
                else if (rule.Limit == RoleLimit.Enough)
                {
                    // Full value while you'd stay within 'enough'; past it, the share of the total that is still wanted.
                    float count = rule.Distinct ? held.Items(give.Role) + rule.Base : have;
                    float after = count + (rule.Distinct ? 1f : gain);
                    if (after > rule.Value) f = rule.Value / after;
                    why = string.Format(CultureInfo.InvariantCulture, "{0} {1:0}, {2:0} is plenty", give.Role, count, rule.Value);
                }
                factor *= f;
                Track(f, why, ref strongest, ref reason);
            }

            bool scales = false;
            foreach (RoleNeed need in roles.Needs)
            {
                RoleRule rule = ruleOf(need.Role);
                float have = (rule.Distinct ? held.Items(need.Role) : held.Amount(need.Role)) + rule.Base;
                float s = rule.Full > 0f ? Clamp01(have / rule.Full) : 1f;
                float f = need.Scales ? ScalesMin + ScalesRange * s : WantsMin + WantsRange * s;
                scales |= need.Scales;
                factor *= f;
                Track(f, have <= 0f ? "no " + need.Role + " yet" : s >= 1f ? "plenty of " + need.Role
                    : string.Format(CultureInfo.InvariantCulture, "low {0}, {1:0} of {2:0}", need.Role, have, rule.Full), ref strongest, ref reason);
            }

            float score = value * factor;
            if (!scales) score = Math.Min(score, value + 1f); // mild synergy lifts an item one grade at most
            Grade shown = FromScore(score);
            return new Rating
            {
                Base = baseGrade,
                Shown = shown,
                Score = score,
                Reason = shown == baseGrade ? null : reason,
                Held = heldThis,
                Step = stackStep
            };
        }

        private static void Track(float f, string why, ref float strongest, ref string reason)
        {
            float distance = Math.Abs((float)Math.Log(Math.Max(f, 0.01f)));
            if (why == null || distance <= strongest) return;
            strongest = distance;
            reason = why;
        }

        private static float Clamp01(float x) => x < 0f ? 0f : x > 1f ? 1f : x;

        // "crit 10, wants crit" / "sustain, crit 5 once, scales burn"
        public static bool TryParseRoles(string text, out ItemRoles roles)
        {
            roles = new ItemRoles();
            foreach (string token in text.Split(new[] { ',' }))
            {
                string[] words = token.Trim().ToLowerInvariant().Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (words.Length == 0) return false;
                if (words[0] == "wants" || words[0] == "scales")
                {
                    if (words.Length != 2) return false;
                    roles.Needs.Add(new RoleNeed { Role = words[1], Scales = words[0] == "scales" });
                    continue;
                }
                string[] roleKind = words[0].Split(new[] { ':' });
                if (roleKind.Length > 2 || roleKind[0].Length == 0 || (roleKind.Length == 2 && roleKind[1].Length == 0)) return false;
                RoleGive give = new RoleGive { Role = roleKind[0], Kind = roleKind.Length == 2 ? roleKind[1] : null, Amount = 1f };
                int i = 1;
                if (i < words.Length && float.TryParse(words[i], NumberStyles.Float, CultureInfo.InvariantCulture, out float amount))
                {
                    give.Amount = amount;
                    i++;
                }
                if (i < words.Length && words[i] == "once")
                {
                    give.Once = true;
                    i++;
                }
                if (i != words.Length) return false;
                roles.Gives.Add(give);
            }
            return true;
        }

        // "cap 100, full 40" / "enough 3" / "uncapped, base 100" / "full 3, distinct"
        public static bool TryParseRule(string text, out RoleRule rule)
        {
            rule = new RoleRule();
            foreach (string token in text.Split(new[] { ',' }))
            {
                string[] words = token.Trim().ToLowerInvariant().Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (words.Length == 1 && words[0] == "uncapped") rule.Limit = RoleLimit.Uncapped;
                else if (words.Length == 1 && words[0] == "distinct") rule.Distinct = true;
                else if (words.Length == 2 && float.TryParse(words[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float n) && n >= 0f)
                {
                    switch (words[0])
                    {
                        case "cap": rule.Limit = RoleLimit.Cap; rule.Value = n; break;
                        case "enough": rule.Limit = RoleLimit.Enough; rule.Value = Math.Max(1f, n); break;
                        case "full": rule.Full = n; break;
                        case "base": rule.Base = n; break;
                        default: return false;
                    }
                }
                else return false;
            }
            return true;
        }
    }
}
