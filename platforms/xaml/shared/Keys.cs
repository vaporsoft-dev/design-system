// What KeyCaps and SearchField read from a shortcut written as text, for every platform alike.
#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Vaporsoft
{
    /// <summary>One key of a shortcut, or a small word between two keys.</summary>
    /// <param name="Spoken">What a screen reader says.</param>
    /// <param name="Text">The text on the key, or after its icons. null for icons alone.</param>
    /// <param name="Icons">The icons on the key.</param>
    /// <param name="IsWord">A word such as "or", drawn without a key around it.</param>
    internal sealed record KeyPart(string Spoken, string? Text, string[] Icons, bool IsWord = false);

    /// <summary>Reads "Ctrl Shift Z", "Ctrl+K", "Alt ↑↓", "⌘N" or "Middle drag".</summary>
    internal static class KeyParts
    {
        static readonly bool Mac = OperatingSystem.IsMacOS();

        // The icon of a key, and how it is spoken when it is written as a sign.
        static readonly Dictionary<string, (string Icon, string? Spoken)> Keys = new(StringComparer.OrdinalIgnoreCase)
        {
            ["↑"] = ("arrow-up", "Up"), ["↓"] = ("arrow-down", "Down"), ["←"] = ("arrow-left", "Left"), ["→"] = ("arrow-right", "Right"),
            ["Up"] = ("arrow-up", null), ["Down"] = ("arrow-down", null), ["Left"] = ("arrow-left", null), ["Right"] = ("arrow-right", null),
            ["Enter"] = ("key-return", null), ["Return"] = ("key-return", null), ["↵"] = ("key-return", "Enter"),
            ["Backspace"] = ("key-backspace", null), ["Tab"] = ("key-tab", null), ["Space"] = ("key-space", null),
            ["Shift"] = ("key-shift", null), ["⇧"] = ("key-shift", "Shift"),
            ["⌘"] = ("key-command", "Command"), ["⌥"] = ("key-option", "Option"),
            ["Wheel"] = ("mouse-scroll", null), ["Wheel up"] = ("mouse-scroll-up", null), ["Wheel down"] = ("mouse-scroll-down", null),
            ["Mouse4"] = ("mouse-back", "Mouse back button"), ["Mouse5"] = ("mouse-forward", "Mouse forward button"),
        };

        static readonly Dictionary<string, string> Buttons = new(StringComparer.OrdinalIgnoreCase) { ["Left"] = "mouse-left", ["Right"] = "mouse-right", ["Middle"] = "mouse-middle" };
        static readonly string[] Gestures = ["click", "drag", "button"], Words = ["or", "then", "and"];

        public static IReadOnlyList<KeyPart> Read(string? text)
        {
            var words = (text ?? "").Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries).SelectMany(Split).ToArray();
            var parts = new List<KeyPart>();
            for (var i = 0; i < words.Length; i++)
            {
                var two = i + 1 < words.Length ? words[i] + " " + words[i + 1] : "";
                if (i + 1 < words.Length && Buttons.TryGetValue(words[i], out var button) && Is(words[i + 1], Gestures))
                    parts.Add(new(two, Is(words[++i], "button") ? null : words[i].ToLowerInvariant(), [button]));
                else if (Keys.ContainsKey(two)) { parts.Add(Key(two)); i++; }
                else if (Is(words[i], Words)) parts.Add(new(words[i], words[i], [], true));
                // "Right or Middle drag": the first one is a button of the mouse too.
                else if (i + 3 < words.Length && Buttons.TryGetValue(words[i], out button) && Is(words[i + 1], Words) && Buttons.ContainsKey(words[i + 2]) && Is(words[i + 3], Gestures))
                    parts.Add(new(words[i], null, [button]));
                else parts.Add(Key(words[i]));
            }
            return parts;
        }

        static bool Is(string word, params string[] any) => any.Contains(word, StringComparer.OrdinalIgnoreCase);

        static KeyPart Key(string word)
        {
            if (Is(word, "Middle", "Mouse3")) return new("Middle button", null, ["mouse-middle"]);
            if (Is(word, "Drag")) return new(word, "drag", ["mouse-left"]);
            if (Is(word, "Click")) return new(word, "click", ["mouse-left"]);
            if (Is(word, "Double-click")) return new(word, "×2", ["mouse-left"]);
            if (word.All(c => "↑↓←→".Contains(c))) // several arrows closed up are one key
                return new(string.Join(' ', word.Select(c => Keys[c.ToString()].Spoken)), null, [.. word.Select(c => Keys[c.ToString()].Icon)]);
            return Keys.TryGetValue(word, out var key) ? new(key.Spoken ?? word, null, [key.Icon]) : new(word == "⌃" ? "Control" : word, word, []);
        }

        // "Ctrl+Shift+Z" and "⌘⇧Z" are several keys, "+" and "Ctrl++" end in the key +. "Mod" is Ctrl, and ⌘ on a Mac.
        static IEnumerable<string> Split(string word)
        {
            while (word.Length > 1)
            {
                var plus = word.IndexOf('+', 1);
                if ("⌘⌥⇧⌃".Contains(word[0])) { yield return word[..1]; word = word[1..].TrimStart('+') is { Length: > 0 } rest ? rest : "+"; }
                else if (plus > 0 && plus < word.Length - 1) { yield return Name(word[..plus]); word = word[(plus + 1)..]; }
                else break;
            }
            yield return Name(word);
        }

        static string Name(string word) => !Is(word, "Mod") ? word : Mac ? "⌘" : "Ctrl";

        /// <summary>The shortcut in words, for a screen reader.</summary>
        public static string Spoken(string? text) => string.Join(' ', Read(text).Select(p => p.Spoken));

        /// <summary>Whether keys that were pressed are the shortcut.</summary>
        /// <param name="shortcut">Such as "Mod K" or "/".</param>
        /// <param name="key">The name of the key: K, F3, D1.</param>
        /// <param name="symbol">What the key types: k, /.</param>
        /// <param name="ctrl">Whether Ctrl was down.</param>
        /// <param name="shift">Whether Shift was down.</param>
        /// <param name="alt">Whether Alt was down.</param>
        /// <param name="command">Whether ⌘ was down.</param>
        public static bool Matches(string? shortcut, string key, string? symbol, bool ctrl, bool shift, bool alt, bool command)
        {
            var names = Read(shortcut).Select(p => p.Spoken).ToArray();
            if (names.Length == 0) return false;
            bool Has(params string[] any) => names[..^1].Any(n => Is(n, any));
            var last = names[^1];
            // A sign such as ? needs Shift on some keyboards and not on others.
            var sign = last.Length == 1 && !char.IsLetterOrDigit(last[0]);
            return Has("Ctrl", "Control") == ctrl && Has("Alt", "Option") == alt && Has("Command") == command && (sign || Has("Shift") == shift)
                && (Is(last, key) || (last.Length == 1 && (last == symbol || (char.IsDigit(last[0]) && key == "D" + last))));
        }

        /// <summary>Whether the shortcut would also be a letter typed into a field.</summary>
        public static bool Types(string? shortcut) => Read(shortcut) is [.., var last] all && last.Spoken.Length == 1 && all.All(p => p == last || Is(p.Spoken, "Shift"));
    }
}
