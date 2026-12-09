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
    // For adaptive mode, [Roles] holds "Item = what it gives" and [Rules] / [Rules:BodyName] hold "role = how it stacks up".
    internal sealed class GradeTable
    {
        private readonly Dictionary<string, Dictionary<string, Grade>> sections =
            new Dictionary<string, Dictionary<string, Grade>>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, ItemRoles> roles = new Dictionary<string, ItemRoles>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, float> copies = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, float> steps = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        // Position of each [General] line: the built-in list is in rank order within each tier.
        private readonly Dictionary<string, int> order = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        // Keyed by body name; "" is the general [Rules] section.
        private readonly Dictionary<string, Dictionary<string, RoleRule>> rules =
            new Dictionary<string, Dictionary<string, RoleRule>>(StringComparer.OrdinalIgnoreCase);

        public IEnumerable<KeyValuePair<string, Dictionary<string, Grade>>> Sections => sections;
        public IEnumerable<string> RoleItems => roles.Keys;
        public IEnumerable<string> CopyItems => copies.Keys;
        public IEnumerable<string> StackingItems => steps.Keys;

        public bool TryGetCopyValue(string item, out float value) => copies.TryGetValue(item, out value);
        public bool TryGetStackStep(string item, out float value) => steps.TryGetValue(item, out value);

        public int RankOf(string item) => order.TryGetValue(item, out int rank) ? rank : int.MaxValue;
        public IEnumerable<string> RuleSurvivors => rules.Keys;

        public bool TryGetRoles(string item, out ItemRoles found) => roles.TryGetValue(item, out found);

        public bool TryGetRule(string body, string role, out RoleRule rule)
        {
            rule = null;
            return rules.TryGetValue(body ?? "", out Dictionary<string, RoleRule> byRole) && byRole.TryGetValue(role, out rule);
        }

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
                string key = eq > 0 ? line.Substring(0, eq).Trim() : null;
                string value = eq > 0 ? line.Substring(eq + 1) : null;
                if (section.Equals(Grades.RolesSection, StringComparison.OrdinalIgnoreCase))
                {
                    if (key != null && Adaptive.TryParseRoles(value, out ItemRoles itemRoles))
                        table.roles[key] = itemRoles;
                    else
                        log.LogWarning($"{source} line {number}: expected 'ItemName = role [amount] [once], wants role, scales role', got '{line}'");
                    continue;
                }
                if (section.Equals(Grades.CopiesSection, StringComparison.OrdinalIgnoreCase))
                {
                    if (key != null && float.TryParse(value.Trim(), System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out float copyValue) && copyValue >= 0f && copyValue <= 2f)
                        table.copies[key] = copyValue;
                    else
                        log.LogWarning($"{source} line {number}: expected 'ItemName = 0.5' (value of each extra copy, 0 to 2), got '{line}'");
                    continue;
                }
                if (section.Equals(Grades.StackingSection, StringComparison.OrdinalIgnoreCase))
                {
                    if (key != null && float.TryParse(value.Trim(), System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out float step) && step >= 0f && step <= 10f)
                        table.steps[key] = step;
                    else
                        log.LogWarning($"{source} line {number}: expected 'ItemName = 0.75' (what one copy adds, 0 to 10), got '{line}'");
                    continue;
                }
                if (Grades.IsRulesSection(section, out string body))
                {
                    if (key != null && Adaptive.TryParseRule(value, out RoleRule rule))
                    {
                        if (!table.rules.TryGetValue(body, out Dictionary<string, RoleRule> byRole))
                            table.rules[body] = byRole = new Dictionary<string, RoleRule>(StringComparer.OrdinalIgnoreCase);
                        byRole[key] = rule;
                    }
                    else
                        log.LogWarning($"{source} line {number}: expected 'role = uncapped / cap N / enough N, full N, base N, distinct', got '{line}'");
                    continue;
                }
                if (eq <= 0 || !GradeStyle.TryParse(line.Substring(eq + 1), out Grade grade))
                {
                    log.LogWarning($"{source} line {number}: expected 'ItemName = S/A/B/C/D' (or '-' for no grade), got '{line}'");
                    continue;
                }
                if (!table.sections.TryGetValue(section, out Dictionary<string, Grade> items))
                    table.sections[section] = items = new Dictionary<string, Grade>(StringComparer.OrdinalIgnoreCase);
                items[key] = grade;
                if (section.Equals(Grades.GeneralSection, StringComparison.OrdinalIgnoreCase) && !table.order.ContainsKey(key))
                    table.order[key] = table.order.Count;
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
        public const string RolesSection = "Roles";
        public const string CopiesSection = "Copies";
        public const string StackingSection = "Stacking";
        private const string RulesSection = "Rules";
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

        // The file's time is remembered only after a successful read, so a failed read (the file still locked by
        // an editor or a sync tool) is retried on the next check and your previous grades stay in use meanwhile.
        // The error is logged once per run of failures.
        private static bool readFailing;

        private static bool LoadUser()
        {
            try
            {
                DateTime stamp = File.GetLastWriteTimeUtc(userPath);
                user = GradeTable.Parse(File.ReadAllLines(userPath), userPath, log);
                userStamp = stamp;
                readFailing = false;
                return true;
            }
            catch (Exception e)
            {
                if (!readFailing) log.LogError($"Could not read {userPath}, keeping the grades already loaded: {e.Message}");
                readFailing = true;
                return false;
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
            if (!LoadUser()) return;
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

        // "[Rules]" -> "", "[Rules:CommandoBody]" -> "CommandoBody".
        public static bool IsRulesSection(string section, out string body)
        {
            body = null;
            if (!section.StartsWith(RulesSection, StringComparison.OrdinalIgnoreCase)) return false;
            string rest = section.Substring(RulesSection.Length).Trim();
            if (rest.Length == 0) body = "";
            else if (rest[0] == ':') body = rest.Substring(1).Trim();
            return body != null;
        }

        private static float CopyValueOf(string itemName)
        {
            if (user.TryGetCopyValue(itemName, out float value)) return value;
            return defaults.TryGetCopyValue(itemName, out value) ? value : 1f;
        }

        private static float StackStepOf(string itemName)
        {
            if (user.TryGetStackStep(itemName, out float value)) return value;
            return defaults.TryGetStackStep(itemName, out value) ? value : Adaptive.DefaultStackStep;
        }

        private static ItemRoles RolesOf(string itemName)
        {
            if (user.TryGetRoles(itemName, out ItemRoles roles)) return roles;
            return defaults.TryGetRoles(itemName, out roles) ? roles : null;
        }

        // Survivor rules first, then general; your file beats the defaults at each step. So a built-in survivor rule
        // (proc-adjusted chance caps, Railgunner's crit) wins over a general rule in your own file: deliberate, a
        // survivor rule describes that survivor's mechanics, and you override it with your own [Rules:<Body>] line.
        // Rules apply whatever
        // 'Per-survivor lists' says: they describe how the game works (Railgunner turns crit chance into crit damage).
        private static RoleRule RuleOf(string role, string bodyName)
        {
            if (bodyName != null)
            {
                if (user.TryGetRule(bodyName, role, out RoleRule rule)) return rule;
                if (defaults.TryGetRule(bodyName, role, out rule)) return rule;
            }
            if (user.TryGetRule("", role, out RoleRule general)) return general;
            return defaults.TryGetRule("", role, out general) ? general : RoleRule.Default;
        }

        // The grade to show for an item now. heldOffset -1 is for the pickup popup: the new copy is already counted.
        public static Rating RateItem(ItemDef def, int heldOffset = 0)
        {
            if (!def) return Rating.None;
            CharacterBody body = CurrentBody();
            string bodyName = BodyName(body);
            Grade grade = Get(def.name, bodyName);
            if (grade == Grade.None || Plugin.Mode.Value != GradeMode.Adaptive) return Rating.Static(grade);

            Inventory inventory = LocalUserManager.GetFirstLocalUser()?.cachedMaster?.inventory;
            int heldThis = inventory ? Math.Max(0, inventory.GetItemCountPermanent(def.itemIndex) + heldOffset) : 0;
            Holdings held = HoldingsOf(inventory, body, heldOffset < 0 ? def.itemIndex : ItemIndex.None);
            Rating rating = Adaptive.Rate(grade, RolesOf(def.name), role => RuleOf(role, bodyName), held, heldThis, CopyValueOf(def.name),
                StackStepOf(def.name));
            // Items a survivor's own list raises above the general list are that survivor's key items: first on ties.
            rating.Rank = grade > Get(def.name, null) ? -1 : defaults.RankOf(def.name);
            return rating;
        }

        // Sums the roles of every item you hold. Only permanent items count, so temporary items and buffs
        // (Hiker's Boots' crit, for one) never fill a cap. Deliberate even for chance items the game counts with
        // GetItemCountEffective (temporary copies included): temporary copies expire, so a permanent pick
        // shouldn't lose value because of them. lessOne: an item to count one copy fewer of.
        private static Holdings HoldingsOf(Inventory inventory, CharacterBody body, ItemIndex lessOne)
        {
            Holdings held = new Holdings();
            if (body) held.Add("crit", body.baseCrit + body.levelCrit * Math.Max(0f, body.level - 1f), null);
            if (!inventory) return held;

            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (GradeTable table in new[] { user, defaults })
                foreach (string name in table.RoleItems)
                {
                    if (!seen.Add(name)) continue; // the user's entry already counted
                    ItemIndex index = ItemCatalog.FindItemIndex(name);
                    if (index == ItemIndex.None) continue;
                    int count = inventory.GetItemCountPermanent(index) - (index == lessOne ? 1 : 0);
                    if (count <= 0) continue;
                    foreach (RoleGive give in RolesOf(name).Gives)
                        held.Add(give.Role, give.Once ? give.Amount : give.Amount * count, give.Kind ?? name);
                }
            return held;
        }

        // Equipment doesn't stack, so it always shows its list grade.
        public static Rating RateEquipment(EquipmentDef def) =>
            def ? Rating.Static(Get(def.name, BodyName(CurrentBody()))) : Rating.None;

        // heldOffset: as for RateItem; -1 rates a held item by what its last copy is worth (the scrapper).
        public static Rating RatePickup(PickupIndex index, int heldOffset = 0)
        {
            PickupDef def = PickupCatalog.GetPickupDef(index);
            if (def == null) return Rating.None;
            if (def.itemIndex != ItemIndex.None) return RateItem(ItemCatalog.GetItemDef(def.itemIndex), heldOffset);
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
            foreach (string item in table.RoleItems)
                if (ItemCatalog.FindItemIndex(item) == ItemIndex.None)
                    log.LogWarning($"{source}: unknown item '{item}' in [{RolesSection}]");
            foreach (string item in table.CopyItems)
                if (ItemCatalog.FindItemIndex(item) == ItemIndex.None)
                    log.LogWarning($"{source}: unknown item '{item}' in [{CopiesSection}]");
            foreach (string item in table.StackingItems)
                if (ItemCatalog.FindItemIndex(item) == ItemIndex.None)
                    log.LogWarning($"{source}: unknown item '{item}' in [{StackingSection}]");
            foreach (string body in table.RuleSurvivors)
                if (body.Length > 0 && BodyCatalog.FindBodyIndex(body) == BodyIndex.None)
                    log.LogWarning($"{source}: unknown survivor section [{RulesSection}:{body}]");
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
# Adaptive mode changes a grade only when what you hold changes what the item adds:
#   [Roles]  what an item gives and needs:   ItemName = role[:kind] [amount] [once], wants role, scales role
#            kind groups items that count as one for 'distinct' roles (debuff:burn).
#            Only the first role given is scored; the others count toward what you hold.
#            wants = weaker without that role, up to one grade better with plenty of it. scales = useless without it.
#   [Rules]  how a role holds up:             role = cap N / enough N / uncapped, full N, base N, distinct
#            cap = hard limit (crit 100). enough = value falls past N. full = amount that fully feeds wants/scales.
#            base = amount the survivor starts with. distinct = count different items, not copies.
#   [Rules:RailgunnerBody] overrides a rule for one survivor.
#   [Copies] what each copy after the first adds, relative to the first:   ItemName = 0.35
#            1 (the default) for items that scale linearly; Ukulele's extra copies only add targets, so 0.35.
#   [Stacking] what one copy adds relative to having none, for the best pick only:   ItemName = 0.75
#            Copies add to each other but different items multiply, so the next copy of an item worth 'step'
#            counts 1 / (1 + step x copies held). Default 0.15; 0 for items that multiply per copy (Shaped Glass).
# The built-in roles and rules are at the end of grades.default.txt. Roles not listed in [Rules] never drop.
#
# Examples (remove the # to use them):
# [General]
# Syringe = A
#
# [CommandoBody]
# Crowbar = S
#
# [Roles]
# Feather = jumps
#
# [Rules]
# jumps = enough 2

[General]
";
    }
}
