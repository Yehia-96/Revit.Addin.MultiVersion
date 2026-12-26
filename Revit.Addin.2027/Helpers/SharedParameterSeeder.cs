// File: SharedParameterSeeder.cs (cleaned for Revit 2024)
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.DB;
using Revit.Addin._2027.Services;
using Revit.Addin._2027.Services.Planungsdatenbank;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using RevitDialog = Autodesk.Revit.UI.TaskDialog;

namespace Revit.Addin._2027.Helpers
{
    // This class ensures that the parameters from the excel file are added
    // to the shared parameter .txt file if they do not already exist.
    public static class SharedParameterSeeder
    {
        // Main method to ensure parameters exist in the shared parameter file.
        // sayNothingNew: also say so when the file had all of them already.
        // guidsFromNames: give each new one the GUID made from its name (ParameterGuids), as the Planungsdatenbank's get.
        public static void EnsureParametersExist(
            Application app,
            IEnumerable<IDictionary<string, ParamMetaData>> metaDicts,
            string spPath,
            bool sayNothingNew = true,
            bool guidsFromNames = false)
        {
            if (!File.Exists(spPath))
                throw new FileNotFoundException("Shared parameter file not found:", spPath);

            // The add-in's own file as it is now, to go back to (OpenAgain); one the user picked is theirs.
            byte[] before = guidsFromNames ? File.ReadAllBytes(spPath) : null;
            string originalSpFile = app.SharedParametersFilename;
            app.SharedParametersFilename = spPath;

            bool addedAny = false;
            List<string> missing;
            var keptTypes = new List<string>();

            try
            {
                DefinitionFile spFile = app.OpenSharedParameterFile();
                if (spFile == null)
                    throw new InvalidOperationException("Failed to open shared-parameter file.");

                // Across ALL groups, not only the target group (safer), and each name once.
                var names = new SharedParameterNames(NamesIn(spFile));
                Dictionary<string, ForgeTypeId> types = TypesIn(spFile);

                foreach (ParamMetaData meta in metaDicts.SelectMany(metaDict => metaDict.Values).Where(m => m != null))
                {
                    string parameterName = meta.Name?.Trim();
                    if (string.IsNullOrWhiteSpace(parameterName))
                    {
                        names.Refused("<empty name>");
                        continue;
                    }

                    if (!names.Take(parameterName))
                    {
                        // Projektnummer, for one, is in both sheets: said once.
                        string kept = KeptType(types, parameterName, meta);
                        if (kept != null && !keptTypes.Contains(kept)) keptTypes.Add(kept);
                        continue;
                    }

                    if (TryCreate(spFile.Groups, parameterName, meta, guidsFromNames))
                        addedAny = true;
                    else
                        names.Refused(parameterName);
                }

                // The file is read again: only what it lacks is worth a warning.
                missing = names.Missing(NamesIn(OpenAgain(app, spPath, before)));
            }
            finally
            {
                app.SharedParametersFilename = originalSpFile;
            }

            var said = new List<string>();
            if (missing.Count > 0)
                said.Add($"Some parameters could not be created and were skipped: {string.Join(", ", missing)}");
            if (keptTypes.Count > 0)
                said.Add("These are in the shared parameter file already, with another data type than the Parameterliste names now, " +
                    "and keep the file's, as a parameter's type can't change once it's made:\n" +
                    string.Join("\n", keptTypes) + "\n\nA new name in the Parameterliste makes a new parameter, of the type it names.");
            if (said.Count > 0)
                RevitDialog.Show("Shared Parameters", string.Join("\n\n", said));
            else if (!addedAny && sayNothingNew)
                RevitDialog.Show("Shared Parameters", "No new parameters were added. All are already present.");
        }

        // The file with what was made in it. If Revit can't read that, it can't read any of the file any more, and every later run
        // would fail on it too: so the add-in's own goes back to what it was. The types were tried before (TypeTrials), which is
        // the one cause known.
        private static DefinitionFile OpenAgain(Application app, string path, byte[] before)
        {
            try
            {
                return app.OpenSharedParameterFile();
            }
            catch (Exception ex) when (before != null)
            {
                throw new InvalidOperationException("Revit can't read the add-in's shared parameter file with the new parameters in it (" +
                    ex.Message.Trim().TrimEnd('.') + "), " + OwnParameterFile.PutBack(path, before) + "\n\n" + path, ex);
            }
        }

        // Each name's type as the file has it; the first, when a name is there twice.
        private static Dictionary<string, ForgeTypeId> TypesIn(DefinitionFile file)
        {
            var types = new Dictionary<string, ForgeTypeId>(StringComparer.OrdinalIgnoreCase);
            foreach (Definition definition in file.Groups.Cast<DefinitionGroup>().SelectMany(g => g.Definitions.Cast<Definition>()))
            {
                if (definition != null && !types.ContainsKey(definition.Name)) types.Add(definition.Name, definition.GetDataType());
            }
            return types;
        }

        // "BAU-GEO-Dicke: Text in the file, Länge in the Parameterliste", when the list names a type (P8) the file's isn't.
        private static string KeptType(Dictionary<string, ForgeTypeId> types, string parameterName, ParamMetaData meta)
        {
            ForgeTypeId had;
            if (meta.Spec == null || !types.TryGetValue(parameterName, out had) || had == null || had == meta.Spec)
                return null;
            return parameterName + ": " + LabelOf(had) + " in the file, " + LabelOf(meta.Spec) + " in the Parameterliste";
        }

        private static string LabelOf(ForgeTypeId spec)
        {
            try
            {
                return LabelUtils.GetLabelForSpec(spec);
            }
            catch (Autodesk.Revit.Exceptions.ArgumentException)
            {
                return spec.TypeId;
            }
        }

        // The file's names as it was opened; it doesn't show what's created in it afterwards.
        private static List<string> NamesIn(DefinitionFile file)
        {
            if (file == null)
                return new List<string>();
            return file.Groups
                .Cast<DefinitionGroup>()
                .SelectMany(g => g.Definitions.Cast<Definition>())
                .Select(d => d.Name)
                .ToList();
        }

        // False when Revit refuses it.
        private static bool TryCreate(DefinitionGroups groups, string parameterName, ParamMetaData meta, bool guidsFromNames)
        {
            string groupName = string.IsNullOrWhiteSpace(meta.GroupName)
                ? "General"
                : meta.GroupName.Trim();

            try
            {
                DefinitionGroup group = groups.get_Item(groupName) ?? groups.Create(groupName);
                try
                {
                    group.Definitions.Create(OptionsFor(parameterName, meta.DataTypeRevit, meta, "", guidsFromNames));
                }
                catch (SEHException)
                {
                    group.Definitions.Create(OptionsFor(parameterName, SpecTypeId.String.Text, meta, " (fallback: text)", guidsFromNames));
                }
                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[WARN] Shared parameter '{parameterName}' was refused: {ex.Message}");
                return false;
            }
        }

        // Use the per-parameter prefix (from the Excel prefix row) as the Revit
        // description. This shared-parameter description is inherited by both the
        // family parameter and the project parameter created from this definition.
        // Fall back to the auto-generated text when no prefix is present.
        private static ExternalDefinitionCreationOptions OptionsFor(
            string parameterName, ForgeTypeId dataType, ParamMetaData meta, string note, bool guidFromName)
        {
            var options = new ExternalDefinitionCreationOptions(parameterName, dataType)
            {
                Visible = true,
                UserModifiable = true,
                Description = string.IsNullOrWhiteSpace(meta.Description)
                    ? $"Auto-generated on {DateTime.Now:yyyy-MM-dd}{note}"
                    : meta.Description
            };
            // Without one, Revit makes up a GUID, and each file would have its own.
            if (guidFromName) options.GUID = ParameterGuids.For(parameterName);
            return options;
        }
    }

}
