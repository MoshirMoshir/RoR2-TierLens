// Run after build.ps1, from the repo root in PowerShell (x86 because BepInEx.dll is 32-bit only):
//   Copy-Item "$env:APPDATA\r2modmanPlus-local\RiskOfRain2\profiles\VanillaQoL\BepInEx\core\BepInEx.dll" bin\
//   C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe -nologo -platform:x86 -r:bin\BepInEx.dll -out:bin\SelfCheck.exe tools\SelfCheck.cs
//   bin\SelfCheck.exe bin\TierLens.dll      (exit code = number of failures)
// Self-check for TierLens.GradeTable.Parse/TryGet. Built as x86 because BepInEx.dll is 32-bit only.
using System;
using System.Reflection;
static class SelfCheck
{
    static object table;
    static MethodInfo tryGet;
    static int fails;

    static int Main(string[] a)
    {
        Type type = Assembly.LoadFrom(a[0]).GetType("TierLens.GradeTable");
        var log = new BepInEx.Logging.ManualLogSource("test");
        string[] lines = { "# comment", "Syringe = S", "bear=a", "[CommandoBody]", "Crowbar = s", "Mushroom = -", "Broken line", "Hoof = Z" };
        table = type.GetMethod("Parse").Invoke(null, new object[] { lines, "test", log });
        tryGet = type.GetMethod("TryGet");
        Check("General", "Syringe", "S", true);
        Check("general", "BEAR", "A", true);            // case-insensitive section and item
        Check("CommandoBody", "Crowbar", "S", true);     // lowercase grade
        Check("CommandoBody", "Mushroom", "None", true); // '-' = explicitly ungraded
        Check("CommandoBody", "Hoof", "", false);        // invalid grade line skipped
        Check("General", "Crowbar", "", false);          // sections stay separate
        return fails;
    }

    static void Check(string sec, string item, string want, bool found)
    {
        object[] args = { sec, item, null };
        bool ok = (bool)tryGet.Invoke(table, args);
        bool pass = ok == found && (!found || args[2].ToString() == want);
        Console.WriteLine(string.Format("{0} [{1}] {2} -> {3}", pass ? "ok  " : "FAIL", sec, item, ok ? args[2] : "missing"));
        if (!pass) fails++;
    }
}
