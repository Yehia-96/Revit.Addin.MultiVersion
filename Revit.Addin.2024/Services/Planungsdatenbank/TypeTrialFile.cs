// Shared source: keep identical in Revit.Addin.2024 / .2026 / .2027 apart from the namespace year.
// C# 7.3 / net48 floor - see PlanungsdatenbankLayout.cs for the full restriction list.
using System;
using System.IO;
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.DB;

namespace Revit.Addin._2024.Services.Planungsdatenbank
{
    /// <summary>
    /// Tries one of Revit's data types in a throwaway shared parameter file, for <see cref="TypeTrials"/>: a parameter of it goes in,
    /// and the file is opened again, as the add-in's own is after it was filled. API context.
    /// </summary>
    internal static class TypeTrialFile
    {
        private const string Name = "Trial";

        /// <summary>True when the parameter comes back with its type. The user's own shared parameter file is put back.</summary>
        internal static bool ComesBack(Application app, string typeId)
        {
            string folder = Path.Combine(Path.GetTempPath(), "MH.RevitTools." + Guid.NewGuid().ToString("N"));
            string own = app.SharedParametersFilename;
            try
            {
                string path = Path.Combine(folder, Name + ".txt");
                OwnParameterFile.Create(path);
                app.SharedParametersFilename = path;
                DefinitionFile file = app.OpenSharedParameterFile();
                if (file == null) return false;

                var type = new ForgeTypeId(typeId);
                file.Groups.Create(Name).Definitions.Create(new ExternalDefinitionCreationOptions(Name, type));

                Definition back = app.OpenSharedParameterFile()?.Groups.get_Item(Name)?.Definitions.get_Item(Name);
                return back != null && back.GetDataType() == type;
            }
            catch (Exception)
            {
                // Revit refused the type, or the file couldn't be written: TypeTrials tells the two apart by a text.
                return false;
            }
            finally
            {
                app.SharedParametersFilename = own;
                Delete(folder);
            }
        }

        // A file that can't be deleted only stays in the temp folder.
        private static void Delete(string folder)
        {
            try
            {
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }
}
