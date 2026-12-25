using System;
using System.Collections.Generic;
using System.Text;
using RTLTMPro;
using TMPro;
using UnityEngine;

namespace EscapeWay.Presentation
{
    internal static class GameLanguage
    {
        private const string Preference = "english";
        private static readonly Dictionary<char, List<string>> Starts = new Dictionary<char, List<string>>();
        private static readonly Dictionary<string, string> English = new Dictionary<string, string>();
        private static readonly Dictionary<string, string> Recent = new Dictionary<string, string>();
        public static bool IsEnglish { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize() => Apply(PlayerPrefs.GetInt(Preference, 0) == 1);

        public static void Choose(bool english)
        {
            Apply(english);
            PlayerPrefs.SetInt(Preference, english ? 1 : 0);
            PlayerPrefs.Save();
            foreach (var label in Resources.FindObjectsOfTypeAll<RTLTextMeshPro>())
                if (label.gameObject.scene.IsValid())
                {
                    if (label.alignment == TextAlignmentOptions.Left || label.alignment == TextAlignmentOptions.Right)
                        label.alignment = ReadingEdge;
                    if (label.alignment == TextAlignmentOptions.MidlineLeft || label.alignment == TextAlignmentOptions.MidlineRight)
                        label.alignment = ReadingMidline;
                    label.UpdateText();
                }
        }

        public static TextAlignmentOptions ReadingEdge => IsEnglish ? TextAlignmentOptions.Left : TextAlignmentOptions.Right;
        public static TextAlignmentOptions ReadingMidline => IsEnglish ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.MidlineRight;

        private static void Apply(bool english)
        {
            if (english && English.Count == 0)
            {
                foreach (var line in Resources.Load<TextAsset>("English").text.Split('\n'))
                {
                    var pair = line.TrimEnd('\r').Split('\t');
                    if (pair.Length != 2 || pair[0].Length == 0) continue;
                    string key = pair[0];
                    English.Add(key, pair[1]);
                    if (!Starts.TryGetValue(key[0], out var list)) Starts.Add(key[0], list = new List<string>());
                    list.Add(key);
                }
                foreach (var list in Starts.Values) list.Sort((a, b) => b.Length.CompareTo(a.Length));
            }
            IsEnglish = english;
            RTLTextMeshPro.ResolveText = english ? Translate : (Func<string, string>)null;
        }

        // HUD values combine phrases, changing numbers, names and line breaks.
        // Match whole phrases first so short labels cannot split a longer translation.
        private static string Translate(string source)
        {
            if (source.Length == 0) return source;
            if (English.TryGetValue(source, out string value) || Recent.TryGetValue(source, out value)) return value;
            var result = new StringBuilder(source.Length);
            for (int i = 0; i < source.Length;)
            {
                char c = source[i];
                string found = null;
                if ((i == 0 || !char.IsLetter(source[i - 1])) && Starts.TryGetValue(c, out var choices))
                    foreach (string key in choices)
                    {
                        int end = i + key.Length;
                        if (end > source.Length || end < source.Length && char.IsLetter(source[end])) continue;
                        if (string.CompareOrdinal(source, i, key, 0, key.Length) != 0) continue;
                        found = key;
                        break;
                    }
                if (found != null)
                {
                    result.Append(English[found]);
                    i += found.Length;
                    continue;
                }
                if (c >= '۰' && c <= '۹') c = (char)('0' + c - '۰');
                result.Append(c == '،' ? ',' : c == '٪' ? '%' : c == '؟' ? '?' : c);
                i++;
            }
            if (Recent.Count >= 512) Recent.Clear();
            return Recent[source] = result.ToString();
        }
    }
}
