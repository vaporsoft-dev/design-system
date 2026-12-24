using System;
using System.Collections.Generic;

namespace Vaporsoft;

/// <summary>What became of a value.</summary>
public enum Change
{
    /// <summary>It is the same.</summary>
    Same,
    /// <summary>It is another one.</summary>
    Changed,
    /// <summary>It is new.</summary>
    Added,
    /// <summary>It is gone.</summary>
    Removed,
}

/// <summary>A value before and after.</summary>
/// <param name="Name">Its name.</param>
/// <param name="Before">What it was, or null when it is new.</param>
/// <param name="After">What it is, or null when it is gone.</param>
/// <param name="Change">What became of it.</param>
public sealed record Compared(string Name, string? Before, string? After, Change Change)
{
    /// <summary>The sign for it, as in a diff.</summary>
    public string Sign => Change switch { Change.Added => "+", Change.Removed => "−", Change.Changed => "~", _ => "" };

    /// <summary>It is new.</summary>
    public bool IsAdded => Change == Change.Added;
    /// <summary>It is gone.</summary>
    public bool IsRemoved => Change == Change.Removed;
    /// <summary>It is another one.</summary>
    public bool IsChanged => Change == Change.Changed;

    /// <summary>What a screen reader says.</summary>
    public string Spoken => Change switch
    {
        Change.Added => $"{Name}: new, {After}",
        Change.Removed => $"{Name}: gone, was {Before}",
        Change.Changed => $"{Name}: {After}, was {Before}",
        _ => $"{Name}: {After}, the same",
    };

    /// <summary>
    /// Puts two lists of names and values together, whatever their order. The rows go by the second list, and what is
    /// gone stands after the row that it followed. Values with the same name are taken one after the other.
    /// </summary>
    internal static List<Compared> Of(IEnumerable<(string Name, string Value)> before, IEnumerable<(string Name, string Value)> after)
    {
        List<(string Name, string Value)> old = [.. before];
        var open = new Dictionary<string, Queue<int>>();
        for (var i = 0; i < old.Count; i++) (open.TryGetValue(old[i].Name, out var q) ? q : open[old[i].Name] = new()).Enqueue(i);

        var rows = new List<(Compared Row, int Old)>();
        foreach (var (name, value) in after)
        {
            var at = open.TryGetValue(name, out var q) && q.Count > 0 ? q.Dequeue() : -1;
            rows.Add((at < 0 ? new(name, null, value, Change.Added) : new(name, old[at].Value, value, old[at].Value == value ? Change.Same : Change.Changed), at));
        }

        // What is gone, by the one before it in the old list. The first ones stand at the top.
        var kept = new HashSet<int>();
        foreach (var r in rows) if (r.Old >= 0) kept.Add(r.Old);
        var gone = new Dictionary<int, List<Compared>>();
        var last = -1;
        for (var i = 0; i < old.Count; i++)
        {
            if (kept.Contains(i)) { last = i; continue; }
            (gone.TryGetValue(last, out var list) ? list : gone[last] = []).Add(new(old[i].Name, old[i].Value, null, Change.Removed));
        }
        List<Compared> all = [.. gone.GetValueOrDefault(-1) ?? []];
        foreach (var (row, from) in rows)
        {
            all.Add(row);
            if (from >= 0 && gone.TryGetValue(from, out var list)) all.AddRange(list);
        }
        return all;
    }
}
