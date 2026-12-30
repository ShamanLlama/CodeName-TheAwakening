using System;
using System.Collections.Generic;
using Awakening.Core.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Awakening.UI
{
    /// <summary>One hit area for an order, its terms and any obstacle to signing.</summary>
    internal sealed class ChoiceRow : Button
    {
        sealed class ChoiceChevron : VisualElement
        {
            public ChoiceChevron()
            {
                name = "choice-open";
                pickingMode = PickingMode.Ignore;
                AddToClassList("aw-choice-open");
                style.width = 10;
                style.height = 18;
                generateVisualContent += context =>
                {
                    Painter2D p = context.painter2D;
                    float cy = contentRect.height * 0.5f;
                    Draw2D.Line(p, new Vector2(1f, cy - 6.5f), new Vector2(1f, cy + 6.5f), Palette.Alpha(Palette.Cult, 0.34f), 1f);
                    Draw2D.Polyline(p, new[] { new Vector2(4.5f, cy - 4f), new Vector2(8.5f, cy), new Vector2(4.5f, cy + 4f) }, Palette.Cult, 1.6f);
                };
            }
        }

        public ChoiceRow(string title, string price, bool available, Action choose = null, string lockReason = "")
        {
            price = price.Replace(" FAITHFUL", "\u00a0FAITHFUL");
            AddToClassList("aw-choice");
            if (Kit.Compact) AddToClassList("aw-choice-compact");
            focusable = choose != null;
            userData = choose;
            if (choose != null)
                clicked += () =>
                {
                    if (Kit.Touch && RevealTerms()) return;
                    choose();
                };
            SetEnabled(available);
            if (!available && lockReason != "")
            {
                var locked = Kit.Body($"× {title} · {price} · {lockReason}", 14, Palette.Warn, Fonts.BodyBold);
                locked.style.fontSize = Mathf.Max(locked.style.fontSize.value.value, Kit.Physical(13));
                Add(locked);
                return;
            }
            var head = Kit.HBox(8);
            head.pickingMode = PickingMode.Ignore;
            head.style.alignItems = Align.Center;
            var name = Kit.Body(title, 20, available ? Palette.Text : Palette.Muted, Fonts.DisplaySc);
            SheetUI.Equal(name);
            head.Add(name);
            // The narrow file stacks a double price. Anywhere wider it stays on the title's line: left to wrap, it climbs over the card's edge.
            bool stacked = Kit.Compact && choose == null;
            var cost = Kit.Body(stacked ? price.Replace(" · ", "\n") : price, 13, available ? Palette.Text : Palette.Muted, Fonts.TypeBold);
            cost.style.fontSize = Mathf.Max(cost.style.fontSize.value.value, Kit.Physical(13));
            if (stacked) cost.style.maxWidth = Length.Percent(available ? 48 : 52);
            else cost.style.whiteSpace = WhiteSpace.NoWrap;
            cost.style.unityTextAlign = TextAnchor.MiddleRight;
            head.Add(cost);
            if (available) head.Add(new ChoiceChevron());
            Add(head);
        }

        // Read a clipped choice before signing it. An oversized answer has to expose its
        // last line, while a shorter one can be brought entirely into view.
        internal bool RevealTerms()
        {
            var scroll = GetFirstAncestorOfType<ScrollView>();
            if (scroll == null) return false;
            Rect view = scroll.contentViewport.worldBound;
            Rect row = worldBound;
            if (row.yMax <= view.yMax + 1 && (row.yMin >= view.yMin - 1 || row.height > view.height)) return false;
            if (row.height > view.height) scroll.verticalScroller.value += row.yMax - view.yMax;
            else scroll.ScrollTo(this);
            return true;
        }

        public void Fact(string tag, string text, Color? color = null, string key = "")
        {
            if (string.IsNullOrEmpty(text)) return;
            var line = Kit.HBox(6);
            line.name = key;
            line.pickingMode = PickingMode.Ignore;
            line.style.alignItems = Align.FlexStart;
            line.style.marginTop = 3;
            var label = Kit.Caption(tag, color);
            label.style.fontSize = Mathf.Max(label.style.fontSize.value.value, Kit.Physical(12));
            label.style.width = Mathf.Max(Kit.Compact ? 64 : 54, 4 * label.style.fontSize.value.value);
            label.style.marginTop = 2;
            line.Add(label);
            var body = Kit.Body(text, Kit.Compact ? 14 : 16, color ?? Palette.Text);
            body.style.fontSize = Mathf.Max(body.style.fontSize.value.value, Kit.Physical(13));
            SheetUI.Equal(body);
            line.Add(body);
            Add(line);
        }

        // Several orders spend something outside the purse. Story tolls are applied after
        // PreviewAction, so read the actual loss on Core's copy when the page opens.
        internal static string Price(GameState s, string action, ActionPreview p)
        {
            switch (action)
            {
                case "scatter": return $"{GameEngine.ScatterMonths(s)} MO DISPERSED";
                case "consume": return "ALL FAITHFUL HERE";
                case "reveal_figure": return "SECRET BENEFIT";
                case "hide": return "PUBLIC GROWTH";
                case "ward": return $"{Deep.WardMonths} MO OF WARD";
                case "yield_altar": return $"{Stories.Damage(s)} MO OF ALTAR PLANS";
                case "open_door" when Stories.Chosen(s, "ordain"): return "PROPHET LOST";
            }
            int faithful = p.Followers;
            if (p.Ok && s.God == OldGods.Cthulhu && s.God.Actions[action].Rules.Kind == ActionKind.Choice
                && (action == "stand" || p.Influence + p.Dread + p.Followers == 0))
            {
                string region = Stories.Current(s).Region;
                var next = GameEngine.PerformAction(s, action, region).State;
                faithful = (int)Math.Round(Derived.TotalFollowers(s) - Derived.TotalFollowers(next));
                if (faithful <= 0 && action != "stand")
                {
                    if (action == "keep_silent" || action == "open_door" && Stories.Chosen(s, "burn_canvas"))
                        return $"VALE IN {next.InspectorDue - s.ElapsedMonths} MO";
                    if (next.Awareness > s.Awareness) return $"+{Js.Num(Math.Round(next.Awareness - s.Awareness, 2))} AWARENESS";
                    double exposure = next.Regions[region].Exposure - s.Regions[region].Exposure;
                    if (exposure > 0) return $"+{Js.Num(Math.Round(exposure, 2))} EXPOSURE";
                }
            }
            var parts = new List<string>();
            if (p.Influence > 0) parts.Add(p.Influence + " INF");
            if (p.Dread > 0) parts.Add(p.Dread + " DREAD");
            if (faithful > 0) parts.Add(faithful + " FAITHFUL");
            return parts.Count == 0 ? "FREE" : string.Join(" · ", parts);
        }

        public static Stack Sacrifice(GameState state, string region, ActionPreview price)
        {
            var cell = state.Regions[region];
            var table = Kit.VBox(3);
            table.name = "sacrifice-changes";
            void Change(string label, string from, string to, Color ink)
            {
                var row = Kit.HBox(8);
                row.Add(Kit.Label(label, 16, Palette.Text, Fonts.BodyBold));
                row.Add(Kit.Spacer());
                row.Add(Kit.Label(from, 15, Palette.Muted, Fonts.Type));
                row.Add(Kit.Label("→", 17, Palette.Text));
                var after = Kit.Label(to, 15, ink, Fonts.TypeBold);
                after.style.width = 72;
                after.style.unityTextAlign = TextAnchor.MiddleRight;
                row.Add(after);
                table.Add(row);
            }

            double left = Math.Max(0, cell.Population.Followers - price.Followers);
            double net = Derived.NetIncomeAfterLoss(state, cell, price.Followers, price.Awareness);
            Change("Faithful", Format.Count(cell.Population.Followers), Format.Count(left), Palette.Danger);
            Change("Income · INF/mo", Js.Fixed(Derived.NetInfluencePerMonth(state), 2), Js.Fixed(net, 2), Palette.Text);
            Change("Dread", Js.Fixed(state.Dread, 1), Js.Fixed(Math.Min(Balance.DreadCap, state.Dread + GameEngine.SacrificeDread(state)), 1), Palette.Cult);
            Change("Madness", Js.Fixed(cell.Madness, 1), Js.Fixed(Math.Min(100, cell.Madness + GameEngine.SacrificeMadness(state)), 1), Palette.Omen);
            if (left == 0) table.Add(Kit.Body(cell.Site.Invested ? "The cell and its altar will be lost." : "The cell will be lost.", 15, Palette.Danger));
            else if (state.God.Victory.UsesRite)
            {
                double need = Derived.SiteRequirement(cell);
                bool supported = left >= need && !cell.Scattered;
                string status = !cell.Site.Invested ? $"An altar here needs {Format.Count(need)} faithful."
                    : !supported ? $"The altar loses support. It needs {Format.Count(need)} faithful."
                    : cell.Site.Dormant ? "The altar remains unpaid." : $"The altar keeps its support ({Format.Count(need)} needed).";
                table.Add(Kit.Body(status, 15, cell.Site.Invested && !supported ? Palette.Danger : Palette.Muted));
            }
            return table;
        }

        public static string Shortfall(GameState s, string region, ActionPreview p, int reserve = 0)
        {
            var parts = new List<string>();
            void Check(int price, double held, string unit)
            {
                int missing = price - (int)Math.Floor(held);
                if (missing > 0) parts.Add($"{missing} {unit} SHORT");
            }
            Check(p.Influence, s.Influence, "INF");
            Check(p.Dread, s.Dread, "DREAD");
            if (p.Followers > 0) Check(p.Followers + reserve, s.Regions[region].Population.Followers, "FAITHFUL");
            return string.Join(" · ", parts);
        }

        public void Blocker(GameState s, string region, ActionPreview p, string reason, int reserve = 0)
        {
            if (p.Ok) return;
            string missing = Shortfall(s, region, p, reserve);
            Fact("Locked", reason + (missing == "" ? "" : " · " + missing), Palette.Warn);
        }
    }
}
