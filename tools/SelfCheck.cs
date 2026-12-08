// Run after build.ps1, from the repo root in PowerShell (x86 because BepInEx.dll is 32-bit only):
//   Copy-Item "$env:APPDATA\r2modmanPlus-local\RiskOfRain2\profiles\VanillaQoL\BepInEx\core\BepInEx.dll" bin\
//   C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe -nologo -platform:x86 -r:bin\BepInEx.dll -out:bin\SelfCheck.exe tools\SelfCheck.cs
//   bin\SelfCheck.exe bin\TierLens.dll      (exit code = number of failures)
// Self-check for TierLens.GradeTable.Parse/TryGet/TryGetStacking and the adaptive score.
using System;
using System.Reflection;
static class SelfCheck
{
    static Assembly asm;
    static object table;
    static MethodInfo tryGet;
    static int fails;

    static int Main(string[] a)
    {
        asm = Assembly.LoadFrom(a[0]);
        Type type = asm.GetType("TierLens.GradeTable");
        var log = new BepInEx.Logging.ManualLogSource("test");
        string[] lines = { "# comment", "Syringe = S", "bear=a", "[CommandoBody]", "Crowbar = s", "Mushroom = -", "Broken line", "Hoof = Z",
            "[Stacking]", "Feather = once", "Bear = WEAK", "Hoof = sometimes" };
        table = type.GetMethod("Parse").Invoke(null, new object[] { lines, "test", log });
        tryGet = type.GetMethod("TryGet");
        Check("General", "Syringe", "S", true);
        Check("general", "BEAR", "A", true);            // case-insensitive section and item
        Check("CommandoBody", "Crowbar", "S", true);     // lowercase grade
        Check("CommandoBody", "Mushroom", "None", true); // '-' = explicitly ungraded
        Check("CommandoBody", "Hoof", "", false);        // invalid grade line skipped
        Check("General", "Crowbar", "", false);          // sections stay separate
        Check("Stacking", "Feather", "", false);         // stacking lines are not grades

        MethodInfo tryStacking = type.GetMethod("TryGetStacking");
        Stacking(tryStacking, "feather", "Once", true);
        Stacking(tryStacking, "Bear", "Weak", true);
        Stacking(tryStacking, "Hoof", "", false);        // invalid stacking skipped

        // Score = value / (1 + falloff * held), S = 5 ... D = 1; thresholds S 4.5, A 3.5, B 2.5, C 1.5.
        Adaptive("S", "Normal", 0, false, "S");
        Adaptive("S", "Normal", 1, false, "S");          // 4.55
        Adaptive("S", "Normal", 2, false, "A");          // 4.17
        Adaptive("S", "Normal", 5, false, "B");          // 3.33
        Adaptive("S", "Strong", 2, false, "S");          // 4.55
        Adaptive("S", "Weak", 1, false, "A");            // 4.0
        Adaptive("A", "Weak", 4, false, "C");            // 2.0
        Adaptive("S", "Once", 0, false, "S");
        Adaptive("S", "Once", 1, false, "D");
        Adaptive("S", "Crit", 0, true, "D");             // at 100% crit chance
        Adaptive("D", "Normal", 20, false, "D");         // never below D
        return fails;
    }

    static void Check(string sec, string item, string want, bool found)
    {
        object[] args = { sec, item, null };
        bool ok = (bool)tryGet.Invoke(table, args);
        bool pass = ok == found && (!found || args[2].ToString() == want);
        Report(pass, string.Format("[{0}] {1} -> {2}", sec, item, ok ? args[2] : "missing"));
    }

    static void Stacking(MethodInfo tryStacking, string item, string want, bool found)
    {
        object[] args = { item, null };
        bool ok = (bool)tryStacking.Invoke(table, args);
        bool pass = ok == found && (!found || args[1].ToString() == want);
        Report(pass, string.Format("[Stacking] {0} -> {1}", item, ok ? args[1] : "missing"));
    }

    static void Adaptive(string grade, string kind, int held, bool critCapped, string want)
    {
        Type adaptive = asm.GetType("TierLens.Adaptive");
        object g = Enum.Parse(asm.GetType("TierLens.Grade"), grade);
        object k = Enum.Parse(asm.GetType("TierLens.Stacking"), kind);
        object score = adaptive.GetMethod("Score").Invoke(null, new object[] { g, k, held, critCapped });
        object shown = adaptive.GetMethod("FromScore").Invoke(null, new object[] { score });
        Report(shown.ToString() == want, string.Format("{0} {1} held {2}{3} -> {4} ({5:0.00})",
            grade, kind, held, critCapped ? " crit-capped" : "", shown, score));
    }

    static void Report(bool pass, string text)
    {
        Console.WriteLine((pass ? "ok   " : "FAIL ") + text);
        if (!pass) fails++;
    }
}
