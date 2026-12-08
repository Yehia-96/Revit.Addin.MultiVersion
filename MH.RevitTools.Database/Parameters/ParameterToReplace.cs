using System;

namespace MH.RevitTools.Database.Parameters
{
    /// <summary>
    /// An Other GUID parameter that Replace swaps: Revit can't change a parameter's GUID, so the model's
    /// parameter of the same name (<see cref="Old"/>) is deleted, with its values in every element and
    /// on every category, and the database's (<see cref="Add"/>) is bound in its place. Or one of 5.3.x's
    /// old names, which is only deleted (<see cref="DeleteOnly"/>; PARAMETER_PREFIXES.md, P4c): Replace's
    /// questions and its list of what else Revit deletes serve both.
    /// </summary>
    public sealed class ParameterToReplace
    {
        public ParameterToReplace(ModelBinding old, ParameterToAdd add)
        {
            Old = old ?? throw new ArgumentNullException(nameof(old));
            Add = add ?? throw new ArgumentNullException(nameof(add));
        }

        private ParameterToReplace(ModelBinding old)
        {
            Old = old ?? throw new ArgumentNullException(nameof(old));
        }

        /// <summary>One of 5.3.x's old names, only deleted: Add puts the database's parameters in afterwards.</summary>
        public static ParameterToReplace DeleteOnly(ModelBinding old) => new ParameterToReplace(old);

        /// <summary>The model's parameter, deleted first.</summary>
        public ModelBinding Old { get; }

        /// <summary>The database's parameter, bound in its place from the master file; null when it's only deleted.</summary>
        public ParameterToAdd Add { get; }

        /// <summary>True for an old name that's only deleted, with nothing bound in its place.</summary>
        public bool OnlyDeletes => Add == null;
    }
}
