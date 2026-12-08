using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using MH.RevitTools.Database.Connection;
using MH.RevitTools.Database.Link;
using MH.RevitTools.Database.Linking;
using Revit.Addin._2027.Commands;
using Revit.Addin._2027.DatabaseLink.SignIn;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows.Threading;

namespace Revit.Addin._2027.DatabaseLink.Pane
{
    /// <summary>
    /// Links a model that isn't linked yet by the project number in its own name (Yehia, 2026-12-08), e.g.
    /// "1800-01.Tunnel Hegne.rvt" to project 1800-01, when exactly one project in the database has that number and
    /// sub-number and Project Information names no other (<see cref="NameLink"/>). The database is read only while someone
    /// is signed in; it never asks anyone to sign in. A model is looked up once while it's open: after Undo, or Link project by
    /// hand, its name doesn't link it again until it's opened again. When its name doesn't link it, the pane says why under
    /// "This model is not linked yet." (<see cref="NoteFor"/>). Everything but reading the projects runs on Revit's main thread.
    /// </summary>
    internal sealed class LinkByName
    {
        private const string What = "linking the model by its name";

        // After a read that failed, showing the model again reads again only this much later; signing in reads at once.
        private static readonly TimeSpan ReadAgainAfter = TimeSpan.FromMinutes(1);

        private readonly RevitQueue _revit;
        private readonly Dispatcher _dispatcher;
        private readonly Action<Document> _noteChanged;

        // The models seen since they were opened; the main thread's.
        private readonly List<Model> _models = new List<Model>();

        /// <param name="noteChanged">Called on Revit's main thread when what the pane says of a model's name changes.</param>
        public LinkByName(RevitQueue revit, Dispatcher dispatcher, Action<Document> noteChanged)
        {
            _revit = revit ?? throw new ArgumentNullException(nameof(revit));
            _dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));
            _noteChanged = noteChanged ?? throw new ArgumentNullException(nameof(noteChanged));
        }

        /// <summary>What the pane says of the model's name while it isn't linked; empty for nothing.</summary>
        public string NoteFor(Document document)
        {
            Model model = Find(document);
            return model == null ? "" : model.Note;
        }

        /// <summary>Links the model by its name if it can, unless it was looked up already. Call on Revit's main thread.</summary>
        /// <param name="signedInNow">Someone just signed in: a read that failed a moment ago is tried again at once.</param>
        public void Consider(Document document, bool signedInNow = false)
        {
            Model model = Find(document);
            if (document == null || (model != null && !model.CanLookUp(DateTime.UtcNow, signedInNow)))
                return;
            _revit.Run(What, application => LookUp(document, signedInNow));
        }

        /// <summary>Link project runs by hand for the model: its name doesn't link it any more while it's open.</summary>
        public void Skip(Document document)
        {
            if (document != null && document.IsValidObject)
                FindOrAdd(document).ByHand = true;
        }

        // API context. Not signed in, or nothing to read: tried again when the model is shown again, or someone signs in.
        private void LookUp(Document document, bool signedInNow)
        {
            if (!IsUnlinkedProject(document))
                return;
            Model model = FindOrAdd(document);
            if (!model.CanLookUp(DateTime.UtcNow, signedInNow))
                return;

            string modelName = LinkProjectCommand.ModelName(document);
            if (NameNumber.In(modelName).Count == 0)
                return;
            // Link the model… says what's wrong with the file; signing in needs it too.
            ConnectionFileResult file = ConnectionFiles.Read();
            if (!file.IsLoaded)
                return;
            if (file.Settings.NeedsPassword || SignInGate.Session.PersonFor(file.Settings) == null)
            {
                Say(document, model, NameLink.SignInNote(modelName));
                return;
            }

            model.IsLookedUp = true;
            // What it said before the read, such as to sign in, no longer holds.
            Say(document, model, "");
            ConnectionSettings settings = file.Settings;
            string projectNumber = document.ProjectInformation?.Number ?? "";
            Task.Run(() => NameLink.For(modelName, projectNumber, ConnectionFiles.Open(settings).GetProjects()))
                .ContinueWith(read =>
                {
                    // Seen here, so a fault never goes unobserved, even while Revit closes.
                    _ = read.Exception;
                    Post(() => Take(document, model, modelName, read));
                }, TaskScheduler.Default);
        }

        // Main thread, outside API context.
        private void Take(Document document, Model model, string modelName, Task<NameLink> read)
        {
            Exception error = null;
            if (read.Status != TaskStatus.RanToCompletion)
                error = read.Exception?.InnerException ?? read.Exception ?? (Exception)new OperationCanceledException("The read was stopped.");
            if (!document.IsValidObject)
                return;
            if (error != null)
            {
                // Not at every view the model shows while the database is out of reach.
                model.IsLookedUp = false;
                model.ReadAgainAtUtc = DateTime.UtcNow + ReadAgainAfter;
                var unreachable = error as LinkDatabaseException;
                if (unreachable == null)
                    Trace.WriteLine("[Parameter Tools] The model couldn't be linked by its name: " + error);
                Say(document, model, NameLink.UnreachableNote(
                    modelName, unreachable != null ? unreachable.Message : "Something went wrong in the add-in: " + error.Message));
                return;
            }

            NameLink decision = read.Result;
            if (decision.Kind == NameLinkKind.Link)
                _revit.Run(What, application => Save(application, document, model, modelName, decision));
            else
                Say(document, model, decision.Note);
        }

        // API context. As Link project saves it, and only into the model the Database button shows.
        private void Save(UIApplication application, Document document, Model model, string modelName, NameLink decision)
        {
            if (model.ByHand || !IsUnlinkedProject(document))
                return;
            UIDocument active = application.ActiveUIDocument;
            if (active == null || !active.Document.Equals(document))
            {
                // Another model is active by now: this one is looked up again when it's shown again.
                model.IsLookedUp = false;
                return;
            }

            ModelLink link = ModelLink.To(decision.Project, DateTime.UtcNow, application.Application.Username);
            string headline;
            string problem = LinkProjectCommand.TrySave(document, link, out headline);
            if (problem != null)
            {
                Say(document, model, decision.NotSavedNote(problem));
                return;
            }
            LinkProjectCommand.ShowLinked(link, NameLink.FoundByName(modelName, document.IsWorkshared));
        }

        private void Say(Document document, Model model, string note)
        {
            model.Note = note ?? "";
            _noteChanged(document);
        }

        private void Post(Action action)
        {
            if (_dispatcher.HasShutdownStarted)
                return;
            _dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
            {
                // Never into Revit.
                try
                {
                    action();
                }
                catch (Exception ex)
                {
                    Trace.WriteLine("[Parameter Tools] The MH Database pane failed " + What + ": " + ex);
                }
            }));
        }

        private static bool IsUnlinkedProject(Document document) =>
            document != null && document.IsValidObject && !document.IsFamilyDocument && ProjectLinkStorage.Read(document) == null;

        private Model Find(Document document)
        {
            _models.RemoveAll(seen => !seen.Document.IsValidObject);
            if (document == null || !document.IsValidObject)
                return null;
            return _models.Find(seen => seen.Document.Equals(document));
        }

        private Model FindOrAdd(Document document)
        {
            Model model = Find(document);
            if (model == null)
            {
                model = new Model(document);
                _models.Add(model);
            }
            return model;
        }

        private sealed class Model
        {
            public Model(Document document)
            {
                Document = document;
            }

            public Document Document { get; }

            /// <summary>Its projects are read, or being read.</summary>
            public bool IsLookedUp { get; set; }

            /// <summary>Link project ran by hand for it.</summary>
            public bool ByHand { get; set; }

            /// <summary>After a read that failed: not read again before this, unless someone signs in.</summary>
            public DateTime ReadAgainAtUtc { get; set; } = DateTime.MinValue;

            public string Note { get; set; } = "";

            public bool CanLookUp(DateTime nowUtc, bool signedInNow) =>
                !IsLookedUp && !ByHand && (signedInNow || nowUtc >= ReadAgainAtUtc);
        }
    }
}
