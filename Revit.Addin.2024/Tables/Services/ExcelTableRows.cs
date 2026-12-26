// Shared source: keep identical in Revit.Addin.2024 / .2026 / .2027 apart from the namespace year.
// C# 7.3 / net48 floor - see PlanungsdatenbankLayout.cs for the full restriction list.
// Without Revit, so it's under tests: MH.RevitTools.Database.Tests\ExcelImport.
using System;
using System.Collections.Generic;
using System.Linq;
using Revit.Addin._2024.Services.Planungsdatenbank;
using TableColumn = Revit.Addin._2024.Tables.Models.TableColumn;
using TableRow = Revit.Addin._2024.Tables.Models.TableRow;

namespace Revit.Addin._2024.Tables.Services
{
    /// <summary>
    /// The rows a table gets from the loaded workbook: Bauteile picked there, for those the model doesn't have.
    /// <para>
    /// A row goes by its key, as the model's rows do (PARAMETER_PREFIXES.md, step P2d): a Planungsdatenbank's key is its
    /// Bauteil_ID, a Material-Bauteilliste's its Bauteilnummer, which a model from it goes by too. So the model's row wins and a
    /// key left out stays out. Values are read by their prefixed names first (<see cref="PrefixedNames"/>).
    /// </para>
    /// </summary>
    internal static class ExcelTableRows
    {
        /// <summary>The section of a row without a group.</summary>
        internal const string NoGroup = "(Ohne Gruppe)";

        /// <summary>Adds a row for each picked key the table has neither yet nor among those left out.</summary>
        /// <param name="rowsBySection">The table's rows so far, by section and then by key. The new rows go in here.</param>
        /// <param name="sortName">The parameter the table's rows go by, the Bauteil_ID; a column asking for it shows the key.</param>
        /// <param name="groupName">The parameter the table's sections come from.</param>
        /// <param name="keys">The rows picked, by their keys in <paramref name="workbook"/>.</param>
        /// <param name="workbook">The loaded workbook's rows: by key, each value by its parameter's name.</param>
        /// <param name="leftOut">Keys the user left out of the table.</param>
        internal static void Add(Dictionary<string, Dictionary<string, TableRow>> rowsBySection, string sortName, string groupName,
            IEnumerable<TableColumn> columns, IEnumerable<string> keys, IReadOnlyDictionary<string, Dictionary<string, string>> workbook,
            ISet<string> leftOut)
        {
            if (rowsBySection == null) throw new ArgumentNullException("rowsBySection");
            if (columns == null) throw new ArgumentNullException("columns");
            if (keys == null || workbook == null) return;

            var present = new HashSet<string>(rowsBySection.Values.SelectMany(rows => rows.Keys), StringComparer.OrdinalIgnoreCase);
            foreach (string picked in keys)
            {
                string key = (picked ?? string.Empty).Trim();
                Dictionary<string, string> values;
                if (key.Length == 0 || !workbook.TryGetValue(key, out values) || values == null) continue;

                if ((leftOut != null && leftOut.Contains(key)) || !present.Add(key)) continue;

                string section = ValueOf(values, groupName) ?? NoGroup;
                Dictionary<string, TableRow> rows;
                if (!rowsBySection.TryGetValue(section, out rows))
                {
                    rows = new Dictionary<string, TableRow>(StringComparer.OrdinalIgnoreCase);
                    rowsBySection[section] = rows;
                }
                rows[key] = RowOf(columns, sortName, key, values);
            }
        }

        // A column asking for the parameter the rows go by shows the row's key, which the row's values don't have.
        private static TableRow RowOf(IEnumerable<TableColumn> columns, string sortName, string key, Dictionary<string, string> values)
        {
            var row = new TableRow { SortKey = key };
            foreach (TableColumn column in columns)
            {
                string[] parts = (column.ParameterNames ?? new string[0])
                    .Select(name => string.Equals(name, sortName, StringComparison.OrdinalIgnoreCase) ? key : ValueOf(values, name))
                    .Where(value => !string.IsNullOrWhiteSpace(value))
                    .ToArray();
                row.Cells[column.Header] = parts.Length == 0 ? string.Empty : string.Join(column.Separator ?? ", ", parts);
            }
            return row;
        }

        // The row's value for a parameter, by its prefixed name first, trimmed; null if it has none.
        private static string ValueOf(Dictionary<string, string> values, string name)
        {
            string value = PrefixedNames.FirstValue(name, candidate =>
            {
                string found;
                return values.TryGetValue(candidate, out found) ? found : null;
            });
            return value == null ? null : value.Trim();
        }
    }
}
