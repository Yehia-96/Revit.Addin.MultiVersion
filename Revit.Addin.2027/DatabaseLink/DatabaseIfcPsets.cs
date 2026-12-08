// Without Revit, so it's under tests: MH.RevitTools.Database.Tests\ExcelImport, with the import's writer it uses.
using MH.RevitTools.Database.Link;
using Revit.Addin._2027.Services.Planungsdatenbank;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security;
using System.Text;

namespace Revit.Addin._2027.DatabaseLink
{
    /// <summary>
    /// The IFC export's property sets from the MH database (PARAMETER_PREFIXES.md, P6; Yehia, 2026-12-05: "there should be two
    /// checkboxes, one is always ticked, one of the checkboxes selects the Pset creation from excel and the other selects the
    /// Pset creation from the database"). The Database pane writes it at each full read of the database, with the Excel import's
    /// writer (<see cref="IfcPsetFile"/>), so both files follow the same rules, into a file of its own beside the import's: the
    /// IFC export reads the one its Property sets tab has ticked, and needs no database connection. It's rewritten only when its
    /// property sets would change, so the export sees a change only when there is one.
    /// </summary>
    internal static class DatabaseIfcPsets
    {
        internal const string FileName = "MH IFC Psets (database).txt";

        // What the problems start with, as "Parameterliste" does for the workbook's.
        private const string Source = "MH database";

        private const string MaterialCategory = "Material";

        /// <summary>Beside the import's file, in <c>%LOCALAPPDATA%\MH\RevitTools\</c>.</summary>
        internal static string DefaultPath
        {
            get { return In(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)); }
        }

        internal static string In(string localAppData)
        {
            return Path.Combine(localAppData, "MH", "RevitTools", FileName);
        }

        /// <summary>
        /// The database's parameters as the Parameterliste's rows, in the sheet's order, its Parameter-ID's (Code): of two rows
        /// that clash, the same one stays as in the workbook's file. Names in Unicode's composed form, as the import reads them.
        /// A parameter whose Revit name isn't the rule's, or that has a Pset but no category, is left out, and said in the
        /// result's problems.
        /// </summary>
        internal static ParameterListResult ListOf(IEnumerable<LinkParameter> parameters)
        {
            if (parameters == null) throw new ArgumentNullException(nameof(parameters));

            var rows = new List<ParameterListRow>();
            var problems = new List<string>();
            foreach (LinkParameter parameter in InSheetOrder(parameters))
            {
                ParameterListRow row = RowOf(parameter);
                // The file names the parameter in Revit by the rule; Studio names it so too, and one it named otherwise isn't
                // in the model under the file's name.
                if (!string.Equals(row.RevitName, Composed(parameter.RevitName).Trim(), StringComparison.Ordinal))
                {
                    problems.Add(LeftOut(row, parameter) + "its Revit name isn't its set, group and name (\"" + row.RevitName + "\").");
                    continue;
                }
                if (row.Pset.Length > 0 && parameter.Categories.Count == 0)
                {
                    problems.Add(LeftOut(row, parameter) + "it has no Revit category the database's views know.");
                    continue;
                }
                rows.Add(row);
            }
            return new ParameterListResult(rows, problems, new string[0]);
        }

        /// <summary>
        /// Writes the file at <paramref name="path"/> for the database's parameters, unless it holds the same property sets
        /// already, whatever its first lines say. A database that gives no parameters, none with a Pset, or none that can go
        /// into the IFC leaves it as it is, as the export would drop every property set it had from it. Neither that nor a file
        /// that can't be written is an error: the export keeps the one before.
        /// </summary>
        /// <param name="writer">E.g. "MH RevitTools 5.4.0.0".</param>
        /// <param name="written">Now, in local time.</param>
        /// <param name="database">Which database, e.g. "CADSQL · MH_Database".</param>
        /// <param name="read">When the database was read, in local time.</param>
        /// <param name="tryAgain">The file couldn't be written, as when the IFC export has it open: worth trying again.</param>
        /// <param name="changes">
        /// The parameters whose property set the new file changed, for the pane (<see cref="IfcPsetChanges"/>): none when it
        /// wasn't written, nor when there was no file before, as the first one changes nothing the export had.
        /// </param>
        /// <returns>
        /// What happened, a line each, for the trace: first whether it was written, then each parameter's changed property set,
        /// then what it left out and why.
        /// </returns>
        internal static IReadOnlyList<string> WriteFor(IReadOnlyList<LinkParameter> parameters, string path, string writer,
            DateTime written, string database, DateTime read, out bool tryAgain, out IReadOnlyList<IfcPsetChange> changes)
        {
            if (parameters == null) throw new ArgumentNullException(nameof(parameters));

            tryAgain = false;
            changes = new IfcPsetChange[0];
            if (parameters.Count == 0)
                return new[] { "The IFC property set file " + path + " stays as it was: the MH database gave no parameters." };
            if (parameters.All(parameter => parameter.Pset == null))
                return new[] { "The IFC property set file " + path + " stays as it was: no parameter in the MH database has a Pset." };

            ParameterListResult list = ListOf(parameters);
            IfcPsetFile file = IfcPsetFile.From(list, writer, written,
                "the MH database " + database + " (read " + IfcPsetFile.Minute(read) + ")", Source);

            string before = TextAt(path);
            var lines = new List<string>();
            if (BodyOf(file.Text).Length == 0)
            {
                lines.Add("The IFC property set file " + path + " stays as it was: none of the MH database's parameters with a " +
                    "Pset can go into the IFC.");
            }
            else if (before != null && string.Equals(BodyOf(before), BodyOf(file.Text), StringComparison.Ordinal))
            {
                lines.Add("The IFC property set file " + path + " stays as it was: its property sets are the same.");
            }
            else
            {
                string whyNot = file.WhyNotWritten(path);
                tryAgain = whyNot != null;
                lines.Add(whyNot == null
                    ? "IFC property sets from the MH database written to " + path + "."
                    : "The IFC property set file " + path + " couldn't be written, so the IFC export still has the one before: " + whyNot);
                if (whyNot == null && before != null)
                {
                    changes = IfcPsetChanges.Between(before, file.Text);
                    lines.AddRange(changes.Select(change => "IFC property set of \"" + change.Parameter + "\": " + change.Detail + "."));
                }
            }
            lines.AddRange(list.Problems);
            lines.AddRange(file.Problems);
            lines.AddRange(file.Notes);
            return lines;
        }

        // By Parameter-ID, as the sheet has them; those without one last, by their id in the database.
        private static IEnumerable<LinkParameter> InSheetOrder(IEnumerable<LinkParameter> parameters)
        {
            return parameters
                .Where(parameter => parameter != null)
                .OrderBy(parameter => parameter.Code == null ? 1 : 0)
                .ThenBy(parameter => parameter.Code, StringComparer.Ordinal)
                .ThenBy(parameter => parameter.ParameterId);
        }

        // A row as the import reads the sheet: no sheet row, its Nr the Code; the Kategorie Material for materials, the Revit
        // category itself for elements, as only Material tells the sides apart; the Datentyp as the sheet spells it.
        private static ParameterListRow RowOf(LinkParameter parameter)
        {
            string categories = string.Join(";", parameter.Categories
                .Select(category => category == LinkParameter.MaterialsCategory ? MaterialCategory : category));
            return new ParameterListRow(0, parameter.Code, Composed(parameter.SetCode), string.Empty, Composed(parameter.GroupCode),
                string.Empty, Composed(parameter.Name), categories, Composed(parameter.RevitName), DataTypeOf(parameter.DataType),
                parameter.Unit, Composed(parameter.Pset));
        }

        // Studio's Datentyp: String, Integer, Double, Boolean, Date and Url as the sheet's, without its brackets; Coordinates is
        // the sheet's gpx, which the IFC export takes as text.
        private static string DataTypeOf(string dataType)
        {
            return string.Equals((dataType ?? string.Empty).Trim(), "Coordinates", StringComparison.OrdinalIgnoreCase) ? "gpx" : dataType;
        }

        // The file there, to see whether it holds these property sets already, and which it held; null when there's none, or it
        // can't be read.
        private static string TextAt(string path)
        {
            try
            {
                return File.Exists(path) ? File.ReadAllText(path) : null;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is NotSupportedException ||
                ex is SecurityException || ex is ArgumentException)
            {
                return null;
            }
        }

        // The lines below the first ones, which start with # and say who wrote it, when and from where.
        private static string BodyOf(string text)
        {
            int start = 0;
            while (start < text.Length && text[start] == '#')
            {
                int end = text.IndexOf('\n', start);
                if (end < 0) return string.Empty;
                start = end + 1;
            }
            return text.Substring(start);
        }

        // "MH database, Nr 00025: "PRI-DAT-Ordner" isn't in the IFC: "
        private static string LeftOut(ParameterListRow row, LinkParameter parameter)
        {
            return Source + ", " + row.Where + ": \"" + parameter.RevitName + "\" isn't in the IFC: ";
        }

        private static string Composed(string text)
        {
            return (text ?? string.Empty).Normalize(NormalizationForm.FormC);
        }
    }
}
