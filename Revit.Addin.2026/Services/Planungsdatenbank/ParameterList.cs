// Shared source: keep identical in Revit.Addin.2024 / .2026 / .2027 apart from the namespace year.
// C# 7.3 / net48 floor - see PlanungsdatenbankLayout.cs for the full restriction list.
// Without Revit, so it's under tests: MH.RevitTools.Database.Tests\ExcelImport.
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;

namespace Revit.Addin._2026.Services.Planungsdatenbank
{
    /// <summary>
    /// The Planungsdatenbank's Parameterliste, which the parameters are made from: one per row, each with its Revit name by the
    /// rule and its GUID, and what's left out and why. PARAMETER_PREFIXES.md has the rules.
    /// <para>
    /// It reads the cells through a function, so it needs neither Revit nor the workbook's library: the import hands it
    /// <c>SheetGrid.Text</c>.
    /// </para>
    /// </summary>
    internal static class ParameterList
    {
        /// <summary>
        /// The categories the add-in knows, by Revit's German name. A new one goes into every tool, Studio and the IFC export
        /// too, before the list uses it.
        /// </summary>
        internal static readonly ReadOnlyCollection<string> Categories = Array.AsReadOnly(new[] { "Allgemeines Modell", "Material" });

        // The list's own data types, without their brackets.
        private static readonly HashSet<string> DataTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "string", "integer", "double", "boolean", "date", "url", "gpx"
        };

        // The list's own that Revit's dialog has too: written without brackets, they're Revit's.
        private static readonly HashSet<string> RevitsToo = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "integer", "url" };

        // A message names so many parameters, and counts the rest.
        private const int NamesShown = 5;

        /// <summary>
        /// True for a Datentyp that's one of Revit's data types, as Länge, Apparent Power or Integer (P8): any without brackets
        /// but the list's own that Revit hasn't, as double. One in brackets is the list's own, as [double], or one the list doesn't
        /// know, as [105], as before.
        /// </summary>
        internal static bool IsRevitDataType(string dataType)
        {
            string type = Trimmed(dataType);
            if (type.Length == 0 || type.StartsWith("[", StringComparison.Ordinal) || type.EndsWith("]", StringComparison.Ordinal))
                return false;
            return !DataTypes.Contains(type) || RevitsToo.Contains(type);
        }

        /// <summary>
        /// A parameter's name in Revit: its Pset-ID, Parametergruppen-ID and Parametername with a dash between, e.g. BAU-GEO-Dicke.
        /// Bauteil_ID keeps its plain name (Yehia, 2026-12-02): the modellers type it in, and there's never a second one.
        /// </summary>
        internal static string RevitName(string psetId, string groupId, string name)
        {
            string plain = Trimmed(name);
            if (plain == PlanungsdatenbankLayout.Headers.BauteilId) return plain;
            return Trimmed(psetId) + "-" + Trimmed(groupId) + "-" + plain;
        }

        /// <summary>
        /// Reads the sheet. A row without a Parametername holds no parameter and is passed over. A row that breaks a rule is left
        /// out and said in <see cref="ParameterListResult.Problems"/>, and the rest is read all the same. A sheet whose columns
        /// can't be found gives no parameters, and says why.
        /// </summary>
        /// <param name="text">A cell's text by row and column, both counted from 1.</param>
        internal static ParameterListResult Read(Func<int, int, string> text, int lastRow, int lastColumn)
        {
            if (text == null) throw new ArgumentNullException("text");

            // In Unicode's composed form, as the GUID takes a name: an ü written as u and its two dots is the same as the one ü.
            Func<int, int, string> cell = (row, column) => Trimmed(text(row, column)).Normalize(NormalizationForm.FormC);
            var problems = new List<string>();
            var notes = new List<string>();
            ListColumns columns = ListColumns.Find(cell, lastRow, lastColumn, problems);
            if (columns == null) return new ParameterListResult(new ParameterListRow[0], problems, notes);

            var rows = new List<ParameterListRow>();
            var bauteilIds = new List<ParameterListRow>();
            for (int row = columns.TitleRow + 1; row <= lastRow; row++)
            {
                ParameterListRow parameter = columns.Read(cell, row);
                if (parameter == null) continue;

                string problem = ProblemWith(parameter, true);
                if (problem == null) rows.Add(parameter);
                else problems.Add(problem);

                // Bauteil_ID keeps its plain name whatever the Revit column says (decision 15).
                if (IsBauteilId(parameter) && ProblemWith(parameter, false) == null) bauteilIds.Add(parameter);
            }

            List<ParameterListRow> parameters = OncePerName(rows, problems, notes);
            problems.AddRange(DisciplinesWithoutEffect(columns, parameters));
            return new ParameterListResult(parameters, problems, notes, IdentityOf(parameters, bauteilIds));
        }

        // Whoever filled a Disziplin meant something by it, so it's said when it changes nothing: under "Datenbank", where it isn't
        // read, and beside one of the list's own data types, as [double] in [m] is a Länge under Allgemein whatever it says.
        // Allgemein itself passes there.
        private static IEnumerable<string> DisciplinesWithoutEffect(ListColumns columns, List<ParameterListRow> parameters)
        {
            if (columns.DisciplineIsUnderDatabase && parameters.Any(parameter => parameter.NamesRevitType))
                yield return "The Parameterliste has \"" + PlanungsdatenbankLayout.ListTitles.Discipline + "\" under \"Datenbank\", but " +
                    "it's read under \"" + PlanungsdatenbankLayout.ListTitles.RevitBlock + "\" only, so each of Revit's data types in " +
                    PlanungsdatenbankLayout.Labels.DataType + " is looked up under Allgemein.";

            string[] passedOver = parameters
                .Where(parameter => !parameter.NamesRevitType && parameter.Discipline.Length > 0 && !IsCommon(parameter.Discipline))
                .Select(parameter => parameter.RevitName + " (" + parameter.Discipline + ", " + parameter.DataType + ")").ToArray();
            if (passedOver.Length > 0)
                yield return "Parameterliste: the " + PlanungsdatenbankLayout.ListTitles.Discipline + " counts only beside one of Revit's " +
                    "data types in " + PlanungsdatenbankLayout.Labels.DataType + ", so it changes nothing for " +
                    string.Join(", ", passedOver.Take(NamesShown).ToArray()) +
                    (passedOver.Length > NamesShown ? " and " + (passedOver.Length - NamesShown) + " more" : string.Empty) + ".";
        }

        // Allgemein, in Revit's German or English.
        private static bool IsCommon(string discipline)
        {
            return RevitTypeNames.Of(RevitTypeNames.CommonDiscipline).Any(name => Same(name, discipline));
        }

        private static bool IsBauteilId(ParameterListRow parameter)
        {
            return parameter.Name == PlanungsdatenbankLayout.Headers.BauteilId;
        }

        // Bauteil_ID's row for the IFC export's file: the one the list took; else, as the Revit column is all that's wrong with
        // them, the first of the rows when they're alike. None when the list left it out for anything else, unlike rows included.
        private static ParameterListRow IdentityOf(List<ParameterListRow> parameters, List<ParameterListRow> bauteilIds)
        {
            ParameterListRow taken = parameters.FirstOrDefault(IsBauteilId);
            if (taken != null) return taken;

            ParameterListRow first = bauteilIds.FirstOrDefault();
            return first != null && bauteilIds.All(row => Alike(row, first)) ? first : null;
        }

        // Null when the row keeps the rules; the Revit column's only when withRevitName.
        private static string ProblemWith(ParameterListRow parameter, bool withRevitName)
        {
            string where = "Parameterliste, " + parameter.Where + ": ";
            if (!IsBauteilId(parameter) && (parameter.PsetId.Length == 0 || parameter.GroupId.Length == 0))
                return where + "\"" + parameter.Name + "\" has no Pset-ID or Parametergruppen-ID.";

            if (withRevitName && parameter.SheetRevitName != parameter.RevitName)
            {
                string sheet = parameter.SheetRevitName.Length == 0
                    ? "the Revit name is missing"
                    : "the Revit name is \"" + parameter.SheetRevitName + "\"";
                return where + sheet + ", but the rule gives \"" + parameter.RevitName + "\".";
            }

            string named = where + "\"" + parameter.RevitName + "\" ";
            if (parameter.DataType.Length == 0)
                return named + "has no data type.";

            // One of Revit's data types is looked up in Revit as the import runs (ListedTypes); the list's own are known here.
            if (!parameter.NamesRevitType && !DataTypes.Contains(parameter.DataType.Trim('[', ']', ' ')))
                return named + "has the data type \"" + parameter.DataType + "\", which the add-in doesn't know.";

            // Several have ";" between (PARAMETER_PREFIXES.md, "Categories").
            string[] categories = parameter.Category.Split(';')
                .Select(category => category.Trim()).Where(category => category.Length > 0).ToArray();
            if (categories.Length == 0)
                return named + "has no category.";
            string unknown = categories.FirstOrDefault(category => !Categories.Contains(category, StringComparer.OrdinalIgnoreCase));
            if (unknown != null)
                return named + "is for \"" + unknown + "\", a category the add-in doesn't know yet.";

            return null;
        }

        // Rows of one Revit name are one parameter when they're alike. Otherwise, or with the name spelled two ways, none is taken.
        private static List<ParameterListRow> OncePerName(List<ParameterListRow> rows, List<string> problems, List<string> notes)
        {
            var parameters = new List<ParameterListRow>();
            foreach (IGrouping<string, ParameterListRow> name in rows.GroupBy(row => row.RevitName, StringComparer.OrdinalIgnoreCase))
            {
                List<ParameterListRow> same = name.ToList();
                ParameterListRow first = same[0];
                if (same.Count == 1)
                {
                    parameters.Add(first);
                    continue;
                }

                string where = RowsText(same);
                if (same.Any(row => row.RevitName != first.RevitName))
                {
                    string spellings = string.Join("\" and \"", same.Select(row => row.RevitName).Distinct().ToArray());
                    problems.Add("Parameterliste: \"" + spellings + "\" (" + where + ") differ only in upper and lower case, so none is taken.");
                }
                else if (same.Any(row => !Alike(row, first)))
                {
                    problems.Add("Parameterliste: \"" + first.RevitName + "\" is in " + where +
                        " with another data type, unit, category, Pset or " + PlanungsdatenbankLayout.ListTitles.Discipline +
                        ", so none is taken.");
                }
                else
                {
                    notes.Add("Parameterliste: \"" + first.RevitName + "\" is in " + where + " alike, and is taken once.");
                    parameters.Add(first);
                }
            }
            return parameters;
        }

        // The Disziplin counts beside one of Revit's data types only; the list's own are the same type under any.
        private static bool Alike(ParameterListRow one, ParameterListRow other)
        {
            return Same(one.DataType, other.DataType) && Same(one.Unit, other.Unit)
                && Same(one.Category, other.Category) && Same(one.Pset, other.Pset)
                && (!one.NamesRevitType || Same(one.Discipline, other.Discipline));
        }

        // "row 7 (Nr 1) and row 82 (Nr 76)"
        private static string RowsText(List<ParameterListRow> rows)
        {
            string[] each = rows.Select(row => row.Where).ToArray();
            return string.Join(", ", each, 0, each.Length - 1) + " and " + each[each.Length - 1];
        }

        private static bool Same(string one, string other)
        {
            return string.Equals(one, other, StringComparison.OrdinalIgnoreCase);
        }

        private static string Trimmed(string text)
        {
            return text == null ? string.Empty : text.Trim();
        }

        /// <summary>
        /// Where the sheet's columns are, by their titles. The row above the titles says which block each column is in, as
        /// Parametername, Datentyp and Einheit are titles in the "Datenbank" block and again under "Revit".
        /// </summary>
        private sealed class ListColumns
        {
            private readonly int _number;
            private readonly int _psetId;
            private readonly int _parameterSet;
            private readonly int _groupId;
            private readonly int _group;
            private readonly int _name;
            private readonly int _category;
            private readonly int _revitName;
            private readonly int _dataType;
            private readonly int _unit;
            private readonly int _pset;
            private readonly int _discipline;

            private ListColumns(int titleRow, Titles titles)
            {
                TitleRow = titleRow;
                _number = titles.Database(PlanungsdatenbankLayout.Labels.ParameterIdTypo, PlanungsdatenbankLayout.Labels.ParameterId);
                _psetId = titles.Database(PlanungsdatenbankLayout.Labels.PsetId);
                _parameterSet = titles.Database(PlanungsdatenbankLayout.Labels.ParameterSet);
                _groupId = titles.Database(PlanungsdatenbankLayout.Labels.ParameterGroupId);
                _group = titles.Database(PlanungsdatenbankLayout.Labels.ParameterGroup);
                _name = titles.Database(PlanungsdatenbankLayout.Labels.ParameterName);
                _category = titles.Revit(PlanungsdatenbankLayout.ListTitles.Category);
                _revitName = titles.Revit(PlanungsdatenbankLayout.Labels.ParameterName);
                _dataType = titles.Revit(PlanungsdatenbankLayout.Labels.DataType);
                _unit = titles.Revit(PlanungsdatenbankLayout.Labels.Unit);
                _pset = titles.Revit(PlanungsdatenbankLayout.ListTitles.Pset);
                _discipline = titles.Revit(PlanungsdatenbankLayout.ListTitles.Discipline);
                DisciplineIsUnderDatabase = _discipline == 0 && titles.Database(PlanungsdatenbankLayout.ListTitles.Discipline) > 0;
            }

            /// <summary>The row of titles; the parameters are below it.</summary>
            internal int TitleRow { get; }

            /// <summary>True when the sheet has the Disziplin under "Datenbank" only, where it isn't read.</summary>
            internal bool DisciplineIsUnderDatabase { get; }

            /// <summary>Null when the sheet hasn't the columns it needs, which problems then says.</summary>
            internal static ListColumns Find(Func<int, int, string> cell, int lastRow, int lastColumn, List<string> problems)
            {
                int titleRow = TitleRowOf(cell, lastRow, lastColumn);
                if (titleRow == 0)
                {
                    problems.Add("The Parameterliste has no row of titles with \"" + PlanungsdatenbankLayout.Labels.PsetId +
                        "\" and \"" + PlanungsdatenbankLayout.Labels.ParameterGroupId + "\" in its first " +
                        PlanungsdatenbankLayout.MaxLabelRow + " rows.");
                    return null;
                }

                var titles = new Titles(cell, titleRow, lastColumn);
                if (!titles.HasRevitBlock)
                {
                    problems.Add("The Parameterliste has no columns under \"" + PlanungsdatenbankLayout.ListTitles.RevitBlock +
                        "\": the row above its titles says which they are.");
                    return null;
                }

                var columns = new ListColumns(titleRow, titles);
                int before = problems.Count;
                Need(columns._psetId, PlanungsdatenbankLayout.Labels.PsetId, false, problems);
                Need(columns._groupId, PlanungsdatenbankLayout.Labels.ParameterGroupId, false, problems);
                Need(columns._name, PlanungsdatenbankLayout.Labels.ParameterName, false, problems);
                Need(columns._category, PlanungsdatenbankLayout.ListTitles.Category, true, problems);
                Need(columns._revitName, PlanungsdatenbankLayout.Labels.ParameterName, true, problems);
                Need(columns._dataType, PlanungsdatenbankLayout.Labels.DataType, true, problems);
                Need(columns._unit, PlanungsdatenbankLayout.Labels.Unit, true, problems);
                return problems.Count == before ? columns : null;
            }

            /// <summary>The parameter in that row; null when the row has no Parametername.</summary>
            internal ParameterListRow Read(Func<int, int, string> cell, int row)
            {
                string name = cell(row, _name);
                if (name.Length == 0) return null;

                return new ParameterListRow(row, Optional(cell, row, _number), cell(row, _psetId),
                    Optional(cell, row, _parameterSet), cell(row, _groupId), Optional(cell, row, _group), name,
                    cell(row, _category), cell(row, _revitName), cell(row, _dataType), cell(row, _unit), Optional(cell, row, _pset),
                    Optional(cell, row, _discipline));
            }

            private static string Optional(Func<int, int, string> cell, int row, int column)
            {
                return column > 0 ? cell(row, column) : string.Empty;
            }

            private static void Need(int column, string title, bool underRevit, List<string> problems)
            {
                if (column > 0) return;
                problems.Add("The Parameterliste has no \"" + title + "\" column" +
                    (underRevit ? " under \"" + PlanungsdatenbankLayout.ListTitles.RevitBlock + "\"." : "."));
            }

            // The first row in the label rows' reach that has both Pset-ID and Parametergruppen-ID; 0 when none has.
            private static int TitleRowOf(Func<int, int, string> cell, int lastRow, int lastColumn)
            {
                int last = Math.Min(lastRow, PlanungsdatenbankLayout.MaxLabelRow);
                for (int row = 1; row <= last; row++)
                {
                    bool psetId = false;
                    bool groupId = false;
                    for (int column = 1; column <= lastColumn; column++)
                    {
                        string text = cell(row, column);
                        psetId = psetId || Same(text, PlanungsdatenbankLayout.Labels.PsetId);
                        groupId = groupId || Same(text, PlanungsdatenbankLayout.Labels.ParameterGroupId);
                    }
                    if (psetId && groupId) return row;
                }
                return 0;
            }
        }

        /// <summary>The titles' row, each column with the block it's in.</summary>
        private sealed class Titles
        {
            private readonly string[] _titles;
            private readonly bool[] _underRevit;

            internal Titles(Func<int, int, string> cell, int titleRow, int lastColumn)
            {
                _titles = new string[lastColumn + 1];
                _underRevit = new bool[lastColumn + 1];
                string block = string.Empty;
                for (int column = 1; column <= lastColumn; column++)
                {
                    _titles[column] = cell(titleRow, column);

                    // A block's name can stand in its first cell only, as in merged cells: it holds until the next.
                    string label = titleRow > 1 ? cell(titleRow - 1, column) : string.Empty;
                    if (label.Length > 0) block = label;
                    _underRevit[column] = Same(block, PlanungsdatenbankLayout.ListTitles.RevitBlock);
                }
            }

            internal bool HasRevitBlock
            {
                get { return _underRevit.Any(underRevit => underRevit); }
            }

            /// <summary>The first column with one of the titles outside the Revit block; 0 when there's none.</summary>
            internal int Database(params string[] titles)
            {
                return Column(false, titles);
            }

            /// <summary>The first column with one of the titles under "Revit"; 0 when there's none.</summary>
            internal int Revit(params string[] titles)
            {
                return Column(true, titles);
            }

            private int Column(bool underRevit, string[] titles)
            {
                foreach (string title in titles)
                {
                    for (int column = 1; column < _titles.Length; column++)
                    {
                        if (_underRevit[column] == underRevit && Same(_titles[column], title)) return column;
                    }
                }
                return 0;
            }
        }
    }
}
