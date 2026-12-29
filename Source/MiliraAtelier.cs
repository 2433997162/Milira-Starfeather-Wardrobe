using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace MiliraAtelier;

public sealed class AtelierMod : Mod
{
    public AtelierMod(ModContentPack content) : base(content)
    {
        new Harmony("atelier.milira.adultfigure").PatchAll(typeof(AtelierMod).Assembly);
    }
}

internal sealed record Look(string Id, string Name, string Group, string Pair, bool IsLegwear, string CustomPath = null)
{
    internal string Path => CustomPath ?? "MiliraAtelier/" + Id + "/" + Id;
    internal string Worn(int mode) => Path + (mode == 2 ? "_MiliraTierS" : mode == 1 ? "_MiliraFull" : "_Female");
}

internal static class Wardrobe
{
    internal const string BaseBody = "Milira/Pawn/Body/Naked_Female";
    internal const string ElainaBody = "Elaina/Body/Naked_Female";
    internal const string TierSBody = "MiliraAtelierBodies/MiliraTierS";
    internal const string FullBody = "MiliraAtelierBodies/MiliraFull";
    internal static readonly Dictionary<string, Look> ById = Catalogue.All.ToDictionary(t => t.Id, StringComparer.Ordinal);
    internal static readonly Dictionary<string, Look> ByPath = Catalogue.All.ToDictionary(t => t.Path, StringComparer.Ordinal);

    // 保留原版 Female 的头部、伤痕、翅膀和第三方服装解析。只有成年米莉拉可以启用独立的体型贴图。
    internal static bool Eligible(string race, string stage, string type, Gender sex, int age)
    {
        return race == "Milira_Race" && stage == "HumanlikeAdult" && type == "Female" && sex == Gender.Female && age >= 18;
    }

    internal static bool Eligible(Pawn pawn)
    {
        return pawn?.def?.defName == "Milira_Race" && pawn.ageTracker != null &&
            Eligible(pawn.def.defName, pawn.ageTracker.CurLifeStage?.defName, pawn.story?.bodyType?.defName,
                     pawn.gender, pawn.ageTracker.AgeBiologicalYears);
    }

    internal static Look GetLook(Apparel item)
    {
        var choice = item.TryGetComp<CompAtelierPiece>();
        if (choice != null) return choice.Selected;
        string path = item.WornGraphicPath;
        return path != null && ByPath.TryGetValue(path, out var sample) ? sample : null;
    }

    // 幻化可能提供没有 Wearer 的临时服装，最终以渲染节点上的贴图和角色为准。
    private static readonly Dictionary<string, Look> VisibleLooks = Catalogue.All
        .SelectMany(t => new[] { t.Path, t.Worn(0), t.Worn(1), t.Worn(2) }
            .Select(path => (path, look: t)))
        .ToDictionary(x => x.path, x => x.look, StringComparer.Ordinal);

    internal static string VisiblePath(string path, int mode)
    {
        return path != null && VisibleLooks.TryGetValue(path, out var look) ? look.Worn(mode) : path;
    }

    internal static int FigureFor(Pawn pawn)
    {
        if (!Eligible(pawn)) return 0;
        return pawn.TryGetComp<CompFigure>()?.Mode ?? 0;
    }

    internal static Graphic WithPath(Graphic original, string newPath)
    {
        if (original == null || original.path == newPath) return original;
        return GraphicDatabase.Get<Graphic_Multi>(newPath, original.Shader, original.drawSize,
                                                  original.color, original.colorTwo, original.data);
    }

    internal static void Redraw(Pawn pawn)
    {
        pawn?.Drawer?.renderer?.SetAllGraphicsDirty();
    }
}

// 由玩家对每个殖民者单独设置。旧存档缺少标记时保持原体型。
public sealed class CompFigure : ThingComp
{
    private bool full;
    private bool tierS;
    internal int Mode => tierS ? 2 : full ? 1 : 0;
    private static string NameOf(int i) => ("MiliraAtelier_Mode" + i).Translate();

    public override void PostExposeData()
    {
        Scribe_Values.Look(ref full, "miliraAtelierFullAdult", false);
        Scribe_Values.Look(ref tierS, "miliraAtelierTierS", false);
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        if (parent is not Pawn pawn || pawn.Dead || pawn.Faction != Faction.OfPlayer || !Wardrobe.Eligible(pawn))
            yield break;
        yield return new Command_Action
        {
            defaultLabel = "MiliraAtelier_Figure".Translate() + " · " + NameOf(Mode),
            defaultDesc = "MiliraAtelier_Info".Translate(),
            icon = ContentFinder<Texture2D>.Get("UI/MiliraAtelier/Measure"),
            action = () =>
            {
                var options = new List<FloatMenuOption>();
                foreach (int i in new[]{ 0, 1, 2 })
                {
                    options.Add(new FloatMenuOption((Mode == i ? "✓  " : "") + NameOf(i), () =>
                    {
                        if (!Wardrobe.Eligible(pawn)) return;
                        full = i == 1;
                        tierS = i == 2;
                        Wardrobe.Redraw(pawn);
                    }));
                }
                Find.WindowStack.Add(new FloatMenu(options));
            }
        };
        if (pawn.apparel == null) yield break;
        foreach (var item in pawn.apparel.WornApparel)
        {
            var piece = item.TryGetComp<CompAtelierPiece>();
            if (piece != null) yield return piece.Command(pawn);
        }
    }
}

public sealed class CompAtelierPiece : ThingComp
{
    private string selectedId;
    private bool Socks => parent.def.defName == "MiliraAtelier_FittingSocks";
    internal Look Selected => selectedId != null && Wardrobe.ById.TryGetValue(selectedId, out var look) &&
                              look.IsLegwear == Socks ? look : Wardrobe.ById[Socks ? "Azure" : "BU4"];

    public override void PostExposeData()
    {
        Scribe_Values.Look(ref selectedId, "miliraAtelierLook");
    }

    public override string TransformLabel(string label) => label + " · " + Selected.Name;

    internal Gizmo Command(Pawn pawn)
    {
        Look chosen = Selected;
        return new Command_Action
        {
            defaultLabel = (Socks ? "MiliraAtelier_Sock" : "MiliraAtelier_Change").Translate(),
            defaultDesc = chosen.Name,
            icon = ContentFinder<Texture2D>.Get(chosen.Path),
            action = () => OpenMenu(pawn)
        };
    }

    private void Pick(Pawn pawn, Look chosen)
    {
        if (parent is not Apparel apparel || apparel.Wearer != pawn || !Wardrobe.Eligible(pawn) ||
            chosen.IsLegwear != Socks) return;
        selectedId = chosen.Id;
        Wardrobe.Redraw(pawn);
    }

    private void OpenMenu(Pawn pawn)
    {
        var options = new List<FloatMenuOption>();
        if (Socks)
        {
            foreach (var item in pawn.apparel.WornApparel)
            {
                Look top = Wardrobe.GetLook(item);
                if (top == null || top.IsLegwear || !Wardrobe.ById.TryGetValue(top.Pair, out var matched)) continue;
                options.Add(new FloatMenuOption("MiliraAtelier_Match".Translate() + " · " + matched.Name, () => Pick(pawn, matched)));
                break;
            }
        }
        var groups = Catalogue.All.Where(t => t.IsLegwear == Socks).GroupBy(t => t.Group)
            .Select(g => (Title:g.Key, Items:g.OrderBy(t => t.Name).ToArray())).ToList();
        if (!Socks)
            groups.Insert(0, ("最近添加", Catalogue.Latest.Select(id => Wardrobe.ById[id]).ToArray()));
        foreach (var group in groups)
        {
            Look[] presets = group.Items;
            options.Add(new FloatMenuOption(group.Title + "  (" + presets.Length + ")", () =>
            {
                var list = new List<FloatMenuOption>();
                foreach (Look t in presets)
                {
                    string caption = (t == Selected ? "✓  " : "") + t.Name;
                    list.Add(new FloatMenuOption(caption, () => Pick(pawn, t)));
                }
                Find.WindowStack.Add(new FloatMenu(list));
            }));
        }
        Find.WindowStack.Add(new FloatMenu(options));
    }
}

// 伊蕾娜也在 Priority.Last 替换身体。等她的专属贴图确定后再应用体型，切回原体型时保留原图。
[HarmonyPatch(typeof(PawnRenderNode_Body), nameof(PawnRenderNode_Body.GraphicFor))]
internal static class BodyGraphicPatch
{
    [HarmonyPostfix, HarmonyPriority(Priority.Last)]
    [HarmonyAfter("ElainaSyalisSparkle.ElainaMilira")]
    internal static void Postfix(Pawn pawn, ref Graphic __result)
    {
        if (__result?.path is not (Wardrobe.BaseBody or Wardrobe.ElainaBody)) return;
        int mode = Wardrobe.FigureFor(pawn);
        if (mode != 0) __result = Wardrobe.WithPath(__result, mode == 2 ? Wardrobe.TierSBody : Wardrobe.FullBody);
    }
}

[HarmonyPatch(typeof(ApparelGraphicRecordGetter), nameof(ApparelGraphicRecordGetter.TryGetGraphicApparel))]
internal static class ApparelGraphicPatch
{
    [HarmonyPostfix, HarmonyPriority(Priority.Last)]
    internal static void Postfix(Apparel apparel, bool forStatue, bool __result, ref ApparelGraphicRecord rec)
    {
        if (!__result || forStatue || rec.graphic == null || apparel?.Wearer is not Pawn pawn ||
            pawn.def?.defName != "Milira_Race" || !Wardrobe.Eligible(pawn)) return;
        var mode = Wardrobe.FigureFor(pawn);
        string path = rec.graphic.path;
        var target = Wardrobe.VisiblePath(path, mode);
        // 旧试穿道具只有在仍显示自身占位图时才使用手动选择的款式。
        var piece = apparel.TryGetComp<CompAtelierPiece>();
        if (piece != null && path != null && !string.IsNullOrEmpty(apparel.WornGraphicPath) &&
            (path == apparel.WornGraphicPath || path == apparel.WornGraphicPath + "_Female"))
            target = piece.Selected.Worn(mode);
        if (target != path) rec.graphic = Wardrobe.WithPath(rec.graphic, target);
    }
}

[HarmonyPatch(typeof(PawnRenderNode_Apparel), "GraphicsFor", new Type[] { typeof(Pawn) })]
internal static class VisibleApparelPatch
{
    [HarmonyPostfix, HarmonyPriority(Priority.Last)]
    internal static void Postfix(Pawn __0, ref IEnumerable<Graphic> __result)
    {
        if (__result == null || !Wardrobe.Eligible(__0)) return;
        __result = Adapt(__result, Wardrobe.FigureFor(__0));
    }

    private static IEnumerable<Graphic> Adapt(IEnumerable<Graphic> graphics, int mode)
    {
        foreach (var graphic in graphics)
        {
            var target = Wardrobe.VisiblePath(graphic?.path, mode);
            yield return target == graphic?.path ? graphic : Wardrobe.WithPath(graphic, target);
        }
    }
}
