using System;
using System.Collections.Generic;
using HarmonyLib;
using RoR2;
using RoR2.UI;
using UnityEngine;

namespace TierLens
{
    // Every patch only touches local UI, so the mod is client-side: the host and other players don't need it.
    [HarmonyPatch]
    internal static class Patches
    {
        private const string LookingGlassMethod = "LookingGlass.ItemStats.ItemStats:GetItemDescription";

        private static readonly AccessTools.FieldRef<PickupPickerPanel, UIElementAllocator<MPButton>> PickerButtons =
            AccessTools.FieldRefAccess<PickupPickerPanel, UIElementAllocator<MPButton>>("buttonAllocator");
        private static readonly AccessTools.FieldRef<PickupPickerPanel, PickupPickerController.Option[]> PickerOptions =
            AccessTools.FieldRefAccess<PickupPickerPanel, PickupPickerController.Option[]>("pickupOptions");

        // ---- Command / scrapper / void potential menus: badge on every option button.
        [HarmonyPostfix, HarmonyPatch(typeof(PickupPickerPanel), nameof(PickupPickerPanel.SetPickupOptions))]
        private static void PickerOptionsSet(PickupPickerPanel __instance) => Safe(() =>
        {
            UIElementAllocator<MPButton> allocator = PickerButtons(__instance);
            PickupPickerController.Option[] options = PickerOptions(__instance);
            if (allocator == null || options == null) return;

            bool show = Plugin.Enabled.Value && Plugin.ShowInPicker.Value;
            int count = Math.Min(allocator.elements.Count, options.Length);
            for (int i = 0; i < count; i++)
            {
                RectTransform button = (RectTransform)allocator.elements[i].transform;
                Grade grade = show && options[i].available ? Grades.ForPickup(options[i].pickup.pickupIndex) : Grade.None;
                GradeBadge.On(button).Show(grade);
            }
        });

        // ---- Tab inspect on ground items, multishop terminals and printers.
        [HarmonyPostfix, HarmonyPatch(typeof(InspectPanelController), nameof(InspectPanelController.Show),
            new[] { typeof(InspectInfo), typeof(bool), typeof(UserProfile) })]
        private static void InspectShown(InspectPanelController __instance, InspectInfo __0) => Safe(() =>
        {
            if (!__instance.InspectVisual) return;
            RectTransform icon = __instance.InspectVisual.rectTransform;
            Grade grade = Plugin.Enabled.Value && Plugin.ShowInInspect.Value ? GradeOf(__0) : Grade.None;
            GradeBadge.On(icon).Show(grade);
        });

        // Drones use their own Show overload; hide a badge left over from an item.
        [HarmonyPostfix, HarmonyPatch(typeof(InspectPanelController), nameof(InspectPanelController.Show),
            new[] { typeof(DroneDef), typeof(bool), typeof(UserProfile), typeof(int) })]
        private static void InspectDroneShown(InspectPanelController __instance) => Safe(() =>
        {
            if (__instance.InspectVisual) GradeBadge.Hide(__instance.InspectVisual.rectTransform);
        });

        // ---- Pickup notification popup.
        [HarmonyPostfix, HarmonyPatch(typeof(GenericNotification), nameof(GenericNotification.SetItem))]
        private static void NotificationItem(GenericNotification __instance, ItemDef __0) =>
            Safe(() => NotificationBadge(__instance, Grades.ForItem(__0)));

        [HarmonyPostfix, HarmonyPatch(typeof(GenericNotification), nameof(GenericNotification.SetEquipment))]
        private static void NotificationEquipment(GenericNotification __instance, EquipmentDef __0) =>
            Safe(() => NotificationBadge(__instance, Grades.ForEquipment(__0)));

        private static void NotificationBadge(GenericNotification notification, Grade grade)
        {
            if (!notification.iconImage) return;
            if (!Plugin.Enabled.Value || !Plugin.ShowOnPickup.Value) grade = Grade.None;
            GradeBadge.On(notification.iconImage.rectTransform).Show(grade);
        }

        // ---- LookingGlass tooltips (inventory, scoreboard, Command hover, pings). Patched by name so
        // LookingGlass stays optional. Harmony postfixes on LookingGlass's own method run after it builds the text.
        public static void PatchLookingGlass(Harmony harmony)
        {
            var target = AccessTools.Method(LookingGlassMethod);
            if (target == null)
            {
                Plugin.Log.LogWarning($"LookingGlass is installed but {LookingGlassMethod} was not found; no grade line in its tooltips.");
                return;
            }
            harmony.Patch(target, postfix: new HarmonyMethod(typeof(Patches), nameof(LookingGlassDescription)));
        }

        private static void LookingGlassDescription(ItemDef __0, ref string __result)
        {
            try
            {
                if (__result == null || !Plugin.Enabled.Value || !Plugin.ShowInLookingGlass.Value) return;
                Grade grade = Grades.ForItem(__0);
                if (grade == Grade.None) return;
                __result = $"<color=#{GradeStyle.Hex(grade)}>TierLens: <b>{grade}</b></color>\n" + __result;
            }
            catch (Exception e) { Plugin.Log.LogError(e); }
        }

        // ---- Helpers

        private static Dictionary<string, PickupIndex> pickupByNameToken;

        private static Grade GradeOf(InspectInfo info)
        {
            if (info == null) return Grade.None;
            if (info.dynamicInspectPickupIndex.isValid) return Grades.ForPickup(info.dynamicInspectPickupIndex);

            // Fallback: match the title against item and equipment names.
            if (pickupByNameToken == null)
            {
                pickupByNameToken = new Dictionary<string, PickupIndex>();
                foreach (ItemDef item in ItemCatalog.allItemDefs)
                    if (item && !string.IsNullOrEmpty(item.nameToken)) pickupByNameToken[item.nameToken] = PickupCatalog.FindPickupIndex(item.itemIndex);
                for (int i = 0; i < EquipmentCatalog.equipmentCount; i++)
                {
                    EquipmentDef equipment = EquipmentCatalog.GetEquipmentDef((EquipmentIndex)i);
                    if (equipment && !string.IsNullOrEmpty(equipment.nameToken)) pickupByNameToken[equipment.nameToken] = PickupCatalog.FindPickupIndex(equipment.equipmentIndex);
                }
            }
            return info.TitleToken != null && pickupByNameToken.TryGetValue(info.TitleToken, out PickupIndex index)
                ? Grades.ForPickup(index)
                : Grade.None;
        }

        // A UI patch must never break the game's own menu.
        private static void Safe(Action action)
        {
            try { action(); }
            catch (Exception e) { Plugin.Log.LogError(e); }
        }
    }
}
