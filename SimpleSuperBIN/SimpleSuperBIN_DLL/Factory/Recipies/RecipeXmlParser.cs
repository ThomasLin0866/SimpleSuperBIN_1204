using System;
using System.Collections.Generic;
using System.Globalization;
using System.Xml.Linq;

namespace SimpleSuperBIN_DLL.Factory.Recipies
{
    public class RecipeXmlParser
    {
        public static Recipe Parse(string xmlContent)
        {
            var xdoc = XDocument.Parse(xmlContent, LoadOptions.SetLineInfo);
            var root = xdoc.Root ?? throw new InvalidOperationException("Missing root <Recipe>");

            var recipe = new Recipe
            {
                Name = (string)root.Attribute("name") ?? "Unnamed",
                Version = (string)root.Attribute("version") ?? "1.0"
            };

            // Params
            var xParams = root.Element("Params");
            if (xParams != null)
            {
                foreach (var p in xParams.Elements("Param"))
                {
                    var name = (string)p.Attribute("name");
                    var value = (string)p.Attribute("value");
                    if (!string.IsNullOrWhiteSpace(name))
                        recipe.Params[name] = value ?? "";
                }
            }

            // Steps
            foreach (var s in root.Elements("Step"))
            {
                var step = new RecipeStep
                {
                    Type = (string)s.Attribute("type") ?? throw new InvalidOperationException("Step missing 'type'")
                };
                foreach (var a in s.Attributes())
                {
                    if (a.Name.LocalName == "type") continue;
                    step.Attrs[a.Name.LocalName] = a.Value;
                }
                recipe.Steps.Add(step);
            }

            return recipe;
        }
    }

    public static class RecipeParamHelper
    {
        public static string GetValueOrNull(Dictionary<string, string> dict, string key)
        {
            return dict != null && dict.TryGetValue(key, out var value) ? value : null;
        }

        public static string Expand(string raw, IReadOnlyDictionary<string, string> vars)
        {
            if (string.IsNullOrEmpty(raw)) return raw;
            // 格式：${name}
            foreach (var kv in vars)
            {
                raw = raw.Replace("${" + kv.Key + "}", kv.Value);
            }
            return raw;
        }

        public static double GetDouble(string raw, IReadOnlyDictionary<string, string> vars, double defaultValue = 0)
        {
            var s = Expand(raw, vars);
            if (double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v))
                return v;
            return defaultValue;
        }

        public static int GetInt(string raw, IReadOnlyDictionary<string, string> vars, int defaultValue = 0)
        {
            var s = Expand(raw, vars);
            if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v))
                return v;
            return defaultValue;
        }

        public static bool GetBool(string raw, IReadOnlyDictionary<string, string> vars, bool defaultValue = false)
        {
            var s = Expand(raw, vars);
            if (bool.TryParse(s, out var v)) return v;
            // 支援 "1"/"0"
            if (s == "1") return true;
            if (s == "0") return false;
            return defaultValue;
        }
    }

    public sealed class Recipe
    {
        public string Name { get; set; }
        public string Version { get; set; }
        public Dictionary<string, string> Params { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public List<RecipeStep> Steps { get; } = new List<RecipeStep>();
    }

    public sealed class RecipeStep
    {
        public string Type { get; set; }                   // e.g. "Motion.MoveTo"
        public Dictionary<string, string> Attrs { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    }

}
