using System.Text.RegularExpressions;

namespace VoicePrompt.Infrastructure.Config;

public static class SimpleTomlParser
{
    public static Dictionary<string, Dictionary<string, string>> Parse(string text)
    {
        var result = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        var currentSection = "_root";
        result[currentSection] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var rawLine in text.Split(new[] { '\r', '\n' }, StringSplitOptions.None))
        {
            var line = rawLine.Split('#')[0].Trim();
            if (string.IsNullOrEmpty(line)) continue;

            if (line.StartsWith('[') && line.EndsWith(']'))
            {
                currentSection = line[1..^1].Trim();
                if (!result.ContainsKey(currentSection))
                    result[currentSection] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                continue;
            }

            var eqIdx = line.IndexOf('=');
            if (eqIdx > 0)
            {
                var key = line[..eqIdx].Trim();
                var value = line[(eqIdx + 1)..].Trim();

                value = StripQuotes(value);

                result[currentSection][key] = value;
            }
        }

        return result;
    }

    private static string StripQuotes(string value)
    {
        if (value.Length >= 2 && value.StartsWith('"') && value.EndsWith('"'))
            return value[1..^1];
        return value;
    }

    public static string? GetString(this Dictionary<string, Dictionary<string, string>> dict, string section, string key, string? defaultValue = null)
    {
        if (dict.TryGetValue(section, out var sec) && sec.TryGetValue(key, out var val))
            return val;
        return defaultValue;
    }

    public static int GetInt(this Dictionary<string, Dictionary<string, string>> dict, string section, string key, int defaultValue)
    {
        var s = dict.GetString(section, key);
        return int.TryParse(s, out var v) ? v : defaultValue;
    }

    public static double GetDouble(this Dictionary<string, Dictionary<string, string>> dict, string section, string key, double defaultValue)
    {
        var s = dict.GetString(section, key);
        return double.TryParse(s, out var v) ? v : defaultValue;
    }

    public static bool GetBool(this Dictionary<string, Dictionary<string, string>> dict, string section, string key, bool defaultValue)
    {
        var s = dict.GetString(section, key);
        if (bool.TryParse(s, out var v)) return v;
        if (s == "1" || s?.ToLower() == "true" || s?.ToLower() == "yes") return true;
        if (s == "0" || s?.ToLower() == "false" || s?.ToLower() == "no") return false;
        return defaultValue;
    }
}
