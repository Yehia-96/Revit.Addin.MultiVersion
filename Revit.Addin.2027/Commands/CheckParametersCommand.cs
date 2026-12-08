using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using MH.RevitTools.Database.Connection;
using MH.RevitTools.Database.Link;
using MH.RevitTools.Database.Parameters;
using MH.RevitTools.Database.Studio;
using Revit.Addin._2027.DatabaseLink;
using Revit.Addin._2027.DatabaseLink.Pane;
using Revit.Addin._2027.DatabaseLink.SignIn;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows.Interop;
using System.Windows.Threading;

namespace Revit.Addin._2027.Commands
{
    /// <summary>
    /// Database → Check parameters. Lists the MH database's parameters in the open model as Ready,
    /// Missing, Other GUID or Can't add, and adds the missing ones as project parameters from Studio's
    /// master shared parameter file, where Studio's Settings page says it is (step 14). Replace swaps Other GUID ones for
    /// the database's after asking, and once more for those that schedules or view filters use; Delete old parameters
    /// deletes 5.3.x's names the same way (P4c), and then removes them from the families placed with a Bauteil_ID, which it
    /// loads back. Add and Replace reload no family. It only reads the database.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    public class CheckParametersCommand : IExternalCommand
    {
        private const string Title = "Check parameters";

        // Revit reads the master file from a copy here, so Studio can always replace its own; one copy per
        // Revit, so two Revits never write over each other's.
        private static readonly string CopyFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MH", "RevitTools");

        private static readonly TimeSpan OldCopy = TimeSpan.FromDays(1);

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements) =>
            Run(commandData.Application, ref message);

        /// <summary>The whole command, for the MH Database pane's buttons too. Call in API context.</summary>
        public static Result Run(UIApplication application, ref string message)
        {
            try
            {
                Document document = application.ActiveUIDocument?.Document;
                if (document == null || document.IsFamilyDocument)
                {
                    Show("Open a project first", "Only a project model has project parameters to check.", TaskDialogIcon.TaskDialogIconInformation);
                    return Result.Cancelled;
                }

                ConnectionFileResult file = ConnectionFiles.Read();
                if (!file.IsLoaded)
                {
                    Show("Can't use the connection file", file.Problem, TaskDialogIcon.TaskDialogIconWarning);
                    return Result.Cancelled;
                }

                ConnectionSettings settings = SignInGate.Ensure(application, file);
                if (settings == null)
                    return Result.Cancelled;

                MasterFileCopies.RemoveOld(CopyFolder, DateTime.UtcNow, OldCopy);
                string localCopy = MasterFileCopies.PathFor(CopyFolder, Process.GetCurrentProcess().Id);

                // The elements Replace would delete, to go through in Revit: it can only switch views, and be used beside
                // their list, once the dialog has closed.
                ReplaceDeletions toGoThrough = null;
                var actions = new ParameterActions(
                    () => ModelParameterScan.Read(document),
                    () => FamilyParameterScan.Read(document),
                    toAdd => ParameterAdder.Add(application.Application, document, localCopy, toAdd),
                    toReplace => ParameterUseScan.Find(document, toReplace),
                    toReplace => DeletionPreview.Find(document, toReplace),
                    (toReplace, alsoDelete) => ParameterAdder.Replace(application.Application, document, localCopy, toReplace, alsoDelete),
                    (toDelete, alsoDelete) => ParameterAdder.DeleteOld(document, toDelete, alsoDelete),
                    (families, parameters) => FamilyParameterCleaner.Remove(application.Application, document, localCopy, families, parameters),
                    deletions => toGoThrough = deletions,
                    AskToReplace,
                    AskToDeleteOld,
                    AskAboutUses,
                    category => CategoryLabel(document, category));
                ILinkDatabase database = ConnectionFiles.Open(settings);
                var window = new CheckParametersWindow(
                    database, () => StudioPaths.MasterParameterFile(file, settings, database.GetStudioSettings), localCopy,
                    ModelParameterScan.Read(document), actions);
                new WindowInteropHelper(window).Owner = application.MainWindowHandle;
                window.ShowDialog();

                if (toGoThrough != null)
                    GoThrough(application, document, toGoThrough);

                // Succeeded keeps what Add bound; with nothing added there is nothing to keep either way.
                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                message = ex.Message;
                return Result.Failed;
            }
        }

        // Replace's question, with Keep as the safe default: replacing deletes the old parameters' values.
        private static bool AskToReplace(string title, string question)
        {
            var dialog = new TaskDialog(Title)
            {
                MainInstruction = title,
                MainContent = question,
                MainIcon = TaskDialogIcon.TaskDialogIconWarning,
                CommonButtons = TaskDialogCommonButtons.Cancel,
                DefaultButton = TaskDialogResult.Cancel,
            };
            dialog.AddCommandLink(TaskDialogCommandLinkId.CommandLink1, "Replace them",
                "Delete the model's parameters and their values, and add the database's.");
            dialog.AddCommandLink(TaskDialogCommandLinkId.CommandLink2, "Keep them",
                "Leave the model's parameters as they are; the link leaves them empty.");
            return dialog.Show() == TaskDialogResult.CommandLink1;
        }

        // The command links Revit's dialog offers, in order, and what each answers.
        private static readonly TaskDialogCommandLinkId[] Links =
        {
            TaskDialogCommandLinkId.CommandLink1, TaskDialogCommandLinkId.CommandLink2, TaskDialogCommandLinkId.CommandLink3,
        };

        private static readonly TaskDialogResult[] LinkResults =
        {
            TaskDialogResult.CommandLink1, TaskDialogResult.CommandLink2, TaskDialogResult.CommandLink3,
        };

        // Replace's second question, when schedules or view filters use some of the parameters (Yehia,
        // 2026-11-22): replace them anyway, or not. Delete old parameters asks it too. Cancel is the safe default.
        private static ReplaceChoice AskAboutUses(ReplaceUses uses) =>
            Ask(ParameterCheckTexts.ReplaceUsedTitle(uses), ParameterCheckTexts.ReplaceUsedQuestion(uses), null,
                ParameterCheckTexts.ReplaceUsedAnswers(uses));

        // Delete old parameters' first question (P4c), with Keep as the safe default: deleting takes the old parameters'
        // values. Every old name is under the details when the question can't list them all.
        private static bool AskToDeleteOld(ParameterCheck check) =>
            Ask(ParameterCheckTexts.DeleteOldTitle(check), ParameterCheckTexts.DeleteOldQuestion(check),
                ParameterCheckTexts.DeleteOldDetails(check), ParameterCheckTexts.DeleteOldAnswers(check)) == ReplaceChoice.ReplaceAll;

        // A question with one of Revit's command links per answer, the details (if any) under Revit's expander, and Cancel
        // as the default.
        private static ReplaceChoice Ask(string title, string content, string details, IReadOnlyList<ReplaceUsedAnswer> answers)
        {
            var dialog = new TaskDialog(Title)
            {
                MainInstruction = title,
                MainContent = content,
                MainIcon = TaskDialogIcon.TaskDialogIconWarning,
                CommonButtons = TaskDialogCommonButtons.Cancel,
                DefaultButton = TaskDialogResult.Cancel,
            };
            if (!string.IsNullOrEmpty(details))
                dialog.ExpandedContent = details;
            int offered = Math.Min(answers.Count, Links.Length);
            for (int i = 0; i < offered; i++)
                dialog.AddCommandLink(Links[i], answers[i].Label, answers[i].Note);

            int chosen = Array.IndexOf(LinkResults, dialog.Show());
            return chosen >= 0 && chosen < offered ? answers[chosen].Choice : ReplaceChoice.Cancel;
        }

        // The list of elements Replace, or deleting the old names, would delete that stays open beside Revit (step 16); a new
        // one closes the one before.
        private static DeletedElementsWindow _goingThrough;

        // The model elements among them get a 3D view of their own first, opened and zoomed to all of them; then the list
        // opens beside Revit, with Show on each element. Its external event is made here, in API context, and goes with it.
        // Whatever goes wrong is said here: the command mustn't fail now, as Revit would then undo all it did, an Add before
        // it too.
        private static void GoThrough(UIApplication application, Document document, ReplaceDeletions deletions)
        {
            RevitQueue queue = null;
            DeletedElementsWindow window = null;
            bool shown = false;
            try
            {
                List<long> model = deletions.Elements
                    .Where(element => element.Show == DeletedElementShow.In3DView)
                    .Select(element => element.Id)
                    .ToList();
                View3D view = null;
                string status = "";
                if (model.Count > 0)
                {
                    string problem;
                    view = DeletedElementsView.Create(document, model, DeletedElementTexts.ViewName(deletions), out problem);
                    status = view == null ? DeletedElementTexts.NoModelView(problem) : Open(application.ActiveUIDocument, view, model);
                }

                _goingThrough?.Close();
                RevitQueue revit = queue = new RevitQueue(Dispatcher.CurrentDispatcher, "MH Replace list");
                var shower = new DeletedElementShower(document, view);
                DeletedElementsWindow list = window = new DeletedElementsWindow(
                    deletions,
                    (element, done) => revit.Run("showing element " + element.Id, running => done(shower.Show(running, element))),
                    status);
                new WindowInteropHelper(list).Owner = application.MainWindowHandle;
                Autodesk.Revit.DB.Rectangle revitWindow = application.MainWindowExtents;
                list.SourceInitialized += (sender, e) => list.PlaceBeside(revitWindow.Right, revitWindow.Top);
                list.Closed += (sender, e) =>
                {
                    revit.Dispose();
                    if (_goingThrough == list)
                        _goingThrough = null;
                };
                _goingThrough = list;
                list.Show();
                shown = true;
            }
            catch (Exception ex)
            {
                Trace.WriteLine("[Parameter Tools] The list of elements Replace would delete didn't open: " + ex);
                if (!shown)
                {
                    queue?.Dispose();
                    if (_goingThrough == window)
                        _goingThrough = null;
                }
                Show(DeletedElementTexts.ListNotOpenedTitle, DeletedElementTexts.ListNotOpened(ex.Message), TaskDialogIcon.TaskDialogIconWarning);
            }
        }

        // Switches to the view of the model elements (setting ActiveView switches at once, unlike RequestViewChange), then
        // zooms to them. The view is already in the model, so a failure here only means opening it from the Project
        // Browser; a failed zoom just leaves the view as it opens. Returns the list's first bottom line.
        private static string Open(UIDocument active, View3D view, IReadOnlyCollection<long> elementIds)
        {
            try
            {
                active.ActiveView = view;
            }
            catch (Exception ex) when (RevitErrors.IsRefusal(ex))
            {
                return DeletedElementTexts.ModelViewNotOpened(view.Name, ex.Message);
            }

            try
            {
                active.ShowElements(elementIds.Select(id => new ElementId(id)).ToList());
            }
            catch (Exception ex) when (RevitErrors.IsRefusal(ex))
            {
                Trace.WriteLine("[Parameter Tools] Couldn't zoom to the elements Replace would delete: " + ex.Message);
            }
            return DeletedElementTexts.ModelViewOpened(view.Name, elementIds.Count);
        }

        // Revit's own name for the category, in Revit's language, e.g. "Generic Models".
        private static string CategoryLabel(Document document, string builtInCategoryName)
        {
            BuiltInCategory builtIn;
            if (string.IsNullOrEmpty(builtInCategoryName)
                || !Enum.TryParse(builtInCategoryName, out builtIn)
                || !Enum.IsDefined(typeof(BuiltInCategory), builtIn))
                return string.IsNullOrEmpty(builtInCategoryName) ? "—" : builtInCategoryName;
            Category category = Category.GetCategory(document, builtIn);
            return category == null ? builtInCategoryName : category.Name;
        }

        private static void Show(string headline, string content, TaskDialogIcon icon)
        {
            var dialog = new TaskDialog(Title)
            {
                MainInstruction = headline,
                MainContent = content,
                MainIcon = icon,
                CommonButtons = TaskDialogCommonButtons.Close,
            };
            dialog.Show();
        }
    }
}
