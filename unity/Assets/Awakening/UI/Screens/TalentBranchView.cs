using System;
using System.Linq;
using Awakening.Core.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Awakening.UI
{
    internal sealed class TalentBranchView
    {
        readonly Action<string> _take, _invoke;

        internal TalentBranchView(Action<string> take, Action<string> invoke)
        {
            _take = take;
            _invoke = invoke;
        }

        internal static int Capacity(GameState s, string branchId)
        {
            var nodes = s.God.Tree.Talents.Values.Where(t => t.Branch == branchId);
            return nodes.Count() - nodes.Count(t => t.Excludes != null) / 2;
        }

        internal VisualElement Build(GameState s, string branchId, int cost)
        {
            BranchDefinition branch = s.God.Tree.Branches[branchId];
            var nodes = s.God.Tree.TalentIds.Select(id => s.God.Tree.Talents[id]).Where(t => t.Branch == branchId).ToList();
            int branchTaken = nodes.Count(n => GameEngine.HasTalent(s, n.Id));

            var panel = Kit.VBox(Kit.Compact ? 3 : 6);
            Kit.Box(panel, Palette.Alpha(Palette.Paper, .25f), Palette.PaperEdge, 1, new Vector4(10, 8, 10, 10));
            panel.name = "talent-branch-" + branchId;
            panel.style.borderTopWidth = 2;
            panel.style.borderTopColor = branchTaken > 0 ? Palette.Cult : Palette.PaperEdge;

            if (!Kit.Compact)
            {
                var head = Kit.HBox(8);
                head.Add(Emblem(branchId, false));
                var nameLabel = Kit.Label(branch.Name, 21, branchTaken > 0 ? Palette.Cult : Palette.Text, Fonts.DisplaySc);
                nameLabel.style.flexGrow = 1;
                nameLabel.style.flexShrink = 1;
                head.Add(nameLabel);
                head.Add(Kit.Label($"{branchTaken} / {Capacity(s, branchId)}", 12, branchTaken > 0 ? Palette.Cult : Palette.Muted, Fonts.TypeBold));
                panel.Add(head);
            }
            if (!Kit.Compact) panel.Add(Kit.Body(branch.Description, 15, Palette.Muted, Fonts.Italic));

            if (nodes.Count != 4 || nodes[1].Excludes != nodes[2].Id)
            {
                foreach (var node in nodes) panel.Add(BuildTalentNode(s, node, cost));
                return panel;
            }
            TalentDefinition root = nodes[0], midA = nodes[1], midB = nodes[2], cap = nodes[3];
            bool rootTaken = GameEngine.HasTalent(s, root.Id);
            bool aTaken = GameEngine.HasTalent(s, midA.Id);
            bool bTaken = GameEngine.HasTalent(s, midB.Id);
            panel.Add(BuildTalentNode(s, root, cost));

            var forkRow = Kit.VBox(2);
            forkRow.style.alignItems = Align.Center;
            forkRow.Add(new TreeConnector(fork: true, rootTaken, aTaken, bTaken));
            string forkCaption = aTaken || bTaken ? "TIER II · ONE TAKEN, THE OTHER CLOSED" : "TIER II · CHOOSE ONE PATH (CLOSES THE OTHER)";
            var forkLabel = Kit.Body(forkCaption, 12, aTaken || bTaken ? Palette.Muted : Palette.Warn, Fonts.TypeBold);
            forkLabel.style.fontSize = Mathf.Max(forkLabel.style.fontSize.value.value, Kit.Physical(12));
            forkLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
            forkRow.Add(forkLabel);
            panel.Add(forkRow);

            var pair = Kit.HBox(8);
            pair.style.alignItems = Align.Stretch;
            var cardA = BuildTalentNode(s, midA, cost);
            var cardB = BuildTalentNode(s, midB, cost);
            SheetUI.Equal(cardA);
            SheetUI.Equal(cardB);
            pair.Add(cardA);
            pair.Add(cardB);
            panel.Add(pair);

            panel.Add(new TreeConnector(fork: false, aTaken || bTaken, aTaken, bTaken));
            panel.Add(BuildTalentNode(s, cap, cost));
            return panel;
        }

        static (string condition, string effect, string cost) CapstoneFacts(string id)
        {
            switch (id)
            {
                case "great_procession":
                    return (
                        $"≥{Balance.ProcessionPublicRegions} public regions when the final rite begins",
                        $"Final rite takes {Balance.ProcessionRiteMonths} months instead of {Balance.FinalMonths}",
                        $"+{Js.Num(Balance.ProcessionAwareness)} awareness/mo per public region; cannot hide"
                    );
                case "world_forgets":
                    return (
                        "Once per chronicle",
                        $"−{Balance.WorldForgetsAwareness} world awareness; all active threats dissolve",
                        $"All cells scatter {Balance.WorldForgetsScatterMonths} mo (active rite halts)"
                    );
                case "dreams_of_rlyeh":
                    return (
                        $"Passive from {Js.Num(Balance.DreamsSpreadFrom)}+ Madness; sacrifice in final rite with 3 sites left",
                        $"Sacrifices leave ×{Js.Num(Balance.DreamsSacrificeMadness)} Madness; +{Js.Num(Balance.DreamsSpread)}/mo to neighbouring cells; +1 rite mo ({Balance.DreamsMadRiteMonths} at {Js.Num(Balance.DreamsRiteMadness)}+ Madness)",
                        $"+{Js.Num(Balance.DreamsAwareness)} world awareness per rite sacrifice; spreading Madness draws occultists"
                    );
                default:
                    return ("", "", "");
            }
        }

        VisualElement BuildTalentNode(GameState s, TalentDefinition t, int cost)
        {
            bool capstone = t.Tier == 3;
            bool invokable = s.God.Tree.IsInvokable(t.Id);
            bool taken = GameEngine.HasTalent(s, t.Id);
            bool spent = invokable && s.CapstonesUsed != null && s.CapstonesUsed.Contains(t.Id);
            string invokeReason = invokable && taken ? GameEngine.InvokeReason(s, t.Id) : "";
            bool canInvoke = invokable && taken && !spent && invokeReason.Length == 0;
            bool excluded = !taken && t.Excludes != null && GameEngine.HasTalent(s, t.Excludes);
            string reason = GameEngine.TalentReason(s, t.Id);
            bool available = reason.Length == 0;
            bool shortInf = !taken && !excluded && !available && reason.StartsWith("Need ", StringComparison.Ordinal);
            bool sealLocked = !taken && !excluded && !available && (reason.StartsWith("The next seal", StringComparison.Ordinal) || reason.StartsWith("Every seal", StringComparison.Ordinal));

            bool quiet = !taken && !available || spent;
            Color fill = quiet ? Palette.Paper : Palette.PaperLight;
            Color edge = quiet ? Palette.Alpha(Palette.PaperEdge, .65f) : canInvoke ? Palette.Omen : Palette.Cult;
            var padding = new Vector4(10, 6, 10, 6);
            var card = quiet ? Kit.VBox(4) : Kit.Panel(fill, edge, padding, 0.05f, 4);
            if (quiet) Kit.Box(card, Palette.Alpha(fill, .3f), edge, 1, padding);
            card.name = "talent-node-" + t.Id;
            card.AddToClassList("aw-talent-card");
            card.focusable = true;
            card.RegisterCallback<FocusInEvent>(_ => card.schedule.Execute(() => card.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(card)));
            card.style.borderLeftWidth = quiet ? 1 : 4;

            var head = Kit.HBox(6);
            if (taken) head.Add(Emblem(t.Branch, true));
            string tierName = capstone ? "TIER III · CAPSTONE" : t.Tier == 1 ? "TIER I · ROOT" : "TIER II · FORK";
            Color tierColor = quiet ? Palette.Faint : Palette.Cult;
            var tierLabel = Kit.Label(tierName, 12, tierColor, Fonts.TypeBold);
            tierLabel.style.flexGrow = 1;
            tierLabel.style.flexShrink = 1;
            if (!quiet && !Kit.Compact && t.Tier != 2) head.Add(tierLabel);

            int next = GameEngine.NextTalentSlotMonth(s);
            string badgeText = spent ? "× SPENT"
                : canInvoke ? "◈ READY TO INVOKE"
                : taken ? "TAKEN"
                : available ? "AVAILABLE"
                : excluded ? "× CLOSED"
                : shortInf ? $"{cost - (int)Math.Floor(s.Influence)} INF SHORT"
                : sealLocked ? (next >= 0 ? $"SEAL IN {next - s.ElapsedMonths} MO" : "NO SEALS LEFT")
                : "LOCKED";
            Color badgeColor = spent ? Palette.Muted
                : canInvoke ? Palette.Omen
                : taken || available ? Palette.Cult
                : excluded ? Palette.Faint
                : shortInf ? Palette.Warn
                : Palette.Muted;
            var badge = Kit.Label(badgeText, Kit.Compact ? 15 : 13, badgeColor, Fonts.TypeBold);
            badge.name = "talent-state-" + t.Id;
            badge.style.flexShrink = 0;
            head.Add(badge);
            card.Add(head);

            var title = Kit.Body(t.Name, capstone ? (Kit.Compact ? 17 : 19) : (Kit.Compact ? 16 : 17),
                quiet ? Palette.Muted : taken ? Palette.Cult : capstone ? Palette.Omen : Palette.Text,
                excluded || spent ? Fonts.Italic : Fonts.DisplaySc);
            title.AddToClassList("aw-talent-name");
            if (quiet || Kit.Compact)
            {
                SheetUI.Equal(title);
                head.Insert(taken ? 1 : 0, title);
            }
            else card.Add(title);

            var details = Kit.VBox(3);
            // Leave the full terms of the next tier open across all three desktop columns.
            bool later = s.God.Tree.RequirementReason(s.Talents, t.Id) != "";
            string shortEffect = t.Id switch
            {
                "open_worship" => $"Public recruitment ×{Js.Num(Balance.OpenWorshipRecruitment)}.",
                "great_procession" => $"{Balance.ProcessionPublicRegions}+ open realms at the start · {Balance.ProcessionRiteMonths} mo rite.",
                "quiet_friends" => $"Threat warning +{Balance.QuietFriendsWarning} mo. Obstruct costs a third less.",
                "contingency" => $"Mend all lost months · {Balance.RestoreMonthCost} Influence/mo, +0 Exposure.",
                "world_forgets" => $"−{Balance.WorldForgetsAwareness} Awareness. All threats end. Cells disperse for {Balance.WorldForgetsScatterMonths} mo.",
                "red_altars" => $"Sacrifice yields {Balance.RedAltarsSacrificeDread} Dread.",
                "mute_witnesses" => $"Silence · +{Js.Num(Balance.MuteWitnessesSeverityAwareness)} Awareness per severity.",
                "dreams_of_rlyeh" => $"Sacrifice with 3 sites left · +1 rite mo (+{Balance.DreamsMadRiteMonths} at {Js.Num(Balance.DreamsRiteMadness)}+ Madness).",
                _ => ""
            };
            if (!taken && !available && (Kit.Compact || later) && shortEffect != "")
            {
                card.AddToClassList("aw-talent-fold");
                var summary = Kit.VBox(2);
                summary.Add(Kit.Body(shortEffect, 15, Palette.Muted));
                summary.Add(Kit.Label("Terms ↓", 13, Palette.Cult, Fonts.BodyBold));
                card.Add(summary);
                bool hovered = false;
                void Reveal(bool show)
                {
                    Kit.SetVisible(summary, !show);
                    Kit.SetVisible(details, show);
                }
                Reveal(false);
                card.RegisterCallback<FocusEvent>(_ => Reveal(true));
                card.RegisterCallback<BlurEvent>(_ => Reveal(hovered));
                card.RegisterCallback<ClickEvent>(_ => card.Focus());
                if (!Kit.Touch)
                {
                    card.RegisterCallback<PointerEnterEvent>(_ => { hovered = true; Reveal(true); });
                    card.RegisterCallback<PointerLeaveEvent>(_ => { hovered = false; Reveal(card.panel?.focusController.focusedElement == card); });
                }
            }
            card.Add(details);

            // The structured capstone rules already spell out the effect and all conditions.
            var (cond, eff, price) = CapstoneFacts(t.Id);
            if (cond == "")
            {
                var desc = Kit.Body(Notes.TalentEffect(t), 15, quiet ? Palette.Muted : Palette.Text);
                desc.name = "talent-effect-" + t.Id;
                desc.style.flexGrow = 1;
                details.Add(desc);
            }
            card.tooltip = Prose.TalentDescription(t);

            if (capstone)
            {
                if (cond != "")
                {
                    Color accent = quiet ? Palette.PaperEdge : taken ? Palette.Cult : Palette.Omen;
                    Color tagColor = quiet ? Palette.Muted : accent;
                    var facts = Kit.VBox(2);
                    facts.name = "capstone-rules-" + t.Id;
                    facts.style.backgroundColor = Palette.Alpha(accent, quiet ? 0 : .06f);
                    facts.style.borderLeftWidth = 2;
                    facts.style.borderLeftColor = accent;
                    facts.style.paddingLeft = facts.style.paddingRight = 7;
                    facts.style.paddingTop = facts.style.paddingBottom = 4;
                    void FactRow(string tag, string text, Color valueColor)
                    {
                        var r = Kit.HBox(6);
                        r.style.alignItems = Align.FlexStart;
                        var k = Kit.Label(tag, 12, tagColor, Fonts.TypeBold);
                        k.style.minWidth = Mathf.Max(52, 4 * Kit.Physical(12));
                        k.style.flexShrink = 0;
                        var v = Kit.Body(text, 13, valueColor);
                        SheetUI.Equal(v);
                        r.Add(k);
                        r.Add(v);
                        facts.Add(r);
                    }
                    FactRow("WHEN", cond, quiet ? Palette.Muted : Palette.Text);
                    FactRow("EFFECT", eff, quiet ? Palette.Muted : Palette.Cult);
                    FactRow("COST", price, quiet ? Palette.Warn : Palette.Danger);
                    details.Add(facts);
                }

                if (t.Id == "great_procession" && !GameEngine.IsOver(s))
                {
                    int pub = CthulhuRite.ProcessionRegions(s);
                    int req = Balance.ProcessionPublicRegions;
                    bool inRite = s.Status == "awakening";
                    bool met = inRite ? CthulhuRite.InProcession(s) : pub >= req;
                    string statusText = inRite
                        ? (met ? $"◆ PROCESSION ACTIVE · {s.Cthulhu().RiteMonthsRequired}-MONTH RITE" : $"STANDARD RITE · {s.Cthulhu().RiteMonthsRequired} MONTHS")
                        : met
                            ? $"◆ CONDITION MET NOW · {pub}/{req} PUBLIC ({Balance.ProcessionRiteMonths}-MO RITE)"
                            : $"PUBLIC NOW: {pub} / {req} REGIONS (NEEDS {req - pub} MORE)";
                    var procStatus = Kit.Body(statusText, 12, met ? Palette.Cult : taken ? Palette.Warn : Palette.Muted, Fonts.TypeBold);
                    procStatus.name = "procession-status";
                    details.Add(procStatus);
                }
            }

            if (taken)
            {
                string yieldText = Prose.TalentYield(s, t.Id);
                if (!string.IsNullOrEmpty(yieldText) && !canInvoke)
                {
                    var yieldBox = Kit.VBox(0);
                    yieldBox.style.backgroundColor = spent ? Palette.Alpha(Palette.PaperEdge, 0.16f) : Palette.CultWash;
                    yieldBox.style.borderLeftWidth = 2;
                    yieldBox.style.borderLeftColor = spent ? Palette.Muted : Palette.Cult;
                    yieldBox.style.paddingLeft = yieldBox.style.paddingRight = 7;
                    yieldBox.style.paddingTop = yieldBox.style.paddingBottom = 3;
                    var yieldLabel = Kit.Body(yieldText, 12, spent ? Palette.Muted : Palette.Cult, Fonts.TypeBold);
                    yieldLabel.name = "talent-yield-" + t.Id;
                    yieldBox.Add(yieldLabel);
                    card.Add(yieldBox);
                }
            }

            if (available)
            {
                if (t.Tier == 2 && t.Excludes != null)
                    card.Add(Kit.Body("Closes " + s.God.Tree.Talents[t.Excludes].Name + ".", 13, Palette.Danger, Fonts.BodyBold));
                string talentId = t.Id;
                var pick = SheetUI.Button($"Take · {cost} INF", () => _take(talentId), primary: true, height: Kit.Touch ? Kit.Physical(44) : 34);
                pick.name = "take-" + t.Id;
                pick.style.fontSize = Kit.Compact ? 15 : 16;
                pick.style.paddingLeft = pick.style.paddingRight = 3;
                pick.style.paddingTop = pick.style.paddingBottom = 4;
                card.Add(pick);
            }
            else if (taken && invokable)
            {
                if (spent)
                {
                    var spentNote = Kit.Body("Spent — already invoked in this chronicle.", Kit.Compact ? 12 : 14, Palette.Muted, Fonts.Italic);
                    spentNote.name = "talent-spent-" + t.Id;
                    card.Add(spentNote);
                }
                else
                {
                    string talentId = t.Id;
                    Action openConfirm = () => _invoke(talentId);
                    Button invokeBtn = Kit.Stamp("INVOKE", openConfirm, Accent.Omen);
                    invokeBtn.name = "invoke-" + t.Id;
                    invokeBtn.userData = openConfirm;
                    invokeBtn.focusable = true;
                    invokeBtn.style.minHeight = Kit.Touch ? Kit.Physical(44) : 34;
                    invokeBtn.style.fontSize = Kit.Compact ? 14 : 13;
                    invokeBtn.SetEnabled(canInvoke);
                    invokeBtn.tooltip = canInvoke ? Prose.InvokeRisk(s, talentId) : Prose.InvokeReason(invokeReason);
                    card.Add(invokeBtn);
                    if (!canInvoke && !string.IsNullOrEmpty(invokeReason))
                    {
                        var why = Kit.Body(Prose.InvokeReason(invokeReason), Kit.Compact ? 12 : 14, Palette.Warn, Fonts.Italic);
                        why.name = "invoke-reason-" + t.Id;
                        card.Add(why);
                    }
                }
            }
            else if (!taken && !sealLocked)
            {
                // The header already shows when the next seal becomes available.
                var why = Kit.Body(Prose.TalentReason(reason), Kit.Compact ? 12 : 14, shortInf ? Palette.Warn : Palette.Muted, Fonts.Body);
                why.name = "talent-reason-" + t.Id;
                card.Add(why);
            }
            var outline = new VisualElement { pickingMode = PickingMode.Ignore };
            outline.AddToClassList("aw-talent-outline");
            card.hierarchy.Add(outline);
            float minimum = Kit.Physical(12);
            card.Query<Label>().ForEach(label =>
            {
                if (label.style.fontSize.value.value < minimum) label.style.fontSize = minimum;
            });
            return card;
        }

        // The branch device is also the die struck into each spent seal.
        static VisualElement Emblem(string branch, bool wax)
        {
            float size = wax ? 30 : 42;
            var mark = new VisualElement { pickingMode = PickingMode.Ignore };
            mark.style.width = mark.style.height = size;
            mark.style.flexShrink = 0;
            mark.generateVisualContent += context =>
            {
                var p = context.painter2D;
                float unit = size / 40;
                Vector2 At(float x, float y) => new Vector2(20 + x, 20 + y) * unit;
                var center = At(0, 0);
                Color ink = wax ? Palette.PaperLight : Palette.Text;
                if (wax)
                {
                    var rim = new Vector2[48];
                    for (int i = 0; i < rim.Length; i++)
                    {
                        float a = 2 * Mathf.PI * i / rim.Length;
                        rim[i] = center + Draw2D.FromAngle(a) * (18 + Mathf.Sin(7 * a) + .7f * Mathf.Cos(11 * a)) * unit;
                    }
                    Draw2D.Polygon(p, rim, Palette.Cult);
                    Draw2D.Polyline(p, rim, Palette.Text, 1, true);
                    Draw2D.Circle(p, center, 14 * unit, Palette.Darkened(Palette.Cult, .25f));
                }
                else
                {
                    Draw2D.Ring(p, center, 19 * unit, ink, 1.25f);
                    for (int i = 0; i < 36; i++)
                    {
                        var ray = Draw2D.FromAngle(i * Mathf.PI / 18) * unit;
                        Draw2D.Line(p, center + ray * 15, center + ray * (i % 3 == 0 ? 18 : 16), ink);
                    }
                }
                Draw2D.Ring(p, center, 14 * unit, ink, 1);
                void Stroke(float x, float y, float u, float v) => Draw2D.Line(p, At(x, y), At(u, v), ink, 1.6f * unit);
                if (branch == "congregation")
                {
                    for (int i = -1; i <= 1; i++)
                    {
                        int x = i * 7, y = i == 0 ? -7 : -2;
                        Draw2D.Circle(p, At(x, y), 2.4f * unit, ink);
                        Draw2D.Polygon(p, new[] { At(x, y + 3), At(x - 3, 7), At(x + 3, 7) }, ink);
                    }
                    Stroke(-7, 9, 7, 9);
                }
                else if (branch == "hidden_hand")
                {
                    Draw2D.Ring(p, At(-4, -4), 5 * unit, ink, 2 * unit);
                    Stroke(-1, -1, 9, 9);
                    Stroke(7, 8, 3, 11);
                    Stroke(5, 5, 2, 8);
                }
                else
                {
                    Stroke(0, -11, 0, -5);
                    Stroke(-7, -5, 7, -5);
                    Draw2D.Polygon(p, new[] { At(-3, -4), At(3, -4), At(0, 11) }, ink);
                    Stroke(-10, -2, -4, 2);
                    Stroke(10, -2, 4, 2);
                    Stroke(-9, 4, -5, 5);
                    Stroke(9, 4, 5, 5);
                }
            };
            return mark;
        }

        /// <summary>Ink stem connecting tiers in the talent tree: forks into Tier II and converges into Tier III.</summary>
        sealed class TreeConnector : VisualElement
        {
            readonly bool _fork, _active, _leftActive, _rightActive;

            public TreeConnector(bool fork, bool active, bool leftActive, bool rightActive)
            {
                _fork = fork;
                _active = active;
                _leftActive = leftActive;
                _rightActive = rightActive;
                pickingMode = PickingMode.Ignore;
                style.height = 12;
                style.width = Length.Percent(100);
                style.flexShrink = 0;
                generateVisualContent += Draw;
            }

            void Draw(MeshGenerationContext context)
            {
                Painter2D p = context.painter2D;
                Rect r = contentRect;
                float cx = r.width * 0.5f;
                float midY = r.height * 0.5f;
                Color dim = Palette.Alpha(Palette.PaperEdge, 0.7f);
                Color lit = Palette.Cult;
                float lx = r.width * 0.25f;
                float rx = r.width * 0.75f;
                if (_fork)
                {
                    Draw2D.Line(p, new Vector2(cx, 0), new Vector2(cx, midY), _active ? lit : dim, _active ? 2f : 1.25f);
                    Draw2D.Line(p, new Vector2(lx, midY), new Vector2(cx, midY), _leftActive ? lit : dim, _leftActive ? 2f : 1.25f);
                    Draw2D.Line(p, new Vector2(cx, midY), new Vector2(rx, midY), _rightActive ? lit : dim, _rightActive ? 2f : 1.25f);
                    Draw2D.Line(p, new Vector2(lx, midY), new Vector2(lx, r.height), _leftActive ? lit : dim, _leftActive ? 2f : 1.25f);
                    Draw2D.Line(p, new Vector2(rx, midY), new Vector2(rx, r.height), _rightActive ? lit : dim, _rightActive ? 2f : 1.25f);
                }
                else
                {
                    Draw2D.Line(p, new Vector2(lx, 0), new Vector2(lx, midY), _leftActive ? lit : dim, _leftActive ? 2f : 1.25f);
                    Draw2D.Line(p, new Vector2(rx, 0), new Vector2(rx, midY), _rightActive ? lit : dim, _rightActive ? 2f : 1.25f);
                    Draw2D.Line(p, new Vector2(lx, midY), new Vector2(cx, midY), _leftActive ? lit : dim, _leftActive ? 2f : 1.25f);
                    Draw2D.Line(p, new Vector2(cx, midY), new Vector2(rx, midY), _rightActive ? lit : dim, _rightActive ? 2f : 1.25f);
                    Draw2D.Line(p, new Vector2(cx, midY), new Vector2(cx, r.height), _active ? lit : dim, _active ? 2f : 1.25f);
                }
            }
        }
    }
}
