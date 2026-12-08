using System.IO;
using System.Runtime.CompilerServices;
using BepInEx.Configuration;
using RiskOfOptions;
using RiskOfOptions.Options;
using UnityEngine;

namespace TierLens
{
    // Kept in its own class so RiskOfOptions.dll is only loaded when the mod is installed.
    internal static class RiskOfOptionsCompat
    {
        public const string Guid = "com.rune580.riskofoptions";

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void Register()
        {
            ModSettingsManager.SetModDescription(
                "Letter grades (S to D) for items in the Command menu, the inspect panel, pickup popups and LookingGlass tooltips. " +
                "Edit your own grades in BepInEx/config/TierLens/grades.txt.", Plugin.Guid, Plugin.Name);

            AddCheckBox(Plugin.Enabled);
            ModSettingsManager.AddOption(new ChoiceOption(Plugin.Mode), Plugin.Guid, Plugin.Name);
            ModSettingsManager.AddOption(new ChoiceOption(Plugin.BestPick), Plugin.Guid, Plugin.Name);
            foreach (ConfigEntry<bool> entry in new[]
            {
                Plugin.PerSurvivor, Plugin.ShowLetter, Plugin.ShowBorder, Plugin.HighVisibility,
                Plugin.ShowInPicker, Plugin.ShowInInspect, Plugin.ShowOnPickup,
                Plugin.ShowInLookingGlass, // only bound when LookingGlass is installed
            })
                if (entry != null) AddCheckBox(entry);

            Sprite icon = LoadIcon();
            if (icon) ModSettingsManager.SetModIcon(icon, Plugin.Guid, Plugin.Name);
        }

        private static void AddCheckBox(ConfigEntry<bool> entry) =>
            ModSettingsManager.AddOption(new CheckBoxOption(entry), Plugin.Guid, Plugin.Name);

        // icon.png is embedded in the DLL by build.ps1, so it works however the mod is installed.
        private static Sprite LoadIcon()
        {
            using (Stream stream = typeof(RiskOfOptionsCompat).Assembly.GetManifestResourceStream("icon.png"))
            {
                if (stream == null) return null;
                byte[] bytes = new byte[stream.Length];
                stream.Read(bytes, 0, bytes.Length);

                Texture2D texture = new Texture2D(2, 2);
                if (!texture.LoadImage(bytes)) return null;
                return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
            }
        }
    }
}
