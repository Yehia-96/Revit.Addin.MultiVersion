// Shared source: keep identical in Revit.Addin.2024 / .2026 / .2027 apart from the namespace year.
// C# 7.3 / net48 floor - see PlanungsdatenbankLayout.cs for the full restriction list.
// Without Revit, so it's under tests: MH.RevitTools.Database.Tests\ExcelImport.
using System.Collections.Generic;
using System.Linq;

namespace Revit.Addin._2027.Services.Planungsdatenbank
{
    /// <summary>What converting a model says (PARAMETER_PREFIXES.md, "Converting a model").</summary>
    internal static class PreviousParameterTexts
    {
        // Longer lists are cut there, with how many more.
        private const int Shown = 15;

        internal static string QuestionTitle(
            ICollection<string> inModel, ICollection<KeyValuePair<string, IList<string>>> inFamilies)
        {
            int count = inModel.Count + inFamilies.Sum(family => family.Value.Count);
            return "This model has " + Count(count, "parameter", "parameters") + " with the old names.";
        }

        /// <param name="inFamilies">Each family's name with its old parameters.</param>
        internal static string Question(
            ICollection<string> inModel, ICollection<KeyValuePair<string, IList<string>>> inFamilies, bool isWorkshared)
        {
            string text = "The Planungsdatenbank's parameters have prefixed names now. Delete the old ones? Their values go with " +
                "them, and the import then writes the workbook's values into the new ones, for every row of the workbook, and the " +
                "materials'. A value typed in by hand where the workbook is blank doesn't come back, nor one on an element without a " +
                "row. Bauteil_ID stays as it is.\n";
            if (inModel.Count > 0)
                text += "\nIn the model: " + Listed(inModel, ", ");
            if (inFamilies.Count > 0)
                text += "\nIn families: " + Listed(inFamilies.Select(family => family.Key + " (" + string.Join(", ", family.Value) + ")"), "; ");
            text += "\n\nCheck the list first: a shared parameter of one of these names that comes from elsewhere would go too. " +
                "Schedules lose their columns and view filters their rules, the families' as well. Tags show the new parameters once " +
                "their tag families have them.";
            if (isWorkshared)
                text += "\n\nThe model is workshared: what others hold can't be deleted, and Revit says so.";
            return text;
        }

        /// <summary>Every one of them, for the question's details: the question itself shows the first ones.</summary>
        internal static string AllNames(ICollection<string> inModel, ICollection<KeyValuePair<string, IList<string>>> inFamilies)
        {
            var lines = new List<string>();
            if (inModel.Count > 0)
            {
                lines.Add("In the model:");
                lines.AddRange(inModel.Select(name => "- " + name));
            }
            if (inFamilies.Count > 0)
            {
                if (lines.Count > 0) lines.Add(string.Empty);
                lines.Add("In families:");
                lines.AddRange(inFamilies.Select(family => "- " + family.Key + ": " + string.Join(", ", family.Value)));
            }
            return string.Join("\n", lines);
        }

        internal static string AlsoDeletedTitle(int count)
        {
            return "Revit would delete " + Count(count, "other element", "other elements") + " with them.";
        }

        /// <param name="elements">Each one's name and kind.</param>
        internal static string AlsoDeleted(ICollection<string> elements)
        {
            string text = "Deleting the old parameters, Revit would delete these as well:";
            foreach (string element in elements.Take(Shown))
                text += "\n- " + element;
            if (elements.Count > Shown)
                text += "\n- and " + (elements.Count - Shown) + " more";
            return text + "\n\nDelete them all, or cancel and nothing changes.";
        }

        internal static string Report(int fromModel, int fromFamilies, int families, ICollection<string> problems)
        {
            string text = "Deleted " + Count(fromModel, "parameter", "parameters") + " from the model, and " + fromFamilies + " from " +
                Count(families, "family", "families") + ".";
            if (problems.Count > 0)
                text += "\n\nNot deleted:\n- " + string.Join("\n- ", problems);
            return text + "\n\nThe import now writes the workbook's values into the new ones: every row's values, and the materials'.";
        }

        /// <param name="inModel">Whether the model has any of the workbook's materials: they may be made only after this.</param>
        /// <param name="notAdded">The material parameters that couldn't be put on the materials, each with why.</param>
        internal static string MaterialsWritten(int written, bool inModel, ICollection<string> notAdded)
        {
            string text;
            if (!inModel)
                text = "The model has none of the workbook's materials yet, so there were no values to write. " +
                    "Use Create Missing Materials, then Populate Material Parameters.";
            else if (written == 0)
                text = "The materials got no values from the workbook.";
            else
                text = "The materials got their " + Count(written, "value", "values") + " from the workbook again.";
            if (notAdded.Count > 0)
                text += "\n\nNot added to the materials:\n- " + string.Join("\n- ", notAdded);
            return text;
        }

        private static string Listed(IEnumerable<string> items, string separator)
        {
            List<string> all = items.ToList();
            string text = string.Join(separator, all.Take(Shown));
            return all.Count > Shown ? text + " and " + (all.Count - Shown) + " more (all under the details)" : text;
        }

        private static string Count(int count, string one, string many)
        {
            return count + " " + (count == 1 ? one : many);
        }
    }
}
