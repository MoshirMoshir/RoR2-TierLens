using System;
using System.Collections.Generic;
using System.IO;
using BepInEx.Logging;
using RoR2;
using UnityEngine;
using Path = System.IO.Path;

namespace TierLens
{
    // Ordered so a higher value is a better grade.
    internal enum Grade { None = -1, D = 0, C = 1, B = 2, A = 3, S = 4 }

    internal static class GradeStyle
    {
        // Hue runs red (best) to blue (worst) so neighbouring grades stay easy to tell apart.
        private static readonly Color[] colors =
        {
            new Color32(0x5B, 0x9B, 0xE0, 0xFF), // D blue
            new Color32(0x6F, 0xD9, 0x6F, 0xFF), // C green
            new Color32(0xFF, 0xD9, 0x3D, 0xFF), // B yellow
            new Color32(0xFF, 0x9A, 0x3D, 0xFF), // A orange
            new Color32(0xFF, 0x4F, 0x4F, 0xFF), // S red
        };

        public static Color ColorOf(Grade grade) => grade == Grade.None ? Color.clear : colors[(int)grade];

        public static string Hex(Grade grade) => ColorUtility.ToHtmlStringRGB(ColorOf(grade));

        public static bool TryParse(string text, out Grade grade)
        {
            switch (text.Trim().ToUpperInvariant())
            {
                case "S": grade = Grade.S; return true;
                case "A": grade = Grade.A; return true;
                case "B": grade = Grade.B; return true;
                case "C": grade = Grade.C; return true;
                case "D": grade = Grade.D; return true;
                case "-": grade = Grade.None; return true; // explicitly ungraded
                default: grade = Grade.None; return false;
            }
        }
    }

    // One grade file: "[Section]" headers and "Item = Grade" lines. Section and item names ignore case.
    // The [Stacking] section holds "Item = strong/normal/weak/once/crit" for adaptive mode instead of grades.
    internal sealed class GradeTable
    {
        private readonly Dictionary<string, Dictionary<string, Grade>> sections =
            new Dictionary<string, Dictionary<string, Grade>>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Stacking> stacking = new Dictionary<string, Stacking>(StringComparer.OrdinalIgnoreCase);

        public IEnumerable<KeyValuePair<string, Dictionary<string, Grade>>> Sections => sections;
        public IEnumerable<string> StackingItems => stacking.Keys;

        public bool TryGetStacking(string item, out Stacking kind) => stacking.TryGetValue(item, out kind);

        public static GradeTable Parse(IEnumerable<string> lines, string source, ManualLogSource log)
        {
            GradeTable table = new GradeTable();
            string section = Grades.GeneralSection;
            int number = 0;
            foreach (string raw in lines)
            {
                number++;
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;

                if (line.StartsWith("[") && line.EndsWith("]"))
                {
                    section = line.Substring(1, line.Length - 2).Trim();
                    continue;
                }

                int eq = line.IndexOf('=');
                if (eq > 0 && section.Equals(Grades.StackingSection, StringComparison.OrdinalIgnoreCase))
                {
                    if (Adaptive.TryParseStacking(line.Substring(eq + 1), out Stacking kind))
                        table.stacking[line.Substring(0, eq).Trim()] = kind;
                    else
                        log.LogWarning($"{source} line {number}: expected 'ItemName = strong/normal/weak/once/crit', got '{line}'");
                    continue;
                }
                if (eq <= 0 || !GradeStyle.TryParse(line.Substring(eq + 1), out Grade grade))
                {
                    log.LogWarning($"{source} line {number}: expected 'ItemName = S/A/B/C/D' (or '-' for no grade), got '{line}'");
                    continue;
                }
                if (!table.sections.TryGetValue(section, out Dictionary<string, Grade> items))
                    table.sections[section] = items = new Dictionary<string, Grade>(StringComparer.OrdinalIgnoreCase);
                items[line.Substring(0, eq).Trim()] = grade;
            }
            return table;
        }

        public bool TryGet(string section, string item, out Grade grade)
        {
            grade = Grade.None;
            return section != null && sections.TryGetValue(section, out Dictionary<string, Grade> items) && items.TryGetValue(item, out grade);
        }
    }

    // Default grades ship inside the DLL; the user's own file in the config folder overrides them.
    internal static class Grades
    {
        public const string GeneralSection = "General";
        public const string StackingSection = "Stacking";
        private const string DefaultsResource = "TierLens.grades.default.txt";

        private static ManualLogSource log;
        private static GradeTable defaults = new GradeTable();
        private static GradeTable user = new GradeTable();
        private static string userPath;
        private static DateTime userStamp;
        private static float nextReloadCheck;

        public static void Init(string configDir, ManualLogSource logger)
        {
            log = logger;
            Directory.CreateDirectory(configDir);
            userPath = Path.Combine(configDir, "grades.txt");

            string[] defaultLines = ReadDefaults();
            defaults = GradeTable.Parse(defaultLines, "built-in grades", log);

            // A read-only reference copy, so users can see every default grade and copy lines from it.
            File.WriteAllLines(Path.Combine(configDir, "grades.default.txt"), defaultLines);
            if (!File.Exists(userPath)) File.WriteAllText(userPath, UserTemplate);
            LoadUser();
        }

        private static string[] ReadDefaults()
        {
            using (Stream stream = typeof(Grades).Assembly.GetManifestResourceStream(DefaultsResource))
            {
                if (stream == null)
                {
                    log.LogError($"{DefaultsResource} is missing from the DLL; only your own grades.txt is used.");
                    return new string[0];
                }
                using (StreamReader reader = new StreamReader(stream))
                    return reader.ReadToEnd().Replace("\r\n", "\n").Split('\n');
            }
        }

        private static void LoadUser()
        {
            try
            {
                userStamp = File.GetLastWriteTimeUtc(userPath);
                user = GradeTable.Parse(File.ReadAllLines(userPath), userPath, log);
            }
            catch (Exception e)
            {
                log.LogError($"Could not read {userPath}: {e.Message}");
                user = new GradeTable();
            }
        }

        // Picks up edits to grades.txt while the game runs. Checks the file at most once a second.
        public static void ReloadIfChanged()
        {
            if (userPath == null || Time.unscaledTime < nextReloadCheck) return;
            nextReloadCheck = Time.unscaledTime + 1f;
            try
            {
                if (File.GetLastWriteTimeUtc(userPath) == userStamp) return;
            }
            catch (IOException) { return; }
            LoadUser();
            ValidateNames();
            log.LogInfo("Reloaded grades.txt");
        }

        // Survivor list first (when per-survivor lists are on), then the general list; your file beats the defaults at each step.
        public static Grade Get(string itemName, string bodyName)
        {
            if (string.IsNullOrEmpty(itemName)) return Grade.None;
            ReloadIfChanged();
            if (Plugin.PerSurvivor.Value && bodyName != null)
            {
                if (user.TryGet(bodyName, itemName, out Grade g)) return g;
                if (defaults.TryGet(bodyName, itemName, out g)) return g;
            }
            if (user.TryGet(GeneralSection, itemName, out Grade general)) return general;
            if (defaults.TryGet(GeneralSection, itemName, out general)) return general;
            return Grade.None;
        }

        public static Stacking StackingOf(string itemName)
        {
            if (user.TryGetStacking(itemName, out Stacking kind)) return kind;
            return defaults.TryGetStacking(itemName, out kind) ? kind : Stacking.Normal;
        }

        // The grade to show for an item now. heldOffset -1 is for the pickup popup: the new copy is already counted.
        public static Rating RateItem(ItemDef def, int heldOffset = 0)
        {
            if (!def) return Rating.None;
            CharacterBody body = CurrentBody();
            Grade grade = Get(def.name, BodyName(body));
            if (grade == Grade.None || Plugin.Mode.Value != GradeMode.Adaptive) return Rating.Static(grade);

            Inventory inventory = LocalUserManager.GetFirstLocalUser()?.cachedMaster?.inventory;
            int held = inventory ? Math.Max(0, inventory.GetItemCountPermanent(def.itemIndex) + heldOffset) : 0;
            return Adaptive.Rate(grade, StackingOf(def.name), held, body);
        }

        // Equipment doesn't stack, so it always shows its list grade.
        public static Rating RateEquipment(EquipmentDef def) =>
            def ? Rating.Static(Get(def.name, BodyName(CurrentBody()))) : Rating.None;

        public static Rating RatePickup(PickupIndex index)
        {
            PickupDef def = PickupCatalog.GetPickupDef(index);
            if (def == null) return Rating.None;
            if (def.itemIndex != ItemIndex.None) return RateItem(ItemCatalog.GetItemDef(def.itemIndex));
            if (def.equipmentIndex != EquipmentIndex.None) return RateEquipment(EquipmentCatalog.GetEquipmentDef(def.equipmentIndex));
            return Rating.None;
        }

        private static CharacterBody CurrentBody() => LocalUserManager.GetFirstLocalUser()?.cachedBody;

        private static string BodyName(CharacterBody body) => body ? BodyCatalog.GetBodyName(body.bodyIndex) : null;

        // Logs typos in item names once the item catalogs are loaded.
        public static void ValidateNames()
        {
            if (ItemCatalog.itemCount == 0) return;
            Validate(defaults, "built-in grades");
            Validate(user, userPath);
        }

        private static void Validate(GradeTable table, string source)
        {
            foreach (KeyValuePair<string, Dictionary<string, Grade>> section in table.Sections)
            {
                if (!section.Key.Equals(GeneralSection, StringComparison.OrdinalIgnoreCase) &&
                    BodyCatalog.FindBodyIndex(section.Key) == BodyIndex.None)
                    log.LogWarning($"{source}: unknown survivor section [{section.Key}] (use body names like CommandoBody)");
                foreach (string item in section.Value.Keys)
                    if (ItemCatalog.FindItemIndex(item) == ItemIndex.None && EquipmentCatalog.FindEquipmentIndex(item) == EquipmentIndex.None)
                        log.LogWarning($"{source}: unknown item or equipment '{item}' in [{section.Key}]");
            }
            foreach (string item in table.StackingItems)
                if (ItemCatalog.FindItemIndex(item) == ItemIndex.None)
                    log.LogWarning($"{source}: unknown item '{item}' in [{StackingSection}]");
        }

        private const string UserTemplate =
@"# TierLens: your own grades. Lines here override the built-in grades (see grades.default.txt next to this file).
# Edits are picked up while the game runs.
#
# Format:   ItemName = S, A, B, C or D      ('-' removes the grade)
# Names are internal names, the same ones used in grades.default.txt (e.g. Syringe, Bear, CritGlasses).
#
# [General] applies to every survivor. A survivor section such as [CommandoBody] or [HuntressBody]
# applies only to that survivor, and only while 'Per-survivor lists' is on in the settings.
# Order of lookup: your survivor section, built-in survivor section, your [General], built-in [General].
#
# Adaptive mode lowers a grade for every copy you already hold. [Stacking] sets how fast, per item:
#   strong = keeps its value, normal = default, weak = diminishing returns, once = only the first copy counts,
#   crit = normal until you reach 100% crit chance.
#
# Examples (remove the # to use them):
# [General]
# Syringe = A
#
# [CommandoBody]
# Crowbar = S
#
# [Stacking]
# Feather = once

[General]
";
    }
}
