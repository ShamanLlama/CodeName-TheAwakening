using System;
using System.Collections.Generic;
using System.Linq;

namespace Awakening.Core.Json
{
    internal static class JsonFields
    {
        internal static Dictionary<string, object> Record(object value) => value as Dictionary<string, object>;
        internal static object Get(Dictionary<string, object> value, string key) => value != null && value.TryGetValue(key, out var entry) ? entry : null;
        internal static double N(object value) => Convert.ToDouble(value, System.Globalization.CultureInfo.InvariantCulture);
        internal static bool Number(object value, double maximum = 9007199254740991.0)
        {
            if (!(value is double || value is int || value is uint || value is long)) return false;
            double n = N(value);
            return !double.IsNaN(n) && !double.IsInfinity(n) && n >= 0 && n <= maximum;
        }
        internal static bool Integer(object value, double maximum = int.MaxValue) => Number(value, maximum) && N(value) == Math.Floor(N(value));
        internal static bool OneOf(object value, string[] choices) => value is string s && choices.Contains(s);
    }
}
