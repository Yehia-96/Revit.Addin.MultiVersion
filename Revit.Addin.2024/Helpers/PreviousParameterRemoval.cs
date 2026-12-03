// Shared source: keep identical in Revit.Addin.2024 / .2026 / .2027 apart from the namespace year.
// C# 7.3 / net48 floor - see PlanungsdatenbankLayout.cs for the full restriction list.
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Revit.Addin._2024.Services.Planungsdatenbank;
using System.Collections.Generic;
using System.Linq;
using RevitDialog = Autodesk.Revit.UI.TaskDialog;

namespace Revit.Addin._2024.Helpers
{
    /// <summary>
    /// Converting a model (PARAMETER_PREFIXES.md, step P3): before the import adds the prefixed parameters, it offers to delete
    /// the ones under the names 5.3.x gave. Nothing goes without the user's word.
    /// </summary>
    internal static class PreviousParameterRemoval
    {
        private const string Title = "Parameters with the old names";

        internal enum Answer
        {
            /// <summary>The model has none.</summary>
            NoneFound,

            /// <summary>The user keeps them for now; the import goes on and adds the new ones beside them.</summary>
            Kept,

            /// <summary>They're deleted: the import is to write every row's values, and the materials'.</summary>
            Deleted,

            /// <summary>The user cancelled, and the import stops there. Nothing changed.</summary>
            Cancelled,
        }

        /// <param name="previousNames">The names 5.3.x gave the loaded workbook's columns.</param>
        internal static Answer Offer(Document document, IEnumerable<string> previousNames)
        {
            PreviousParameters found = PreviousParameters.Find(document, previousNames);
            if (!found.Any) return Answer.NoneFound;

            List<string> inModel = found.InModel.Select(parameter => parameter.Key).ToList();
            List<KeyValuePair<string, IList<string>>> inFamilies = found.InFamilies
                .Select(family => new KeyValuePair<string, IList<string>>(family.Key.Name, family.Value))
                .ToList();

            var question = new RevitDialog(Title)
            {
                MainInstruction = PreviousParameterTexts.QuestionTitle(inModel, inFamilies),
                MainContent = PreviousParameterTexts.Question(inModel, inFamilies, document.IsWorkshared),
                ExpandedContent = PreviousParameterTexts.AllNames(inModel, inFamilies),
                CommonButtons = TaskDialogCommonButtons.Cancel,
                DefaultButton = TaskDialogResult.Cancel,
            };
            question.AddCommandLink(TaskDialogCommandLinkId.CommandLink1, "Delete them");
            question.AddCommandLink(TaskDialogCommandLinkId.CommandLink2, "Keep them for now");
            TaskDialogResult answer = question.Show();
            if (answer == TaskDialogResult.CommandLink2) return Answer.Kept;
            if (answer != TaskDialogResult.CommandLink1) return Answer.Cancelled;

            // What Revit would take along is listed before anything goes.
            List<KeyValuePair<ElementId, string>> also = found.AlsoDeleted(document);
            if (also.Count > 0)
            {
                var warning = new RevitDialog(Title)
                {
                    MainInstruction = PreviousParameterTexts.AlsoDeletedTitle(also.Count),
                    MainContent = PreviousParameterTexts.AlsoDeleted(also.Select(element => element.Value).ToList()),
                    CommonButtons = TaskDialogCommonButtons.Cancel,
                    DefaultButton = TaskDialogResult.Cancel,
                };
                warning.AddCommandLink(TaskDialogCommandLinkId.CommandLink1, "Delete them all");
                if (warning.Show() != TaskDialogResult.CommandLink1) return Answer.Cancelled;
            }

            RevitDialog.Show(Title, found.Delete(document, also.Select(element => element.Key).ToList()));
            return Answer.Deleted;
        }
    }
}
