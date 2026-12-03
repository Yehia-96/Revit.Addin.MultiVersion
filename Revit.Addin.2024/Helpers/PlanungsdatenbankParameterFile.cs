// Shared source: keep identical in Revit.Addin.2024 / .2026 / .2027 apart from the namespace year.
// C# 7.3 / net48 floor - see PlanungsdatenbankLayout.cs for the full restriction list.
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Revit.Addin._2024.Services;
using Revit.Addin._2024.Services.Planungsdatenbank;
using System;
using System.Collections.Generic;
using System.IO;
using RevitDialog = Autodesk.Revit.UI.TaskDialog;

namespace Revit.Addin._2024.Helpers
{
    /// <summary>
    /// The add-in's own shared parameter file, which a Planungsdatenbank's parameters are made in (PARAMETER_PREFIXES.md,
    /// decision 12), from Revit's side: it asks before making a new one, and puts the user's own setting back.
    /// </summary>
    internal static class PlanungsdatenbankParameterFile
    {
        /// <summary>
        /// Its path, once it's there. When it isn't, it says so and offers to make a new one; null when the user doesn't want one.
        /// </summary>
        internal static string Ready()
        {
            string path = OwnParameterFile.DefaultPath;
            if (File.Exists(path)) return path;

            var dialog = new RevitDialog("Shared parameter file")
            {
                MainInstruction = "The add-in's shared parameter file isn't there.",
                MainContent = "The Planungsdatenbank's parameters are made in a shared parameter file of the add-in's own, from the " +
                    "workbook's Parameterliste:\n" + path + "\n\nIt isn't on this computer, yet or any more. A new one gives the " +
                    "same parameters as before, as each one's GUID comes from its name.",
                CommonButtons = TaskDialogCommonButtons.Cancel,
            };
            dialog.AddCommandLink(TaskDialogCommandLinkId.CommandLink1, "Make a new one");
            // Only now: Revit takes a default button the dialog already has, and throws otherwise.
            dialog.DefaultButton = TaskDialogResult.CommandLink1;
            if (dialog.Show() != TaskDialogResult.CommandLink1) return null;

            OwnParameterFile.Create(path);
            return path;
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
            return SeedMaterialParameters.ApplyValuesByMaterialName(document, ExcelParser.MaterialData);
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
