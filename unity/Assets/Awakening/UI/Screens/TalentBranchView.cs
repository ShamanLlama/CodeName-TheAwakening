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

            var panel = Kit.Panel(Palette.Paper, Palette.PaperEdge, new Vector4(10, 10, 10, 10), 0.06f, 6);
            panel.name = "talent-branch-" + branchId;
            panel.style.borderTopWidth = 2;
            panel.style.borderTopColor = branchTaken > 0 ? Palette.Cult : Palette.PaperEdge;

            var head = Kit.HBox(8);
            var nameLabel = Kit.Label(branch.Name, Kit.Compact ? 20 : 21, branchTaken > 0 ? Palette.Cult : Palette.Text, Fonts.DisplaySc);
            nameLabel.style.flexGrow = 1;
            nameLabel.style.flexShrink = 1;
            head.Add(nameLabel);
            head.Add(Kit.Label($"{branchTaken} / {Capacity(s, branchId)}", 12, branchTaken > 0 ? Palette.Cult : Palette.Muted, Fonts.TypeBold));
            panel.Add(head);
            panel.Add(Kit.Body(branch.Description, Kit.Compact ? 12 : 14, Palette.Muted, Fonts.Italic));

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
            string forkCaption = aTaken || bTaken ? "TIER II · ONE SWORN, THE OTHER SEALED" : "TIER II · SWEAR ONE PATH (SEALS THE OTHER)";
            var forkLabel = Kit.Body(forkCaption, 12, aTaken || bTaken ? Palette.Muted : Palette.Warn, Fonts.TypeBold);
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
                        "Invoke once per run · free (0 Influence)",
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

            Color fill = capstone
                ? (spent ? Palette.PaperShade : Palette.PaperLight)
                : (taken || available ? Palette.PaperLight : excluded ? Palette.PaperShade : Palette.Paper);
            Color edge = capstone
                ? (spent ? Palette.PaperEdge : canInvoke ? Palette.Omen : taken || available ? Palette.Cult : Palette.Omen)
                : (taken || available ? Palette.Cult : excluded ? Palette.Alpha(Palette.Danger, 0.5f) : Palette.PaperEdge);
            Color leftBar = capstone
                ? (spent ? Palette.Muted : canInvoke ? Palette.Omen : taken || available ? Palette.Cult : shortInf ? Palette.Warn : Palette.Omen)
                : (taken || available ? Palette.Cult : excluded ? Palette.Danger : shortInf ? Palette.Warn : Palette.PaperEdge);

            var card = Kit.Panel(fill, edge, capstone ? new Vector4(11, 9, 11, 9) : new Vector4(10, 8, 10, 8), capstone ? 0.08f : 0.05f, 4);
            card.name = "talent-node-" + t.Id;
            card.style.borderLeftWidth = capstone ? 5 : taken ? 4 : 3;
            card.style.borderLeftColor = leftBar;
            if (taken || capstone) card.style.borderTopWidth = card.style.borderBottomWidth = card.style.borderRightWidth = 2;

            var head = Kit.HBox(6);
            string tierName = capstone ? "★ TIER III · CAPSTONE" : t.Tier == 1 ? "TIER I · ROOT" : "TIER II · FORK";
            Color tierColor = capstone ? (spent ? Palette.Muted : taken || available ? Palette.Cult : Palette.Omen) : Palette.Faint;
            var tierLabel = Kit.Label(tierName, 12, tierColor, Fonts.TypeBold);
            tierLabel.style.flexGrow = 1;
            tierLabel.style.flexShrink = 1;
            if (t.Tier != 2) head.Add(tierLabel);

            string badgeText = spent ? "× SPENT"
                : canInvoke ? "◈ READY TO INVOKE"
                : taken ? "◆ TAKEN"
                : available ? $"READY · {cost} INF"
                : excluded ? "× CLOSED"
                : shortInf ? $"NEED {cost} INF"
                : sealLocked ? "SEALED"
                : "LOCKED";
            Color badgeColor = spent ? Palette.Muted
                : canInvoke ? Palette.Omen
                : taken || available ? Palette.Cult
                : excluded ? Palette.Danger
                : shortInf ? Palette.Warn
                : Palette.Muted;
            var badge = Kit.Label(badgeText, 12, badgeColor, Fonts.TypeBold);
            badge.name = "talent-state-" + t.Id;
            badge.style.flexShrink = 0;
            head.Add(badge);
            card.Add(head);

            var title = Kit.Body(t.Name, capstone ? (Kit.Compact ? 17 : 19) : (Kit.Compact ? 16 : 17),
                spent ? Palette.Muted : taken ? Palette.Cult : capstone ? Palette.Omen : excluded ? Palette.Muted : Palette.Text,
                excluded || spent ? Fonts.Italic : Fonts.DisplaySc);
            card.Add(title);

            // One plain line; the full rule, numbers included, is the card's tooltip.
            var desc = Kit.Body(Notes.TalentEffect(t), 15, excluded || spent ? Palette.Muted : Palette.Text);
            desc.name = "talent-effect-" + t.Id;
            desc.style.flexGrow = 1;
            card.Add(desc);
            card.tooltip = Prose.TalentDescription(t);

            if (capstone)
            {
                var (cond, eff, price) = CapstoneFacts(t.Id);
                if (cond != "")
                {
                    Color accent = spent ? Palette.PaperEdge : taken ? Palette.Cult : Palette.Omen;
                    Color tagColor = spent ? Palette.Muted : accent;
                    var facts = Kit.VBox(2);
                    facts.name = "capstone-rules-" + t.Id;
                    facts.style.backgroundColor = Palette.Alpha(accent, 0.08f);
                    facts.style.borderLeftWidth = 2;
                    facts.style.borderLeftColor = accent;
                    facts.style.paddingLeft = facts.style.paddingRight = 7;
                    facts.style.paddingTop = facts.style.paddingBottom = 4;
                    void FactRow(string tag, string text, Color valueColor)
                    {
                        var r = Kit.HBox(6);
                        r.style.alignItems = Align.FlexStart;
                        var k = Kit.Label(tag, 12, tagColor, Fonts.TypeBold);
                        k.style.minWidth = 52;
                        k.style.flexShrink = 0;
                        var v = Kit.Body(text, 13, valueColor);
                        SheetUI.Equal(v);
                        r.Add(k);
                        r.Add(v);
                        facts.Add(r);
                    }
                    FactRow("WHEN", cond, spent ? Palette.Muted : Palette.Text);
                    FactRow("EFFECT", eff, spent ? Palette.Muted : Palette.Cult);
                    FactRow("COST", price, spent ? Palette.Muted : Palette.Danger);
                    card.Add(facts);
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
                    card.Add(procStatus);
                }
            }

            if (taken)
            {
                string yieldText = Prose.TalentYield(s, t.Id);
                if (!string.IsNullOrEmpty(yieldText))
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
                var pick = SheetUI.Button($"Take · {cost} Inf", () => _take(talentId), primary: true, height: Kit.Touch ? 38 : 30);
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
                    invokeBtn.style.minHeight = Kit.Touch ? 38 : 30;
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
                // A sealed card says SEALED in its corner; the next seal's date is in the header.
                var why = Kit.Body(Prose.TalentReason(reason), Kit.Compact ? 12 : 14, excluded ? Palette.Danger : shortInf ? Palette.Warn : Palette.Muted, excluded ? Fonts.BodyBold : Fonts.Body);
                why.name = "talent-reason-" + t.Id;
                card.Add(why);
            }
            return card;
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
