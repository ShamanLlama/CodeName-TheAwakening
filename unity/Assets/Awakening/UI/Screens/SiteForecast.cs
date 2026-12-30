using System;
using System.Collections.Generic;
using Awakening.Core.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Awakening.UI
{
    /// <summary>Compact engraved progress bar let into the ledger wood, matching AwarenessGauge.</summary>
    internal sealed class TermGauge : VisualElement
    {
        float _value;
        float _max = 100f;
        int _divisions = 4;
        Color _fill = Palette.OmenBright;

        public TermGauge(float height = 7f, int divisions = 4)
        {
            _divisions = divisions;
            pickingMode = PickingMode.Ignore;
            style.height = height;
            style.flexShrink = 0;
            generateVisualContent += Draw;
        }

        public void Set(float value, float max, Color fill)
        {
            if (Mathf.Approximately(_value, value) && Mathf.Approximately(_max, max) && _fill == fill) return;
            _value = value;
            _max = max;
            _fill = fill;
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext context)
        {
            Painter2D p = context.painter2D;
            Rect r = contentRect;
            if (r.width <= 4 || r.height <= 2) return;
            Draw2D.Rect(p, r, Palette.Groove);
            Draw2D.Rect(p, new Rect(r.x, r.yMax - 1, r.width, 1), Palette.GrooveLight);
            var tube = new Rect(r.x + 1.5f, r.y + 1.5f, r.width - 3f, Mathf.Max(1f, r.height - 3.5f));
            Draw2D.Rect(p, tube, Palette.Alpha(Palette.LampDim, 0.16f));
            float ratio = _max > 0 ? Mathf.Clamp01(_value / _max) : 0f;
            float filled = tube.width * ratio;
            if (filled > 0f)
            {
                Draw2D.Rect(p, new Rect(tube.x, tube.y, filled, tube.height), _fill);
                Draw2D.Rect(p, new Rect(tube.x, tube.y, filled, 1.2f), Palette.Lamp);
            }
            for (int i = 1; i < _divisions; i++)
            {
                float x = tube.x + tube.width * i / _divisions;
                Draw2D.Rect(p, new Rect(x - 0.5f, tube.y, 1f, tube.height), Palette.Groove);
            }
        }
    }

    internal sealed class SiteForecast : Stack
    {
        readonly Sfx _sfx = UnityEngine.Object.FindFirstObjectByType<Sfx>();
        readonly Action _refresh;
        readonly Action<string> _open;
        readonly Label _marginLine, _dreadBadge;
        readonly TermGauge _dreadGauge;
        readonly Stack _siteDetail;
        readonly Flow _marginChips;
        readonly RiteTimeline _timeline;
        /// <summary>What the rite itself asks for: Dread, and open regions for the Procession. The screen files it under the rite.</summary>
        internal readonly Stack Terms = Kit.VBox(2);
        internal TermGauge DreadGauge => _dreadGauge;
        string _selectedSite = "";
        string _marginShown = "";

        internal SiteForecast(Action refresh, Action<string> open) : base(false, Kit.Compact ? 2 : 4)
        {
            _refresh = refresh;
            _open = open;
            name = "rite-margin";
            _marginLine = Kit.Body("", 17, Palette.Text, Fonts.BodyBold);
            _marginLine.name = "rite-margin-line";
            _dreadBadge = Kit.Label("", Kit.Compact ? 15 : 14, Palette.OmenBright, Fonts.TypeBold);
            _dreadBadge.name = "rite-margin-dread";
            _dreadBadge.pickingMode = PickingMode.Position;
            _dreadGauge = new TermGauge(Kit.Compact ? 6f : 7f, 4);
            _dreadGauge.name = "rite-margin-dread-gauge";
            _dreadGauge.style.marginBottom = Kit.Compact ? 2 : 3;
            _marginChips = new Flow(Kit.Compact ? 4 : 6, Kit.Compact ? 2 : 4);
            _marginChips.name = "rite-margin-sites";
            _siteDetail = Kit.HBox(8);
            _siteDetail.name = "rite-site-detail";
            _siteDetail.style.alignItems = Align.Center;
            Kit.SetVisible(_siteDetail, false);
            _timeline = new RiteTimeline();
            _timeline.name = "rite-timeline";
            _timeline.tooltip = "The celestial timetable. The brass hand marks today.";
            Add(_timeline);
            if (Kit.Compact)
            {
                // Keep the price of the final rite with its forecast and leave a full row for site controls.
                var summary = Kit.HBox(6);
                _marginLine.style.flexGrow = _marginLine.style.flexShrink = 1;
                _dreadBadge.style.flexShrink = 0;
                summary.Add(_marginLine);
                summary.Add(_dreadBadge);
                Add(summary);
            }
            else
            {
                Add(_marginLine);
                Terms.Add(_dreadBadge);
                Terms.Add(_dreadGauge);
            }
            Add(_marginChips);
            Add(_siteDetail);
        }

        void AddChip(Button button, bool useLabel = false)
        {
            if (Kit.Touch)
            {
                // The brass key stays at print size within a full finger-height button.
                var key = Kit.Label(button.text, 14, button.style.color.value, Fonts.BodyBold);
                key.AddToClassList("aw-chip");
                key.style.paddingLeft = key.style.paddingRight = Kit.Compact ? 8 : 10;
                key.style.paddingTop = 4;
                key.style.paddingBottom = 7;
                key.style.minHeight = 32;
                key.EnableInClassList("aw-on", button.ClassListContains("aw-on"));
                button.text = "";
                button.RemoveFromClassList("aw-chip");
                button.AddToClassList("aw-site-target");
                button.Add(key);
                FitTouchTarget(button);
            }
            else if (useLabel)
            {
                var label = Kit.Label(button.text, 15, button.style.color.value, Fonts.TypeBold);
                button.text = "";
                button.Add(label);
            }
            _marginChips.Add(button);
        }

        static string ShortRegionName(string id) => id switch
        {
            "north_america" => "N. America",
            "latin_america" => "S. America",
            "middle_east" => "W. Asia",
            "south_asia" => "S. Asia",
            "east_asia" => "E. Asia",
            _ => GameData.Regions[id].Name,
        };

        static string HaltedChipText(GameState s, SiteMargin site, bool compact)
        {
            RegionState r = s.Regions[site.Region];
            string name = compact ? ShortRegionName(site.Region) : GameData.Regions[site.Region].Name;
            if (r.Site.Dormant) return $"× {name}: dormant · earn INF";
            if (site.Scattered)
            {
                int wait = Math.Max(1, r.ScatteredUntil - s.ElapsedMonths);
                return compact ? $"× {name}: dispersed {wait} mo · wait" : $"× {name}: dispersed ({wait} mo) · wait";
            }
            if (!site.Supported)
            {
                int need = Math.Max(1, site.Required - site.Followers);
                return compact ? $"× {name}: need {need} · recruit" : $"× {name}: lacks faithful (−{need} · recruit)";
            }
            return $"◆ {name} · ready";
        }

        static string SiteRemedy(GameState s, SiteMargin site)
        {
            RegionState r = s.Regions[site.Region];
            if (r.Site.Dormant) return "Raise net Influence income to resume.";
            if (site.Scattered) return $"Wait {Format.Months(Math.Max(1, r.ScatteredUntil - s.ElapsedMonths))} for dispersal to end.";
            if (!site.Supported) return $"Recruit {Format.Count(Math.Max(1, site.Required - site.Followers))} more faithful.";
            return "";
        }

        static void FitTouchTarget(Button button)
        {
            void Fit()
            {
                float side = Mathf.Ceil(45 / button.panel.scaledPixelsPerPoint);
                button.style.minHeight = button.style.minWidth = side;
            }
            button.RegisterCallback<AttachToPanelEvent>(_ => Fit());
            button.RegisterCallback<GeometryChangedEvent>(_ => Fit());
        }

        internal void ResetSelection()
        {
            _marginShown = "";
            _selectedSite = "";
        }

        internal void RefreshSites(GameState s, RiteMargin margin, RiteStatus riteStatus, string level, string haltedSummary)
        {
            bool rite = level == "rite";
            bool doomed = level == "doomed";
            bool riteHalted = rite && riteStatus.Blockers.Count > 0;
            Kit.SetVisible(_timeline, !rite);
            _timeline.Now = s.ElapsedMonths;
            _timeline.FundBy = margin.Sites.Count < Balance.RequiredSites ? GameEngine.LatestSiteStart(s) : -1;
            _timeline.Late = !margin.Fits;
            _timeline.Ready = Derived.ReadySites(s) >= Balance.RequiredSites;
            _timeline.Refresh();
            bool hideMargin = riteHalted || (Kit.Compact && rite);
            Kit.SetVisible(_marginLine, !hideMargin);
            if (Kit.Compact && _marginLine.parent != null && _marginLine.parent != this)
                Kit.SetVisible(_marginLine.parent, !hideMargin);
            string marginText = Notes.RiteMarginLine(s, margin, Kit.Compact);
            if (Kit.Compact && !rite && s.Status == "playing" && s.Progress is CthulhuProgress dreams) marginText += $" · Ward {dreams.Ward}/{Deep.WardMonths}";
            _marginLine.text = marginText;
            _marginLine.style.color = doomed || riteHalted ? Palette.DangerBright : (margin.EarliestStart >= 0 && margin.Margin <= 6 && !margin.Started) ? Palette.WarnBright : Palette.Lamp;

            int dread = (int)Math.Floor(s.Dread);
            bool hasProcession = GameEngine.HasTalent(s, "great_procession");
            int procRegions = hasProcession ? CthulhuRite.ProcessionRegions(s) : 0;
            var keyParts = new List<string>
            {
                level, margin.Started.ToString(), margin.Fits.ToString(), margin.EarliestStart.ToString(), margin.LatestStart.ToString(),
                margin.Margin.ToString(), dread.ToString(), _selectedSite, Kit.Compact.ToString(), s.Status,
                riteStatus.Progress.ToString(), riteStatus.Required.ToString(), riteStatus.Advancing.ToString(), riteHalted.ToString(), haltedSummary,
                hasProcession.ToString(), procRegions.ToString(),
            };
            for (int i = 0; i < Balance.RequiredSites; i++)
            {
                if (i < margin.Sites.Count)
                {
                    SiteMargin sm = margin.Sites[i];
                    RegionState r = s.Regions[sm.Region];
                    keyParts.Add($"{sm.Region}:{sm.MonthsLeft}:{sm.Followers}/{sm.Required}:{sm.Supported}:{sm.Scattered}:{r.Site.Dormant}:{(sm.Scattered ? r.ScatteredUntil - s.ElapsedMonths : 0)}:{GameEngine.MadnessQuickens(s, sm.Region)}:{(int)Math.Round(r.Madness, MidpointRounding.AwayFromZero)}:{GameEngine.ThreatGraceLeft(s, sm.Region)}");
                }
                else keyParts.Add("empty");
            }
            string key = string.Join("|", keyParts);
            if (key == _marginShown && _marginChips.childCount > 0) return;
            _marginShown = key;

            var focused = panel?.focusController.focusedElement as Button;
            Button restore = null;
            _marginChips.Clear();
            var shownRegions = new HashSet<string>();
            // Preparation can reorder the list each month. Pin the region, not its rank.
            int selectedSlot = -1;
            for (int slot = 0; slot < Balance.RequiredSites; slot++)
            {
                string siteId = slot < margin.Sites.Count ? margin.Sites[slot].Region : $"empty-{slot}";
                if (_selectedSite == siteId) selectedSlot = slot;
                Action toggleSlot = () =>
                {
                    _sfx?.Play("tab");
                    _selectedSite = _selectedSite == siteId ? "" : siteId;
                    _refresh();
                };
                var chip = new Button(toggleSlot) { focusable = true, name = "rite-site-" + slot };
                chip.style.fontSize = Kit.Compact ? 16 : 15;
                if (Kit.Compact) Fonts.Apply(chip, Fonts.BodyBold);
                chip.style.minHeight = Kit.Touch ? 32 : 30;
                chip.userData = toggleSlot;
                chip.AddToClassList("aw-chip");
                chip.EnableInClassList("aw-on", selectedSlot == slot);
                if (slot < margin.Sites.Count)
                {
                    SiteMargin site = margin.Sites[slot];
                    shownRegions.Add(site.Region);
                    RegionState r = s.Regions[site.Region];
                    chip.text = riteHalted ? HaltedChipText(s, site, Kit.Compact) : Notes.SiteChipText(s, site, Kit.Compact);
                    string remedy = SiteRemedy(s, site);
                    chip.tooltip = Notes.SiteMarginDetail(s, site)
                        + (remedy != "" ? " " + remedy : "")
                        + (Kit.Touch ? "" : "\nClick to pin detail.");
                    Color chipColor = r.Site.Dormant || site.Scattered || !site.Supported ? Palette.DangerBright : site.MonthsLeft == 0 ? Palette.CultBright : Palette.OmenBright;
                    chip.style.color = chipColor;
                }
                else
                {
                    chip.text = slot == margin.Sites.Count
                        ? $"Next · {s.God.Actions["prepare"].Influence} INF · {GameEngine.SiteDreadCost(s)} DREAD"
                        : Kit.Compact ? $"○ Altar {slot + 1}" : $"○ Altar {slot + 1} · unfunded";
                    chip.tooltip = Notes.UnfundedSiteDetail(slot + 1, s);
                    chip.style.color = Palette.LampDim;
                }
                chip.AddToClassList("site-" + siteId);
                if (focused?.ClassListContains("site-" + siteId) == true) restore = chip;
                AddChip(chip, useLabel: riteHalted);
            }
            if (riteHalted && riteStatus.Blockers != null)
            {
                foreach (RiteBlocker blocker in riteStatus.Blockers)
                {
                    if (shownRegions.Contains(blocker.Region)) continue;
                    string target = blocker.Region;
                    Action openBlocker = () => _open(target);
                    var bChip = new Button(openBlocker) { focusable = true, name = "rite-blocker-" + blocker.Region };
                    bChip.userData = openBlocker;
                    bChip.AddToClassList("aw-chip");
                    if (Kit.Compact)
                    {
                        Fonts.Apply(bChip, Fonts.BodyBold);
                        bChip.style.fontSize = 16;
                    }
                    string bName = Kit.Compact ? ShortRegionName(blocker.Region) : GameData.Regions[blocker.Region].Name;
                    bChip.text = $"× {bName}: {Notes.RiteBlockerReason(blocker.Reason)} · fund another";
                    bChip.tooltip = $"Halting the final rite ({Notes.RiteBlockerReason(blocker.Reason)}). Fund another altar to resume. Click to open case file.";
                    bChip.style.color = Palette.DangerBright;
                    if (focused?.name == bChip.name) restore = bChip;
                    AddChip(bChip, useLabel: true);
                }
            }
            Terms.Q("rite-margin-procession")?.RemoveFromHierarchy();
            Kit.SetVisible(_dreadBadge, !margin.Started);
            Kit.SetVisible(_dreadGauge, !margin.Started);
            if (!margin.Started)
            {
                bool enoughDread = dread >= Balance.FinalDread;
                Color dreadColor = enoughDread ? Palette.CultBright : (s.Status == "alignment" || level == "tight" || doomed) ? Palette.WarnBright : Palette.OmenBright;
                _dreadBadge.text = Kit.Compact ? $"DREAD {dread}/{Balance.FinalDread}" : $"RITE · {dread}/{Balance.FinalDread} DREAD";
                _dreadBadge.style.color = dreadColor;
                _dreadBadge.tooltip = enoughDread
                    ? $"You have enough Dread for the final rite. Keep {Balance.FinalDread} for the alignment."
                    : $"The final rite costs {Balance.FinalDread} Dread. Gather {Balance.FinalDread - dread} more.";
                _dreadGauge.Set(dread, Balance.FinalDread, dreadColor);
                if (hasProcession)
                {
                    bool procMet = procRegions >= Balance.ProcessionPublicRegions;
                    Color procColor = procMet ? Palette.CultBright : Palette.WarnBright;
                    string procText = procMet
                        ? $"PROCESSION {procRegions}/{Balance.ProcessionPublicRegions} · {Balance.ProcessionRiteMonths} mo"
                        : $"PROCESSION {procRegions}/{Balance.ProcessionPublicRegions}";
                    var procBadge = Kit.Label(procText, 15, procColor, Fonts.TypeBold);
                    procBadge.name = "rite-margin-procession";
                    procBadge.pickingMode = PickingMode.Position;
                    procBadge.tooltip = Prose.TalentYield(s, "great_procession");
                    if (Kit.Compact) _marginChips.Add(procBadge);
                    else Terms.Add(procBadge);
                }
            }

            _siteDetail.Clear();
            bool showDetail = selectedSlot >= 0;
            if (!showDetail) _selectedSite = "";
            Kit.SetVisible(_siteDetail, showDetail);
            if (showDetail)
            {
                if (selectedSlot < margin.Sites.Count)
                {
                    SiteMargin site = margin.Sites[selectedSlot];
                    string remedy = SiteRemedy(s, site);
                    string detailCopy = Notes.SiteMarginDetail(s, site) + (remedy != "" ? " " + remedy : "");
                    Label detail = Kit.Body(detailCopy, 14, Palette.Lamp, Kit.Compact ? Fonts.Body : Fonts.Italic);
                    detail.style.flexGrow = 1;
                    detail.style.flexShrink = 1;
                    _siteDetail.Add(detail);
                    string targetRegion = site.Region;
                    Action openFile = () => _open(targetRegion);
                    Button open = Kit.Link("OPEN RITES", openFile);
                    open.name = "open-rites";
                    open.focusable = true;
                    if (Kit.Touch) FitTouchTarget(open);
                    if (focused?.name == open.name) restore = open;
                    open.userData = openFile;
                    open.style.color = Palette.CultBright;
                    open.style.flexShrink = 0;
                    _siteDetail.Add(open);
                }
                else
                {
                    Label detail = Kit.Body(Notes.UnfundedSiteDetail(selectedSlot + 1, s), 14, Palette.Lamp);
                    detail.style.flexGrow = 1;
                    detail.style.flexShrink = 1;
                    _siteDetail.Add(detail);
                }
            }
            restore?.Focus();
        }
    }
}
