using System.Collections.Generic;
using System.Linq;
using Verse;
using RimWorld;

namespace MiliraAtelier;

public sealed partial class CompOrderBook : ThingComp
{
    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        if (parent is not Building_WorkTable table || !table.Spawned || table.Faction != Faction.OfPlayer)
            yield break;
        var button = new Command_Action
        {
            defaultLabel = "按款式下单",
            defaultDesc = "查看分组、款号与穿戴效果，点击单款向本台添加一张制作清单。",
            icon = ContentFinder<UnityEngine.Texture2D>.Get("UI/MiliraAtelier/Measure"),
            action = () => OpenGroups(table)
        };
        if (table.billStack.Count >= 15) button.Disable("制作清单已满");
        yield return button;
    }

    private static void OpenGroups(Building_WorkTable table)
    {
        var options = new List<FloatMenuOption>();
        var recipes = table.def.AllRecipes.Where(r => r.ProducedThingDef != null &&
            Entries.ContainsKey(r.ProducedThingDef.defName) && r.AvailableNow && r.AvailableOnNow(table)).ToList();
        var recent = recipes.Where(r => Catalogue.Latest.Any(id => r.ProducedThingDef.defName == "MiliraAtelier_Item_" + id))
            .OrderBy(r => r.ProducedThingDef.label).ToList();
        if (recent.Count > 0)
            options.Add(new FloatMenuOption("最近添加  (" + recent.Count + ")", () => OpenItems(table, recent)));
        foreach (var group in recipes.GroupBy(r => Entries[r.ProducedThingDef.defName].group).OrderBy(g => g.Key == "头饰" ? 0 : int.Parse(g.Key.Split(' ')[0])).ThenBy(g => g.Key.EndsWith("配袜")))
        {
            var choices = group.OrderBy(r => int.TryParse(r.ProducedThingDef.label.Split('-')[0], out int series) ? series : 0)
                .ThenBy(r => r.ProducedThingDef.label).ToList();
            string label = group.Key + "  (" + choices.Count + ")";
            if (choices.Count <= 18)
                options.Add(new FloatMenuOption(label, () => OpenItems(table, choices)));
            else
                options.Add(new FloatMenuOption(label, () =>
                {
                    var pages = new List<FloatMenuOption>();
                    for (int i = 0; i < choices.Count; i += 16)
                    {
                        var part = choices.Skip(i).Take(16).ToList();
                        string first = part.First().ProducedThingDef.label.Split(' ')[0];
                        string last = part.Last().ProducedThingDef.label.Split(' ')[0];
                        pages.Add(new FloatMenuOption(first + " — " + last, () => OpenItems(table, part)));
                    }
                    Find.WindowStack.Add(new FloatMenu(pages));
                }));
        }
        if (options.Count > 0) Find.WindowStack.Add(new FloatMenu(options));
    }

    private static void OpenItems(Building_WorkTable table, List<RecipeDef> recipes)
    {
        var options = new List<FloatMenuOption>();
        foreach (var recipe in recipes)
        {
            var def = recipe.ProducedThingDef;
            string materials = string.Join(" · ", def.costList.Select(c => c.thingDef.label + "×" + c.count));
            var text = def.label + "    " + Entries[def.defName].bonus + "    " + materials;
            options.Add(new FloatMenuOption(text, () =>
            {
                if (!table.Spawned || table.billStack.Count >= 15 || !recipe.AvailableNow || !recipe.AvailableOnNow(table)) return;
                table.billStack.AddBill(recipe.MakeNewBill(null));
                Messages.Message("已加入制作清单 · " + def.label, table, MessageTypeDefOf.TaskCompletion, false);
            }, iconTex: recipe.UIIcon, shownItemForIcon: recipe.UIIconThing, thingStyle: null, forceBasicStyle: false));
        }
        Find.WindowStack.Add(new FloatMenu(options));
    }
}
