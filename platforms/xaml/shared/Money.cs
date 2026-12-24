using System;
using System.Collections.Generic;
using System.Globalization;

namespace Vaporsoft;

/// <summary>Reads and writes the amounts of a tip. The same for every platform.</summary>
static class Money
{
    /// <summary>The amount in a text, with at most two decimals and within the limits, or null. A comma works as well as a point.</summary>
    internal static decimal? Read(string? text, decimal least, decimal most)
    {
        text = text?.Trim().Replace(',', '.') ?? "";
        return decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount) && Fits(amount, least, most) ? amount : null;
    }

    /// <summary>Whether an amount can be paid.</summary>
    internal static bool Fits(decimal amount, decimal least, decimal most) => amount > 0 && amount >= least && amount <= most && amount == Math.Round(amount, 2);

    /// <summary>The amounts in a list such as "2 4 8 16".</summary>
    internal static List<decimal> List(string? text)
    {
        var all = new List<decimal>();
        foreach (var part in (text ?? "").Split([' ', ',', ';'], StringSplitOptions.RemoveEmptyEntries))
            if (decimal.TryParse(part, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount) && amount > 0 && !all.Contains(amount)) all.Add(amount);
        return all;
    }

    /// <summary>An amount as people read it: whole without decimals, others with two.</summary>
    internal static string Write(decimal amount, string? format) => string.Format(CultureInfo.CurrentCulture, string.IsNullOrEmpty(format) ? "{0}" : format, amount.ToString(amount == Math.Truncate(amount) ? "N0" : "N2", CultureInfo.CurrentCulture));
}
