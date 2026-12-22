// Shared source: keep identical in Revit.Addin.2024 / .2026 / .2027 apart from the namespace year.
// C# 7.3 / net48 floor - see PlanungsdatenbankLayout.cs for the full restriction list.
// Without Revit, so it's under tests: MH.RevitTools.Database.Tests\ExcelImport.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security;
using System.Text;

namespace Revit.Addin._2024.Services.Planungsdatenbank
{
    /// <summary>
    /// The IFC export's property sets, which the import writes from the Parameterliste each time it reads one
    /// (PARAMETER_PREFIXES.md, step P2c; the IFC export session's MH-PSETS.md, sections 2 and 3). It's in Revit's format for
    /// user-defined property sets: a block per Pset and side, IfcElement or IfcMaterial, and a line per parameter with the name
    /// the IFC shows, its IFC type and its name in Revit. The export makes its MH property sets from it.
    /// <para>
    /// There's one per Windows user, whichever Revit year reads the workbook: the last Parameterliste read is what the export
    /// gets, a test copy's too. The 2027 database link writes a second one beside it from the MH database, by the same rules
    /// (PARAMETER_PREFIXES.md, P6): the export reads the one its Property sets tab has ticked.
    /// </para>
    /// </summary>
    internal sealed class IfcPsetFile
    {
        internal const string FileName = "MH IFC Psets.txt";

        private const string Elements = "IfcElement";
        private const string Materials = "IfcMaterial";
        private const string MaterialCategory = "Material";
        private const string NewLine = "\r\n";

        // The line that starts a block; a name starting with it would be read as one.
        private const string BlockStart = "PropertySet:";

        // The IFC export's own property set (RevitPsetDefinition.NavigationSetName in its code): its reader takes no block of
        // that name from the file.
        private const string NavigationPset = "ProjectNavigation";

        private IfcPsetFile(string text, List<string> problems, List<string> notes)
        {
            Text = text;
            Problems = problems.AsReadOnly();
            Notes = notes.AsReadOnly();
        }

        /// <summary>Beside the add-in's shared parameter file, in <c>%LOCALAPPDATA%\MH\RevitTools\</c>: where the export looks.</summary>
        internal static string DefaultPath
        {
            get { return In(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)); }
        }

        internal static string In(string localAppData)
        {
            return Path.Combine(localAppData, "MH", "RevitTools", FileName);
        }

        /// <summary>The file's lines, each ending in CR LF.</summary>
        internal string Text { get; }

        /// <summary>Each parameter left out because the list has it wrong for the IFC, a line each: for the load's problems.</summary>
        internal IReadOnlyList<string> Problems { get; }

        /// <summary>Worth knowing: the parameters without a Pset, which aren't in the IFC, as meant.</summary>
        internal IReadOnlyList<string> Notes { get; }

        /// <summary>
        /// The file for the list. Its first lines, which Revit passes over, say which tool wrote it and when, and from which
        /// workbook: the export's report shows them.
        /// </summary>
        /// <param name="writer">E.g. "MH RevitTools 5.4.0.0".</param>
        /// <param name="written">Now, in local time.</param>
        /// <param name="workbook">The workbook's path.</param>
        /// <param name="workbookSaved">When the workbook had been saved, in local time.</param>
        /// <param name="types">The Revit data types the list's rows name (P8); none when null.</param>
        internal static IfcPsetFile From(ParameterListResult list, string writer, DateTime written, string workbook, DateTime workbookSaved,
            ListedTypes types = null)
        {
            return From(list, writer, written,
                workbook + " (last changed " + Minute(workbookSaved) + "), sheet " + PlanungsdatenbankLayout.Sheets.Parameters,
                PlanungsdatenbankLayout.Sheets.Parameters, types);
        }

        /// <summary>
        /// The file for a list from elsewhere than a workbook, by the same rules: the 2027 database link makes one from the MH
        /// database (PARAMETER_PREFIXES.md, P6).
        /// </summary>
        /// <param name="writer">E.g. "MH RevitTools 5.4.0.0".</param>
        /// <param name="written">Now, in local time.</param>
        /// <param name="from">What the second line names after "# from ": where the list comes from, and when it was read.</param>
        /// <param name="source">What each of <see cref="Problems"/> starts with, as "Parameterliste" does for a workbook's.</param>
        /// <param name="types">The Revit data types the list's rows name (P8); none when null.</param>
        internal static IfcPsetFile From(ParameterListResult list, string writer, DateTime written, string from, string source,
            ListedTypes types = null)
        {
            if (list == null) throw new ArgumentNullException("list");
            if (types == null) types = ListedTypes.None;

            var problems = new List<string>();
            var withoutPset = new List<string>();
            var blocks = new List<Block>();
            foreach (ParameterListRow parameter in ParametersOf(list))
            {
                if (parameter.Pset.Length == 0)
                {
                    withoutPset.Add(parameter.RevitName);
                    continue;
                }

                string type;
                string problem = ProblemWith(parameter, types, out type);
                if (problem != null)
                {
                    problems.Add(LeftOut(source, parameter) + problem);
                    continue;
                }

                foreach (string side in SidesOf(parameter))
                {
                    Block block = blocks.FirstOrDefault(each => each.Side == side && Same(each.Name, parameter.Pset));
                    if (block == null)
                    {
                        block = new Block(parameter.Pset, side);
                        blocks.Add(block);
                    }

                    // In a Pset each name once (decision 6), as the IFC can't have it twice.
                    Line already = block.Lines.FirstOrDefault(line => Same(line.Parameter.Name, parameter.Name));
                    if (already == null)
                    {
                        block.Lines.Add(new Line(parameter, type));
                        continue;
                    }
                    problems.Add(LeftOut(source, parameter) + "the Pset \"" + block.Name + "\" for " + (side == Elements ? "elements" : "materials") +
                        " has \"" + already.Parameter.Name + "\" already (\"" + already.Parameter.RevitName + "\", " +
                        already.Parameter.Where + ").");
                }
            }

            var notes = new List<string>();
            if (withoutPset.Count > 0)
            {
                notes.Add("IFC property sets: " + withoutPset.Count + " parameter(s) have no Pset, so they aren't in the IFC: " +
                    string.Join(", ", withoutPset) + ".");
            }
            return new IfcPsetFile(TextOf(blocks, writer, written, from), problems, notes);
        }

        /// <summary>
        /// Writes the file for the list at <paramref name="path"/>, and adds to the load's problems and notes what it leaves out
        /// and whether it's written. A list without parameters leaves the file as it is, as the export would drop every property
        /// set it had from it. Neither that nor a file that can't be written stops the import: the export keeps the one before.
        /// </summary>
        /// <param name="writer">E.g. "MH RevitTools 5.4.0.0".</param>
        /// <param name="written">Now, in local time.</param>
        /// <param name="workbook">The workbook's path.</param>
        /// <param name="workbookSaved">When the workbook had been saved, in local time.</param>
        /// <param name="types">The Revit data types the list's rows name (P8); none when null.</param>
        internal static void WriteFor(ParameterListResult list, string path, string writer, DateTime written, string workbook,
            DateTime workbookSaved, List<string> problems, List<string> notes, ListedTypes types = null)
        {
            if (list == null) throw new ArgumentNullException("list");

            if (list.Parameters.Count == 0)
            {
                notes.Add("The IFC property set file " + path + " stays as it was: the Parameterliste gave no parameters.");
                return;
            }

            IfcPsetFile file = From(list, writer, written, workbook, workbookSaved, types);
            problems.AddRange(file.Problems);
            notes.AddRange(file.Notes);

            string whyNot = file.WhyNotWritten(path);
            if (whyNot == null) notes.Add("IFC property sets written to " + path + ".");
            else problems.Add("The IFC property set file " + path + " couldn't be written, so the IFC export still has the one before: " +
                whyNot);
        }

        /// <summary>
        /// Writes it at <paramref name="path"/>, folder and all, in UTF-8 with its mark: beside it first, and then in its place,
        /// so the export never reads half of it.
        /// </summary>
        /// <exception cref="IOException">It can't be written. The one that was there stays.</exception>
        /// <exception cref="UnauthorizedAccessException">It may not be written. The one that was there stays.</exception>
        internal void Write(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string beside = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(beside, Text, new UTF8Encoding(true));
                if (File.Exists(path)) File.Replace(beside, path, null);
                else File.Move(beside, path);
            }
            finally
            {
                Delete(beside);
            }
        }

        /// <summary>Writes it at <paramref name="path"/>: null when it's written; else why not. The one that was there stays.</summary>
        internal string WhyNotWritten(string path)
        {
            try
            {
                // Windows may give no %LOCALAPPDATA%; then it would land wherever Revit's current folder is.
                if (!Path.IsPathRooted(path)) return "it has no folder, as Windows gave no %LOCALAPPDATA%.";

                Write(path);
                return null;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is NotSupportedException ||
                ex is SecurityException || ex is ArgumentException)
            {
                return ex.Message;
            }
        }

        // The list's parameters, and Bauteil_ID's row when only its Revit column kept it out (decision 15), in the sheet's order.
        private static IEnumerable<ParameterListRow> ParametersOf(ParameterListResult list)
        {
            ParameterListRow identity = list.Identity;
            if (identity == null || list.Parameters.Any(parameter => Same(parameter.RevitName, identity.RevitName)))
                return list.Parameters;
            return list.Parameters.Concat(new[] { identity }).OrderBy(parameter => parameter.SheetRow);
        }

        // Null when it can go into the file, with its IFC type.
        private static string ProblemWith(ParameterListRow parameter, ListedTypes types, out string type)
        {
            RevitTypeChoice chosen = types.For(parameter.RevitName);
            type = chosen != null ? TypeOf(chosen.Kind, parameter.Unit) : TypeOf(parameter.DataType, parameter.Unit);
            if (parameter.Pset.StartsWith("Pset_", StringComparison.OrdinalIgnoreCase))
                return "its Pset \"" + parameter.Pset + "\" starts with Pset_, which is buildingSMART's.";
            if (Same(parameter.Pset, NavigationPset))
                return "its Pset \"" + parameter.Pset + "\" is the IFC export's own.";
            // Its Einheit gives a measure its IFC type: from one of another kind, a Länge in [kg] would be a mass there.
            if (chosen != null && chosen.Kind == RevitTypeKind.Measure && chosen.Unit == null)
                return "it has no " + PlanungsdatenbankLayout.Labels.Unit + " that Revit has for " + parameter.DataType + ".";
            if (type == null)
                return "the IFC export has no type for " + parameter.DataType + (parameter.Unit.Length > 0 ? " in " + parameter.Unit : "") + ".";
            if (Unwritable(parameter.Name) || Unwritable(parameter.Pset) || Unwritable(parameter.RevitName))
                return "its name, Revit name or Pset has a tab or a line break, which the file can't hold.";
            if (parameter.Name.StartsWith("#", StringComparison.Ordinal) ||
                parameter.Name.StartsWith(BlockStart, StringComparison.OrdinalIgnoreCase))
                return "its name starts with # or " + BlockStart + ", so the file would read it as a note or a Pset.";
            return null;
        }

        // MH-PSETS.md, section 3. Null when the IFC export has none: a [double] in a unit other than a length's.
        private static string TypeOf(string dataType, string unit)
        {
            string per = Bare(unit);
            switch (Bare(dataType))
            {
                case "string":
                case "gpx":
                    return "Text";
                case "integer":
                    return "Integer";
                case "boolean":
                    return "Boolean";
                case "url":
                    return "URIReference";
                case "date":
                    return "Date";
                case "double":
                    // As the import makes it: a measure in the table's units, a number without one.
                    return per.Length == 0 || per == "-" ? "Real" : MeasureOf(per);
                default:
                    return null;
            }
        }

        // A row whose Datentyp is one of Revit's data types (P8), by what the type holds: a measure by its Einheit, as a
        // [double]'s. Allgemein / Text, for one that can't be, is Text.
        private static string TypeOf(RevitTypeKind kind, string unit)
        {
            switch (kind)
            {
                case RevitTypeKind.Text:
                    return "Text";
                case RevitTypeKind.Url:
                    return "URIReference";
                case RevitTypeKind.Integer:
                    return "Integer";
                case RevitTypeKind.YesNo:
                    return "Boolean";
                case RevitTypeKind.Number:
                    return "Real";
                case RevitTypeKind.Measure:
                    return MeasureOf(Bare(unit));
                default:
                    return null;
            }
        }

        // The IFC session's table (MH-PSETS.md, section 3; its reply of 2026-12-19): a measure's IFC type by its unit, without
        // brackets and in lower case. Null for any other unit: such a property stays out and is listed until both sides add it.
        private static string MeasureOf(string unit)
        {
            switch (unit)
            {
                case "m":
                case "mm":
                case "cm":
                    return "Length";
                case "m²":
                case "m2":
                    return "Area";
                case "m³":
                case "m3":
                    return "Volume";
                case "°":
                case "grad":
                    return "PlaneAngle";
                case "n":
                case "kn":
                    return "Force";
                case "kg":
                case "t":
                    return "Mass";
                default:
                    return null;
            }
        }

        // The Kategorie's sides: IfcMaterial for Material, IfcElement for any other, both when it names both.
        private static List<string> SidesOf(ParameterListRow parameter)
        {
            string[] categories = parameter.Category.Split(';')
                .Select(category => category.Trim()).Where(category => category.Length > 0).ToArray();
            var sides = new List<string>();
            if (categories.Any(category => !Same(category, MaterialCategory))) sides.Add(Elements);
            if (categories.Any(category => Same(category, MaterialCategory))) sides.Add(Materials);
            return sides;
        }

        private static string TextOf(List<Block> blocks, string writer, DateTime written, string from)
        {
            var text = new StringBuilder();
            text.Append("# MH IFC property sets, written by ").Append(writer).Append(" on ").Append(Minute(written)).Append(NewLine);
            text.Append("# from ").Append(from).Append(NewLine);

            // The elements' first, then the materials', each in the list's order.
            foreach (Block block in blocks.Where(each => each.Side == Elements).Concat(blocks.Where(each => each.Side == Materials)))
            {
                text.Append(BlockStart).Append('\t').Append(block.Name).Append("\tI\t").Append(block.Side).Append(NewLine);
                foreach (Line line in block.Lines)
                {
                    text.Append('\t').Append(line.Parameter.Name).Append('\t').Append(line.Type).Append('\t')
                        .Append(line.Parameter.RevitName).Append(NewLine);
                }
            }
            return text.ToString();
        }

        // "Parameterliste, row 31 (Nr 25): "PRI-DAT-Ordner" isn't in the IFC: "
        private static string LeftOut(string source, ParameterListRow parameter)
        {
            return source + ", " + parameter.Where + ": \"" + parameter.RevitName + "\" isn't in the IFC: ";
        }

        /// <summary>A time as the file's first lines give it, e.g. 2026-12-03 14:05.</summary>
        internal static string Minute(DateTime time)
        {
            return time.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
        }

        private static string Bare(string text)
        {
            return (text ?? string.Empty).Trim('[', ']', ' ').ToLowerInvariant();
        }

        private static bool Unwritable(string text)
        {
            return text.IndexOfAny(new[] { '\t', '\r', '\n' }) >= 0;
        }

        private static bool Same(string one, string other)
        {
            return string.Equals(one, other, StringComparison.OrdinalIgnoreCase);
        }

        // One left beside it only stays there.
        private static void Delete(string path)
        {
            try
            {
                if (File.Exists(path)) File.Delete(path);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        /// <summary>A Pset on one side, with its lines in the list's order.</summary>
        private sealed class Block
        {
            internal Block(string name, string side)
            {
                Name = name;
                Side = side;
                Lines = new List<Line>();
            }

            internal string Name { get; }

            internal string Side { get; }

            internal List<Line> Lines { get; }
        }

        /// <summary>A parameter in a Pset, with its IFC type.</summary>
        private sealed class Line
        {
            internal Line(ParameterListRow parameter, string type)
            {
                Parameter = parameter;
                Type = type;
            }

            internal ParameterListRow Parameter { get; }

            internal string Type { get; }
        }
    }
}
