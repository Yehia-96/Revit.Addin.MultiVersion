using System;

namespace Revit.Addin._2027.DatabaseLink
{
    /// <summary>
    /// An old parameter a family uses itself, which Delete old parameters made the database's in the family instead of removing
    /// it (the guard): “Länge” is “PRI-ABM-Länge” now. Its values are read in the model by its old GUID before the family is
    /// loaded back, and written by the new one after it.
    /// </summary>
    internal sealed class KeptParameter
    {
        public KeptParameter(Guid oldGuid, string oldName, Guid newGuid, string newName, bool isInstance)
        {
            if (newGuid == Guid.Empty)
                throw new ArgumentException("A kept parameter is the database's, which has a GUID.", nameof(newGuid));
            if (string.IsNullOrWhiteSpace(newName))
                throw new ArgumentException("A kept parameter has a new name.", nameof(newName));

            OldGuid = oldGuid;
            OldName = oldName ?? "";
            NewGuid = newGuid;
            NewName = newName;
            IsInstance = isInstance;
        }

        /// <summary>The old shared parameter's, by which the model still knows it until the family is loaded back.</summary>
        public Guid OldGuid { get; }

        public string OldName { get; }

        /// <summary>The database's parameter's, from the master file, by which the model knows it once the family is back.</summary>
        public Guid NewGuid { get; }

        /// <summary>The database's name for it, with its prefix, such as “PRI-ABM-Länge”.</summary>
        public string NewName { get; }

        /// <summary>An instance parameter's values are the instances'; a type parameter's are the types'.</summary>
        public bool IsInstance { get; }
    }
}
