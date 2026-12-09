// Run after build.ps1, from the repo root in PowerShell (x86 because BepInEx.dll is 32-bit only):
//   Copy-Item "$env:APPDATA\r2modmanPlus-local\RiskOfRain2\profiles\VanillaQoL\BepInEx\core\BepInEx.dll" bin\
//   C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe -nologo -platform:x86 -r:bin\BepInEx.dll -out:bin\SelfCheck.exe tools\SelfCheck.cs
//   bin\SelfCheck.exe bin\TierLens.dll      (exit code = number of failures)
// Self-check for the grade file parser (grades, [Roles], [Rules]) and the adaptive score.
using System;
using System.Linq.Expressions;
using System.Reflection;
static class SelfCheck
{
    static Assembly asm;
    static Type tableType;
    static object table;
    static int fails;

    static int Main(string[] a)
    {
        asm = Assembly.LoadFrom(a[0]);
        tableType = asm.GetType("TierLens.GradeTable");
        var log = new BepInEx.Logging.ManualLogSource("test");
        string[] lines =
        {
            "# comment", "Syringe = S", "bear=a", "[CommandoBody]", "Crowbar = s", "Mushroom = -", "Broken line", "Hoof = Z",
            "[Roles]", "CritGlasses = crit 10", "AttackSpeedOnCrit = attackspeed, crit 5 once, wants crit",
            "CritDamage = critdamage, scales crit", "Feather = jumps", "Ring = crit 5 once",
            "DeathMark = debuffboost, scales debuff", "Hoof = speed 14", "Bad = crit ten", "Bad3 = debuff:",
            "[Copies]", "ChainLightning = 0.35", "Bad2 = lots",
            "[Stacking]", "Crowbar = 0.75", "LunarDagger = 0", "Bad4 = -1",
            "[Rules]", "crit = cap 100, full 40", "jumps = enough 3", "speed = enough 100", "debuff = full 3, distinct", "bogus = maybe",
            "[Rules:RailgunnerBody]", "crit = uncapped, base 100",
        };
        table = tableType.GetMethod("Parse").Invoke(null, new object[] { lines, "test", log });

        Grade("General", "Syringe", "S", true);
        Grade("general", "BEAR", "A", true);            // case-insensitive section and item
        Grade("CommandoBody", "Crowbar", "S", true);     // lowercase grade
        Grade("CommandoBody", "Mushroom", "None", true); // '-' = explicitly ungraded
        Grade("CommandoBody", "Hoof", "", false);        // invalid grade line skipped
        Grade("General", "Crowbar", "", false);          // sections stay separate
        Grade("Roles", "Feather", "", false);            // role lines are not grades

        Found("roles CritGlasses", Roles("critglasses") != null, true);
        Found("roles Bad (bad amount)", Roles("Bad") != null, false);
        Found("roles Bad3 (empty kind)", Roles("Bad3") != null, false);
        Found("copies ChainLightning", CopyValue("ChainLightning") == 0.35f, true);
        Found("copies Bad2 (not a number)", CopyValue("Bad2") != 1f, false);
        Found("stacking Crowbar", StackStep("Crowbar") == 0.75f, true);
        Found("stacking LunarDagger", StackStep("LunarDagger") == 0f, true);
        Found("stacking Bad4 (negative)", StackStep("Bad4") != DefaultStep(), false);
        Found("rule crit", Rule("", "crit") != null, true);
        Found("rule bogus", Rule("", "bogus") != null, false);
        Found("rule RailgunnerBody crit", Rule("RailgunnerBody", "crit") != null, true);

        // Score = list value (S 5 ... D 1) x effects; thresholds S 4.5, A 3.5, B 2.5, C 1.5.
        Rate("Syringe", "S", "", 0, "S", "crit", 100f, 0);             // no roles: never drops
        Rate("Syringe", "S", "", 10, "S", "crit", 100f, 0);            // linear, no [Copies]: never drops
        Rate("ChainLightning", "S", "", 0, "S", "crit", 0f, 0);        // first copy
        Rate("ChainLightning", "S", "", 1, "C", "crit", 0f, 0);        // copies add 35%: 1.75
        Rate("CritGlasses", "S", "", 3, "S", "crit", 31f, 3);          // 31% crit: full gain
        Rate("CritGlasses", "S", "", 9, "C", "crit", 96f, 9);          // 4 of 10 below the cap: 2.0
        Rate("CritGlasses", "S", "", 10, "D", "crit", 101f, 10);       // capped
        Rate("CritGlasses", "S", "RailgunnerBody", 10, "S", "crit", 101f, 10); // crit never caps for her
        Rate("Feather", "S", "", 2, "S", "jumps", 2f, 2);              // under 'enough'
        Rate("Feather", "S", "", 3, "A", "jumps", 3f, 3);              // 3/4: 3.75
        Rate("Feather", "S", "", 6, "C", "jumps", 6f, 6);              // 3/7: 2.14
        Rate("Hoof", "S", "", 6, "S", "speed", 90f, 6);                // 100/104 still wanted: 4.8
        Rate("Hoof", "S", "", 9, "C", "speed", 200f, 9);               // 100/214: 2.3
        Rate("CritDamage", "A", "", 0, "C", "crit", 1f, 0);            // scales, no crit: 0.425: 1.7
        Rate("CritDamage", "A", "", 0, "S", "crit", 41f, 4);           // scales, full crit: 1.4: 5.6
        Rate("CritDamage", "A", "RailgunnerBody", 0, "S", "crit", 1f, 0); // base 100 crit
        Rate("AttackSpeedOnCrit", "B", "", 0, "C", "crit", 1f, 0);     // wants, no crit: 0.71: 2.14
        Rate("AttackSpeedOnCrit", "B", "", 0, "A", "crit", 60f, 6);    // wants, plenty: 1.2: 3.6, one grade up
        Rate("AttackSpeedOnCrit", "B", "", 1, "B", "crit", 26f, 3);    // second copy still gives attack speed
        Rate("Ring", "S", "", 1, "D", "crit", 6f, 1);                  // only effect is once and already held
        Rate("DeathMark", "A", "", 0, "B", "debuff", 9f, 1);           // one debuff type (3 copies): 0.73: 2.9
        Rate("DeathMark", "A", "", 0, "S", "debuff", 3f, 3);           // three types: 1.4: 5.6
        // Best pick: the next copy counts 1 / (1 + step x held).
        Report(DefaultStep() == 0.15f, string.Format("default stack step -> {0}", DefaultStep()));
        Pick("Syringe", 1, 5f / 1.15f);   // default step 0.15
        Pick("Crowbar", 1, 5f / 1.75f);   // +75% on +75%
        Pick("Crowbar", 2, 5f / 2.5f);
        Pick("LunarDagger", 5, 5f);       // doubles again with every copy
        // Marked option: best pick, or with lowest the item to scrap. Ties: list grade, then rank (lower is better).
        Best("tie on score goes to the better list grade", false, 1, R(4f, "A", 0), R(4f, "S", 0));
        Best("then to the survivor key item (rank -1)", false, 1, R(5f, "S", 10), R(5f, "S", -1));
        Best("equal options keep the first", false, 0, R(5f, "S", 3), R(5f, "S", 3));
        Best("scrapper marks the lowest", true, 1, R(5f, "S", 0), R(1f, "D", 0), R(3f, "B", 0));
        Best("scrapper tie goes to the worse rank", true, 1, R(3f, "B", 5), R(3f, "B", 20));
        Best("one rated option marks nothing", false, -1, R(5f, "S", 0), R(-1f, "None", 0));
        object holdings = Activator.CreateInstance(asm.GetType("TierLens.Holdings"));
        MethodInfo addKind = holdings.GetType().GetMethod("Add");
        addKind.Invoke(holdings, new object[] { "debuff", 1f, "burn" });
        addKind.Invoke(holdings, new object[] { "debuff", 1f, "burn" });
        addKind.Invoke(holdings, new object[] { "debuff", 1f, "bleed" });
        int kinds = (int)holdings.GetType().GetMethod("Items").Invoke(holdings, new object[] { "debuff" });
        Report(kinds == 2, string.Format("two burns and a bleed -> {0} debuff kinds", kinds));
        return fails;
    }

    static void Grade(string sec, string item, string want, bool found)
    {
        object[] args = { sec, item, null };
        bool ok = (bool)tableType.GetMethod("TryGet").Invoke(table, args);
        Report(ok == found && (!found || args[2].ToString() == want), string.Format("[{0}] {1} -> {2}", sec, item, ok ? args[2] : "missing"));
    }

    static void Found(string what, bool got, bool want)
    {
        Report(got == want, string.Format("{0} -> {1}", what, got ? "found" : "missing"));
    }

    static object Roles(string item)
    {
        object[] args = { item, null };
        return (bool)tableType.GetMethod("TryGetRoles").Invoke(table, args) ? args[1] : null;
    }

    static float CopyValue(string item)
    {
        object[] args = { item, null };
        return (bool)tableType.GetMethod("TryGetCopyValue").Invoke(table, args) ? (float)args[1] : 1f;
    }

    static float StackStep(string item)
    {
        object[] args = { item, null };
        return (bool)tableType.GetMethod("TryGetStackStep").Invoke(table, args) ? (float)args[1] : DefaultStep();
    }

    // Read from the DLL, so a change to the mod's default shows up here.
    static float DefaultStep()
    {
        return (float)asm.GetType("TierLens.Adaptive").GetField("DefaultStackStep").GetValue(null);
    }

    static object R(float score, string grade, int rank)
    {
        Type ratingType = asm.GetType("TierLens.Rating");
        object g = Enum.Parse(asm.GetType("TierLens.Grade"), grade);
        object rating = Activator.CreateInstance(ratingType);
        ratingType.GetField("Score").SetValue(rating, score);
        ratingType.GetField("Base").SetValue(rating, g);
        ratingType.GetField("Shown").SetValue(rating, g);
        ratingType.GetField("Rank").SetValue(rating, rank);
        return rating;
    }

    static void Best(string what, bool lowest, int want, params object[] ratings)
    {
        Array array = Array.CreateInstance(asm.GetType("TierLens.Rating"), ratings.Length);
        for (int i = 0; i < ratings.Length; i++) array.SetValue(ratings[i], i);
        int got = (int)asm.GetType("TierLens.Adaptive").GetMethod("BestOf").Invoke(null, new object[] { array, lowest });
        Report(got == want, string.Format("{0} -> {1}", what, got));
    }

    static void Pick(string item, int heldThis, float want)
    {
        Type ratingType = asm.GetType("TierLens.Rating");
        object rating = Activator.CreateInstance(ratingType);
        ratingType.GetField("Score").SetValue(rating, 5f);
        ratingType.GetField("Held").SetValue(rating, heldThis);
        ratingType.GetField("Step").SetValue(rating, StackStep(item));
        float pick = (float)asm.GetType("TierLens.Adaptive").GetMethod("PickScore").Invoke(null, new object[] { rating });
        Report(Math.Abs(pick - want) < 0.001f, string.Format("pick score of S {0} held {1} -> {2:0.00}", item, heldThis, pick));
    }

    static object Rule(string body, string role)
    {
        object[] args = { body, role, null };
        return (bool)tableType.GetMethod("TryGetRule").Invoke(table, args) ? args[2] : null;
    }

    // Survivor rule, then general rule, then the default; like Grades.RuleOf with a single table.
    static string ruleBody;
    static object RuleFor(string role)
    {
        object rule = Rule(ruleBody, role) ?? Rule("", role);
        return rule ?? asm.GetType("TierLens.RoleRule").GetField("Default").GetValue(null);
    }

    static void Rate(string item, string grade, string body, int heldThis, string want, string role, float amount, int distinctItems)
    {
        Type ruleType = asm.GetType("TierLens.RoleRule");
        ruleBody = body;
        ParameterExpression p = Expression.Parameter(typeof(string), "role");
        Delegate ruleOf = Expression.Lambda(typeof(Func<,>).MakeGenericType(typeof(string), ruleType),
            Expression.Convert(Expression.Call(typeof(SelfCheck).GetMethod("RuleFor", BindingFlags.Static | BindingFlags.NonPublic), p), ruleType), p).Compile();

        Type holdingsType = asm.GetType("TierLens.Holdings");
        object held = Activator.CreateInstance(holdingsType);
        MethodInfo add = holdingsType.GetMethod("Add");
        for (int i = 0; i < Math.Max(1, distinctItems); i++)
            add.Invoke(held, new object[] { role, amount / Math.Max(1, distinctItems), distinctItems > 0 ? "kind" + i : null });

        object g = Enum.Parse(asm.GetType("TierLens.Grade"), grade);
        object rating = asm.GetType("TierLens.Adaptive").GetMethod("Rate").Invoke(null, new object[] { g, Roles(item), ruleOf, held, heldThis, CopyValue(item),
            StackStep(item) });
        Type ratingType = rating.GetType();
        object shown = ratingType.GetField("Shown").GetValue(rating);
        object score = ratingType.GetField("Score").GetValue(rating);
        object reason = ratingType.GetField("Reason").GetValue(rating);
        Report(shown.ToString() == want, string.Format("{0} {1}{2} held {3}, {4} {5} -> {6} ({7:0.00}){8}",
            item, grade, body.Length > 0 ? " as " + body : "", heldThis, role, amount, shown, score, reason != null ? ": " + reason : ""));
    }

    static void Report(bool pass, string text)
    {
        Console.WriteLine((pass ? "ok   " : "FAIL ") + text);
        if (!pass) fails++;
    }
}
