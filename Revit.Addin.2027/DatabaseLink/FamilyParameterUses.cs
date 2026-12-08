using Autodesk.Revit.DB;
using MH.RevitTools.Database.Parameters;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Revit.Addin._2027.DatabaseLink
{
    /// <summary>
    /// What a family does with its own parameters, read in the family's document: a parameter with a formula or named in
    /// another's, one a dimension or an array is labelled with (a reporting one too), one that drives an element's parameter (a
    /// nested family's, a material, a visibility). Removing such a parameter would take its formulas, labels and links with it, so Delete old
    /// parameters keeps it under a new name instead (the guard; Yehia, 2026-12-06: "the guard should instead simply rename the
    /// family parameter and retain the value"). 5.3.x's parameters only held values, so none of theirs is used.
    /// </summary>
    internal sealed class FamilyParameterUses
    {
        private readonly HashSet<ElementId> _labels;
        private readonly List<KeyValuePair<ElementId, string>> _formulas;

        private FamilyParameterUses(HashSet<ElementId> labels, List<KeyValuePair<ElementId, string>> formulas)
        {
            _labels = labels;
            _formulas = formulas;
        }

        public static FamilyParameterUses Of(Document familyDocument)
        {
            if (familyDocument == null)
                throw new ArgumentNullException(nameof(familyDocument));

            var labels = new HashSet<ElementId>();
            foreach (Dimension dimension in new FilteredElementCollector(familyDocument).OfClass(typeof(Dimension)).Cast<Dimension>())
                AddLabel(labels, () => dimension.FamilyLabel);
            foreach (BaseArray array in new FilteredElementCollector(familyDocument).OfClass(typeof(BaseArray)).Cast<BaseArray>())
                AddLabel(labels, () => array.Label);

            List<KeyValuePair<ElementId, string>> formulas = familyDocument.FamilyManager.GetParameters()
                .Where(parameter => !string.IsNullOrEmpty(parameter.Formula))
                .Select(parameter => new KeyValuePair<ElementId, string>(parameter.Id, parameter.Formula))
                .ToList();
            return new FamilyParameterUses(labels, formulas);
        }

        /// <summary>Whether the family uses it itself. A name in another one's formula is found as a whole name
        /// (<see cref="FormulaText"/>); in doubt it counts, as keeping one too many does no harm and removing one too many breaks
        /// the family.</summary>
        public bool Has(FamilyParameter parameter)
        {
            if (parameter == null)
                throw new ArgumentNullException(nameof(parameter));

            if (parameter.IsDeterminedByFormula || parameter.IsReporting || _labels.Contains(parameter.Id))
                return true;
            ParameterSet driven = parameter.AssociatedParameters;
            if (driven != null && !driven.IsEmpty)
                return true;
            string name = parameter.Definition.Name;
            return _formulas.Any(formula => formula.Key != parameter.Id && FormulaText.Mentions(formula.Value, name));
        }

        // A dimension Revit can't label, such as a spot dimension, says so by throwing; it has no label then.
        private static void AddLabel(HashSet<ElementId> labels, Func<FamilyParameter> label)
        {
            try
            {
                FamilyParameter parameter = label();
                if (parameter != null)
                    labels.Add(parameter.Id);
            }
            catch (Exception ex) when (RevitErrors.IsRefusal(ex))
            {
            }
        }
    }
}
