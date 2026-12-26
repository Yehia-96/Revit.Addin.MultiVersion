using System;
using System.Text;

namespace MH.RevitTools.Database.Parameters
{
    /// <summary>
    /// Whether a family parameter's formula names another parameter (P4c, the guard): an old parameter named in a formula is
    /// renamed, not removed, as Revit would remove the formula with it. The name is found whole, with no letter, digit or
    /// underscore right before or after it, so "Typ" isn't found in "Typ_A" or "BauTyp". In doubt it counts, as keeping one too
    /// many does no harm and removing one the family needs breaks it: a name in quotes counts, and so does one in another case,
    /// though Revit's formulas go by case.
    /// </summary>
    public static class FormulaText
    {
        /// <param name="formula">A parameter's formula, e.g. "Länge * 2".</param>
        /// <param name="name">Another parameter's name, e.g. "Länge".</param>
        public static bool Mentions(string formula, string name)
        {
            if (string.IsNullOrEmpty(formula) || string.IsNullOrWhiteSpace(name))
                return false;

            string text = formula.Normalize(NormalizationForm.FormC);
            string sought = name.Trim().Normalize(NormalizationForm.FormC);
            for (int at = text.IndexOf(sought, StringComparison.OrdinalIgnoreCase); at >= 0;
                 at = text.IndexOf(sought, at + 1, StringComparison.OrdinalIgnoreCase))
            {
                if (!IsPartOfAName(text, at - 1) && !IsPartOfAName(text, at + sought.Length))
                    return true;
            }
            return false;
        }

        private static bool IsPartOfAName(string text, int index) =>
            index >= 0 && index < text.Length && (char.IsLetterOrDigit(text[index]) || text[index] == '_');
    }
}
