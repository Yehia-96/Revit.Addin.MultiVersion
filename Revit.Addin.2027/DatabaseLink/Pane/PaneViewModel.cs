using MH.RevitTools.Database.Changes;
using MH.RevitTools.Database.Checking;
using MH.RevitTools.Database.Linking;
using MH.RevitTools.Database.SigningIn;
using Revit.Addin._2027.DatabaseLink.Families;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Windows.Input;

namespace Revit.Addin._2027.DatabaseLink.Pane
{
    /// <summary>What the pane's buttons ask for. The pane's controller does it, in Revit where needed.</summary>
    public interface IPaneActions
    {
        void CheckNow();

        /// <summary>Asks for the Studio account.</summary>
        void SignIn();

        /// <summary>Opens the Link dialog: "Link the model…" and "Change project…".</summary>
        void Link();

        void CheckParameters();

        /// <summary>Selects the elements in the active model; with zoom, also shows them in the view.</summary>
        void Select(IReadOnlyList<long> elementIds, bool zoom);

        /// <summary>Writes the groups' values into the model, as the pane lists them.</summary>
        void Apply(IReadOnlyList<ChangeGroup> groups);

        /// <summary>Asks, then creates the project's materials the model doesn't have.</summary>
        void CreateMaterials();

        /// <summary>
        /// Takes the IFC property sets' changes off the pane once they're done in the IFC export: those <paramref name="shown"/>,
        /// never newer ones it hasn't shown yet.
        /// </summary>
        void AcknowledgePsetChanges(IfcPsetChanges shown);

        void ChooseInterval(CheckInterval interval);
    }

    /// <summary>
    /// The MH Database pane's state, in the mockup's words (<see cref="PaneTexts"/>). <see cref="Show"/> takes a
    /// new <see cref="PaneSnapshot"/> and the view reads everything again. Main thread only.
    /// </summary>
    public sealed class PaneViewModel : INotifyPropertyChanged
    {
        // A first look at a model can list every value; the pane shows this many, then says how many more.
        private const int MaxRows = 300;

        private const string Grey = "#8C95A5";
        private const string Green = "#1F8A4C";
        private const string Blue = "#1F6FEB";
        private const string Red = "#C03A2B";

        /// <summary>The pane's tabs (step 13), as <see cref="SelectedTab"/> counts them.</summary>
        public const int ChangesTab = 0, FamiliesTab = 1;

        private readonly IPaneActions _actions;
        private PaneSnapshot _snapshot;
        private CheckInterval _selectedInterval;
        private bool _notAppliedOpen = true;
        private bool _missingOpen;
        private bool _psetsOpen = true;
        private int _selectedTab = ChangesTab;

        // What the lists were made from. A check every minute mustn't rebuild them, or they'd flicker and lose
        // the keyboard's place.
        private ChangeReport _listedReport;
        private bool _listedCanApply;
        private IfcPsetChanges _listedPsets;

        /// <param name="families">The Families tab; null leaves it empty, as when the pane is drawn for a test.</param>
        public PaneViewModel(IPaneActions actions, FamiliesViewModel families = null)
        {
            _actions = actions ?? throw new ArgumentNullException(nameof(actions));
            Families = families;
            CheckNowCommand = new RelayCommand(() => _actions.CheckNow());
            SignInCommand = new RelayCommand(() => _actions.SignIn());
            LinkCommand = new RelayCommand(() => _actions.Link());
            CheckParametersCommand = new RelayCommand(() => _actions.CheckParameters());
            SelectLinkedCommand = new RelayCommand(() => SelectCounted(counts => counts.Linked));
            SelectWithoutIdCommand = new RelayCommand(() => SelectCounted(counts => counts.WithoutId));
            SelectNotInProjectCommand = new RelayCommand(() => SelectCounted(counts => counts.IdNotInProject));
            ApplyAllCommand = new RelayCommand(ApplyAll);
            ToggleNotAppliedCommand = new RelayCommand(() => Toggle(ref _notAppliedOpen));
            ToggleMissingCommand = new RelayCommand(() => Toggle(ref _missingOpen));
            TogglePsetsCommand = new RelayCommand(() => Toggle(ref _psetsOpen));
            AcknowledgePsetsCommand = new RelayCommand(() => _actions.AcknowledgePsetChanges(_listedPsets));
            CreateCommand = new RelayCommand(() => _actions.CreateMaterials());
            Groups = new ChangeGroupView[0];
            MissingItems = new MissingMaterialView[0];
            NotAppliedItems = new NotAppliedView[0];
            PsetItems = new IfcPsetChange[0];
            Show(new PaneSnapshot(false, null, null, null, null, null, false, null, DateTime.MinValue, null, DateTime.UtcNow, TimeZoneInfo.Local));
        }

        public event PropertyChangedEventHandler PropertyChanged;

        public FamiliesViewModel Families { get; }

        /// <summary>The open tab, <see cref="ChangesTab"/> or <see cref="FamiliesTab"/>. The Families tab reads its folders the first time it opens.</summary>
        public int SelectedTab
        {
            get => _selectedTab;
            set
            {
                if (_selectedTab == value)
                    return;
                _selectedTab = value;
                if (value == FamiliesTab)
                    Families?.EnsureRead();
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SelectedTab)));
            }
        }

        // ---- Header ----
        public string DotColor { get; private set; }
        public string Title { get; private set; }
        public string Where { get; private set; }
        public string When { get; private set; }
        public bool CanCheckNow { get; private set; }
        public bool ShowSignedIn { get; private set; }
        public string SignedInText { get; private set; }

        // ---- Cards ----
        public bool ShowSignIn { get; private set; }
        public string SignInCardTitle { get; private set; }
        public string SignInCardText { get; private set; }
        public bool ShowNoModel { get; private set; }
        public bool ShowFileProblem { get; private set; }
        public string FileProblem { get; private set; }
        public bool ShowSetup { get; private set; }

        // ---- This model ----
        public bool ShowModel { get; private set; }
        public string ProjectCode { get; private set; }
        public string ProjectName { get; private set; }
        public string LinkedLine { get; private set; }
        public bool ShowCounts { get; private set; }
        public string LinkedCount { get; private set; }
        public string LinkedLabel { get; private set; }
        public string WithoutIdCount { get; private set; }
        public string NotInProjectCount { get; private set; }
        public string WithoutIdColor { get; private set; }
        public string NotInProjectColor { get; private set; }
        public string WithoutIdLabel => PaneTexts.WithoutIdLabel;
        public string NotInProjectLabel => PaneTexts.NotInProjectLabel;

        // ---- Banner: not reachable, project gone, or the check's own fault ----
        public bool ShowBanner { get; private set; }
        public string BannerTitle { get; private set; }
        public string BannerText { get; private set; }
        public bool BannerCanRetry { get; private set; }
        public bool BannerOffersLink { get; private set; }

        // ---- Up to date, or the changes ----
        public bool ShowComparing { get; private set; }
        public bool ShowUpToDate { get; private set; }
        public string UpToDateTitle { get; private set; }
        public string UpToDateText { get; private set; }
        public bool ShowChanges { get; private set; }
        public string ChangesTitle { get; private set; }
        public IReadOnlyList<ChangeGroupView> Groups { get; private set; }
        public bool ShowMore { get; private set; }
        public string MoreText { get; private set; }

        // ---- Apply ----
        public bool CanApply { get; private set; }
        public bool ShowApplyWaits { get; private set; }
        public string ApplyWaitsText { get; private set; }
        public bool ShowApplied { get; private set; }
        public bool AppliedSomething { get; private set; }
        public bool AppliedNothing => ShowApplied && !AppliedSomething;
        public string AppliedTitle { get; private set; }
        public string AppliedDetail { get; private set; }
        public string AppliedBack => AppliedSomething ? "#E7F5EC" : "#FDF3E1";
        public string AppliedLine => AppliedSomething ? "#BFE3CC" : "#F0D6A8";
        public string AppliedText => AppliedSomething ? "#145C33" : "#8F5B0A";

        // ---- The project's materials the model doesn't have ----
        public bool ShowMissing { get; private set; }
        public string MissingTitle { get; private set; }
        public string MissingText { get; private set; }
        public bool CanCreate { get; private set; }
        public bool MissingOpen => _missingOpen;
        public IReadOnlyList<MissingMaterialView> MissingItems { get; private set; }
        public bool ShowMoreMissing { get; private set; }
        public string MoreMissingText { get; private set; }

        // ---- Not applied ----
        public bool ShowNotApplied { get; private set; }
        public string NotAppliedTitle { get; private set; }
        public bool NotAppliedOpen => _notAppliedOpen;
        public IReadOnlyList<NotAppliedView> NotAppliedItems { get; private set; }

        // ---- The IFC export's property sets: which parameters' sets the files from the database changed since Done (P6) ----
        public bool ShowPsets { get; private set; }
        public string PsetsTitle { get; private set; }
        public string PsetsText { get; private set; }
        public bool PsetsOpen => _psetsOpen;
        public IReadOnlyList<IfcPsetChange> PsetItems { get; private set; }
        public bool ShowMorePsets { get; private set; }
        public string MorePsetsText { get; private set; }

        // ---- Notes ----
        public bool ShowLastPull { get; private set; }
        public string LastPullText { get; private set; }

        // ---- Footer ----
        public bool ShowFooter { get; private set; }
        public IReadOnlyList<CheckInterval> Intervals => CheckInterval.All;

        public CheckInterval SelectedInterval
        {
            get => _selectedInterval;
            set
            {
                if (value == null || ReferenceEquals(value, _selectedInterval))
                    return;
                _selectedInterval = value;
                _actions.ChooseInterval(value);
            }
        }

        public ICommand CheckNowCommand { get; }
        public ICommand SignInCommand { get; }
        public ICommand LinkCommand { get; }
        public ICommand CheckParametersCommand { get; }
        public ICommand SelectLinkedCommand { get; }
        public ICommand SelectWithoutIdCommand { get; }
        public ICommand SelectNotInProjectCommand { get; }
        public ICommand ApplyAllCommand { get; }
        public ICommand ToggleNotAppliedCommand { get; }
        public ICommand ToggleMissingCommand { get; }
        public ICommand TogglePsetsCommand { get; }
        public ICommand AcknowledgePsetsCommand { get; }
        public ICommand CreateCommand { get; }

        /// <summary>The snapshot shown now.</summary>
        public PaneSnapshot Snapshot => _snapshot;

        public void Show(PaneSnapshot snapshot)
        {
            _snapshot = snapshot ?? throw new ArgumentNullException(nameof(snapshot));
            _selectedInterval = CheckInterval.All.FirstOrDefault(choice => choice.Seconds == snapshot.Interval.Seconds);
            Clear();
            ShowSignedIn = snapshot.SignedInAs != null;
            SignedInText = ShowSignedIn ? SignInTexts.SignedIn(snapshot.SignedInAs) : "";

            if (!snapshot.HasProjectModel)
                ShowWithoutModel();
            else if (snapshot.Link == null)
                ShowUnlinked(snapshot);
            else
                ShowLinked(snapshot);
            ShowPsetChangesOf(snapshot);

            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
        }

        private void Clear()
        {
            CanCheckNow = ShowNoModel = ShowFileProblem = ShowSignIn = ShowSetup = ShowModel = ShowCounts = false;
            ShowBanner = BannerCanRetry = BannerOffersLink = ShowComparing = ShowUpToDate = ShowChanges = ShowMore = false;
            ShowLastPull = ShowFooter = ShowPsets = ShowMorePsets = false;
            CanApply = ShowApplyWaits = ShowApplied = AppliedSomething = ShowNotApplied = ShowMissing = CanCreate = ShowMoreMissing = false;
            Where = When = FileProblem = SignInCardTitle = SignInCardText = ProjectCode = ProjectName = LinkedLine = "";
            LinkedCount = LinkedLabel = WithoutIdCount = NotInProjectCount = "";
            BannerTitle = BannerText = UpToDateTitle = UpToDateText = ChangesTitle = MoreText = LastPullText = "";
            ApplyWaitsText = AppliedTitle = AppliedDetail = NotAppliedTitle = MissingTitle = MissingText = MoreMissingText = "";
            PsetsTitle = PsetsText = MorePsetsText = "";
            WithoutIdColor = NotInProjectColor = "#0F1B2D";
        }

        private void ShowWithoutModel()
        {
            DotColor = Grey;
            Title = "No project model";
            When = "Open a project model to see its link.";
            ShowNoModel = true;
        }

        // With why its name didn't link it, if it says something. While nobody is signed in, the card to sign in comes first: that
        // links a model by its name, where Link the model… would ask for it and go straight on to its dialog (Yehia, 2026-12-08).
        private void ShowUnlinked(PaneSnapshot snapshot)
        {
            DotColor = Grey;
            Title = "Not linked";
            Where = "MH database";
            When = "This model is not linked yet." + (snapshot.NameLinkNote.Length > 0 ? " " + snapshot.NameLinkNote : "");
            ShowSetup = true;
            if (snapshot.SignedInAs != null)
                return;
            ShowSignIn = true;
            SignInCardTitle = SignInTexts.LinkCardTitle;
            SignInCardText = SignInTexts.LinkCardText;
        }

        private void ShowLinked(PaneSnapshot snapshot)
        {
            ModelLink link = snapshot.Link;
            CheckOutcome outcome = snapshot.Outcome;
            ShowFooter = true;
            ShowModel = true;
            ProjectCode = MH.RevitTools.Database.Linking.ProjectCode.Format(link.Number, link.SubNumber);
            ProjectName = link.Name;
            LinkedLine = PaneTexts.LinkedLine(link.Linked(snapshot.TimeZone));

            if (outcome == null)
            {
                DotColor = Grey;
                Title = "Checking…";
                When = "Looking at the database…";
                ShowFault(snapshot);
                return;
            }

            Where = outcome.Where.Length == 0 ? "" : outcome.Where + " · read-only";
            CanCheckNow = true;
            switch (outcome.State)
            {
                case CheckState.NotSetUp:
                    DotColor = Grey;
                    Title = "Not set up";
                    Where = "This computer";
                    When = "Nothing is checked.";
                    ShowModel = false;
                    ShowFileProblem = true;
                    FileProblem = outcome.Problem ?? "";
                    ShowFooter = false;
                    break;
                case CheckState.NotSignedIn:
                    DotColor = Grey;
                    Title = "Not signed in";
                    Where = outcome.Where;
                    When = PaneTexts.NotSignedIn(outcome.DataReadAtUtc, snapshot.NowUtc, snapshot.TimeZone);
                    ShowSignIn = true;
                    SignInCardTitle = SignInTexts.CardTitle;
                    SignInCardText = outcome.Problem ?? SignInTexts.CardText;
                    CanCheckNow = false;
                    ShowFooter = false;
                    break;
                case CheckState.NotReachable:
                    DotColor = Red;
                    Title = "Not reachable";
                    When = PaneTexts.NoAnswer(outcome.LastAnswerUtc, snapshot.NowUtc, snapshot.TimeZone, snapshot.Interval);
                    Banner("The database is not reachable", PaneTexts.NotReachableDetail(outcome.Problem, snapshot.Interval), true, false);
                    break;
                case CheckState.ProjectMissing:
                    DotColor = Red;
                    Title = "Project not found";
                    When = PaneTexts.Checked(outcome.CheckedAtUtc, snapshot.NowUtc, snapshot.TimeZone, snapshot.Interval);
                    Banner("The database doesn't have this project", outcome.Problem + " Link the model again to go on.", false, true);
                    break;
                case CheckState.ProjectChanged:
                    DotColor = Red;
                    Title = "Another project";
                    When = PaneTexts.Checked(outcome.CheckedAtUtc, snapshot.NowUtc, snapshot.TimeZone, snapshot.Interval);
                    Banner("The model's project is another one now", outcome.Problem
                        + " Its values aren't shown. Link the model to the right project to go on.", false, true);
                    break;
                default:
                    DotColor = snapshot.ChangeCount > 0 ? Blue : Green;
                    Title = "Connected";
                    When = PaneTexts.Checked(outcome.CheckedAtUtc, snapshot.NowUtc, snapshot.TimeZone, snapshot.Interval);
                    break;
            }

            ShowFault(snapshot);
            if (outcome.State == CheckState.NotSignedIn)
            {
                // What the model is, by the last pull; nothing about changes until someone signs in.
                if (snapshot.Report != null)
                    ShowCountsOf(snapshot.Report);
                return;
            }

            ShowAppliedBanner(snapshot);
            if (outcome.Data == null)
                return;

            if (outcome.DataFromCache && outcome.DataReadAtUtc.HasValue)
            {
                ShowLastPull = true;
                LastPullText = PaneTexts.FromLastPull(outcome.DataReadAtUtc.Value, snapshot.NowUtc, snapshot.TimeZone);
            }
            ShowReport(snapshot);
        }

        private void ShowReport(PaneSnapshot snapshot)
        {
            ChangeReport report = snapshot.Report;
            if (report == null)
            {
                ShowComparing = true;
                return;
            }

            string waits = ApplyTexts.ApplyWaits(snapshot.Outcome.State, snapshot.IsReadOnly);
            CanApply = waits == null;
            bool relist = !ReferenceEquals(report, _listedReport) || CanApply != _listedCanApply;
            _listedReport = report;
            _listedCanApply = CanApply;

            ShowCountsOf(report);
            if (report.IsUpToDate)
            {
                ShowUpToDate = true;
                UpToDateTitle = ApplyTexts.UpToDateTitle(report);
                UpToDateText = report.HasBlockedDifferences
                    ? ApplyTexts.BlockedDetail
                    : PaneTexts.UpToDate(report, snapshot.NowUtc, snapshot.TimeZone);
            }
            else
            {
                ShowChanges = true;
                ChangesTitle = PaneTexts.ChangesTitle(report.ChangeCount).ToUpperInvariant();
                ShowApplyWaits = !CanApply;
                ApplyWaitsText = waits ?? "";
                if (relist)
                    Groups = GroupsUpTo(report, snapshot, CanApply);
                int more = report.ChangeCount - Groups.Sum(group => group.Rows.Count);
                ShowMore = more > 0;
                MoreText = ShowMore
                    ? "… and " + PaneTexts.Count(more, "more change", "more changes") + ", not listed here. Apply all applies them too."
                    : "";
            }

            ShowMissingOf(report, snapshot, relist);
            ShowNotApplied = report.NotApplied.Count > 0;
            NotAppliedTitle = ApplyTexts.NotAppliedTitle(report.NotApplied.Count).ToUpperInvariant();
            if (relist)
                NotAppliedItems = report.NotApplied.Select(item => new NotAppliedView(item, CheckParametersCommand)).ToList();
        }

        private void ShowMissingOf(ChangeReport report, PaneSnapshot snapshot, bool relist)
        {
            int count = report.MissingMaterials.Count;
            string waits = ApplyTexts.CreateWaits(snapshot.Outcome.State, snapshot.IsReadOnly);
            ShowMissing = count > 0;
            MissingTitle = ApplyTexts.MissingTitle(count).ToUpperInvariant();
            MissingText = waits ?? ApplyTexts.MissingDetail;
            CanCreate = waits == null;
            if (relist)
                MissingItems = report.MissingMaterials.Take(MaxRows).Select(material => new MissingMaterialView(material)).ToList();
            ShowMoreMissing = count > MissingItems.Count;
            MoreMissingText = ShowMoreMissing ? "… and " + Number(count - MissingItems.Count) + " more. Create… makes them too." : "";
        }

        // Whichever state the link is in, until Done takes them off: the file is this computer's. A new list, or one a newer
        // file added to, opens again, as it's news.
        private void ShowPsetChangesOf(PaneSnapshot snapshot)
        {
            IfcPsetChanges psets = snapshot.PsetChanges;
            if (psets == null)
                return;
            if (!ReferenceEquals(psets, _listedPsets))
            {
                _listedPsets = psets;
                _psetsOpen = true;
                PsetItems = psets.Changes.Take(MaxRows).ToList();
            }
            ShowPsets = true;
            PsetsTitle = psets.Title.ToUpperInvariant();
            PsetsText = psets.Text(snapshot.NowUtc, snapshot.TimeZone);
            ShowMorePsets = psets.Changes.Count > PsetItems.Count;
            MorePsetsText = ShowMorePsets ? "… and " + Number(psets.Changes.Count - PsetItems.Count) + " more." : "";
        }

        private void ShowCountsOf(ChangeReport report)
        {
            ShowCounts = true;
            LinkedCount = Number(report.Counts.Linked.Count);
            LinkedLabel = PaneTexts.LinkedLabel(report.Counts.Linked.Count);
            WithoutIdCount = Number(report.Counts.WithoutId.Count);
            NotInProjectCount = Number(report.Counts.IdNotInProject.Count);
            WithoutIdColor = report.Counts.WithoutId.Count > 0 ? "#8F5B0A" : "#0F1B2D";
            NotInProjectColor = report.Counts.IdNotInProject.Count > 0 ? "#8F5B0A" : "#0F1B2D";
        }

        // Whole cards only: a card's Apply writes all it has, so it must also show all of it.
        private IReadOnlyList<ChangeGroupView> GroupsUpTo(ChangeReport report, PaneSnapshot snapshot, bool canApply)
        {
            var groups = new List<ChangeGroupView>();
            int listed = 0;
            foreach (ChangeGroup group in report.Groups)
            {
                if (listed >= MaxRows)
                    break;
                listed += group.Rows.Count;
                groups.Add(new ChangeGroupView(group, snapshot, canApply, _actions));
            }
            return groups;
        }

        private void ShowAppliedBanner(PaneSnapshot snapshot)
        {
            if (snapshot.Applied == null)
                return;
            ShowApplied = true;
            AppliedSomething = snapshot.Applied.DidSomething;
            AppliedTitle = ApplyTexts.AppliedTitle(snapshot.Applied);
            AppliedDetail = ApplyTexts.AppliedDetail(snapshot.Applied, snapshot.AppliedAtUtc, snapshot.NowUtc, snapshot.TimeZone);
        }

        private void ApplyAll()
        {
            ChangeReport report = _snapshot == null ? null : _snapshot.Report;
            if (report != null && CanApply && report.Groups.Count > 0)
                _actions.Apply(report.Groups);
        }

        private void Toggle(ref bool isOpen)
        {
            isOpen = !isOpen;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
        }

        private void Banner(string title, string text, bool canRetry, bool offersLink)
        {
            ShowBanner = true;
            BannerTitle = title;
            BannerText = text;
            BannerCanRetry = canRetry;
            BannerOffersLink = offersLink;
        }

        // A check that failed by the add-in's own fault: said plainly, with Try again.
        private void ShowFault(PaneSnapshot snapshot)
        {
            if (snapshot.Fault == null || ShowBanner)
                return;
            Banner("The check stopped", "Something went wrong in the add-in: " + snapshot.Fault, true, false);
        }

        private void SelectCounted(Func<ModelCounts, IReadOnlyList<long>> which)
        {
            ChangeReport report = _snapshot == null ? null : _snapshot.Report;
            if (report != null)
                _actions.Select(which(report.Counts), false);
        }

        private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>One object's or material's changes in the pane's list.</summary>
    public sealed class ChangeGroupView
    {
        public ChangeGroupView(ChangeGroup group, PaneSnapshot snapshot, bool canApply, IPaneActions actions)
        {
            Key = group.Key;
            Name = group.Name;
            Size = PaneTexts.GroupSize(group);
            Rows = group.Rows.Select(row => new ChangeRowView(row, snapshot)).ToList();
            // A material isn't something a view can show; elements are.
            CanShow = !group.IsMaterial && group.ElementIds.Count > 0;
            IReadOnlyList<long> ids = group.ElementIds;
            ShowCommand = new RelayCommand(() => actions.Select(ids, true));
            CanApply = canApply;
            ApplyLabel = ApplyTexts.ApplyLabel(group.Rows.Count);
            ApplyCommand = new RelayCommand(() => actions.Apply(new[] { group }));
        }

        public string Key { get; }
        public string Name { get; }
        public string Size { get; }
        public IReadOnlyList<ChangeRowView> Rows { get; }
        public bool CanShow { get; }
        public ICommand ShowCommand { get; }
        public bool CanApply { get; }
        public string ApplyLabel { get; }
        public ICommand ApplyCommand { get; }
    }

    /// <summary>One material the model doesn't have, in the pane's list.</summary>
    public sealed class MissingMaterialView
    {
        public MissingMaterialView(MissingMaterial material)
        {
            Key = material.MaterialId;
            Name = material.Name;
        }

        public string Key { get; }
        public string Name { get; }
    }

    /// <summary>One entry of the pane's "Not applied" list.</summary>
    public sealed class NotAppliedView
    {
        private const string Lock = "M7,11 H17 A2,2 0 0 1 19,13 V19 A2,2 0 0 1 17,21 H7 A2,2 0 0 1 5,19 V13 A2,2 0 0 1 7,11 Z M8,11 V8 A4,4 0 0 1 16,8 V11";
        private const string Pencil = "M4,20 H8 L19,9 L15,5 L4,16 Z";
        private const string Warning = "M12,3 L2,20 H22 Z M12,10 V14 M12,17.5 V17.51";

        public NotAppliedView(NotAppliedItem item, ICommand checkParameters)
        {
            Title = ApplyTexts.Title(item);
            Detail = ApplyTexts.Detail(item);
            OffersCheckParameters = item.Reason == NotAppliedReason.MissingParameter;
            CheckParametersCommand = checkParameters;
            switch (item.Reason)
            {
                case NotAppliedReason.Borrowed:
                case NotAppliedReason.OutOfDate:
                case NotAppliedReason.ReadOnly:
                    Icon = Lock;
                    IconColor = "#B7791F";
                    break;
                case NotAppliedReason.Placeholder:
                    Icon = Pencil;
                    IconColor = "#5B6578";
                    break;
                default:
                    Icon = Warning;
                    IconColor = "#B7791F";
                    break;
            }
        }

        public string Title { get; }
        public string Detail { get; }
        public string Icon { get; }
        public string IconColor { get; }
        public bool OffersCheckParameters { get; }
        public ICommand CheckParametersCommand { get; }
    }

    /// <summary>One value in the pane's list: the parameter, who changed it and when, the model's value and the database's.</summary>
    public sealed class ChangeRowView
    {
        public ChangeRowView(ChangeRow row, PaneSnapshot snapshot)
        {
            Parameter = row.Parameter;
            Who = PaneTexts.Who(row, snapshot.NowUtc, snapshot.TimeZone);
            From = row.From;
            To = row.To;
        }

        public string Parameter { get; }
        public string Who { get; }
        public string From { get; }
        public string To { get; }
    }
}
