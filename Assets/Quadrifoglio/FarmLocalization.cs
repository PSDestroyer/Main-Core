using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Quadrifoglio
{
    internal static class FarmLocalization
    {
        static readonly Regex Space = new(@"[ \t]+",RegexOptions.CultureInvariant);
        static readonly Regex Placeholder = new(@"\{([0-9]+)\}",RegexOptions.CultureInvariant);
        static readonly Dictionary<string,string> Exact = new(StringComparer.Ordinal);
        static readonly Dictionary<string,string> Recent = new(StringComparer.Ordinal);
        static readonly List<Template> Templates = new();
        static bool loaded;

        sealed class Template
        {
            internal readonly Regex Pattern;
            internal readonly string Anchor, Value;
            internal readonly int Specificity;

            internal Template(string source,string value)
            {
                var parts=Placeholder.Split(source);
                Anchor=parts.Where((_,index)=>index%2==0).OrderByDescending(part=>part.Length).First();
                var pattern=new System.Text.StringBuilder("^");
                for (int i=0;i<parts.Length;i++)
                {
                    if (i%2==0)
                    {
                        pattern.Append(Regex.Escape(parts[i]));
                        Specificity+=parts[i].Length;
                    }
                    else pattern.Append("(?<arg").Append(parts[i]).Append(">.+?)");
                }
                Pattern=new Regex(pattern.Append('$').ToString(),RegexOptions.CultureInvariant);
                Value=value;
            }
        }

        static string Normalize(string text) => Space.Replace(text.Trim().Replace('’','\'')," ");

        static void Load()
        {
            loaded=true;
            var file=Resources.Load<TextAsset>("Quadrifoglio.ru");
            if (!file) return;
            foreach (string line in file.text.Split('\n'))
            {
                int separator=line.IndexOf('|');
                if (separator<=0 || line.StartsWith("#",StringComparison.Ordinal)) continue;
                string key=Normalize(line.Substring(0,separator).Replace("\\n","\n"));
                string value=line.Substring(separator+1).TrimEnd('\r').Replace("\\n","\n");
                if (Placeholder.IsMatch(key)) Templates.Add(new Template(key,value));
                else Exact[key]=value;
            }
            Templates.Sort((a,b)=>b.Specificity.CompareTo(a.Specificity));
        }

        internal static string Russian(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return text;
            if (!loaded) Load();
            if (Recent.TryGetValue(text,out var known)) return known;
            string key=Normalize(text);
            if (!Exact.TryGetValue(key,out var value))
            {
                foreach (var template in Templates)
                {
                    if (!key.Contains(template.Anchor,StringComparison.Ordinal)) continue;
                    var match=template.Pattern.Match(key);
                    if (!match.Success) continue;
                    value=Placeholder.Replace(template.Value,part=>
                    {
                        var group=match.Groups["arg"+part.Groups[1].Value];
                        return group.Success && group.Value.Length<key.Length?Russian(group.Value):group.Value;
                    });
                    break;
                }
            }
            if (Recent.Count>=512) Recent.Clear();
            return Recent[text]=value??text;
        }
    }
}
