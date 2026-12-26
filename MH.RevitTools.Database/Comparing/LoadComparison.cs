using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Text;
using MH.RevitTools.Database.Changes;
using MH.RevitTools.Database.Checking;

namespace MH.RevitTools.Database.Comparing
{
    /// <summary>
    /// Compares a project as the Planungsdatenbank workbook has it with the same project as the MH database has
    /// it: objects and what they're made of, parameters, values after unit conversion, and materials (step 7, the
    /// acceptance). What differs by design is listed apart, so it doesn't hide what doesn't. Each part is a table
    /// with a row per object, parameter, value or material (step 15). Immutable.
    /// </summary>
    public sealed class LoadComparison
    {
        // The Excel reader leaves these columns out: they identify the row. The database holds them as values.
        private static readonly HashSet<string> ObjectIdentity = Names("Bauteil_ID");
        private static readonly HashSet<string> MaterialIdentity = Names("Material-ID");

        // A material's fill pattern columns in the workbook. The database holds the patterns with the material,
        // where they're compared as what the material is.
        private static readonly HashSet<string> MaterialPatterns = Names("Oberfläche-Ansicht_ID", "Oberfläche-Schnitt_ID");
        private static readonly HashSet<string> ObjectPatterns = Names();

        private static readonly Subject Objects = new Subject("Object", "an object", Headings.BauteilId);
        private static readonly Subject Materials = new Subject("Material", "a material", Headings.MaterialId);

        private LoadComparison(LoadedProject excel, LoadedProject database, IEnumerable<ComparisonSection> sections)
        {
            // What differs first, what differs by design last.
            Sections = new ReadOnlyCollection<ComparisonSection>(sections
                .Where(section => section.Count > 0)
                .OrderBy(section => section.Kind)
                .ToList());
            DifferenceCount = Count(ComparisonSectionKind.Difference);
            RemarkCount = Count(ComparisonSectionKind.Remark);
            Summary = Summarize(excel, database);
        }

        /// <summary>
        /// What differs, what the Excel reader remarks, then what differs by design; parts without anything
        /// aren't listed.
        /// </summary>
        public IReadOnlyList<ComparisonSection> Sections { get; }

        /// <summary>How many objects, parameters, values and materials differ; what differs by design doesn't count.</summary>
        public int DifferenceCount { get; }

        /// <summary>How many things the Excel reader left out or questions: they couldn't be compared.</summary>
        public int RemarkCount { get; }

        /// <summary>True when nothing differs and nothing was left out of the comparison.</summary>
        public bool IsIdentical => DifferenceCount == 0 && RemarkCount == 0;

        /// <summary>"Identical", or e.g. "12 differences between the Excel and the database".</summary>
        public string Title
        {
            get
            {
                if (IsIdentical)
                    return "Identical";
                return DifferenceCount == 0
                    ? "No differences, but " + PaneTexts.Count(RemarkCount, "remark", "remarks") + " about the workbook"
                    : PaneTexts.Count(DifferenceCount, "difference", "differences") + " between the Excel and the database";
            }
        }

        /// <summary>What was compared, e.g. "Excel: 4 objects, 61 materials. Database: 2 objects, 38 materials. In both: …".</summary>
        public string Summary { get; }

        public static LoadComparison Of(LoadedProject excel, LoadedProject database)
        {
            if (excel == null)
                throw new ArgumentNullException(nameof(excel));
            if (database == null)
                throw new ArgumentNullException(nameof(database));

            // The same parameter under another set in the two: its values are still the same values.
            Dictionary<string, string> refiled = Refiled(excel, database);
            excel = excel.WithKeys(refiled);

            var sections = new List<ComparisonSection>
            {
                OnlyIn("Objects only in the Excel", Objects, excel.Objects, database.Objects, ComparisonSectionKind.Difference, row => true),
                OnlyIn("Objects only in the database", Objects, database.Objects, excel.Objects, ComparisonSectionKind.Difference, row => true),
                Facts("Objects made of another material", Objects, excel.Objects, database.Objects),
            };
            sections.AddRange(Values(Objects, excel, database, ObjectIdentity, ObjectPatterns, key => IsOfMaterials(key, database)));
            sections.Add(ParametersOnlyIn("Parameters only in the Excel", "Parameters only in the Excel", ComparisonSectionKind.Difference,
                Missing(excel.Parameters, database.Parameters)));
            sections.Add(Section("Parameters filed under another set", ComparisonSectionKind.Difference,
                new[] { Headings.InTheExcel, Headings.InTheDatabase },
                refiled.OrderBy(pair => pair.Key, NaturalOrder.Instance).Select(pair => new ComparisonRow(pair.Key, pair.Value))));
            sections.Add(Kinds(excel, database));
            sections.Add(OnlyIn("Materials only in the Excel", Materials, excel.Materials, database.Materials, ComparisonSectionKind.Difference,
                row => !ObjectMaterial.IsGlobal(row.Key)));
            sections.Add(OnlyIn("Materials only in the database", Materials, database.Materials, excel.Materials, ComparisonSectionKind.Difference,
                row => true));
            sections.Add(Facts("Materials that differ", Materials, excel.Materials, database.Materials));
            sections.AddRange(Values(Materials, excel, database, MaterialIdentity, MaterialPatterns, key => false));

            sections.Add(Conflicts("Given twice in the Excel", "Given twice in the Excel, differently. Only the first is compared.", excel.Conflicts));
            sections.Add(Conflicts("Given twice in the database", "Given twice in the database, differently. Only the first is compared.",
                database.Conflicts));
            sections.Add(new ComparisonSection("Remarks about the workbook",
                "The Excel reader's remarks about the workbook. What it left out isn't compared.", ComparisonSectionKind.Remark,
                new[] { Headings.Remark }, excel.Remarks.Select(remark => new ComparisonRow(remark))));

            sections.Add(OnlyIn("Global materials only in the Excel",
                "By design: global materials only in the Excel. In the database they belong to no project.",
                Materials, excel.Materials, database.Materials, ComparisonSectionKind.ByDesign, row => ObjectMaterial.IsGlobal(row.Key)));
            sections.Add(ParametersOnlyIn("Parameters only in the database",
                "By design: parameters only in the database. Its dictionary holds more than the workbook.", ComparisonSectionKind.ByDesign,
                Missing(database.Parameters, excel.Parameters)));
            return new LoadComparison(excel, database, sections);
        }

        /// <summary>The whole comparison, every part with its headings and rows, tab-separated: Copy everything.</summary>
        public string ToText()
        {
            var text = new StringBuilder();
            text.Append(Title).Append(ComparisonSection.NewLine).Append(Summary).Append(ComparisonSection.NewLine);
            foreach (ComparisonSection section in Sections)
            {
                text.Append(ComparisonSection.NewLine)
                    .Append(section.Title + " (" + section.Count.ToString(CultureInfo.InvariantCulture) + ")")
                    .Append(ComparisonSection.NewLine)
                    .Append(section.ToTable());
            }
            return text.ToString();
        }

        private int Count(ComparisonSectionKind kind) => Sections.Where(section => section.Kind == kind).Sum(section => section.Count);

        // The values of what's in both: those that differ one by one, and those only one side has.
        private static IEnumerable<ComparisonSection> Values(
            Subject subject, LoadedProject excel, LoadedProject database,
            HashSet<string> identityNames, HashSet<string> patternNames, Func<string, bool> saysMadeOf)
        {
            IReadOnlyDictionary<string, LoadedRow> excelRows = subject == Objects ? excel.Objects : excel.Materials;
            IReadOnlyDictionary<string, LoadedRow> databaseRows = subject == Objects ? database.Objects : database.Materials;
            var differing = new List<ComparisonRow>();
            OneSide onlyExcel = new OneSide(excel, database), onlyDatabase = new OneSide(database, excel);
            OneSide identity = new OneSide(database, excel), patterns = new OneSide(excel, database), madeOf = new OneSide(excel, database);
            foreach (string key in excelRows.Keys.Where(databaseRows.ContainsKey).OrderBy(key => key, NaturalOrder.Instance))
            {
                LoadedRow inExcel = excelRows[key], inDatabase = databaseRows[key];
                foreach (KeyValuePair<string, LoadedValue> value in inExcel.Values.OrderBy(value => value.Key, NaturalOrder.Instance))
                {
                    LoadedValue other;
                    if (!inDatabase.Values.TryGetValue(value.Key, out other))
                        (HasName(value.Key, patternNames) ? patterns : saysMadeOf(value.Key) ? madeOf : onlyExcel).Add(value.Key, key, value.Value);
                    else if (!value.Value.IsSameAs(other))
                        differing.Add(new ComparisonRow(key, Label(value.Key, database, excel), value.Value.Shown, other.Shown));
                }
                foreach (KeyValuePair<string, LoadedValue> value in inDatabase.Values
                             .Where(value => !inExcel.Values.ContainsKey(value.Key))
                             .OrderBy(value => value.Key, NaturalOrder.Instance))
                    (HasName(value.Key, identityNames) ? identity : onlyDatabase).Add(value.Key, key, value.Value);
            }

            yield return Section(subject.Name + " values that differ", ComparisonSectionKind.Difference,
                new[] { subject.Heading, Headings.Parameter, Headings.Excel, Headings.Database }, differing);
            yield return onlyExcel.Section(subject.Name + " values only in the Excel", subject.Name + " values only in the Excel",
                ComparisonSectionKind.Difference, subject.Heading, Headings.Excel);
            yield return onlyDatabase.Section(subject.Name + " values only in the database", subject.Name + " values only in the database",
                ComparisonSectionKind.Difference, subject.Heading, Headings.Database);
            yield return identity.Section("What identifies " + subject.OneOf,
                "By design: what identifies " + subject.OneOf + ". The Excel reader leaves it out, the database holds it as a value.",
                ComparisonSectionKind.ByDesign, subject.Heading, Headings.Database);
            yield return patterns.Section("Fill patterns",
                "By design: fill patterns. The database holds them with the material, and they're compared there.",
                ComparisonSectionKind.ByDesign, subject.Heading, Headings.Excel);
            yield return madeOf.Section("What an object is made of",
                "By design: what an object is made of, among its values. The database holds it once, and it's compared there.",
                ComparisonSectionKind.ByDesign, subject.Heading, Headings.Excel);
        }

        private static bool IsOfMaterials(string key, LoadedProject database)
        {
            LoadedParameter parameter;
            return database.Parameters.TryGetValue(key, out parameter) && parameter.IsOfMaterials;
        }

        // The Excel's parameters that the database has once more under another set: the same group and name, and
        // only one of them on each side.
        private static Dictionary<string, string> Refiled(LoadedProject excel, LoadedProject database)
        {
            var refiled = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            ILookup<string, LoadedParameter> databaseOnly = Missing(database.Parameters, excel.Parameters)
                .ToLookup(parameter => GroupAndName(parameter.Key), StringComparer.OrdinalIgnoreCase);
            foreach (IGrouping<string, LoadedParameter> inExcel in Missing(excel.Parameters, database.Parameters)
                         .GroupBy(parameter => GroupAndName(parameter.Key), StringComparer.OrdinalIgnoreCase))
            {
                List<LoadedParameter> inDatabase = databaseOnly[inExcel.Key].ToList();
                if (inExcel.Count() == 1 && inDatabase.Count == 1)
                    refiled.Add(inExcel.Single().Key, inDatabase[0].Key);
            }
            return refiled;
        }

        // "SPE-Betonstahl Mat.-ID" of BAU-SPE-Betonstahl Mat.-ID.
        private static string GroupAndName(string key)
        {
            int dash = key.IndexOf('-');
            return dash < 0 ? key : key.Substring(dash + 1);
        }

        // What an object or material is besides its values: the material it's made of; a material's name, group and fill patterns.
        private static ComparisonSection Facts(string name, Subject subject,
            IReadOnlyDictionary<string, LoadedRow> excelRows, IReadOnlyDictionary<string, LoadedRow> databaseRows)
        {
            var rows = new List<ComparisonRow>();
            foreach (string key in excelRows.Keys.Where(databaseRows.ContainsKey).OrderBy(key => key, NaturalOrder.Instance))
            {
                IReadOnlyDictionary<string, string> inExcel = excelRows[key].Facts, inDatabase = databaseRows[key].Facts;
                foreach (string fact in inExcel.Keys.Union(inDatabase.Keys, StringComparer.OrdinalIgnoreCase))
                {
                    string mine = Fact(inExcel, fact), other = Fact(inDatabase, fact);
                    if (!string.Equals(mine, other, StringComparison.Ordinal))
                        rows.Add(new ComparisonRow(key, fact, mine, other));
                }
            }
            return Section(name, ComparisonSectionKind.Difference,
                new[] { subject.Heading, Headings.What, Headings.Excel, Headings.Database }, rows);
        }

        private static string Fact(IReadOnlyDictionary<string, string> facts, string name)
        {
            string value;
            return facts.TryGetValue(name, out value) ? value : "";
        }

        private static ComparisonSection Kinds(LoadedProject excel, LoadedProject database) =>
            new ComparisonSection("Parameters Revit takes differently", "Parameters that Revit takes differently", ComparisonSectionKind.Difference,
                new[] { Headings.Parameter, Headings.Excel, Headings.Database },
                excel.Parameters.Values
                    .Where(parameter => database.Parameters.ContainsKey(parameter.Key))
                    .Select(parameter => Tuple.Create(parameter, database.Parameters[parameter.Key]))
                    .Where(pair => !string.Equals(pair.Item1.Kind, pair.Item2.Kind, StringComparison.Ordinal))
                    .OrderBy(pair => pair.Item1.Key, NaturalOrder.Instance)
                    .Select(pair => new ComparisonRow(pair.Item1.Key, pair.Item1.Kind, pair.Item2.Kind)));

        private static ComparisonSection OnlyIn(string name, Subject subject,
            IReadOnlyDictionary<string, LoadedRow> rows, IReadOnlyDictionary<string, LoadedRow> others,
            ComparisonSectionKind kind, Func<LoadedRow, bool> which) =>
            OnlyIn(name, name, subject, rows, others, kind, which);

        // A row each, with how many values it has.
        private static ComparisonSection OnlyIn(string name, string title, Subject subject,
            IReadOnlyDictionary<string, LoadedRow> rows, IReadOnlyDictionary<string, LoadedRow> others,
            ComparisonSectionKind kind, Func<LoadedRow, bool> which) =>
            new ComparisonSection(name, title, kind, new[] { subject.Heading, Headings.Values }, rows.Values
                .Where(row => !others.ContainsKey(row.Key) && which(row))
                .OrderBy(row => row.Key, NaturalOrder.Instance)
                .Select(row => new ComparisonRow(row.Key, row.Values.Count.ToString(CultureInfo.InvariantCulture))));

        private static ComparisonSection ParametersOnlyIn(string name, string title, ComparisonSectionKind kind, IEnumerable<LoadedParameter> parameters) =>
            new ComparisonSection(name, title, kind, new[] { Headings.Parameter, Headings.TypeInRevit },
                parameters.Select(parameter => new ComparisonRow(parameter.Key, parameter.Kind)));

        private static ComparisonSection Conflicts(string name, string title, IEnumerable<LoadedConflict> conflicts) =>
            new ComparisonSection(name, title, ComparisonSectionKind.Difference,
                new[] { Headings.Id, Headings.What, Headings.First, Headings.Second },
                conflicts.Select(conflict => new ComparisonRow(conflict.Key, conflict.What, conflict.First, conflict.Second)));

        private static ComparisonSection Section(string name, ComparisonSectionKind kind, IReadOnlyList<string> columns, IEnumerable<ComparisonRow> rows) =>
            new ComparisonSection(name, name, kind, columns, rows);

        private static IEnumerable<LoadedParameter> Missing(
            IReadOnlyDictionary<string, LoadedParameter> parameters, IReadOnlyDictionary<string, LoadedParameter> others) =>
            parameters.Values.Where(parameter => !others.ContainsKey(parameter.Key)).OrderBy(parameter => parameter.Key, NaturalOrder.Instance);

        private static string Summarize(LoadedProject excel, LoadedProject database) =>
            "Excel: " + Counted(excel.Objects.Count, excel.Materials.Count) + ". Database: " + Counted(database.Objects.Count, database.Materials.Count)
            + ". In both: " + Counted(excel.Objects.Keys.Count(database.Objects.ContainsKey), excel.Materials.Keys.Count(database.Materials.ContainsKey)) + ".";

        private static string Counted(int objects, int materials) =>
            PaneTexts.Count(objects, "object", "objects") + ", " + PaneTexts.Count(materials, "material", "materials");

        // The dictionary name at the key's end: "Dicke" in BAU-GEO-Dicke, "Material-ID" in IDE-KAT-Material-ID.
        private static bool HasName(string parameterKey, HashSet<string> names)
        {
            string[] parts = parameterKey.Split(new[] { '-' }, 3);
            return parts.Length == 3 && names.Contains(parts[2]);
        }

        // The key, and the name where the key doesn't already say it, e.g. "PRI-MAT-Material-ID (Material-ID (Produktinformation))".
        private static string Label(string key, LoadedProject first, LoadedProject second)
        {
            LoadedParameter parameter;
            string name = first.Parameters.TryGetValue(key, out parameter) || second.Parameters.TryGetValue(key, out parameter) ? parameter.Name : key;
            return name == key || key.EndsWith("-" + name, StringComparison.Ordinal) ? key : key + " (" + name + ")";
        }

        private static HashSet<string> Names(params string[] names) => new HashSet<string>(names, StringComparer.OrdinalIgnoreCase);

        // Objects or materials, as the parts name them.
        private sealed class Subject
        {
            public Subject(string name, string oneOf, string heading)
            {
                Name = name;
                OneOf = oneOf;
                Heading = heading;
            }

            /// <summary>"Object", as in "Object values that differ".</summary>
            public string Name { get; }

            /// <summary>"an object".</summary>
            public string OneOf { get; }

            /// <summary>The heading of the column that names it: Bauteil_ID or Material-ID.</summary>
            public string Heading { get; }
        }

        // Values only one side has: a row each, by parameter, then by object or material.
        private sealed class OneSide
        {
            private readonly LoadedProject _first;
            private readonly LoadedProject _second;
            private readonly Dictionary<string, List<ComparisonRow>> _byParameter =
                new Dictionary<string, List<ComparisonRow>>(StringComparer.OrdinalIgnoreCase);

            // The side the values come from names the parameter first.
            public OneSide(LoadedProject first, LoadedProject second)
            {
                _first = first;
                _second = second;
            }

            public void Add(string parameterKey, string rowKey, LoadedValue value)
            {
                List<ComparisonRow> rows;
                if (!_byParameter.TryGetValue(parameterKey, out rows))
                {
                    rows = new List<ComparisonRow>();
                    _byParameter.Add(parameterKey, rows);
                }
                rows.Add(new ComparisonRow(rowKey, Label(parameterKey, _first, _second), value.Shown));
            }

            public ComparisonSection Section(string name, string title, ComparisonSectionKind kind, string rowHeading, string valueHeading) =>
                new ComparisonSection(name, title, kind, new[] { rowHeading, Headings.Parameter, valueHeading },
                    _byParameter.OrderBy(parameter => parameter.Key, NaturalOrder.Instance).SelectMany(parameter => parameter.Value));
        }

        // The columns' headings.
        private static class Headings
        {
            public const string BauteilId = "Bauteil_ID";
            public const string MaterialId = "Material-ID";
            public const string Parameter = "Parameter";
            public const string Excel = "Excel";
            public const string Database = "Database";
            public const string Values = "Values";
            public const string What = "What";
            public const string TypeInRevit = LoadedConflict.TypeInRevit;
            public const string InTheExcel = "In the Excel";
            public const string InTheDatabase = "In the database";
            public const string Id = "ID";
            public const string First = "First";
            public const string Second = "Second";
            public const string Remark = "Remark";
        }
    }

    /// <summary>What a part of the comparison means, in the order they're listed.</summary>
    public enum ComparisonSectionKind
    {
        /// <summary>The two sources don't give the same.</summary>
        Difference,

        /// <summary>The Excel reader left something out or questions it, so it isn't compared.</summary>
        Remark,

        /// <summary>The two differ, and are known to.</summary>
        ByDesign,
    }

    /// <summary>One part of the comparison: a table with a row per object, parameter, value or material. Immutable.</summary>
    public sealed class ComparisonSection
    {
        /// <summary>Between lines of what's copied, as Windows and Excel take it.</summary>
        internal const string NewLine = TabText.NewLine;

        internal ComparisonSection(string name, string title, ComparisonSectionKind kind, IEnumerable<string> columns, IEnumerable<ComparisonRow> rows)
        {
            Name = name;
            Title = title;
            Kind = kind;
            Columns = new ReadOnlyCollection<string>(columns.ToList());
            Rows = new ReadOnlyCollection<ComparisonRow>(rows.ToList());
        }

        /// <summary>For its tab, e.g. "Fill patterns".</summary>
        public string Name { get; }

        /// <summary>The sentence over its table, e.g. "By design: fill patterns. The database holds them with the material, …".</summary>
        public string Title { get; }

        public ComparisonSectionKind Kind { get; }

        /// <summary>What its tab is listed under: "Differences", "Not compared" or "By design".</summary>
        public string Heading => Kind == ComparisonSectionKind.Difference ? "Differences"
            : Kind == ComparisonSectionKind.Remark ? "Not compared"
            : "By design";

        /// <summary>The columns' headings; each row has a cell for each.</summary>
        public IReadOnlyList<string> Columns { get; }

        public IReadOnlyList<ComparisonRow> Rows { get; }

        /// <summary>How many objects, parameters, values or materials: a row each.</summary>
        public int Count => Rows.Count;

        /// <summary>Over the table: "12 rows", or "3 of 12 rows" while Find keeps some.</summary>
        public string RowCount(int shown) =>
            shown == Count
                ? PaneTexts.Count(Count, "row", "rows")
                : shown.ToString(CultureInfo.InvariantCulture) + " of " + PaneTexts.Count(Count, "row", "rows");

        /// <summary>All its rows with the headings, tab-separated, so they paste into Excel as columns.</summary>
        public string ToTable() => ToTable(Rows);

        /// <summary>
        /// The rows given, in their order, with the headings, tab-separated. A cell with a tab, a line break or a quote is
        /// quoted as Excel quotes it, so it stays one cell.
        /// </summary>
        public string ToTable(IEnumerable<ComparisonRow> rows)
        {
            if (rows == null)
                throw new ArgumentNullException(nameof(rows));
            return TabText.Of(Columns, rows.Select(row => row.Cells));
        }
    }

    /// <summary>A row of a part of the comparison. Immutable.</summary>
    public sealed class ComparisonRow
    {
        internal ComparisonRow(params string[] cells)
        {
            Cells = new ReadOnlyCollection<string>(cells.Select(cell => cell ?? "").ToList());
        }

        /// <summary>A cell for each of its part's columns.</summary>
        public IReadOnlyList<string> Cells { get; }

        /// <summary>True when what's typed into Find is in one of its cells, whatever the case; always for nothing typed.</summary>
        public bool Matches(string find)
        {
            if (string.IsNullOrWhiteSpace(find))
                return true;
            string text = find.Trim();
            return Cells.Any(cell => cell.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0);
        }
    }

    /// <summary>
    /// Sorts rows by a column as a click on its heading asks: in natural order, so BT-201-01 comes before BT-1101-01 and 9
    /// before 10, then by the other cells, so rows that agree there keep one order.
    /// </summary>
    public sealed class ComparisonRowOrder : IComparer<ComparisonRow>, System.Collections.IComparer
    {
        private readonly int _column;
        private readonly bool _descending;

        public ComparisonRowOrder(int column, bool descending)
        {
            if (column < 0)
                throw new ArgumentOutOfRangeException(nameof(column));
            _column = column;
            _descending = descending;
        }

        public int Compare(ComparisonRow x, ComparisonRow y)
        {
            if (ReferenceEquals(x, y))
                return 0;
            if (x == null)
                return -1;
            if (y == null)
                return 1;
            int order = NaturalOrder.Instance.Compare(CellOf(x, _column), CellOf(y, _column));
            for (int i = 0; order == 0 && i < Math.Max(x.Cells.Count, y.Cells.Count); i++)
                order = NaturalOrder.Instance.Compare(CellOf(x, i), CellOf(y, i));
            return _descending ? -order : order;
        }

        /// <summary>For a WPF list's own sorting, which takes the older kind of comparer.</summary>
        int System.Collections.IComparer.Compare(object x, object y) => Compare(x as ComparisonRow, y as ComparisonRow);

        private static string CellOf(ComparisonRow row, int column) => column < row.Cells.Count ? row.Cells[column] : "";
    }
}
