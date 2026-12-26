using System;
using System.Collections.Generic;
using System.Linq;
using MH.RevitTools.Database.Link;

namespace MH.RevitTools.Database.Linking
{
    /// <summary>
    /// What the Link dialog says and allows, without any UI: what the model is linked to, which project
    /// its name or Project Number suggests, the project list in order, and the Link button. The dialog only
    /// draws it.
    /// </summary>
    public sealed class ProjectPicker
    {
        private const int MaxButtonProjectLength = 40;

        private const string NotLinkedText =
            " is not linked yet. The link fills its elements by Bauteil_ID from this project's objects.";

        private readonly string _modelName;
        private readonly TimeZoneInfo _timeZone;
        private readonly IReadOnlyList<LinkProject> _ordered;
        private readonly HashSet<int> _sameNumber;
        private readonly HashSet<int> _inName;

        /// <param name="modelName">The model's file name, e.g. "1761_Ulm_Tunnel.rvt"; a number with its sub-number in it, such as
        /// 1800-01, suggests the project.</param>
        /// <param name="projectNumber">Project Information's Project Number, as written.</param>
        /// <param name="currentLink">The link saved in the model; null when it has none.</param>
        /// <param name="projects">The database's projects.</param>
        /// <param name="timeZone">For showing when the model was linked; usually <see cref="TimeZoneInfo.Local"/>.</param>
        public ProjectPicker(
            string modelName,
            string projectNumber,
            ModelLink currentLink,
            IEnumerable<LinkProject> projects,
            TimeZoneInfo timeZone)
        {
            if (projects == null)
                throw new ArgumentNullException(nameof(projects));

            List<LinkProject> all = projects.ToList();
            _modelName = ModelNameOrDefault(modelName);
            _timeZone = timeZone ?? TimeZoneInfo.Utc;
            CurrentLink = currentLink;
            Suggestion = ProjectSuggestion.For(projectNumber, all);
            ByName = NameLink.For(modelName, projectNumber, all);
            LinkCheck = currentLink == null ? null : currentLink.Check(all);
            LinkedProject = LinkCheck != null && LinkCheck.Status == ModelLinkStatus.Matches ? LinkCheck.Project : null;
            SuggestedProject = Suggest();
            _sameNumber = new HashSet<int>(Suggestion.SameNumber.Select(p => p.ProjectId));
            _inName = new HashSet<int>(ByName.Matches.Select(p => p.ProjectId));
            _ordered = Order(all);
        }

        /// <summary>The link saved in the model; null when it has none.</summary>
        public ModelLink CurrentLink { get; }

        /// <summary>Whether the saved link still holds; null when the model has no link.</summary>
        public ModelLinkCheck LinkCheck { get; }

        /// <summary>The database's project the model is linked to, while the link holds; else null.</summary>
        public LinkProject LinkedProject { get; }

        /// <summary>What the Project Number says.</summary>
        public ProjectSuggestion Suggestion { get; }

        /// <summary>What the model's name says, as the link by name reads it (<see cref="NameLink"/>).</summary>
        public NameLink ByName { get; }

        /// <summary>
        /// The project the dialog suggests. While the model's link holds, the one its Project Number suggests, as before. Else the
        /// one whose number and sub-number its name holds (Yehia, 2026-12-08: Link the model… picks it too), unless its Project
        /// Number names another project: then none, as the user has to look. Else the one its Project Number suggests. Null for none.
        /// </summary>
        public LinkProject SuggestedProject { get; }

        /// <summary>The project picked when the dialog opens: the linked one, else the suggested one, else none.</summary>
        public LinkProject InitialPick => LinkedProject ?? SuggestedProject;

        /// <summary>The sentence under the title: the model and what it's linked to.</summary>
        public IReadOnlyList<TextPart> Subtitle => BuildSubtitle();

        /// <summary>True when the saved link no longer holds, so the subtitle is a warning.</summary>
        public bool SubtitleIsWarning => LinkCheck != null && LinkCheck.Status != ModelLinkStatus.Matches;

        /// <summary>What the model's name or Project Number suggests; empty when there's nothing to say.</summary>
        public IReadOnlyList<TextPart> Banner => BuildBanner();

        /// <summary>True when the banner asks the user to look, rather than confirming a suggestion.</summary>
        public bool BannerIsWarning => LinkedProject != null || SuggestedProject == null;

        /// <summary>The subtitle while the projects are still being read, before the link can be checked.</summary>
        public static IReadOnlyList<TextPart> SubtitleBeforeCheck(string modelName, ModelLink currentLink)
        {
            var parts = new List<TextPart> { TextPart.Code(ModelNameOrDefault(modelName)) };
            if (currentLink == null)
            {
                parts.Add(TextPart.Plain(NotLinkedText));
                return parts;
            }
            parts.Add(TextPart.Plain(" is linked to "));
            parts.Add(TextPart.Strong(currentLink.Describe()));
            parts.Add(TextPart.Plain("."));
            return parts;
        }

        /// <summary>
        /// The projects to list. A search keeps those whose number and name hold every word of it, in any
        /// case, so "1761 ulm" finds 1761-01 Ulm. The linked project comes first, then those with the
        /// model's project number, then the rest in the database's order.
        /// </summary>
        public IReadOnlyList<ProjectRow> Rows(string query)
        {
            string[] words = (query ?? "").Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            return _ordered
                .Where(p => HasAllWords(ProjectCode.Describe(p), words))
                .Select(ToRow)
                .ToList()
                .AsReadOnly();
        }

        /// <summary>Whether Link may save this pick: a project, and not the one the model is already linked to.</summary>
        public bool CanLink(LinkProject pick) =>
            pick != null && (LinkedProject == null || pick.ProjectId != LinkedProject.ProjectId);

        public string LinkButtonText(LinkProject pick)
        {
            if (pick == null)
                return "Pick a project";
            if (!CanLink(pick))
                return "Already linked";
            return "Link to " + Shorten(ProjectCode.Describe(pick), MaxButtonProjectLength);
        }

        private IReadOnlyList<TextPart> BuildSubtitle()
        {
            if (CurrentLink == null)
                return SubtitleBeforeCheck(_modelName, null);

            var parts = new List<TextPart> { TextPart.Code(_modelName), TextPart.Plain(" is linked to ") };
            switch (LinkCheck.Status)
            {
                case ModelLinkStatus.Matches:
                    parts.Add(TextPart.Strong(ProjectCode.Describe(LinkedProject)));
                    parts.Add(TextPart.Plain("." + LinkedByText()));
                    break;
                case ModelLinkStatus.ProjectGone:
                    parts.Add(TextPart.Strong(CurrentLink.Describe()));
                    parts.Add(TextPart.Plain(", but the database has no such project any more. Pick the project again."));
                    break;
                default:
                    parts.Add(TextPart.Strong(CurrentLink.Describe()));
                    parts.Add(TextPart.Plain(", but in this database that project is now "));
                    parts.Add(TextPart.Strong(ProjectCode.Describe(LinkCheck.Project)));
                    parts.Add(TextPart.Plain(". Pick the project again."));
                    break;
            }
            return parts;
        }

        private string LinkedByText()
        {
            string linked = CurrentLink.Linked(_timeZone);
            return linked.Length == 0 ? "" : " " + linked;
        }

        private IReadOnlyList<TextPart> BuildBanner()
        {
            string number = Suggestion.ModelNumber.Text;
            LinkProject suggested = Suggestion.Project;

            // While the link holds, only a Project Number that points elsewhere is worth a word.
            if (LinkedProject != null)
            {
                if (suggested == null || suggested.ProjectId == LinkedProject.ProjectId)
                    return new TextPart[0];
                return Parts(
                    TextPart.Plain("Project Number "), TextPart.Strong(number), TextPart.Plain(" matches "),
                    TextPart.Strong(ProjectCode.Describe(suggested)), TextPart.Plain(", not the linked project."));
            }

            // Else the model's name, when one project has its number; the Project Number then agrees, says nothing of a project,
            // or names another. A name that fits none or several leaves it to the Project Number.
            switch (ByName.Kind)
            {
                case NameLinkKind.Link:
                    return Parts(
                        TextPart.Plain("Suggested from the model's name" + (suggested != null ? " and its Project Number: " : ": ")),
                        TextPart.Strong(AsTheNameWritesIt(ByName.Project)), TextPart.Plain(" matches "),
                        TextPart.Strong(ProjectCode.Describe(ByName.Project)), TextPart.Plain("."));
                case NameLinkKind.ProjectInformationDiffers:
                    return Parts(
                        TextPart.Plain("Its name says "), TextPart.Strong(ProjectCode.Describe(ByName.Matches[0])),
                        TextPart.Plain(", but its Project Number is "), TextPart.Strong(number), TextPart.Plain(". Pick the right one."));
            }

            switch (Suggestion.Kind)
            {
                case SuggestionKind.Suggested:
                    return Parts(
                        TextPart.Plain("Suggested from Project Information: Project Number "), TextPart.Strong(number),
                        TextPart.Plain(" matches "), TextPart.Strong(ProjectCode.Describe(suggested)), TextPart.Plain("."));
                case SuggestionKind.NoProjectNumber:
                    return Parts(TextPart.Plain("Project Information has no Project Number. Pick the project."));
                case SuggestionKind.NotAProjectNumber:
                    return Parts(
                        TextPart.Plain("Project Number "), TextPart.Strong(number),
                        TextPart.Plain(" isn't written like 1761 or 1761-01. Pick the project."));
                case SuggestionKind.NoMatch:
                    return Parts(
                        TextPart.Plain("Project Number "), TextPart.Strong(number),
                        TextPart.Plain(" matches no project in the database. Pick the project."));
                default:
                    return Parts(
                        TextPart.Plain("Project Number "), TextPart.Strong(number),
                        TextPart.Plain(Suggestion.ModelNumber.SubNumber.HasValue ? " fits " : " has no sub-number and fits "),
                        TextPart.Strong(Suggestion.Matches.Count + " projects"), TextPart.Plain(". Pick the right one."));
            }
        }

        // The linked project first, then those the model's name holds, then those with its Project Number's number, then the
        // rest in the database's order; each once.
        private List<LinkProject> Order(List<LinkProject> all)
        {
            var first = new List<LinkProject>();
            if (LinkedProject != null)
                first.Add(LinkedProject);
            first.AddRange(ByName.Matches);
            first.AddRange(Suggestion.SameNumber);

            var ordered = new List<LinkProject>();
            var listed = new HashSet<int>();
            foreach (LinkProject project in first.Concat(all))
            {
                if (listed.Add(project.ProjectId))
                    ordered.Add(project);
            }
            return ordered;
        }

        private LinkProject Suggest()
        {
            if (LinkedProject != null)
                return Suggestion.Project;
            switch (ByName.Kind)
            {
                case NameLinkKind.Link:
                    return ByName.Project;
                case NameLinkKind.ProjectInformationDiffers:
                    return null;
                default:
                    return Suggestion.Project;
            }
        }

        // "1761-02", or "1761 – 2" as some names write it.
        private string AsTheNameWritesIt(LinkProject project) =>
            ByName.Numbers.First(n => n.Number == project.Number && n.SubNumber == project.SubNumber).Text;

        private ProjectRow ToRow(LinkProject project)
        {
            bool isLinked = LinkedProject != null && project.ProjectId == LinkedProject.ProjectId;
            bool isSuggested = SuggestedProject != null && project.ProjectId == SuggestedProject.ProjectId;

            var notes = new List<string>();
            if (isLinked)
                notes.Add("Linked");
            if (isSuggested)
                notes.Add("Suggested");
            if (!isLinked && !isSuggested && _inName.Contains(project.ProjectId))
                notes.Add("In its name");
            if (!isLinked && !isSuggested && _sameNumber.Contains(project.ProjectId))
                notes.Add("Same number");

            return new ProjectRow(project, ProjectCode.Format(project), project.Name, string.Join(" · ", notes));
        }

        private static bool HasAllWords(string text, string[] words) =>
            words.All(word => text.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0);

        private static IReadOnlyList<TextPart> Parts(params TextPart[] parts) => parts;

        private static string ModelNameOrDefault(string modelName) =>
            string.IsNullOrWhiteSpace(modelName) ? "This model" : modelName.Trim();

        private static string Shorten(string text, int maxLength) =>
            text.Length <= maxLength ? text : text.Substring(0, maxLength - 1).TrimEnd() + "…";
    }
}
