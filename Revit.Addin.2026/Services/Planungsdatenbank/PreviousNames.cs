// Shared source: keep identical in Revit.Addin.2024 / .2026 / .2027 apart from the namespace year.
// C# 7.3 / net48 floor - see PlanungsdatenbankLayout.cs for the full restriction list.
// Without Revit, so it's under tests: MH.RevitTools.Database.Tests\ExcelImport.
using System;
using System.Collections.Generic;

namespace Revit.Addin._2026.Services.Planungsdatenbank
{
    /// <summary>
    /// The names 5.3.x gave the columns of a sheet, before the prefixes (PARAMETER_PREFIXES.md, "Converting a model"): the
    /// header, or, where the sheet has it more than once, the header with its Parameterset in brackets, and with its group as
    /// well where that was taken already. A model set up by 5.3.x has its parameters under these names; converting it finds them
    /// by them.
    /// </summary>
    internal static class PreviousNames
    {
        /// <summary>A column as 5.3.x read it: its header, Parameterset and Parametergruppe, and whether it was the sheet's key.</summary>
        internal sealed class Column
        {
            internal Column(string header, string parameterSet, string group, bool isIdentity)
            {
                Header = Clean(header);
                ParameterSet = Clean(parameterSet);
                Group = Clean(group);
                IsIdentity = isIdentity;
            }

            internal string Header { get; }

            internal string ParameterSet { get; }

            internal string Group { get; }

            /// <summary>Bauteil_ID or Material-ID: the sheet's key, no parameter.</summary>
            internal bool IsIdentity { get; }
        }

        /// <summary>
        /// Each column's old name, in the columns' order: null for the sheet's key, which was no parameter, and for a column 5.3.x
        /// left out as its name was taken.
        /// </summary>
        internal static List<string> Of(IList<Column> columns)
        {
            if (columns == null) throw new ArgumentNullException("columns");

            // Repeats were counted over every column, the key's too.
            var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (Column column in columns)
            {
                int count;
                counts[column.Header] = counts.TryGetValue(column.Header, out count) ? count + 1 : 1;
            }

            var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var names = new List<string>();
            foreach (Column column in columns)
            {
                if (column.IsIdentity || column.Header.Length == 0)
                {
                    names.Add(null);
                    continue;
                }

                string name = counts[column.Header] > 1 ? Qualified(column.Header, column.ParameterSet) : column.Header;
                if (taken.Contains(name) && column.Group.Length > 0)
                    name = Qualified(column.Header, column.ParameterSet + " / " + column.Group);
                names.Add(taken.Add(name) ? name : null);
            }
            return names;
        }

        // As 5.3.x wrote it.
        private static string Qualified(string header, string parameterSet)
        {
            if (string.IsNullOrWhiteSpace(parameterSet)) return header;
            return header + " (" + parameterSet.Trim() + ")";
        }

        private static string Clean(string text)
        {
            return text == null ? string.Empty : text.Trim();
        }
    }
}
