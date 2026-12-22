using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;

namespace Revit.Addin._2027.DatabaseLink
{
    /// <summary>
    /// The local copy of Studio's master shared parameter file, opened as Revit's shared parameter file for the time of a change,
    /// and the user's own file put back after it: Revit opens only the file set in its options. For Add and Replace, and for
    /// Delete old parameters, which makes an old parameter a family uses itself the database's (the guard).
    /// </summary>
    internal static class MasterFileDefinitions
    {
        private const string CantOpen = "Revit couldn't open the copy of the master shared parameter file";

        /// <summary>
        /// Points Revit at the copy and reads its definitions by GUID. Revit's setting stays on the copy, so call
        /// <see cref="RestoreUsersFile"/> in a finally, with the setting as it was before.
        /// </summary>
        /// <param name="whyNot">
        /// That Revit couldn't open it, for a result of null, with Revit's own word when it gives one. Revit opens none of the file
        /// when a single parameter in it has a type this Revit can't read: "Error in readParamDatabase" (P8's guard).
        /// </param>
        public static Dictionary<Guid, ExternalDefinition> Open(Application application, string masterFileCopy, out string whyNot)
        {
            try
            {
                application.SharedParametersFilename = masterFileCopy;
                DefinitionFile file = application.OpenSharedParameterFile();
                whyNot = file == null ? CantOpen : null;
                return file == null ? null : ByGuid(file);
            }
            catch (Exception ex) when (RevitErrors.IsRefusal(ex))
            {
                whyNot = CantOpen + " (" + ex.Message.Trim().TrimEnd('.') + ")";
                return null;
            }
        }

        /// <summary>Puts the user's shared parameter file setting back: null when it went; otherwise what to tell them.</summary>
        public static string RestoreUsersFile(Application application, string usersFile)
        {
            try
            {
                application.SharedParametersFilename = usersFile ?? "";
                return null;
            }
            catch (Exception ex) when (RevitErrors.IsRefusal(ex))
            {
                return "Revit didn't take your own shared parameter file back (" + usersFile + "): " + ex.Message
                    + " Set it again under Manage > Shared Parameters.";
            }
        }

        private static Dictionary<Guid, ExternalDefinition> ByGuid(DefinitionFile file)
        {
            var byGuid = new Dictionary<Guid, ExternalDefinition>();
            foreach (DefinitionGroup group in file.Groups)
            {
                foreach (Definition definition in group.Definitions)
                {
                    var external = definition as ExternalDefinition;
                    if (external != null && !byGuid.ContainsKey(external.GUID))
                        byGuid.Add(external.GUID, external);
                }
            }
            return byGuid;
        }
    }
}
