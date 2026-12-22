// Shared source: keep identical in Revit.Addin.2024 / .2026 / .2027.
// C# 7.3 / net48 floor - see PlanungsdatenbankLayout.cs for the full restriction list.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Autodesk.Revit.ApplicationServices;
using ClosedXML.Excel;

namespace Revit.Addin._2024.Services.Planungsdatenbank
{
    /// <summary>
    /// What one read of a Planungsdatenbank workbook produced.
    /// <para>
    /// Returned rather than written into <c>ExcelParser</c>'s statics on purpose: this reader is
    /// additive, so nothing that works today can change behaviour because of it. Wiring it into
    /// the command is a separate, later step.
    /// </para>
    /// </summary>
    internal sealed class PlanungsdatenbankParseResult
    {
        /// <summary>Family parameter definitions, keyed by parameter name.</summary>
        internal Dictionary<string, ParamMetaData> ParameterDefinitions { get; private set; }

        /// <summary>Material parameter definitions, keyed by parameter name.</summary>
        internal Dictionary<string, ParamMetaData> MaterialParameterDefinitions { get; private set; }

        /// <summary>
        /// The parameter that connects an element to its row, Bauteil_ID. The modellers type it in by hand, so it
        /// belongs in the shared parameter file, where they get it from. It isn't among
        /// <see cref="ParameterDefinitions"/>, because it's never added to a family and never written.
        /// </summary>
        internal Dictionary<string, ParamMetaData> IdentityDefinitions { get; private set; }

        /// <summary>
        /// Family values: key is the row's Bauteil_ID (see <see cref="ElementKey"/>), value is
        /// parameter name to value. Only cells carrying a real value are present - skipped cells
        /// are absent rather than empty, so a caller cannot accidentally write a blank over
        /// something the modeller set.
        /// </summary>
        internal Dictionary<string, Dictionary<string, string>> FamilyData { get; private set; }

        /// <summary>Material values, keyed by Material-ID.</summary>
        internal Dictionary<string, Dictionary<string, string>> MaterialData { get; private set; }

        /// <summary>
        /// Each material row's own fields by Material-ID, a row the material can't be made of too: its name, its group and its
        /// fill patterns, read from their columns. The values in <see cref="MaterialData"/> are under the parameters' names.
        /// </summary>
        internal Dictionary<string, PlanungsdatenbankMaterial> MaterialFields { get; private set; }

        /// <summary>
        /// The names 5.3.x gave the columns that have a prefixed parameter now, each with the prefixed name or names: a model set
        /// up by 5.3.x has its parameters under these, and converting it deletes them (PARAMETER_PREFIXES.md, step P3).
        /// </summary>
        internal Dictionary<string, List<string>> PreviousNames { get; private set; }

        /// <summary>
        /// The Parameterliste as it was read: the IFC export's property set file is written from it (PARAMETER_PREFIXES.md, step
        /// P2c). Without parameters when the workbook has none to make.
        /// </summary>
        internal ParameterListResult Parameterliste { get; set; }

        /// <summary>
        /// The Revit data types the Parameterliste's rows name (P8), for the IFC export's file too; none when no row names one.
        /// </summary>
        internal ListedTypes ListedTypes { get; set; }

        /// <summary>
        /// Always empty for this format, and deliberately so. The old workbook marked whole
        /// parameters as modeller-owned in a dedicated row; this one marks individual cells, and
        /// those are already excluded from <see cref="FamilyData"/>. Kept so a caller can treat
        /// both formats through one shape.
        /// </summary>
        internal HashSet<string> ParametersToIgnore { get; private set; }

        /// <summary>Things that are wrong and a person should see. Empty means a clean read.</summary>
        internal List<string> Problems { get; private set; }

        /// <summary>Things worth knowing that are not wrong.</summary>
        internal List<string> Notes { get; private set; }

        /// <summary>Distinct <c>Datentyp</c> values seen, so unmapped ones can be reported.</summary>
        internal HashSet<string> DataTypesSeen { get; private set; }

        /// <summary>Distinct <c>Parametergruppe</c> values seen.</summary>
        internal HashSet<string> ParameterGroupsSeen { get; private set; }

        /// <summary>
        /// One entry per material to create in Revit, in sheet order. Plain records rather than
        /// <c>MaterialsDto</c>, whose constructor throws on bad input - converting happens when
        /// the result is loaded, where a bad row can be reported instead of aborting the read.
        /// </summary>
        internal List<PlanungsdatenbankMaterial> Materials { get; private set; }

        /// <summary>Materialname for each Material-ID - the join between the two sheets.</summary>
        internal Dictionary<string, string> MaterialNamesById { get; private set; }

        /// <summary>
        /// Which material each Bauteil gets: Bauteil_ID
        /// to Materialname. Resolved from the Bauteil's Material-ID, because Revit materials are
        /// named by Materialname - the same convention the old format followed.
        /// </summary>
        internal Dictionary<string, string> ElementMaterial { get; private set; }

        internal PlanungsdatenbankParseResult()
        {
            Materials = new List<PlanungsdatenbankMaterial>();
            MaterialNamesById = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            ElementMaterial = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            ParameterDefinitions = new Dictionary<string, ParamMetaData>(StringComparer.OrdinalIgnoreCase);
            MaterialParameterDefinitions = new Dictionary<string, ParamMetaData>(StringComparer.OrdinalIgnoreCase);
            IdentityDefinitions = new Dictionary<string, ParamMetaData>(StringComparer.OrdinalIgnoreCase);
            FamilyData = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
            MaterialData = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
            MaterialFields = new Dictionary<string, PlanungsdatenbankMaterial>(StringComparer.OrdinalIgnoreCase);
            PreviousNames = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            Parameterliste = new ParameterListResult(new ParameterListRow[0], new string[0], new string[0]);
            ListedTypes = ListedTypes.None;
            ParametersToIgnore = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Problems = new List<string>();
            Notes = new List<string>();
            DataTypesSeen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            ParameterGroupsSeen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }
    }

    /// <summary>A material as the workbook describes it, before it becomes a Revit material.</summary>
    internal sealed class PlanungsdatenbankMaterial
    {
        internal string MaterialId;
        internal string Name;

        /// <summary>
        /// The Materialgruppe - Beton, Metall, Kunststoff, Boden, Erdbau, Sonstiges. Material
        /// creation maps exactly these words to a Revit material class already.
        /// </summary>
        internal string Type;

        /// <summary>Never null: empty when the workbook has no pattern yet.</summary>
        internal string SurfacePattern = string.Empty;

        /// <summary>Never null: empty when the workbook has no pattern yet.</summary>
        internal string CutPattern = string.Empty;
    }

    /// <summary>
    /// Reads the Planungsdatenbank workbook: family parameters from <c>Objektdatenbank</c> and
    /// material parameters from <c>Materialdatenbank</c>.
    /// <para>
    /// The two sheets share one layout - label column B, label rows 2-11, data below - so one
    /// routine reads both and only the identity column differs.
    /// </para>
    /// </summary>
    internal static class PlanungsdatenbankParser
    {
        // 5.3.x named a header the sheet has twice with its Parameterset, e.g. "Beschreibung (Bauteilinformation)". Since the
        // prefixes every parameter is named by the rule; PreviousNames works the old names out, for converting a model.

        /// <summary>
        /// Reads the workbook at <paramref name="path"/>.
        /// </summary>
        /// <param name="app">Tries the Revit data types the Parameterliste names (<see cref="TypeTrials"/>).</param>
        /// <exception cref="InvalidDataException">A required sheet or label row is missing.</exception>
        internal static PlanungsdatenbankParseResult Read(string path, Application app)
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("Path is empty.", "path");
            if (!File.Exists(path)) throw new FileNotFoundException("Workbook not found.", path);

            var result = new PlanungsdatenbankParseResult();

            // Families are read before materials but refer to them by Material-ID, so the IDs are
            // collected here and resolved to names once both sheets are in.
            var materialIdByFamilyKey = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            using (var workbook = new XLWorkbook(path))
            {
                ParameterListResult list = ReadParameterList(workbook, result);
                result.Parameterliste = list;
                ListedTypes types = ReadListedTypes(list, app, result);
                result.ListedTypes = types;
                ReadObjects(workbook, list, types, result, materialIdByFamilyKey);
                ReadMaterials(workbook, list, types, result);
            }

            ResolveElementMaterials(materialIdByFamilyKey, result);

            if (result.ParameterDefinitions.Count == 0)
                result.Problems.Add("No family parameters were found in " + PlanungsdatenbankLayout.Sheets.Objects + ".");
            if (result.FamilyData.Count == 0)
                result.Problems.Add("No family rows were found in " + PlanungsdatenbankLayout.Sheets.Objects + ".");

            return result;
        }

        // --- Parameterliste ------------------------------------------------------------------

        /// <summary>
        /// The Parameterliste, which the parameters are made from (PARAMETER_PREFIXES.md). Its problems and notes go with the
        /// workbook's. Without the sheet there are no parameters, which the problems say once.
        /// </summary>
        private static ParameterListResult ReadParameterList(XLWorkbook workbook, PlanungsdatenbankParseResult result)
        {
            if (!SheetGrid.HasSheet(workbook, PlanungsdatenbankLayout.Sheets.Parameters))
            {
                result.Problems.Add("This workbook has no " + PlanungsdatenbankLayout.Sheets.Parameters +
                    " sheet, which the parameters are made from, so none is read.");
                return new ParameterListResult(new ParameterListRow[0], new string[0], new string[0]);
            }

            SheetGrid sheet = SheetGrid.Open(workbook, PlanungsdatenbankLayout.Sheets.Parameters);
            ParameterListResult list = ParameterList.Read(sheet.Text, sheet.LastRow, sheet.LastColumn);
            result.Problems.AddRange(list.Problems);
            result.Notes.AddRange(list.Notes);
            result.Notes.Add(PlanungsdatenbankLayout.Sheets.Parameters + ": " + list.Parameters.Count + " parameters.");
            return list;
        }

        /// <summary>
        /// The Revit data types the Parameterliste's Datentyp names, under each row's Disziplin (PARAMETER_PREFIXES.md, P8), for
        /// both sheets; why a parameter is made as Allgemein / Text instead goes with the workbook's problems, once. When no row
        /// names one, as in a workbook from before, every type comes from Datentyp and Einheit, as before, and Revit's aren't read.
        /// </summary>
        private static ListedTypes ReadListedTypes(ParameterListResult list, Application app, PlanungsdatenbankParseResult result)
        {
            ListedTypes types = ListedTypes.Of(list, () => RevitTypesFromRevit.Catalog(app));
            result.Problems.AddRange(types.Problems);
            if (types.Found + types.AsText > 0)
                result.Notes.Add(PlanungsdatenbankLayout.Sheets.Parameters + ": " + types.Found + " parameters have the Revit data type " +
                    "their " + PlanungsdatenbankLayout.Labels.DataType + " names" +
                    (types.AsText > 0 ? ", " + types.AsText + " are made as text instead" : string.Empty) + "; the others have " +
                    "theirs from the list's own " + PlanungsdatenbankLayout.Labels.DataType + " and " + PlanungsdatenbankLayout.Labels.Unit + ".");
            return types;
        }

        // --- shared column handling -----------------------------------------------------------

        /// <summary>One parameter column: where it is, and the name Revit will see.</summary>
        private sealed class Column
        {
            internal string Name;
            internal int Index;
        }

        /// <summary>
        /// Column number of a required header, by its exact text in the header row.
        /// </summary>
        /// <exception cref="InvalidDataException">
        /// The column is absent, which means the sheet is not the shape we expect - better to
        /// say so than to read a sheet that cannot be keyed.
        /// </exception>
        private static int FindColumn(SheetGrid sheet, int headerRow, string header)
        {
            foreach (KeyValuePair<string, int> candidate in sheet.HeaderColumns(headerRow))
            {
                if (string.Equals(candidate.Key, header, StringComparison.OrdinalIgnoreCase))
                    return candidate.Value;
            }
            throw new InvalidDataException("Sheet \"" + sheet.SheetName + "\" has no \"" + header + "\" column.");
        }

        /// <summary>True when any parameter column of the row holds something.</summary>
        private static bool RowHasAnyValue(SheetGrid sheet, int row, List<Column> columns)
        {
            foreach (Column column in columns)
            {
                if (sheet.Text(row, column.Index).Length > 0) return true;
            }
            return false;
        }

        /// <summary>As <see cref="FindColumn"/>, for a column the read can do without: 0 when absent.</summary>
        private static int TryFindColumn(SheetGrid sheet, int headerRow, string header)
        {
            foreach (KeyValuePair<string, int> candidate in sheet.HeaderColumns(headerRow))
            {
                if (string.Equals(candidate.Key, header, StringComparison.OrdinalIgnoreCase))
                    return candidate.Value;
            }
            return 0;
        }

        /// <summary>
        /// Turns a sheet's header row into the parameter columns to read, and registers a <see cref="ParamMetaData"/> for each.
        /// <para>
        /// Each column is the parameter of the Parameterliste that its own Pset-ID, Parametergruppen-ID and Parametername rows
        /// name, under its prefixed name (PARAMETER_PREFIXES.md), and it's made as the list says: data type, unit and group. A
        /// column the list hasn't is left out, and the problems say so.
        /// </para>
        /// <para>
        /// Both sheets share one layout, so this serves both; only the identity columns and the
        /// parameter target differ.
        /// </para>
        /// </summary>
        private static List<Column> PrepareColumns(
            SheetGrid sheet,
            string sheetName,
            HashSet<int> identityColumns,
            ParamMetaData.ParamTarget target,
            Dictionary<string, ParamMetaData> definitions,
            ParameterListResult parameterList,
            ListedTypes types,
            PlanungsdatenbankParseResult result)
        {
            var prepared = new List<Column>();

            // ReadParameterList has said why there's nothing to make the parameters from.
            if (parameterList.Parameters.Count == 0) return prepared;

            int nameRow = sheet.RequireLabelRow(PlanungsdatenbankLayout.Labels.ParameterName);
            int psetIdRow = sheet.RequireLabelRow(PlanungsdatenbankLayout.Labels.PsetId);
            int groupIdRow = sheet.RequireLabelRow(PlanungsdatenbankLayout.Labels.ParameterGroupId);
            int idRow = sheet.LabelRow(
                PlanungsdatenbankLayout.Labels.ParameterId,
                PlanungsdatenbankLayout.Labels.ParameterIdTypo);
            int setRow = sheet.LabelRow(PlanungsdatenbankLayout.Labels.ParameterSet);
            int groupRow = sheet.LabelRow(PlanungsdatenbankLayout.Labels.ParameterGroup);

            var unknownTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var unknownGroups = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // The name 5.3.x gave each column, so converting a model finds its old parameter.
            List<KeyValuePair<string, int>> headers = sheet.HeaderColumns(nameRow);
            List<string> previousNames = PreviousNames.Of(headers.Select(header => new PreviousNames.Column(
                header.Key,
                setRow > 0 ? sheet.Text(setRow, header.Value) : string.Empty,
                groupRow > 0 ? sheet.Text(groupRow, header.Value) : string.Empty,
                identityColumns.Contains(header.Value))).ToList());

            for (int i = 0; i < headers.Count; i++)
            {
                KeyValuePair<string, int> header = headers[i];
                if (identityColumns.Contains(header.Value)) continue;

                string problem;
                ParameterListRow listed = SheetColumns.Listed(sheetName, header.Key,
                    sheet.Text(psetIdRow, header.Value), sheet.Text(groupIdRow, header.Value), parameterList, out problem);
                if (listed == null)
                {
                    result.Problems.Add(problem);
                    continue;
                }

                string name = listed.RevitName;
                if (definitions.ContainsKey(name))
                {
                    result.Problems.Add(sheetName + ": two columns are both \"" + name + "\", so the later one was skipped.");
                    continue;
                }

                // The Revit data type its Datentyp names under its Disziplin, and the unit its values are converted from (P8);
                // null for one of the list's own, as [double], which decides with the Einheit as before.
                RevitTypeChoice chosen = types.For(name);

                string type = listed.DataType;
                string group = listed.Group;
                result.DataTypesSeen.Add(type);
                result.ParameterGroupsSeen.Add(group.Length == 0 ? "(blank)" : group);
                if (chosen == null && !ParamMetaData.IsKnownDatatype(type)) unknownTypes.Add(type);
                if (!ParamMetaData.IsKnownGroup(group)) unknownGroups.Add(group.Length == 0 ? "(blank)" : group);

                var meta = new ParamMetaData(name, group, type);
                meta.Target = target;
                meta.Unit = listed.Unit;
                if (chosen != null && chosen.IsFallback)
                {
                    // Allgemein / Text, as its own can't be (Yehia, 2026-12-19); ReadListedTypes has said why.
                    meta.Spec = Autodesk.Revit.DB.SpecTypeId.String.Text;
                }
                else if (chosen != null)
                {
                    meta.Spec = new Autodesk.Revit.DB.ForgeTypeId(chosen.Type.TypeId);
                    if (chosen.Unit != null) meta.SpecUnit = new Autodesk.Revit.DB.ForgeTypeId(chosen.Unit.UnitId);
                }

                // Revit's parameter Description: the stable Parameter-ID, the column's own, as Compare with Excel finds the
                // column by it.
                meta.Description = idRow > 0 ? sheet.Text(idRow, header.Value) : listed.Number;

                // Material family, e.g. Beton or Metall: the Parametergruppe.
                if (target == ParamMetaData.ParamTarget.Material) meta.MaterialType = group;

                definitions[name] = meta;
                prepared.Add(new Column { Name = name, Index = header.Value });

                string previous = previousNames[i];
                if (previous != null && !string.Equals(previous, name, StringComparison.OrdinalIgnoreCase))
                    AddPreviousName(result.PreviousNames, previous, name);
            }

            // An unmapped datatype is the dangerous one: the parameter would be created as text
            // and the run would still report success.
            if (unknownTypes.Count > 0)
            {
                var list = new List<string>(unknownTypes);
                result.Problems.Add(sheetName + ": datatype(s) not recognised and treated as text - " +
                    string.Join(", ", list.ToArray()) + ".");
            }
            if (unknownGroups.Count > 0)
            {
                var list = new List<string>(unknownGroups);
                result.Notes.Add(sheetName + ": parameter group(s) not recognised, placed under General - " +
                    string.Join(", ", list.ToArray()) + ".");
            }

            return prepared;
        }

        // --- Objektdatenbank ------------------------------------------------------------------

        private static void ReadObjects(
            XLWorkbook workbook,
            ParameterListResult list,
            ListedTypes types,
            PlanungsdatenbankParseResult result,
            Dictionary<string, string> materialIdByFamilyKey)
        {
            SheetGrid sheet = SheetGrid.Open(workbook, PlanungsdatenbankLayout.Sheets.Objects);
            int nameRow = sheet.RequireLabelRow(PlanungsdatenbankLayout.Labels.ParameterName);

            // Bauteil_ID is the connection: the modellers enter the same value on the element in
            // Revit, and that is what the element is matched by. See ElementKey.
            int idColumn = FindColumn(sheet, nameRow, PlanungsdatenbankLayout.Headers.BauteilId);

            // Optional: without it, families still read fine and simply get no material assigned.
            int materialIdColumn = TryFindColumn(sheet, nameRow, PlanungsdatenbankLayout.Headers.MaterialId);

            // Bauteil_ID is not a parameter to push into Revit: it's typed in by hand and must not be
            // overwritten. Bauteilnummer and Bauteilunternummer are parameters like any other (Yehia,
            // 2026-11-25). They were left out while the two of them were the key.
            var identity = new HashSet<int>();
            identity.Add(idColumn);
            result.IdentityDefinitions[PlanungsdatenbankLayout.Headers.BauteilId] = BauteilIdDefinition(sheet, idColumn);

            List<Column> columns = PrepareColumns(
                sheet, PlanungsdatenbankLayout.Sheets.Objects, identity,
                ParamMetaData.ParamTarget.FamilyElement, result.ParameterDefinitions, list, types, result);

            // Values.
            int firstDataRow = sheet.FirstDataRow();
            if (firstDataRow <= 0)
            {
                result.Problems.Add(PlanungsdatenbankLayout.Sheets.Objects + " has no data rows below its labels.");
                return;
            }

            int rowsRead = 0, rowsSkipped = 0;
            for (int row = firstDataRow; row <= sheet.LastRow; row++)
            {
                string idText = sheet.Text(row, idColumn);
                if (idText.Length == 0)
                {
                    // A row with nothing in it is just the end of the data. A row with values
                    // but no Bauteil_ID cannot be connected to anything - say so.
                    if (RowHasAnyValue(sheet, row, columns))
                    {
                        rowsSkipped++;
                        result.Problems.Add("Row " + row + ": no " + PlanungsdatenbankLayout.Headers.BauteilId +
                            ", so it cannot be matched to an element. Row skipped.");
                    }
                    continue;
                }

                string key = PlanungsdatenbankLayout.IsSkipped(idText)
                    ? null
                    : ElementKey.Normalise(idText, ExcelFormat.Planungsdatenbank);
                if (key == null)
                {
                    rowsSkipped++;
                    result.Problems.Add("Row " + row + ": " + PlanungsdatenbankLayout.Headers.BauteilId +
                        " is \"" + idText + "\", which is a placeholder, not an ID. Row skipped.");
                    continue;
                }

                if (result.FamilyData.ContainsKey(key))
                {
                    rowsSkipped++;
                    result.Problems.Add("Row " + row + ": " + PlanungsdatenbankLayout.Headers.BauteilId +
                        " " + key + " appears more than once. Only the first was kept.");
                    continue;
                }

                var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (Column column in columns)
                {
                    string raw = sheet.Text(row, column.Index);
                    // Absent rather than blank: a skipped cell must never be written over
                    // whatever the modeller already put in Revit.
                    if (PlanungsdatenbankLayout.IsSkipped(raw)) continue;
                    values[column.Name] = raw;
                }

                result.FamilyData[key] = values;
                rowsRead++;

                // [ET] here means an Einbauteil, which has no material - skipped like any marker.
                if (materialIdColumn > 0)
                {
                    string materialId = sheet.Text(row, materialIdColumn);
                    if (!PlanungsdatenbankLayout.IsSkipped(materialId))
                        materialIdByFamilyKey[key] = materialId;
                }
            }

            result.Notes.Add(PlanungsdatenbankLayout.Sheets.Objects + ": " + rowsRead + " rows, " +
                result.ParameterDefinitions.Count + " parameters" +
                (rowsSkipped > 0 ? ", " + rowsSkipped + " rows skipped" : "") + ".");
        }

        /// <summary>
        /// Bauteil_ID as a parameter. A text whatever the sheet's Datentyp says, because that's how it's matched
        /// (<see cref="ElementKey"/>).
        /// </summary>
        private static ParamMetaData BauteilIdDefinition(SheetGrid sheet, int column)
        {
            int groupRow = sheet.RequireLabelRow(PlanungsdatenbankLayout.Labels.ParameterGroup);
            int idRow = sheet.LabelRow(
                PlanungsdatenbankLayout.Labels.ParameterId,
                PlanungsdatenbankLayout.Labels.ParameterIdTypo);

            var meta = new ParamMetaData(PlanungsdatenbankLayout.Headers.BauteilId, sheet.Text(groupRow, column), "[string]");
            meta.Target = ParamMetaData.ParamTarget.FamilyElement;
            if (idRow > 0) meta.Description = sheet.Text(idRow, column);
            return meta;
        }

        // --- Materialdatenbank ----------------------------------------------------------------

        private static void ReadMaterials(
            XLWorkbook workbook, ParameterListResult list, ListedTypes types, PlanungsdatenbankParseResult result)
        {
            if (!SheetGrid.HasSheet(workbook, PlanungsdatenbankLayout.Sheets.Materials))
            {
                result.Notes.Add("This workbook has no " + PlanungsdatenbankLayout.Sheets.Materials +
                    " sheet, so no material data was read.");
                return;
            }

            SheetGrid sheet = SheetGrid.Open(workbook, PlanungsdatenbankLayout.Sheets.Materials);

            int nameRow = sheet.RequireLabelRow(PlanungsdatenbankLayout.Labels.ParameterName);
            int idColumn = FindColumn(sheet, nameRow, PlanungsdatenbankLayout.Headers.MaterialId);

            var identity = new HashSet<int>();
            identity.Add(idColumn);

            List<Column> columns = PrepareColumns(
                sheet, PlanungsdatenbankLayout.Sheets.Materials, identity,
                ParamMetaData.ParamTarget.Material, result.MaterialParameterDefinitions, list, types, result);

            // The material's own fields, read from their columns: the parameters' names are the prefixed ones.
            int nameColumn = TryFindColumn(sheet, nameRow, PlanungsdatenbankLayout.Headers.MaterialName);
            int groupColumn = TryFindColumn(sheet, nameRow, PlanungsdatenbankLayout.Headers.MaterialGroup);
            int surfaceColumn = TryFindColumn(sheet, nameRow, PlanungsdatenbankLayout.Headers.SurfacePattern);
            int cutColumn = TryFindColumn(sheet, nameRow, PlanungsdatenbankLayout.Headers.CutPattern);

            int firstDataRow = sheet.FirstDataRow();
            if (firstDataRow <= 0)
            {
                result.Problems.Add(PlanungsdatenbankLayout.Sheets.Materials + " has no data rows below its labels.");
                return;
            }

            int rowsRead = 0, patternsSeen = 0;
            for (int row = firstDataRow; row <= sheet.LastRow; row++)
            {
                string materialId = sheet.Text(row, idColumn);
                if (materialId.Length == 0) continue;
                if (PlanungsdatenbankLayout.IsSkipped(materialId)) continue;

                if (result.MaterialData.ContainsKey(materialId))
                {
                    result.Problems.Add("Row " + row + ": " + PlanungsdatenbankLayout.Headers.MaterialId +
                        " \"" + materialId + "\" appears more than once. Only the first was kept.");
                    continue;
                }

                var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (Column column in columns)
                {
                    string raw = sheet.Text(row, column.Index);
                    if (PlanungsdatenbankLayout.IsSkipped(raw)) continue;
                    values[column.Name] = raw;
                }

                result.MaterialData[materialId] = values;
                rowsRead++;

                var fields = new PlanungsdatenbankMaterial
                {
                    MaterialId = materialId,
                    Name = Cell(sheet, row, nameColumn),
                    Type = Cell(sheet, row, groupColumn),
                    SurfacePattern = Cell(sheet, row, surfaceColumn),
                    CutPattern = Cell(sheet, row, cutColumn)
                };
                result.MaterialFields[materialId] = fields;
                if (fields.SurfacePattern.Length > 0) patternsSeen++;
                if (fields.CutPattern.Length > 0) patternsSeen++;

                // The material to create in Revit. It is named by Materialname, as the old format
                // named materials from its name column; Material-ID stays the join key between
                // the sheets. Rows without a name or group cannot become a material and are
                // reported rather than created half-specified.
                string name = fields.Name;
                string type = fields.Type;
                if (name.Length == 0)
                {
                    result.Problems.Add("Row " + row + ": material \"" + materialId +
                        "\" has no " + PlanungsdatenbankLayout.Headers.MaterialName + ", so it cannot be created in Revit.");
                    continue;
                }

                string existingId;
                if (NameOwner(result.MaterialNamesById, name, out existingId))
                {
                    result.Problems.Add("Row " + row + ": materials \"" + existingId + "\" and \"" + materialId +
                        "\" share the name \"" + name + "\". Revit materials are named by Materialname, so only the first was kept.");
                    continue;
                }

                result.MaterialNamesById[materialId] = name;
                if (type.Length == 0)
                {
                    // Matches the old reader, which only created materials it had a type for.
                    result.Notes.Add("Material \"" + name + "\" has no " + PlanungsdatenbankLayout.Headers.MaterialGroup +
                        "; its parameters are read, but it is not created as a Revit material.");
                    continue;
                }

                // Its patterns are never null: MaterialsDto calls Trim() on them unguarded.
                result.Materials.Add(fields);
            }

            result.Notes.Add(PlanungsdatenbankLayout.Sheets.Materials + ": " + rowsRead + " materials, " +
                result.MaterialParameterDefinitions.Count + " parameters, " + result.Materials.Count + " to create in Revit.");

            // Patterns are read by label from the start, so this is reporting, not a gate. When
            // the office fills those columns in, the values simply start arriving.
            result.Notes.Add("Fill patterns (" + PlanungsdatenbankLayout.Headers.SurfacePattern + " / " +
                PlanungsdatenbankLayout.Headers.CutPattern + "): " + patternsSeen +
                " values present across " + rowsRead + " materials.");
        }

        /// <summary>
        /// Turns each Bauteil's Material-ID into the Materialname its Revit material carries.
        /// An ID with no matching material is reported - it means the two sheets disagree, and
        /// assigning nothing silently would hide that.
        /// </summary>
        private static void ResolveElementMaterials(
            Dictionary<string, string> materialIdByFamilyKey,
            PlanungsdatenbankParseResult result)
        {
            int resolved = 0;
            foreach (KeyValuePair<string, string> entry in materialIdByFamilyKey)
            {
                string name;
                if (result.MaterialNamesById.TryGetValue(entry.Value, out name))
                {
                    result.ElementMaterial[entry.Key] = name;
                    resolved++;
                }
                else
                {
                    result.Problems.Add("Bauteil " + entry.Key + " refers to " + PlanungsdatenbankLayout.Headers.MaterialId +
                        " \"" + entry.Value + "\", which is not in " + PlanungsdatenbankLayout.Sheets.Materials + ".");
                }
            }
            if (materialIdByFamilyKey.Count > 0)
                result.Notes.Add("Material assignment: " + resolved + " of " + materialIdByFamilyKey.Count + " Bauteile resolved to a material.");
        }

        // One old name can stand for a parameter of each sheet, e.g. Typ.
        private static void AddPreviousName(Dictionary<string, List<string>> previousNames, string previous, string name)
        {
            List<string> names;
            if (!previousNames.TryGetValue(previous, out names))
            {
                names = new List<string>();
                previousNames.Add(previous, names);
            }
            if (!names.Contains(name)) names.Add(name);
        }

        // A cell's value, empty for one that's left alone or a column that isn't there.
        private static string Cell(SheetGrid sheet, int row, int column)
        {
            if (column <= 0) return string.Empty;
            string text = sheet.Text(row, column);
            return PlanungsdatenbankLayout.IsSkipped(text) ? string.Empty : text.Trim();
        }

        /// <summary>True when another Material-ID already owns this name; returns that ID.</summary>
        private static bool NameOwner(Dictionary<string, string> namesById, string name, out string ownerId)
        {
            foreach (KeyValuePair<string, string> entry in namesById)
            {
                if (string.Equals(entry.Value, name, StringComparison.OrdinalIgnoreCase))
                {
                    ownerId = entry.Key;
                    return true;
                }
            }
            ownerId = null;
            return false;
        }
    }
}
