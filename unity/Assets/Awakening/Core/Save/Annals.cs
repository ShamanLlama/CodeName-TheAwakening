using System;
using System.Collections.Generic;
using System.Linq;
using Awakening.Core.Rules;
using static Awakening.Core.Json.JsonFields;

namespace Awakening.Core.Save
{
    /// <summary>
    /// Endings reached and talents carried to an ending, across every run on this device. It is a keepsake: no rule reads it.
    /// Entries are sets, so reloading a finished run never counts it twice.
    /// shortcut: Cthulhu only, key the entries by god when a second one is playable.
    /// </summary>
    public sealed class Annals
    {
        public static readonly IReadOnlyList<string> Awakenings = Array.AsReadOnly(new[] { "black_stair", "procession", "dreams", "blank_file" });
        public static readonly IReadOnlyList<string> Defeats = Array.AsReadOnly(new[] { "contained", "world_awareness", "deadline", "conceded" });
        /// <summary>Entries kept per list, so an edited save cannot grow without limit.</summary>
        const int MaxEntries = 64;

        readonly List<string> _endings, _talents;
        public Annals() : this(new List<string>(), new List<string>()) { }
        Annals(List<string> endings, List<string> talents) { _endings = endings; _talents = talents; }

        public bool HasEnding(string id) => _endings.Contains(id);
        public bool HasTalent(string id) => _talents.Contains(id);
        public int EndingCount => Awakenings.Concat(Defeats).Count(HasEnding);
        public static int EndingTotal => Awakenings.Count + Defeats.Count;
        internal bool IsEmpty => _endings.Count == 0 && _talents.Count == 0;

        /// <summary>The entry a finished Cthulhu run earns; "" while it is active or when an old save kept no cause.</summary>
        public static string EndingOf(GameState s)
        {
            if (s == null || s.God != OldGods.Cthulhu || !GameEngine.IsOver(s)) return "";
            if (s.Status == "won") return Stories.Finale(s);
            return Defeats.Contains(s.ResultCode) ? s.ResultCode : "";
        }

        internal void Record(GameState s)
        {
            string ending = EndingOf(s);
            if (ending == "") return;
            if (!HasEnding(ending)) _endings.Add(ending);
            foreach (string id in s.Talents) if (!HasTalent(id)) _talents.Add(id);
        }

        /// <summary>A damaged record is dropped entry by entry and never rejects the save. Unknown ids stay for newer versions.</summary>
        internal static Annals FromJson(object value)
        {
            List<string> Read(string key) => Get(value as Dictionary<string, object>, key) is List<object> list
                ? list.OfType<string>().Where(id => id.Length > 0 && id.Length <= 40).Distinct().Take(MaxEntries).ToList()
                : new List<string>();
            return new Annals(Read("endings"), Read("talents"));
        }
        internal Dictionary<string, object> ToJson() => new Dictionary<string, object> { ["endings"] = _endings, ["talents"] = _talents };
    }
}
