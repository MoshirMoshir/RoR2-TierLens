using System;
using System.IO;
using System.Linq;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using RoR2;
using Path = System.IO.Path;

namespace TierLens
{
    [BepInPlugin(Guid, Name, Version)]
    [BepInDependency(LookingGlassGuid, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(RiskOfOptionsCompat.Guid, BepInDependency.DependencyFlags.SoftDependency)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "com.Moshir.TierLens";
        public const string Name = "TierLens";
        public const string Version = "0.4.0";
        private const string LookingGlassGuid = "droppod.lookingglass";

        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<bool> PerSurvivor;
        internal static ConfigEntry<GradeMode> Mode;
        internal static ConfigEntry<bool> HighVisibility;
        internal static ConfigEntry<BestPickMarker> BestPick;
        internal static ConfigEntry<bool> ShowLetter;
        internal static ConfigEntry<bool> ShowBorder;
        internal static ConfigEntry<bool> ShowInPicker;
        internal static ConfigEntry<bool> ShowInInspect;
        internal static ConfigEntry<bool> ShowOnPickup;
        internal static ConfigEntry<bool> ShowInLookingGlass; // null when LookingGlass is not installed

        private void Awake()
        {
            Log = Logger;
            Enabled = Config.Bind("General", "Enabled", true, "Show item grades.");
            PerSurvivor = Config.Bind("General", "Per-survivor lists", true,
                "Use the grade list for the survivor you are playing. Off: everyone uses the [General] list.");
            Mode = Config.Bind("General", "Mode", GradeMode.Adaptive,
                "Adaptive: grades follow what you hold (hard caps such as 100% crit, roles you have enough of, synergies " +
                "that need another item), and menus mark the best choice. Static: always the list grade.");
            ShowLetter = Config.Bind("Display", "Grade letter", true, "Show the grade letter in the corner of item icons.");
            ShowBorder = Config.Bind("Display", "Grade border", false,
                "Draw a border in the grade's color around item icons. Off by default: it competes with the rarity colors.");
            HighVisibility = Config.Bind("Display", "High visibility", false, "Thicker border and a larger letter.");
            BestPick = Config.Bind("Display", "Best pick marker", BestPickMarker.PulsingOutline,
                "Adaptive mode: how the best choice in the Command menu and other item choice menus is marked " +
                "(in the scrapper, in red, the item worth least to keep).");
            ShowInPicker = Config.Bind("Where", "Command and picker menus", true,
                "Grades in the Artifact of Command menu and other item choice menus.");
            ShowInInspect = Config.Bind("Where", "Inspect panel", true,
                "Grade on the icon when you inspect an item (Tab on ground items, multishops and printers).");
            ShowOnPickup = Config.Bind("Where", "Pickup popup", true, "Grade on the icon of the popup when you pick an item up.");
            bool lookingGlass = Chainloader.PluginInfos.ContainsKey(LookingGlassGuid);
            if (lookingGlass)
                ShowInLookingGlass = Config.Bind("Where", "LookingGlass tooltips", true,
                    "A 'TierLens: S' line at the top of LookingGlass item tooltips.");

            try { Grades.Init(Path.Combine(Paths.ConfigPath, Name), Log); }
            catch (Exception e) { Log.LogError($"Could not set up the grade files: {e}"); }
            RoR2Application.onLoad += Grades.ValidateNames;

            Harmony harmony = new Harmony(Guid);
            harmony.PatchAll(typeof(Patches));
            if (lookingGlass) Patches.PatchLookingGlass(harmony);
            Log.LogInfo($"Loaded. Patched {harmony.GetPatchedMethods().Count()} methods. LookingGlass {(lookingGlass ? "found" : "not installed")}.");

            // After patching, so a Risk Of Options API change only loses the settings page, not the grades.
            if (Chainloader.PluginInfos.ContainsKey(RiskOfOptionsCompat.Guid))
            {
                try { RiskOfOptionsCompat.Register(); }
                catch (Exception e) { Log.LogWarning($"Could not add Risk Of Options settings, use the config file instead: {e.Message}"); }
            }
        }
    }
}
