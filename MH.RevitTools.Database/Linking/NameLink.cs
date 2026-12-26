using System;
using System.Collections.Generic;
using System.Linq;
using MH.RevitTools.Database.Link;

namespace MH.RevitTools.Database.Linking
{
    /// <summary>What a model's name says about linking it by itself.</summary>
    public enum NameLinkKind
    {
        /// <summary>Exactly one project has a number and sub-number of the name, and Project Information says no other.</summary>
        Link,

        /// <summary>The name has no project number with a sub-number, e.g. "Ulm.rvt" or "1761_Ulm.rvt".</summary>
        NoNumber,

        /// <summary>No project has a number and sub-number of the name.</summary>
        NoMatch,

        /// <summary>The name fits more than one project.</summary>
        SeveralMatch,

        /// <summary>One project fits the name, but Project Information's Project Number is another project's.</summary>
        ProjectInformationDiffers,
    }

    /// <summary>
    /// Linking a model by the project number in its own name (Yehia, 2026-12-08: "search if the project number plus the
    /// subnumber match anything in the database for an automated link"). A model that isn't linked yet is linked without
    /// asking only when exactly one project has a number and sub-number its name holds (<see cref="NameNumber"/>), and
    /// Project Information's Project Number doesn't name another project: another of the database's, or another sub-number of
    /// this one. Otherwise the Link dialog stays the way, and <see cref="Note"/> says why. Immutable.
    /// </summary>
    public sealed class NameLink
    {
        private const string ByHand = " Pick the project with Link the model…";

        private NameLink(NameLinkKind kind, IReadOnlyList<NameNumber> numbers, IReadOnlyList<LinkProject> matches,
            ProjectNumberText projectInformation)
        {
            Kind = kind;
            Numbers = numbers;
            Matches = matches;
            ProjectInformation = projectInformation;
        }

        public NameLinkKind Kind { get; }

        /// <summary>The project to link the model to; null unless <see cref="Kind"/> is <see cref="NameLinkKind.Link"/>.</summary>
        public LinkProject Project => Kind == NameLinkKind.Link ? Matches[0] : null;

        /// <summary>The project numbers with a sub-number in the name.</summary>
        public IReadOnlyList<NameNumber> Numbers { get; }

        /// <summary>Every project the name fits, in the database's order.</summary>
        public IReadOnlyList<LinkProject> Matches { get; }

        /// <summary>Project Information's Project Number, read.</summary>
        public ProjectNumberText ProjectInformation { get; }

        /// <summary>What the pane says under "This model is not linked yet."; empty when there's nothing to say.</summary>
        public string Note
        {
            get
            {
                switch (Kind)
                {
                    case NameLinkKind.NoMatch:
                        return "No project in the database is " + Codes(Numbers) + ", the " + (Numbers.Count == 1 ? "number" : "numbers")
                            + " in its name.";
                    case NameLinkKind.SeveralMatch:
                        return "Its name fits " + Matches.Count + " projects, so it wasn't linked by itself." + ByHand;
                    case NameLinkKind.ProjectInformationDiffers:
                        return "Its name says " + ProjectCode.Describe(Matches[0]) + ", but its Project Number is "
                            + ProjectInformation.Text + ", so it wasn't linked by itself." + ByHand;
                    default:
                        return "";
                }
            }
        }

        /// <param name="modelName">The model's file name, or its title, e.g. "1800-01.Tunnel Hegne.rvt".</param>
        /// <param name="projectInformationNumber">Project Information's Project Number, as written.</param>
        /// <param name="projects">The database's projects, in its order.</param>
        public static NameLink For(string modelName, string projectInformationNumber, IEnumerable<LinkProject> projects)
        {
            if (projects == null)
                throw new ArgumentNullException(nameof(projects));

            IReadOnlyList<NameNumber> numbers = NameNumber.In(modelName);
            ProjectNumberText projectInformation = ProjectNumberText.Parse(projectInformationNumber);
            List<LinkProject> all = projects.Where(p => p != null).ToList();
            List<LinkProject> matches = all
                .Where(p => numbers.Any(n => n.Number == p.Number && n.SubNumber == p.SubNumber))
                .ToList();

            NameLinkKind kind = numbers.Count == 0 ? NameLinkKind.NoNumber
                : matches.Count == 0 ? NameLinkKind.NoMatch
                : matches.Count > 1 ? NameLinkKind.SeveralMatch
                : Differs(projectInformation, matches[0], all) ? NameLinkKind.ProjectInformationDiffers
                : NameLinkKind.Link;
            return new NameLink(kind, numbers, matches.AsReadOnly(), projectInformation);
        }

        /// <summary>
        /// What the pane says while nobody is signed in, as the database can't be asked then; empty for a name without a number.
        /// </summary>
        public static string SignInNote(string modelName)
        {
            IReadOnlyList<NameNumber> numbers = NameNumber.In(modelName);
            if (numbers.Count == 0)
                return "";
            return "Sign in to link it by the " + (numbers.Count == 1 ? "number" : "numbers") + " in its name, " + Codes(numbers) + ".";
        }

        /// <summary>What the pane says when the project was found, but Revit didn't let the link be saved, with the reason.</summary>
        public string NotSavedNote(string reason)
        {
            string project = Matches.Count > 0 ? ProjectCode.Describe(Matches[0]) : Codes(Numbers);
            return "Its name says " + project + ", but the link couldn't be saved: " + Sentence(reason, "Revit gave no reason.");
        }

        /// <summary>What the pane says when the database's projects couldn't be read, with the reason.</summary>
        public static string UnreachableNote(string modelName, string problem)
        {
            IReadOnlyList<NameNumber> numbers = NameNumber.In(modelName);
            return "Couldn't look for " + Codes(numbers) + ", the " + (numbers.Count == 1 ? "number" : "numbers")
                + " in its name, in the database: " + Sentence(problem, "The database gave no reason.");
        }

        /// <summary>The message under "Linked to …" once the model is linked by its name.</summary>
        public static string FoundByName(string modelName, bool isWorkshared) =>
            "Found by the number in the model's name, “" + (modelName ?? "").Trim() + "”. "
            + (isWorkshared ? "Synchronize with central to share the link with everyone who opens the model." : "Save the model to keep the link.")
            + " Undo takes it back.";

        // A Project Number that names another project: another of the database's, or another sub-number of this one. One no
        // project has, as the "0001" of Revit's templates, says nothing of a project.
        private static bool Differs(ProjectNumberText projectInformation, LinkProject project, IEnumerable<LinkProject> projects)
        {
            if (!projectInformation.IsReadable || Names(projectInformation, project))
                return false;
            return projectInformation.Number == project.Number || projects.Any(other => Names(projectInformation, other));
        }

        // 1761 names every 1761, 1761-02 only 1761-02.
        private static bool Names(ProjectNumberText projectInformation, LinkProject project) =>
            projectInformation.Number == project.Number
            && (!projectInformation.SubNumber.HasValue || projectInformation.SubNumber.Value == project.SubNumber);

        // A reason as a sentence of its own: trimmed, with its full stop.
        private static string Sentence(string reason, string none)
        {
            string text = (reason ?? "").Trim();
            if (text.Length == 0)
                return none;
            return text.EndsWith(".", StringComparison.Ordinal) ? text : text + ".";
        }

        // "1761-03", or "1761-03 or 1999-01".
        private static string Codes(IReadOnlyList<NameNumber> numbers)
        {
            string[] codes = numbers.Select(n => n.Code).ToArray();
            return codes.Length <= 1
                ? string.Join("", codes)
                : string.Join(", ", codes, 0, codes.Length - 1) + " or " + codes[codes.Length - 1];
        }
    }
}
