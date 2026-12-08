using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace MH.RevitTools.Database.Linking
{
    /// <summary>
    /// A project number with its sub-number in a model's own name, e.g. 1800-01 in "1800-01.Tunnel Hegne.rvt", for linking the
    /// model by its name (<see cref="NameLink"/>). Only one that stands on its own counts: four digits, a dash, one or two digits,
    /// with no letter, digit or dash right before it, nor a digit and a dot or slash (23.04.2026-01), and no digit right after it,
    /// nor a dash, dot or slash and a digit, as a date (2026-04-23) or a Bauteil_ID (BT-1101-01) has. Without a sub-number
    /// ("1761_Ulm.rvt") a name says no project. Immutable.
    /// </summary>
    public sealed class NameNumber
    {
        // The dashes ProjectNumberText takes too: hyphen, non-breaking hyphen, figure dash, en dash and minus sign.
        private const string Dashes = "\\-‐‑‒–−";

        private static readonly Regex Pattern = new Regex(
            @"(?<![\p{L}0-9" + Dashes + @"])(?<![0-9][./])([0-9]{4})\s*[" + Dashes + @"]\s*([0-9]{1,2})(?![0-9])(?!\s*[" + Dashes
            + @"./]\s*[0-9])",
            RegexOptions.CultureInvariant);

        // Revit's ending, and a backup's number before it, as in "….0001.rvt".
        private static readonly Regex Ending =
            new Regex(@"(\.[0-9]{4})?(\.rvt)?\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private NameNumber(string text, int number, int subNumber)
        {
            Text = text;
            Number = number;
            SubNumber = subNumber;
        }

        /// <summary>As the name writes it, e.g. "1761 – 2".</summary>
        public string Text { get; }

        /// <summary>E.g. 1800.</summary>
        public int Number { get; }

        /// <summary>E.g. 1 for 1800-01.</summary>
        public int SubNumber { get; }

        /// <summary>As the add-in writes a project, e.g. "1761-02".</summary>
        public string Code => ProjectCode.Format(Number, SubNumber);

        /// <summary>Every project number with a sub-number in the name, once each, in the name's order; none for no name.</summary>
        /// <param name="modelName">The model's file name, e.g. "1800-01.Tunnel Hegne.rvt", or its title.</param>
        public static IReadOnlyList<NameNumber> In(string modelName)
        {
            var numbers = new List<NameNumber>();
            if (string.IsNullOrWhiteSpace(modelName))
                return numbers.AsReadOnly();

            string name = Ending.Replace(modelName.Trim(), "");
            foreach (Match match in Pattern.Matches(name))
            {
                var number = new NameNumber(match.Value, Parse(match.Groups[1].Value), Parse(match.Groups[2].Value));
                if (!numbers.Exists(n => n.Number == number.Number && n.SubNumber == number.SubNumber))
                    numbers.Add(number);
            }
            return numbers.AsReadOnly();
        }

        public override string ToString() => Code;

        private static int Parse(string digits) => int.Parse(digits, NumberStyles.None, CultureInfo.InvariantCulture);
    }
}
