using UnityEngine;
using UnityEngine.UIElements;
using MeasureMode = UnityEngine.UIElements.VisualElement.MeasureMode;
using PointerType = UnityEngine.UIElements.PointerType;

namespace Awakening.UI
{
    /// <summary>
    /// Runtime tooltips. UI Toolkit shows an element's <c>tooltip</c> only in the Editor, so this
    /// watches both pointer hover and keyboard focus over a root and shows the nearest ancestor's
    /// tooltip on paper after a short pause, always positioned clear of the control itself.
    /// </summary>
    public sealed class Tooltips
    {
        const long DelayMs = 500;
        const float ControlGap = 8f;
        readonly VisualElement _root;
        readonly Label _tip;
        VisualElement _owner;
        Vector2 _pointer;
        bool _fromFocus;
        bool _pinned;
        int _pressFrame = -10;
        IVisualElementScheduledItem _pending;

        public Tooltips(VisualElement root)
        {
            _root = root;
            _tip = new Label { pickingMode = PickingMode.Ignore, name = "tooltip" };
            _tip.AddToClassList("aw-tooltip");
            Fonts.Apply(_tip, Fonts.Body);
            _tip.style.display = DisplayStyle.None;
            root.Add(_tip);
            root.RegisterCallback<PointerMoveEvent>(OnMove, TrickleDown.TrickleDown);
            root.RegisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            root.RegisterCallback<PointerLeaveEvent>(_ => { if (!_fromFocus) Hide(); });
            root.RegisterCallback<FocusInEvent>(OnFocusIn, TrickleDown.TrickleDown);
            root.RegisterCallback<FocusOutEvent>(OnFocusOut, TrickleDown.TrickleDown);
            root.RegisterCallback<KeyDownEvent>(e =>
            {
                if (e.keyCode == KeyCode.Escape) Hide();
            }, TrickleDown.TrickleDown);
        }

        void OnPointerDown(PointerDownEvent e)
        {
            _pressFrame = Time.frameCount;
            VisualElement tap = FindTap(e.target as VisualElement);
            if (tap != null)
            {
                Toggle(tap);
                return;
            }
            Hide();
        }

        /// <summary>Shows or hides an element's tooltip immediately, for touch taps and keyboard activation.</summary>
        public void Toggle(VisualElement owner)
        {
            if (owner == null || string.IsNullOrEmpty(owner.tooltip)) return;
            if (_owner == owner && _tip.style.display == DisplayStyle.Flex)
            {
                Hide();
                return;
            }
            Hide();
            _owner = owner;
            _fromFocus = true;
            _pinned = true;
            Show();
        }

        void OnMove(PointerMoveEvent e)
        {
            if (e.pointerType == PointerType.touch) return;
            _pointer = e.position;
            VisualElement owner = Find(e.target as VisualElement);
            if (_pinned && (owner == null || owner == _owner)) return;
            if (owner == _owner && !_fromFocus)
            {
                if (_tip.style.display == DisplayStyle.Flex) Position();
                return;
            }
            if (owner == null && _fromFocus) return;
            Hide();
            _owner = owner;
            _fromFocus = false;
            if (owner == null) return;
            _pending = _root.schedule.Execute(Show).StartingIn(DelayMs);
        }

        void OnFocusIn(FocusInEvent e)
        {
            // Screenshots and layout checks auto-focus controls; never cover them with a delayed tip.
            if (Kit.Posed) return;
            // A press focuses its control too: that is not someone walking the screen with the keyboard.
            if (Time.frameCount - _pressFrame <= 1) return;
            var target = e.target as VisualElement;
            if (target == null || target is TextField || target.GetFirstAncestorOfType<TextField>() != null)
            {
                if (_fromFocus) Hide();
                return;
            }
            VisualElement owner = Find(target);
            if (owner == _owner && _fromFocus)
            {
                if (_tip.style.display == DisplayStyle.Flex) Position();
                return;
            }
            Hide();
            _owner = owner;
            _fromFocus = owner != null;
            if (owner == null) return;
            _pending = _root.schedule.Execute(Show).StartingIn(DelayMs);
        }

        void OnFocusOut(FocusOutEvent e)
        {
            if (_fromFocus) Hide();
        }

        static VisualElement Find(VisualElement element)
        {
            for (VisualElement at = element; at != null; at = at.parent)
                if (!string.IsNullOrEmpty(at.tooltip)) return at;
            return null;
        }

        static VisualElement FindTap(VisualElement element)
        {
            for (VisualElement at = element; at != null; at = at.parent)
                if (at.ClassListContains("aw-tip-tap") && !string.IsNullOrEmpty(at.tooltip)) return at;
            return null;
        }

        void Show()
        {
            if (_owner == null || _owner.panel == null || string.IsNullOrEmpty(_owner.tooltip)) return;
            if (_owner.resolvedStyle.display == DisplayStyle.None || _owner.resolvedStyle.visibility != Visibility.Visible) return;
            _tip.text = _owner.tooltip;
            _tip.style.display = DisplayStyle.Flex;
            _tip.BringToFront();
            Position();
        }

        void Position()
        {
            Rect area = _root.contentRect;
            if (area.width <= 0 || area.height <= 0) return;
            float maxTextWidth = Mathf.Max(80f, Mathf.Min(360f, area.width - 16f) - 24f);
            Vector2 size = _tip.MeasureTextSize(_tip.text, maxTextWidth, MeasureMode.AtMost, 0, MeasureMode.Undefined) + new Vector2(26, 20);
            Rect anchor = AnchorRect(_owner);

            bool Fits(Rect candidate) =>
                candidate.xMin >= 4f && candidate.yMin >= 4f
                && candidate.xMax <= area.width - 4f && candidate.yMax <= area.height - 4f
                && !candidate.Overlaps(anchor);

            if (!_fromFocus)
            {
                Vector2 local = _root.WorldToLocal(_pointer);
                float px = Mathf.Clamp(local.x + 14f, 4f, Mathf.Max(4f, area.width - size.x - 4f));
                Rect belowPtr = new Rect(px, local.y + 22f, size.x, size.y);
                if (Fits(belowPtr)) { Place(belowPtr); return; }
                Rect abovePtr = new Rect(px, local.y - size.y - 8f, size.x, size.y);
                if (Fits(abovePtr)) { Place(abovePtr); return; }
            }

            // Place adjacent to the control without covering it: below, above, left, right.
            float clampedX = Mathf.Clamp(anchor.xMin, 4f, Mathf.Max(4f, area.width - size.x - 4f));
            float clampedY = Mathf.Clamp(anchor.yMin, 4f, Mathf.Max(4f, area.height - size.y - 4f));
            var candidates = new[]
            {
                new Rect(clampedX, anchor.yMax + ControlGap, size.x, size.y),
                new Rect(clampedX, anchor.yMin - size.y - ControlGap, size.x, size.y),
                new Rect(anchor.xMin - size.x - ControlGap, clampedY, size.x, size.y),
                new Rect(anchor.xMax + ControlGap, clampedY, size.x, size.y),
            };
            foreach (Rect candidate in candidates)
            {
                if (Fits(candidate)) { Place(candidate); return; }
            }

            // Fallback when the control fills most of the screen: pick the side with the most room.
            float belowRoom = area.height - anchor.yMax;
            float aboveRoom = anchor.yMin;
            float y = belowRoom >= aboveRoom
                ? Mathf.Clamp(anchor.yMax + ControlGap, 4f, Mathf.Max(4f, area.height - size.y - 4f))
                : Mathf.Clamp(anchor.yMin - size.y - ControlGap, 4f, Mathf.Max(4f, area.height - size.y - 4f));
            Place(new Rect(clampedX, y, size.x, size.y));
        }

        Rect AnchorRect(VisualElement element)
        {
            if (element == null || element.panel == null) return Rect.zero;
            Rect world = element.worldBound;
            if (float.IsNaN(world.x) || float.IsNaN(world.y) || world.width <= 0 || world.height <= 0) return Rect.zero;
            Vector2 min = _root.WorldToLocal(world.min);
            Vector2 max = _root.WorldToLocal(world.max);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        void Place(Rect rect)
        {
            _tip.style.left = rect.x;
            _tip.style.top = rect.y;
        }

        public void Hide()
        {
            _pending?.Pause();
            _pending = null;
            _owner = null;
            _fromFocus = false;
            _pinned = false;
            _tip.style.display = DisplayStyle.None;
        }
    }
}
