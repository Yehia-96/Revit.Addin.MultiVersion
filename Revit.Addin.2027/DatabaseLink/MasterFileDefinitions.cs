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
        /// <summary>
        /// Points Revit at the copy and reads its definitions by GUID; null when Revit couldn't open it. Revit's setting stays on
        /// the copy, so call <see cref="RestoreUsersFile"/> in a finally, with the setting as it was before.
        /// </summary>
        public static Dictionary<Guid, ExternalDefinition> Open(Application application, string masterFileCopy)
        {
            application.SharedParametersFilename = masterFileCopy;
            DefinitionFile file = application.OpenSharedParameterFile();
            return file == null ? null : ByGuid(file);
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
