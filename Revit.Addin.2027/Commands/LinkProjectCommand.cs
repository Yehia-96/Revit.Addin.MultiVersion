using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using MH.RevitTools.Database.Connection;
using MH.RevitTools.Database.Link;
using MH.RevitTools.Database.Linking;
using Revit.Addin._2027.DatabaseLink;
using Revit.Addin._2027.DatabaseLink.Pane;
using Revit.Addin._2027.DatabaseLink.SignIn;
using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Interop;

namespace Revit.Addin._2027.Commands
{
    /// <summary>
    /// Link project: the MH Database pane's "Link the model…" and "Change project…". Asks which MH database
    /// project the open model is, suggesting one from its name or its Project Number, and saves the answer in the model
    /// (<see cref="ProjectLinkStorage"/>), so everyone who opens it works with the same project. It only
    /// reads the database.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    public class LinkProjectCommand : IExternalCommand
    {
        private const string Title = "Link project";

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements) =>
            Run(commandData.Application, ref message);

        /// <summary>The whole command, for the pane's buttons too. Call in API context.</summary>
        public static Result Run(UIApplication application, ref string message)
        {
            try
            {
                Document document = application.ActiveUIDocument?.Document;
                if (document == null || document.IsFamilyDocument)
                {
                    Show("Open a project first", "Only a project model can be linked to an MH database project.",
                        TaskDialogIcon.TaskDialogIconInformation);
                    return Result.Cancelled;
                }

                // Picked by hand now: the model's name no longer links it by itself, this session.
                LinkMonitor.Current?.LinkingByHand(document);

                ConnectionFileResult file = ConnectionFiles.Read();
                if (!file.IsLoaded)
                {
                    Show("Can't use the connection file", file.Problem, TaskDialogIcon.TaskDialogIconWarning);
                    return Result.Cancelled;
                }

                ConnectionSettings settings = SignInGate.Ensure(application, file);
                if (settings == null)
                    return Result.Cancelled;

                LinkProject chosen = AskForProject(application, document, ConnectionFiles.Open(settings));
                if (chosen == null)
                    return Result.Cancelled;

                ModelLink link = ModelLink.To(chosen, DateTime.UtcNow, application.Application.Username);
                return SaveLink(document, link) ? Result.Succeeded : Result.Cancelled;
            }
            catch (Exception ex)
            {
                message = ex.Message;
                return Result.Failed;
            }
        }

        private static LinkProject AskForProject(UIApplication application, Document document, ILinkDatabase database)
        {
            var window = new LinkProjectWindow(
                ModelName(document), document.ProjectInformation.Number, ProjectLinkStorage.Read(document), database);
            new WindowInteropHelper(window).Owner = application.MainWindowHandle;
            return window.ShowDialog() == true ? window.ChosenProject : null;
        }

        private static bool SaveLink(Document document, ModelLink link)
        {
            string headline;
            string problem = TrySave(document, link, out headline);
            if (problem != null)
            {
                Show(headline, problem, TaskDialogIcon.TaskDialogIconWarning);
                return false;
            }

            ShowLinked(link, document.IsWorkshared
                ? "Synchronize with central to share the link with everyone who opens the model."
                : "Save the model to keep the link.");
            return true;
        }

        /// <summary>
        /// Saves the link in the model, as an undoable change of its own, and shows it on the Database button. Null when it's
        /// saved; else why not, in a sentence, with a headline for it. Call in API context.
        /// </summary>
        internal static string TrySave(Document document, ModelLink link, out string headline)
        {
            headline = "Can't save the link now";
            string blocked = WhyTheLinkCantBeSaved(document);
            if (blocked != null)
                return blocked;

            headline = "The link wasn't saved";
            using (var transaction = new Transaction(document, "Link to MH project"))
            {
                transaction.Start();
                try
                {
                    ProjectLinkStorage.Write(document, link);
                }
                catch (Exception ex) when (RevitErrors.IsRefusal(ex))
                {
                    transaction.RollBack();
                    return "Revit refused the change: " + ex.Message;
                }

                if (transaction.Commit() != TransactionStatus.Committed)
                    return "Revit undid the change; its own message said why. The model isn't linked.";
            }

            headline = null;
            // The ribbon follows the change itself; this makes sure it shows the number before the message.
            DatabaseButton.Refresh(document);
            return null;
        }

        /// <summary>Says which project the model is linked to now, and what to do to keep it.</summary>
        internal static void ShowLinked(ModelLink link, string content) =>
            Show("Linked to " + link.Describe(), content, TaskDialogIcon.TaskDialogIconInformation);

        private static string WhyTheLinkCantBeSaved(Document document)
        {
            if (document.IsReadOnly)
                return "The model is open read-only.";
            if (!document.IsWorkshared)
                return null;

            // Borrow Project Information first, so a model that someone else is editing, or one that is
            // behind the central model, gets a plain answer instead of a failed change.
            ElementId projectInformation = document.ProjectInformation.Id;
            ICollection<ElementId> borrowed;
            try
            {
                borrowed = WorksharingUtils.CheckoutElements(document, new List<ElementId> { projectInformation });
            }
            catch (Exception ex) when (RevitErrors.IsRefusal(ex))
            {
                return "Revit couldn't borrow Project Information from the central model: " + ex.Message;
            }
            if (borrowed.Contains(projectInformation))
                return null;

            string owner;
            if (WorksharingUtils.GetCheckoutStatus(document, projectInformation, out owner) == CheckoutStatus.OwnedByOtherUser)
                return owner + " is editing Project Information. Ask them to synchronize with central, then link again.";
            return "Project Information has changed in the central model. Reload Latest (Collaborate tab), then link again.";
        }

        /// <summary>The file name, as the dialog shows it; an unsaved model has only its title.</summary>
        internal static string ModelName(Document document) =>
            string.IsNullOrEmpty(document.PathName) ? document.Title : Path.GetFileName(document.PathName);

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
