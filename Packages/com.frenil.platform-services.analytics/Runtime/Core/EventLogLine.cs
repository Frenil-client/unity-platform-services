using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Frenil.PlatformServices.Analytics
{
    /// <summary>
    /// local-log 제공사가 파일에 쓰는 한 줄(JSON Lines). 분석 SDK가 없는 플랫폼(Steam)에서 이벤트를 남겨
    /// 나중에 모으거나 눈으로 확인한다. 파라미터 순서는 이름순으로 고정해 같은 이벤트는 같은 줄이 된다.
    /// </summary>
    public static class EventLogLine
    {
        public static string Format(DateTime utc, string userId, string eventName, IReadOnlyDictionary<string, object> parameters)
        {
            var builder = new StringBuilder(128);
            builder.Append("{\"time\":");
            AppendString(builder, utc.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture));
            builder.Append(",\"user\":");
            if (userId == null) builder.Append("null");
            else AppendString(builder, userId);
            builder.Append(",\"event\":");
            AppendString(builder, eventName ?? string.Empty);
            builder.Append(",\"params\":{");

            if (parameters != null && parameters.Count > 0)
            {
                var keys = new List<string>(parameters.Keys);
                keys.Sort(StringComparer.Ordinal);
                for (var i = 0; i < keys.Count; i++)
                {
                    if (i > 0) builder.Append(',');
                    AppendString(builder, keys[i]);
                    builder.Append(':');
                    AppendValue(builder, parameters[keys[i]]);
                }
            }

            builder.Append("}}");
            return builder.ToString();
        }

        private static void AppendValue(StringBuilder builder, object value)
        {
            switch (value)
            {
                case null:
                    builder.Append("null");
                    break;
                case bool b:
                    builder.Append(b ? "true" : "false");
                    break;
                case string s:
                    AppendString(builder, s);
                    break;
                case float f:
                    // float를 double로 넓히면 41.2가 41.200000762939453이 된다. float 자체로 쓴다.
                    if (float.IsNaN(f) || float.IsInfinity(f)) builder.Append("null");
                    else builder.Append(f.ToString("R", CultureInfo.InvariantCulture));
                    break;
                case double d:
                    AppendNumber(builder, d);
                    break;
                case decimal m:
                    builder.Append(m.ToString(CultureInfo.InvariantCulture));
                    break;
                case IFormattable formattable when IsInteger(value):
                    builder.Append(formattable.ToString(null, CultureInfo.InvariantCulture));
                    break;
                default:
                    AppendString(builder, Convert.ToString(value, CultureInfo.InvariantCulture));
                    break;
            }
        }

        private static bool IsInteger(object value) =>
            value is int || value is long || value is short || value is byte || value is sbyte || value is uint || value is ulong || value is ushort;

        private static void AppendNumber(StringBuilder builder, double value)
        {
            // JSON에는 NaN, 무한대가 없다.
            if (double.IsNaN(value) || double.IsInfinity(value)) builder.Append("null");
            else builder.Append(value.ToString("R", CultureInfo.InvariantCulture));
        }

        private static void AppendString(StringBuilder builder, string value)
        {
            builder.Append('"');
            foreach (var c in value)
            {
                switch (c)
                {
                    case '"': builder.Append("\\\""); break;
                    case '\\': builder.Append("\\\\"); break;
                    case '\n': builder.Append("\\n"); break;
                    case '\r': builder.Append("\\r"); break;
                    case '\t': builder.Append("\\t"); break;
                    default:
                        if (c < 0x20) builder.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else builder.Append(c);
                        break;
                }
            }

            builder.Append('"');
        }
    }
}
