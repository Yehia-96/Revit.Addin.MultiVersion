// Shared source: keep identical in Revit.Addin.2024 / .2026 / .2027 apart from the namespace year.
// C# 7.3 / net48 floor - see PlanungsdatenbankLayout.cs for the full restriction list.
// Without Revit, so it's under tests: MH.RevitTools.Database.Tests\ExcelImport.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Revit.Addin._2024.Services.Planungsdatenbank
{
    /// <summary>A workbook's unit, such as [mm], among the units Revit has for a type, by the symbol Revit shows.</summary>
    internal static class UnitSymbols
    {
        // The workbook's own units as Revit shows them, by every spelling ParamMetaData.SourceUnit takes, in any case. Each means
        // the same under every type, whatever else Revit shows so: its "grad" is the gradian, and its "T" the US ton.
        private static readonly Dictionary<string, string> Own = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "m", "m" }, { "cm", "cm" }, { "mm", "mm" },
            { "m2", "m²" }, { "m²", "m²" }, { "m3", "m³" }, { "m³", "m³" },
            { "grad", "°" }, { "°", "°" },
            { "N", "N" }, { "kN", "kN" }, { "kg", "kg" }, { "t", "t" },
        };

        // In the ids of Revit's US ton, as a mass and as a force. Revit calls it Tons, and Tonnen in German, which in a workbook
        // is the metric one: so it's never the unit found.
        private const string UsTon = "usTonnes";

        /// <summary>The unit without the workbook's brackets, e.g. "mm" for "[mm]"; empty for none, [-] too.</summary>
        internal static string Plain(string unit)
        {
            string plain = (unit ?? string.Empty).Trim();
            if (plain.Length >= 2 && plain[0] == '[' && plain[plain.Length - 1] == ']')
                plain = plain.Substring(1, plain.Length - 2).Trim();
            return plain == "-" ? string.Empty : plain;
        }

        /// <summary>True when the workbook gives a unit, not [-] or nothing.</summary>
        internal static bool HasUnit(string unit)
        {
            return Plain(unit).Length > 0;
        }

        /// <summary>
        /// The unit the workbook writes, by the symbol Revit shows for it; null when there's none, or no unit.
        /// <para>
        /// The workbook's own units have their one meaning: [grad] is a degree, and [t] a mass, so it finds no force. Of any other,
        /// upper and lower case count, unless one unit alone fits either way, as kVA for KVA. Spaces don't, as a German and an
        /// English Revit set them otherwise.
        /// </para>
        /// </summary>
        internal static RevitUnit Find(string unit, IEnumerable<RevitUnit> units)
        {
            string plain = Closed(Plain(unit));
            if (plain.Length == 0 || units == null) return null;

            List<RevitUnit> candidates = units.Where(each => each != null && each.Symbol.Length > 0 && !IsUsTon(each)).ToList();
            string own;
            if (Own.TryGetValue(plain, out own)) return Exact(own, candidates);
            return Exact(plain, candidates) ?? InAnyCase(plain, candidates);
        }

        /// <summary>
        /// The symbols of a type's units that a workbook can write, for a problem to offer: each finds its own unit, which Revit's
        /// "grad" and "T" don't.
        /// </summary>
        internal static IReadOnlyList<string> Writable(IReadOnlyList<RevitUnit> units)
        {
            return units.Where(each => ReferenceEquals(Find(each.Symbol, units), each)).Select(each => each.Symbol).ToList().AsReadOnly();
        }

        private static RevitUnit Exact(string symbol, List<RevitUnit> units)
        {
            return units.FirstOrDefault(each => string.Equals(Closed(each.Symbol), symbol, StringComparison.Ordinal));
        }

        // The one unit that fits when upper and lower case don't count. An m at the start always does: it's milli, and M mega, and
        // Revit often has only one of the two, as MPa without mPa.
        private static RevitUnit InAnyCase(string symbol, List<RevitUnit> units)
        {
            List<RevitUnit> alike = units
                .Where(each => string.Equals(Closed(each.Symbol), symbol, StringComparison.OrdinalIgnoreCase)).ToList();
            if (alike.Select(each => each.UnitId).Distinct(StringComparer.Ordinal).Count() != 1) return null;

            char first = alike[0].Symbol[0];
            bool milliForMega = first != symbol[0] && (first == 'm' || first == 'M');
            return milliForMega ? null : alike[0];
        }

        private static bool IsUsTon(RevitUnit unit)
        {
            return unit.UnitId.IndexOf(UsTon, StringComparison.Ordinal) >= 0;
        }

        // Without its spaces.
        private static string Closed(string symbol)
        {
            return string.Concat(symbol.Where(each => !char.IsWhiteSpace(each)));
        }
    }
}
