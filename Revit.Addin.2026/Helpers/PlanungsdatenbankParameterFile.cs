// Shared source: keep identical in Revit.Addin.2024 / .2026 / .2027 apart from the namespace year.
// C# 7.3 / net48 floor - see PlanungsdatenbankLayout.cs for the full restriction list.
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Revit.Addin._2026.Services;
using Revit.Addin._2026.Services.Planungsdatenbank;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using RevitDialog = Autodesk.Revit.UI.TaskDialog;

namespace Revit.Addin._2026.Helpers
{
    /// <summary>
    /// The add-in's own shared parameter file, which a Planungsdatenbank's parameters are made in (PARAMETER_PREFIXES.md,
    /// decision 12), from Revit's side: it asks before making a new one, and puts the user's own setting back.
    /// </summary>
    internal static class PlanungsdatenbankParameterFile
    {
        /// <summary>
        /// Its path, once it's there and Revit can read it. Otherwise it says which it is and offers to make a new one; null when the
        /// user doesn't want one. Revit's own setting is put back.
        /// </summary>
        internal static string Ready(Application app)
        {
            string path = OwnParameterFile.DefaultPath;
            bool there = File.Exists(path);
            if (there && CanRead(app, path)) return path;

            var dialog = new RevitDialog("Shared parameter file")
            {
                MainInstruction = there
                    ? "Revit can't read the add-in's shared parameter file."
                    : "The add-in's shared parameter file isn't there.",
                MainContent = "The Planungsdatenbank's parameters are made in a shared parameter file of the add-in's own, from the " +
                    "workbook's Parameterliste:\n" + path + "\n\n" +
                    (there ? string.Empty : "It isn't on this computer, yet or any more. ") +
                    "A new one gives the same parameters as before, as each one's GUID comes from its name." +
                    (there ? " The old one stays beside it, as \"" + OwnParameterFile.UnreadableFileName + "\"." : string.Empty),
                CommonButtons = TaskDialogCommonButtons.Cancel,
            };
            dialog.AddCommandLink(TaskDialogCommandLinkId.CommandLink1, "Make a new one");
            // Only now: Revit takes a default button the dialog already has, and throws otherwise.
            dialog.DefaultButton = TaskDialogResult.CommandLink1;
            if (dialog.Show() != TaskDialogResult.CommandLink1) return null;

            if (there) OwnParameterFile.SetAside(path);
            OwnParameterFile.Create(path);
            return path;
        }

        // False for one with a line Revit can't read, as of a type it can't read back (TypeTrials): it opens none of it then.
        private static bool CanRead(Application app, string path)
        {
            return Using(app, () =>
            {
                app.SharedParametersFilename = path;
                try
                {
                    return app.OpenSharedParameterFile() != null;
                }
                catch (Exception)
                {
                    return false;
                }
            });
        }

        /// <summary>Puts the definitions in, each new one with the GUID from its name. Revit's own setting is put back.</summary>
        internal static void Seed(
            Application app, IEnumerable<IDictionary<string, ParamMetaData>> definitions, string path, bool sayNothingNew)
        {
            SharedParameterSeeder.EnsureParametersExist(app, definitions, path, sayNothingNew, guidsFromNames: true);
        }

        /// <summary>
        /// The loaded workbook's material parameters onto the model's materials, and their values, matched by the materials'
        /// names. Each definition goes into the file first, with the GUID from its name, as the binder makes a missing one
        /// without. Revit's own setting is put back.
        /// </summary>
        /// <param name="notAdded">Takes the parameters that couldn't be put on, each with why.</param>
        /// <param name="bound">How many were put on the materials.</param>
        /// <returns>How many values were written.</returns>
        internal static int PopulateMaterials(Document document, Application app, string path, ICollection<string> notAdded, out int bound)
        {
            Seed(app, new[] { ExcelParser.MaterialParameterDefinitions }, path, false);
            bound = Using(app, () => SeedMaterialParameters.BindSharedParametersToMaterials(
                document, app, path, ExcelParser.MaterialParameterDefinitions, notAdded: notAdded));
            return SeedMaterialParameters.ApplyValuesByMaterialName(document, ExcelParser.MaterialData,
                toInternalDouble: (parameter, value) => InRevitsUnit(document, parameter, value, notAdded));
        }

        // A material's number as its parameter takes it, by the rule an element's goes in by: a measure is in the unit of its row's
        // Einheit, and Revit keeps its own. Null, and said once in notAdded, when the parameter's type hasn't that unit.
        private static double? InRevitsUnit(Document document, Parameter parameter, double value, ICollection<string> notAdded)
        {
            ParamMetaData meta;
            if (parameter.Definition == null || !ExcelParser.MaterialParameterDefinitions.TryGetValue(parameter.Definition.Name, out meta))
                return value;

            var converted = ParamMetaData.ValueFor(document, parameter, meta, value.ToString("R", CultureInfo.InvariantCulture))
                as DoubleParameterValue;
            if (converted != null) return converted.Value;

            string problem = parameter.Definition.Name + "'s values: the type it has in the model doesn't take the Einheit " +
                (string.IsNullOrEmpty(meta.Unit) ? "[-]" : meta.Unit);
            if (!notAdded.Contains(problem)) notAdded.Add(problem);
            return null;
        }

        /// <summary>Does the work, which points Revit at the file, and puts the user's own shared parameter file back afterwards.</summary>
        internal static T Using<T>(Application app, Func<T> work)
        {
            string own = app.SharedParametersFilename;
            try
            {
                return work();
            }
            finally
            {
                app.SharedParametersFilename = own;
            }
        }
    }
}
