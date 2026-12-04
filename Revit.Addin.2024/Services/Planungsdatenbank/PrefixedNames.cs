// Shared source: keep identical in Revit.Addin.2024 / .2026 / .2027 apart from the namespace year.
// C# 7.3 / net48 floor - see PlanungsdatenbankLayout.cs for the full restriction list.
// Without Revit, so it's under tests: MH.RevitTools.Database.Tests\ExcelImport.
using System;
using System.Collections.Generic;

namespace Revit.Addin._2024.Services.Planungsdatenbank
{
    /// <summary>
    /// The parameters that tools other than the import read by name, Hide Elements (Show by ID) and the Einbauteile table: each
    /// by its prefixed name first, then by the plain name a model from the Material-Bauteilliste or 5.3.x has. A tool takes the
    /// first that gives a value. PARAMETER_PREFIXES.md, "Names written into the code", says why each is the one it is.
    /// <para>
    /// The Bauteil_ID has no prefix (decision 15). It's read as <c>Bauteil_ID</c>, then as <c>Bauteil-ID</c>, as a modeller may
    /// have typed it; the import's <c>ElementKey</c> takes these two from here.
    /// </para>
    /// </summary>
    internal static class PrefixedNames
    {
        /// <summary>The Bauteil_ID's name, the one parameter without a prefix.</summary>
        internal const string BauteilId = PlanungsdatenbankLayout.Headers.BauteilId;

        // How a modeller may have typed it by hand.
        private const string BauteilIdWithAHyphen = "Bauteil-ID";

        private static readonly Dictionary<string, string> ByPlainName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "Bauteilnummer", ParameterList.RevitName("BAU", "KAT", "Bauteilnummer") },
            { "Bauteilgruppe", ParameterList.RevitName("BAU", "KAT", "Bauteilgruppe") },
            { "Bauteil", ParameterList.RevitName("BAU", "KAT", "Bauteil") },
            { "Teilelement", ParameterList.RevitName("BAU", "KAT", "Teilelement") },
            { "Ort", ParameterList.RevitName("BAU", "ORT", "Ort") },
            // Typ, Beschreibung and Norm are the product's. No data sheet has a column for BAU-SPE-Typ or BAU-SPE-Norm, so the
            // import never makes them.
            { "Typ", ParameterList.RevitName("PRI", "BES", "Typ") },
            { "Beschreibung", ParameterList.RevitName("PRI", "BES", "Beschreibung") },
            { "Norm", ParameterList.RevitName("PRI", "BES", "Produktnorm") },
        };

        /// <summary>
        /// The names to read for <paramref name="name"/>, in order: its prefixed name, then itself; for the Bauteil_ID its two
        /// spellings. A name the list doesn't have, a prefixed one among them, is read as it is; without a name there's nothing
        /// to read.
        /// </summary>
        internal static IReadOnlyList<string> Of(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return new string[0];
            string trimmed = name.Trim();
            if (IsBauteilId(trimmed)) return new[] { BauteilId, BauteilIdWithAHyphen };
            string prefixed;
            if (ByPlainName.TryGetValue(trimmed, out prefixed)) return new[] { prefixed, name };
            return new[] { name };
        }

        /// <summary>
        /// What the Einbauteile table tells an element by: its Bauteil_ID, else its Bauteilnummer, as a model set up from the
        /// Material-Bauteilliste has no Bauteil_ID (PARAMETER_PREFIXES.md, step P2d). Hide Elements reads the Bauteil_ID alone.
        /// Trimmed; null if it has neither.
        /// </summary>
        /// <param name="valueOf">The value under a name; null or empty if there's none.</param>
        internal static string KeyOf(Func<string, string> valueOf)
        {
            string key = FirstValue(BauteilId, valueOf) ?? FirstValue("Bauteilnummer", valueOf);
            return key == null ? null : key.Trim();
        }

        private static bool IsBauteilId(string name)
        {
            return string.Equals(name, BauteilId, StringComparison.OrdinalIgnoreCase)
                || string.Equals(name, BauteilIdWithAHyphen, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>The first value that isn't empty, by <see cref="Of"/>'s names in order; null if none gives one.</summary>
        /// <param name="valueOf">The value under a name; null or empty if there's none.</param>
        internal static string FirstValue(string name, Func<string, string> valueOf)
        {
            if (valueOf == null) throw new ArgumentNullException("valueOf");
            foreach (string candidate in Of(name))
            {
                string value = valueOf(candidate);
                if (!string.IsNullOrWhiteSpace(value)) return value;
            }
            return null;
        }

        /// <summary>The first thing found, by <see cref="Of"/>'s names in order; null if none is.</summary>
        /// <param name="find">What's under a name; null if there's nothing.</param>
        internal static T First<T>(string name, Func<string, T> find) where T : class
        {
            if (find == null) throw new ArgumentNullException("find");
            foreach (string candidate in Of(name))
            {
                T found = find(candidate);
                if (found != null) return found;
            }
            return null;
        }
    }
}
