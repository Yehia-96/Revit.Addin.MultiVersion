using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using Revit.Addin._2024.Services.Planungsdatenbank;
using Revit.Addin._2024.Tables.Templates;
using TableData = Revit.Addin._2024.Tables.Models.TableData;
using TableRow = Revit.Addin._2024.Tables.Models.TableRow;
using TableSection = Revit.Addin._2024.Tables.Models.TableSection;

namespace Revit.Addin._2024.Tables.Services
{
    /// <summary>
    /// Pulls elements out of the active view, applies a template to read parameter values,
    /// deduplicates by the template's key, then groups + orders the rows into a <see cref="TableData"/>.
    ///
    /// The same Bauteil_ID can occur on many physical elements; the printed table only
    /// shows one row per Bauteil_ID, so we deduplicate on the key within a section.
    ///
    /// An optional set of rows from the loaded Excel sheet can be appended after the model
    /// pass — useful for elements that are described in the Excel sheet but are never
    /// modelled. Model rows always win: if a Bauteil_ID is already present from the
    /// active view, the Excel row for the same one is skipped (<see cref="ExcelTableRows"/>).
    ///
    /// Parameters are read by their prefixed names first (BAU-KAT-Bauteilgruppe), then by
    /// the plain ones an older model has (<see cref="ParameterValueReader"/>).
    /// </summary>
    public static class TableDataBuilder
    {
        public static TableData Build(Document doc, ITableTemplate template)
            => Build(doc, template, null, null, null);

        public static TableData Build(
            Document doc,
            ITableTemplate template,
            IEnumerable<string> extraBauteilnummern,
            IReadOnlyDictionary<string, Dictionary<string, string>> excelFamilyData)
            => Build(doc, template, extraBauteilnummern, excelFamilyData, null);

        public static TableData Build(
            Document doc,
            ITableTemplate template,
            IEnumerable<string> extraBauteilnummern,
            IReadOnlyDictionary<string, Dictionary<string, string>> excelFamilyData,
            IEnumerable<string> excludedBauteilnummern)
        {
            if (doc == null) throw new ArgumentNullException(nameof(doc));
            if (template == null) throw new ArgumentNullException(nameof(template));

            // Sort keys the user explicitly chose to omit from the table. Trimmed +
            // case-insensitive so the comparison matches the values shown in the picker.
            var excludedSet = new HashSet<string>(
                (excludedBauteilnummern ?? Enumerable.Empty<string>())
                    .Where(v => !string.IsNullOrWhiteSpace(v))
                    .Select(v => v.Trim()),
                StringComparer.OrdinalIgnoreCase);

            var rowsBySection = new Dictionary<string, Dictionary<string, TableRow>>(StringComparer.OrdinalIgnoreCase);

            // -----------------------------
            // Pass 1 — model elements in the active view.
            // -----------------------------
            foreach (var element in CollectActiveViewElements(doc, template))
            {
                string sortKey = template.KeyOf(element);
                if (string.IsNullOrWhiteSpace(sortKey))
                    continue;
                sortKey = sortKey.Trim();

                // Honour the user's exclusion list.
                if (excludedSet.Contains(sortKey))
                    continue;

                string sectionName = ParameterValueReader.GetParameterValue(element, template.GroupParameterName);
                if (string.IsNullOrWhiteSpace(sectionName))
                    sectionName = ExcelTableRows.NoGroup;

                if (!rowsBySection.TryGetValue(sectionName, out var byKey))
                {
                    byKey = new Dictionary<string, TableRow>(StringComparer.OrdinalIgnoreCase);
                    rowsBySection[sectionName] = byKey;
                }

                // First element wins per (section, sortKey) — duplicates would render the
                // same row twice.
                if (byKey.ContainsKey(sortKey)) continue;

                byKey[sortKey] = BuildRow(element, template, sortKey);
            }

            // -----------------------------
            // Pass 2 — append rows for Bauteile picked from the loaded Excel sheet. Model wins:
            // a row whose key is already in any section from the model view is skipped
            // (ExcelTableRows, without Revit, so it's under tests).
            // -----------------------------
            if (extraBauteilnummern != null && excelFamilyData != null)
            {
                ExcelTableRows.Add(rowsBySection, template.SortParameterName, template.GroupParameterName,
                    template.Columns, extraBauteilnummern, excelFamilyData, excludedSet);
            }

            var data = new TableData
            {
                Title = template.Title,
                Columns = template.Columns.ToList(),
                Sections = OrderSections(rowsBySection, template).ToList(),
            };

            return data;
        }

        /// <summary>
        /// Returns the distinct keys (Bauteil_IDs) of the model elements that the
        /// template matches in the active view, naturally sorted. Used to populate the
        /// "exclude from table" picker so the modeller only sees keys that would
        /// actually appear in the generated table.
        /// </summary>
        public static IReadOnlyList<string> GetActiveViewSortKeys(Document doc, ITableTemplate template)
        {
            if (doc == null || template == null)
                return new List<string>();

            var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var element in CollectActiveViewElements(doc, template))
            {
                string sortKey = template.KeyOf(element);
                if (!string.IsNullOrWhiteSpace(sortKey))
                    keys.Add(sortKey.Trim());
            }

            return keys.OrderBy(k => k, ElementKey.NaturalOrder).ToList();
        }

        /// <summary>
        /// The single source of truth for "which elements does this template pull from the
        /// active view". Shared by <see cref="Build"/> and <see cref="GetActiveViewSortKeys"/>.
        /// </summary>
        private static List<Element> CollectActiveViewElements(Document doc, ITableTemplate template)
        {
            View activeView = doc.ActiveView;
            if (activeView == null)
                return new List<Element>();

            return new FilteredElementCollector(doc, activeView.Id)
                .WhereElementIsNotElementType()
                .Where(e => e.Category != null)
                .Where(e => e.Category.CategoryType == CategoryType.Model)
                .Where(e => !e.ViewSpecific)
                .Where(template.MatchesElement)
                .ToList();
        }

        // A column asking for the template's sort parameter shows the row's key, so an element
        // without a Bauteil_ID shows the Bauteilnummer it goes by.
        private static TableRow BuildRow(Element element, ITableTemplate template, string sortKey)
        {
            var row = new TableRow { SortKey = sortKey };

            foreach (var column in template.Columns)
            {
                var parts = column.ParameterNames
                    .Select(p => string.Equals(p, template.SortParameterName, StringComparison.OrdinalIgnoreCase)
                        ? sortKey
                        : ParameterValueReader.GetParameterValue(element, p))
                    .Where(v => !string.IsNullOrWhiteSpace(v))
                    .ToArray();

                row.Cells[column.Header] = parts.Length == 0
                    ? string.Empty
                    : string.Join(column.Separator ?? ", ", parts);
            }

            return row;
        }

        private static IEnumerable<TableSection> OrderSections(
            Dictionary<string, Dictionary<string, TableRow>> rowsBySection,
            ITableTemplate template)
        {
            var preferredOrder = (template.SectionOrder ?? Enumerable.Empty<string>()).ToList();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // Preferred order first.
            foreach (var name in preferredOrder)
            {
                if (rowsBySection.TryGetValue(name, out var byKey))
                {
                    seen.Add(name);
                    yield return new TableSection
                    {
                        Name = name,
                        Rows = SortRows(byKey.Values).ToList(),
                    };
                }
            }

            // Anything else, alphabetically.
            foreach (var entry in rowsBySection
                         .Where(kv => !seen.Contains(kv.Key))
                         .OrderBy(kv => kv.Key, StringComparer.OrdinalIgnoreCase))
            {
                yield return new TableSection
                {
                    Name = entry.Key,
                    Rows = SortRows(entry.Value.Values).ToList(),
                };
            }
        }

        private static IEnumerable<TableRow> SortRows(IEnumerable<TableRow> rows)
        {
            // Digit runs compare as numbers, so "201" < "1001" and BT-201-01 < BT-1101-01.
            return rows.OrderBy(r => r.SortKey, ElementKey.NaturalOrder);
        }
    }
}
