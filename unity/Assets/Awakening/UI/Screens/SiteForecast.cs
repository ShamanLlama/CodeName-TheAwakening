using System;
using System.Collections.Generic;
using Awakening.Core.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Awakening.UI
{
    internal sealed class SiteForecast : Stack
    {
        readonly Action _refresh;
        readonly Action<string> _open;
        readonly Label _marginLine, _dreadBadge;
        readonly Stack _siteDetail;
        readonly Flow _marginChips;
        readonly RiteTimeline _timeline;
        string _selectedSite = "";
        string _marginShown = "";

        internal SiteForecast(Action refresh, Action<string> open) : base(false, Kit.Compact ? 2 : 4)
        {
            _refresh = refresh;
            _open = open;
            name = "rite-margin";
            _marginLine = Kit.Body("", 17, Palette.Text, Fonts.BodyBold);
            _marginLine.name = "rite-margin-line";
            _dreadBadge = Kit.Label("", Kit.Compact ? 17 : 13, Palette.OmenBright, Fonts.TypeBold);
            _dreadBadge.name = "rite-margin-dread";
            _dreadBadge.pickingMode = PickingMode.Position;
            _dreadBadge.style.paddingLeft = _dreadBadge.style.paddingRight = Kit.Compact ? 6 : 7;
            _dreadBadge.style.paddingTop = _dreadBadge.style.paddingBottom = Kit.Touch ? 3 : 2;
            _dreadBadge.style.borderTopWidth = _dreadBadge.style.borderBottomWidth = _dreadBadge.style.borderLeftWidth = _dreadBadge.style.borderRightWidth = 1;
            _marginChips = new Flow(Kit.Compact ? 4 : 6, Kit.Compact ? 2 : 4);
            _marginChips.name = "rite-margin-sites";
            _siteDetail = Kit.HBox(8);
            _siteDetail.name = "rite-site-detail";
            _siteDetail.style.alignItems = Align.Center;
            Kit.SetVisible(_siteDetail, false);
            _timeline = new RiteTimeline();
            _timeline.name = "rite-timeline";
            _timeline.tooltip = "The celestial timetable. Verdigris: months left to raise the missing sites. Amber: sites under consecration. Violet: the alignment, when the deep may be unsealed.";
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
            else Add(_marginLine);
            Add(_marginChips);
            Add(_siteDetail);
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
            // Omit the decorative timeline on short screens to leave room for the chart.
            Kit.SetVisible(_timeline, !rite && !Kit.Compact);
            _timeline.Now = s.ElapsedMonths;
            _timeline.FundBy = margin.Sites.Count < Balance.RequiredSites ? GameEngine.LatestSiteStart(s) : -1;
            _timeline.Late = !margin.Fits;
            _timeline.MarkDirtyRepaint();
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
                riteStatus.Progress.ToString(), riteStatus.Required.ToString(), riteStatus.Advancing.ToString(), haltedSummary,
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
                    _selectedSite = _selectedSite == siteId ? "" : siteId;
                    _refresh();
                };
                var chip = new Button(toggleSlot) { focusable = false, name = "rite-site-" + slot };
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
                    chip.text = Notes.SiteChipText(s, site, Kit.Compact);
                    chip.tooltip = Notes.SiteMarginDetail(s, site) + (Kit.Touch ? "" : "\nClick to pin detail.");
                    Color chipColor = r.Site.Dormant || site.Scattered || !site.Supported ? Palette.DangerBright : site.MonthsLeft == 0 ? Palette.CultBright : Palette.OmenBright;
                    chip.style.color = chipColor;
                    chip.style.borderTopColor = chip.style.borderBottomColor = chip.style.borderLeftColor = chip.style.borderRightColor = Palette.Alpha(chipColor, 0.7f);
                }
                else
                {
                    chip.text = slot == margin.Sites.Count
                        ? $"Next · {s.God.Actions["prepare"].Influence} Inf · {GameEngine.SiteDreadCost(s)} Dread"
                        : Kit.Compact ? $"○ Site {slot + 1}" : $"○ Site {slot + 1} · unfunded";
                    chip.tooltip = Notes.UnfundedSiteDetail(slot + 1, s);
                    chip.style.color = Palette.LampDim;
                }
                _marginChips.Add(chip);
            }
            if (riteHalted && riteStatus.Blockers != null)
            {
                foreach (RiteBlocker blocker in riteStatus.Blockers)
                {
                    if (shownRegions.Contains(blocker.Region)) continue;
                    string target = blocker.Region;
                    Action openBlocker = () => _open(target);
                    var bChip = new Button(openBlocker) { focusable = false, name = "rite-blocker-" + blocker.Region };
                    bChip.userData = openBlocker;
                    bChip.AddToClassList("aw-chip");
                    if (Kit.Compact)
                    {
                        Fonts.Apply(bChip, Fonts.BodyBold);
                        bChip.style.fontSize = 16;
                    }
                    bChip.text = $"× {GameData.Regions[blocker.Region].Name} · {blocker.Reason}";
                    bChip.tooltip = $"Halting the final rite ({Notes.RiteBlockerReason(blocker.Reason)}). Click to open case file.";
                    bChip.style.color = Palette.DangerBright;
                    bChip.style.borderTopColor = bChip.style.borderBottomColor = bChip.style.borderLeftColor = bChip.style.borderRightColor = Palette.Alpha(Palette.DangerBright, 0.7f);
                    _marginChips.Add(bChip);
                }
            }
            Kit.SetVisible(_dreadBadge, !margin.Started);
            if (!margin.Started)
            {
                bool enoughDread = dread >= Balance.FinalDread;
                Color dreadColor = enoughDread ? Palette.CultBright : (s.Status == "alignment" || level == "tight" || doomed) ? Palette.WarnBright : Palette.OmenBright;
                _dreadBadge.text = Kit.Compact ? $"DREAD {dread}/{Balance.FinalDread}" : $"RITE · {dread}/{Balance.FinalDread} DREAD";
                _dreadBadge.style.color = dreadColor;
                _dreadBadge.style.borderTopColor = _dreadBadge.style.borderBottomColor = _dreadBadge.style.borderLeftColor = _dreadBadge.style.borderRightColor = Palette.Alpha(dreadColor, 0.7f);
                _dreadBadge.style.backgroundColor = Palette.Alpha(dreadColor, 0.08f);
                _dreadBadge.tooltip = enoughDread
                    ? $"You have enough Dread for the final rite. Keep {Balance.FinalDread} for the alignment."
                    : $"The final rite costs {Balance.FinalDread} Dread. Gather {Balance.FinalDread - dread} more.";
                if (!Kit.Compact) _marginChips.Add(_dreadBadge);

                if (hasProcession)
                {
                    bool procMet = procRegions >= Balance.ProcessionPublicRegions;
                    Color procColor = procMet ? Palette.CultBright : Palette.WarnBright;
                    string procText = procMet
                        ? $"PROCESSION {procRegions}/{Balance.ProcessionPublicRegions} · {Balance.ProcessionRiteMonths}m"
                        : $"PROCESSION {procRegions}/{Balance.ProcessionPublicRegions}";
                    var procBadge = Kit.Label(procText, 13, procColor, Fonts.TypeBold);
                    procBadge.name = "rite-margin-procession";
                    procBadge.pickingMode = PickingMode.Position;
                    procBadge.style.paddingLeft = procBadge.style.paddingRight = Kit.Compact ? 6 : 7;
                    procBadge.style.paddingTop = procBadge.style.paddingBottom = Kit.Touch ? 3 : 2;
                    procBadge.style.borderTopWidth = procBadge.style.borderBottomWidth = procBadge.style.borderLeftWidth = procBadge.style.borderRightWidth = 1;
                    procBadge.style.borderTopColor = procBadge.style.borderBottomColor = procBadge.style.borderLeftColor = procBadge.style.borderRightColor = Palette.Alpha(procColor, 0.7f);
                    procBadge.style.backgroundColor = Palette.Alpha(procColor, 0.08f);
                    procBadge.tooltip = Prose.TalentYield(s, "great_procession");
                    _marginChips.Add(procBadge);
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
                    Label detail = Kit.Body(Notes.SiteMarginDetail(s, site), 14, Palette.Lamp, Kit.Compact ? Fonts.Body : Fonts.Italic);
                    detail.style.flexGrow = 1;
                    detail.style.flexShrink = 1;
                    _siteDetail.Add(detail);
                    string targetRegion = site.Region;
                    Action openFile = () => _open(targetRegion);
                    Button open = Kit.Link("OPEN RITES", openFile);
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
        }
    }
}
