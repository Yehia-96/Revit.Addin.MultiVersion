using System;

namespace MH.RevitTools.Database.Parameters
{
    /// <summary>
    /// An old parameter a family uses itself, in a formula, a dimension or a nested element, which Delete old parameters made the
    /// database's parameter of its name instead of deleting it, keeping its values (Yehia, 2026-12-06: "the guard should instead
    /// simply rename the family parameter and retain the value", then "Pleas just make it rename it to the parameter name with
    /// prefix").
    /// </summary>
    public sealed class RenamedFamilyParameter
    {
        public RenamedFamilyParameter(string familyName, string oldName, string newName)
        {
            if (string.IsNullOrWhiteSpace(oldName))
                throw new ArgumentException("A renamed parameter has an old name.", nameof(oldName));
            if (string.IsNullOrWhiteSpace(newName))
                throw new ArgumentException("A renamed parameter has a new name.", nameof(newName));

            FamilyName = (familyName ?? "").Trim();
            OldName = oldName.Trim();
            NewName = newName.Trim();
        }

        public string FamilyName { get; }

        /// <summary>5.3.x's name, such as “Länge”.</summary>
        public string OldName { get; }

        /// <summary>The database's name for it, with its prefix, such as “PRI-ABM-Länge”.</summary>
        public string NewName { get; }
    }
}
