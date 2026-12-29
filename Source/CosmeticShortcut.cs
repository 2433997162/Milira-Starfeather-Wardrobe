using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace MiliraAtelier;

// 从角色已有的检查页签进入，保持幻化模组自己的可见性和状态管理。
[HarmonyPatch(typeof(Pawn), nameof(Pawn.GetGizmos))]
internal static class CosmeticShortcut
{
    internal static bool Matches(string type, string key)
        => type == "LayeredApparel.ITab_LayeredApparel" || key == "LayeredApparel.TabLabel"
        || key == "幻化" || key == "服装幻化";

    private static InspectTabBase FindTab(Pawn pawn)
    {
        if (pawn == null || pawn.Dead || pawn.Faction != Faction.OfPlayer ||
            Find.Selector?.SingleSelectedThing != pawn) return null;
        var pane = MainButtonDefOf.Inspect?.TabWindow as MainTabWindow_Inspect;
        var tabs = pane?.CurTabs;
        if (tabs == null) return null;
        foreach (var tab in tabs)
        {
            if (tab == null || !Matches(tab.GetType().FullName, tab.labelKey)) continue;
            if (tab.IsVisible && !tab.Hidden) return tab;
        }
        return null;
    }

    [HarmonyPostfix]
    internal static void Postfix(Pawn __instance, ref IEnumerable<Gizmo> __result)
    {
        if (__result != null && FindTab(__instance) != null)
            __result = WithShortcut(__result, __instance);
    }

    private static IEnumerable<Gizmo> WithShortcut(IEnumerable<Gizmo> original, Pawn pawn)
    {
        foreach (var gizmo in original) yield return gizmo;
        yield return new Command_Action
        {
            defaultLabel = "MiliraAtelier_Cosmetic".Translate(),
            defaultDesc = "MiliraAtelier_CosmeticInfo".Translate(),
            icon = ContentFinder<Texture2D>.Get("UI/LayeredPanelButton", false)
                ?? ContentFinder<Texture2D>.Get("UI/MiliraAtelier/Measure"),
            action = () =>
            {
                var tab = FindTab(pawn);
                if (tab != null) InspectPaneUtility.OpenTab(tab.GetType());
            }
        };
    }
}
