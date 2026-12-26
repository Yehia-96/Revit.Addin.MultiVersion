using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MH.RevitTools.Database.Linking;

namespace MH.RevitTools.Database.Parameters
{
    /// <summary>What the Check parameters dialog says, as in the mockup, so it's tested without any UI.</summary>
    public static class ParameterCheckTexts
    {
        public const string Footer =
            "Parameters are only added to the categories; families are not reloaded. Add touches no values; "
            + "Replace asks first, as it deletes the old parameters' values.";

        public const string OtherGuidHint =
            "Other GUID: the model has a parameter with this name from another shared parameter file, so the link "
            + "leaves it empty. Revit can't change a parameter's GUID: Replace deletes the model's parameter, with "
            + "its values in every element, and adds the database's in its place.";

        // How many names the Replace questions list before "and N more".
        private const int NamesListed = 8;

        // How many schedules, or view filters, the second question names for one parameter.
        private const int PlacesListed = 3;

        // How many old names the banner names before "and N more".
        private const int OldNamesListed = 3;

        // How many old names Delete old parameters' question lists; all of them are under its details, as in the Excel import's.
        private const int OldNamesAsked = 15;

        // How many families that question lists, each with its first few old names; all of them are under its details too.
        private const int FamiliesAsked = 10;

        // How many problems the banner after Delete old parameters names before "And N more.".
        private const int ProblemsListed = 3;

        /// <summary>The sentence under the title, naming the master file and when Studio wrote it.</summary>
        public static IReadOnlyList<TextPart> Subtitle(MasterParameterFile masterFile, TimeZoneInfo timeZone)
        {
            string name = masterFile == null ? "MH_Parameter.txt" : masterFile.FileName;
            string written = masterFile == null || !masterFile.WrittenAtUtc.HasValue
                ? ""
                : " (" + TimeZoneInfo.ConvertTimeFromUtc(masterFile.WrittenAtUtc.Value, timeZone ?? TimeZoneInfo.Utc)
                    .ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ")";
            return new[]
            {
                TextPart.Plain("The link finds each parameter by its GUID from the master shared parameter file, "),
                TextPart.Code(name),
                TextPart.Plain(written + ", and Bauteil_ID by its name."),
            };
        }

        /// <summary>
        /// The banner for a model that still has 5.3.x's names, in the model or in its families, beside Delete old parameters
        /// (PARAMETER_PREFIXES.md, P4c): delete them here, or convert the model with the Excel import (P3). Empty when it has
        /// none.
        /// </summary>
        public static IReadOnlyList<TextPart> OldNamesHint(ParameterCheck check)
        {
            if (check == null) throw new ArgumentNullException(nameof(check));
            List<string> all = OldNamesOf(check);
            int count = all.Count;
            if (count == 0)
                return new TextPart[0];

            List<string> names = all.Take(OldNamesListed).Select(name => "“" + name + "”").ToList();
            if (count > OldNamesListed)
                names.Add((count - OldNamesListed).ToString(CultureInfo.InvariantCulture) + " more");
            return new[]
            {
                TextPart.Strong("This model still has 5.3.x's names. "),
                TextPart.Plain(JoinWithAnd(names)
                    + (count == 1 ? " is the old name of a database parameter" : " are old names of database parameters")
                    + WhereTheOldAre(check) + ". "
                    + (count == 1
                        ? "Delete it first: here, then Add the new one and apply its values in the Database pane; or with Add "
                          + "Parameters to Families and the Planungsdatenbank, which also makes and fills the new one. Add alone "
                          + "would put the new one beside it."
                        : "Delete them first: here, then Add the new ones and apply their values in the Database pane; or with Add "
                          + "Parameters to Families and the Planungsdatenbank, which also makes and fills the new ones. Add alone "
                          + "would put the new ones beside them.")),
            };
        }

        /// <summary>
        /// E.g. "Delete 55 old parameters…", the model's and the families', beside the banner; empty when there are none (P4c).
        /// </summary>
        public static string DeleteOldButton(ParameterCheck check)
        {
            if (check == null) throw new ArgumentNullException(nameof(check));
            int count = check.OldCount;
            return count == 0 ? "" : "Delete " + OldParameters(count) + "…";
        }

        /// <summary>
        /// The tip on Delete old parameters while it can't be used (<see cref="ParameterCheck.CanDeleteOld"/>); empty when it
        /// can.
        /// </summary>
        public static string DeleteOldTip(ParameterCheck check)
        {
            if (check == null) throw new ArgumentNullException(nameof(check));
            return !check.HasOldNames || check.CanDeleteOld ? ""
                : "Add can't put the new parameters in while the master file can't be read, so nothing is deleted until it can.";
        }

        /// <summary>
        /// The banner when the model couldn't be read again after Add, Replace or Delete old parameters: what they did stands,
        /// so it mustn't read as failed, and the list is from before it.
        /// </summary>
        public static IReadOnlyList<TextPart> NotCheckedAgain(string error)
        {
            string why = string.IsNullOrWhiteSpace(error) ? "" : " (" + error.Trim().TrimEnd('.') + ")";
            return new[]
            {
                TextPart.Strong("The list couldn't follow the change. "),
                TextPart.Plain("Reading the model's parameters again failed" + why
                    + ". Close this window and open Check parameters again to see the model as it is now."),
            };
        }

        /// <summary>The question Delete old parameters asks first: its title.</summary>
        public static string DeleteOldTitle(ParameterCheck check)
        {
            if (check == null) throw new ArgumentNullException(nameof(check));
            if (check.OldCount != 1)
                return "Delete " + check.OldCount.ToString(CultureInfo.InvariantCulture) + " old parameters?";
            if (check.ToDeleteOld.Count == 1)
                return "Delete “" + check.ToDeleteOld[0].Old.Name + "”?";
            FamilySharedParameters family = check.OldInFamilies[0];
            return "Delete “" + family.Parameters[0].Name + "” from the family “" + family.FamilyName + "”?";
        }

        /// <summary>
        /// The question Delete old parameters asks first: what goes, the model's first fifteen old names and the first ten
        /// families with theirs (all of them under the details), what to check, and what comes after. Each family is opened,
        /// cleaned and loaded back; Undo takes the model's back in one step and each family's in one of its own.
        /// </summary>
        public static string DeleteOldQuestion(ParameterCheck check)
        {
            if (check == null) throw new ArgumentNullException(nameof(check));
            bool one = check.OldCount == 1;
            bool inModel = check.ToDeleteOld.Count > 0;
            int families = check.OldInFamilies.Count;

            var sections = new List<string>();
            if (inModel)
                sections.Add((families > 0 ? "In the model:\n" : "") + string.Join("\n", ModelLines(check)));
            if (families > 0)
            {
                sections.Add("In " + Families(families) + (FamiliesCut(check) ? " (all of them under the details)" : "") + ":\n"
                    + string.Join("\n", FamilyLines(check)));
            }

            return (one
                    ? "This is 5.3.x's name of a database parameter. Deleting it deletes its values in every element"
                    : "These are 5.3.x's names of database parameters. Deleting them deletes their values in every element")
                + (inModel ? " and on every category:" : ":")
                + "\n\n" + string.Join("\n\n", sections) + "\n\n"
                + (one
                    ? "Check that it isn't someone else's. Then Add puts the new parameter in, where it's missing, and Apply in "
                      + "the Database pane fills it for the elements the database has. "
                    : "Check that none of them is someone else's. Then Add puts the new parameters in, where they're missing, and "
                      + "Apply in the Database pane fills them for the elements the database has. ")
                + WhatHappensToFamilies(check, one);
        }

        /// <summary>
        /// Every old name for the question's details, the model's one a line and each family's after its name; empty when the
        /// question lists them all.
        /// </summary>
        public static string DeleteOldDetails(ParameterCheck check)
        {
            if (check == null) throw new ArgumentNullException(nameof(check));
            if (check.ToDeleteOld.Count <= OldNamesAsked && !FamiliesCut(check))
                return "";
            List<string> model = check.ToDeleteOld.Select(item => item.Old.Name).ToList();
            if (check.OldInFamilies.Count == 0)
                return string.Join("\n", model);

            var sections = new List<string>();
            if (model.Count > 0)
                sections.Add("In the model:\n" + string.Join("\n", model));
            sections.Add("In " + Families(check.OldInFamilies.Count) + ":\n" + string.Join("\n", check.OldInFamilies
                .Select(family => family.FamilyName + ": " + string.Join(", ", family.Parameters.Select(p => p.Name)))));
            return string.Join("\n\n", sections);
        }

        /// <summary>Delete old parameters' first question: its answers, delete or keep. Cancel is the dialog's own.</summary>
        public static IReadOnlyList<ReplaceUsedAnswer> DeleteOldAnswers(ParameterCheck check)
        {
            if (check == null) throw new ArgumentNullException(nameof(check));
            bool one = check.OldCount == 1;
            return new[]
            {
                new ReplaceUsedAnswer(ReplaceChoice.ReplaceAll, one ? "Delete it" : "Delete them",
                    one ? "Delete the old parameter and its values. Add puts the new one in afterwards."
                        : "Delete the old parameters and their values. Add puts the new ones in afterwards."),
                new ReplaceUsedAnswer(ReplaceChoice.Cancel, one ? "Keep it" : "Keep them", "Leave the model as it is."),
            };
        }

        /// <summary>
        /// The banner after Delete old parameters: how many went, from the model and from how many families, and what comes
        /// next, or why some stayed.
        /// </summary>
        public static IReadOnlyList<TextPart> DeletedOld(ParameterDeleteResult result)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            int deleted = result.Count;
            int renamed = result.Renamed.Count;
            string count = DeletedCount(result);
            if (deleted + renamed > 0 && result.Problems.Count == 0)
            {
                var parts = new List<TextPart>();
                if (deleted > 0)
                    parts.Add(TextPart.Strong("Deleted " + count + ". "));
                if (renamed > 0)
                    parts.Add(deleted > 0 ? TextPart.Plain(RenamedOld(result.Renamed) + " ") : TextPart.Strong(RenamedOld(result.Renamed) + " "));
                parts.Add(TextPart.Plain(deleted + renamed == 1
                    ? "Add puts the new one in, where it's missing; then apply its values in the Database pane."
                    : "Add puts the new ones in, where they're missing; then apply their values in the Database pane."));
                return parts;
            }

            if (result.Problems.Count == 0)
                return new[] { TextPart.Strong("Nothing was deleted.") };
            string problems = string.Join(" ", result.Problems.Take(ProblemsListed));
            if (result.Problems.Count > ProblemsListed)
                problems += " And " + (result.Problems.Count - ProblemsListed).ToString(CultureInfo.InvariantCulture) + " more.";
            return new[]
            {
                TextPart.Strong(deleted > 0 ? "Deleted " + count + ", not all. " : "Nothing was deleted. "),
                TextPart.Plain((renamed > 0 ? RenamedOld(result.Renamed) + " " : "") + problems),
            };
        }

        // "Renamed 2 that their families use, keeping their values: “Länge” to “PRI-ABM-Länge” in Anker and “Material” to
        // “PRI-BES-Material” in Konsole."; three at most, then "and N more".
        private static string RenamedOld(IReadOnlyList<RenamedFamilyParameter> renamed)
        {
            List<string> named = renamed.Take(OldNamesListed)
                .Select(each => "“" + each.OldName + "” to “" + each.NewName + "”"
                    + (each.FamilyName.Length > 0 ? " in " + each.FamilyName : ""))
                .ToList();
            if (renamed.Count > OldNamesListed)
                named.Add((renamed.Count - OldNamesListed).ToString(CultureInfo.InvariantCulture) + " more");
            return renamed.Count == 1
                ? "Renamed 1 that its family uses, keeping its values: " + named[0] + "."
                : "Renamed " + renamed.Count.ToString(CultureInfo.InvariantCulture) + " that their families use, keeping their values: "
                  + JoinWithAnd(named) + ".";
        }

        /// <summary>
        /// A problem for that banner when the families couldn't be read or cleaned at all, after the model's went: what was
        /// deleted stands.
        /// </summary>
        public static string FamiliesNotCleaned(string error) =>
            "The families couldn't be cleaned" + (string.IsNullOrWhiteSpace(error) ? "" : " (" + error.Trim().TrimEnd('.') + ")")
            + ", so they keep their old parameters.";

        // Every old name once, the model's first, then the families' others, each by name.
        private static List<string> OldNamesOf(ParameterCheck check)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            IEnumerable<string> families = check.OldInFamilies
                .SelectMany(family => family.Parameters)
                .Select(parameter => parameter.Name)
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase);
            return check.OldNames.Select(binding => binding.Name).Concat(families).Where(seen.Add).ToList();
        }

        // ", in the model and in 6 families", ", in a family"; nothing when they're only the model's.
        private static string WhereTheOldAre(ParameterCheck check)
        {
            int families = check.OldInFamilies.Count;
            if (families == 0)
                return "";
            return (check.OldNames.Count > 0 ? ", in the model and in " : ", in ") + Families(families);
        }

        // The model's old names for the question, "• Dicke" each; the rest counted.
        private static List<string> ModelLines(ParameterCheck check)
        {
            IReadOnlyList<ParameterToReplace> old = check.ToDeleteOld;
            List<string> lines = old.Take(OldNamesAsked).Select(item => "• " + item.Old.Name).ToList();
            if (old.Count > OldNamesAsked)
                lines.Add("and " + (old.Count - OldNamesAsked).ToString(CultureInfo.InvariantCulture) + " more (all under the details)");
            return lines;
        }

        // The families for the question, "• Konsole: “Bauteil”, “Dicke”, “Typ” and 12 more" each; the rest counted.
        private static List<string> FamilyLines(ParameterCheck check)
        {
            IReadOnlyList<FamilySharedParameters> families = check.OldInFamilies;
            List<string> lines = families.Take(FamiliesAsked).Select(family =>
            {
                List<string> names = family.Parameters.Take(OldNamesListed).Select(p => "“" + p.Name + "”").ToList();
                if (family.Parameters.Count > OldNamesListed)
                    names.Add((family.Parameters.Count - OldNamesListed).ToString(CultureInfo.InvariantCulture) + " more");
                return "• " + family.FamilyName + ": " + JoinWithAnd(names);
            }).ToList();
            if (families.Count > FamiliesAsked)
                lines.Add("and " + (families.Count - FamiliesAsked).ToString(CultureInfo.InvariantCulture) + " more families");
            return lines;
        }

        // Whether the question leaves out some of the families' names.
        private static bool FamiliesCut(ParameterCheck check) =>
            check.OldInFamilies.Count > FamiliesAsked || check.OldInFamilies.Any(family => family.Parameters.Count > OldNamesListed);

        // How the families are cleaned, a model's family copy of one too, and how Undo takes it all back: the model's own in one
        // step, and each family, opened and loaded back, in one of its own. One a family uses itself becomes the database's
        // parameter of its name and keeps its values (the guard). The next questions, about schedules, view filters and what Revit deletes with them, are for the
        // model's only, so the user checks the families' afterwards.
        private static string WhatHappensToFamilies(ParameterCheck check, bool one)
        {
            int families = check.OldInFamilies.Count;
            if (check.ToDeleteOld.Count == 0)
            {
                return (families == 1
                        ? "The family is opened, cleaned and loaded back, keeping the project's type values. "
                        : "Each family is opened, cleaned and loaded back, keeping the project's type values. ")
                    + KeptWhereUsed(one, families == 1)
                    + (families == 1 ? " Undo puts the family back." : " Undo puts each family back in a step of its own.")
                    + (one
                        ? " Schedules and view filters that use it aren't asked about: check those afterwards."
                        : " Schedules and view filters that use them aren't asked about: check those afterwards.");
            }
            return (families == 0
                    ? (one ? "A family that has it too loses it as well: " : "A family that has one of them too loses it as well: ")
                      + "it's opened, cleaned and loaded back, keeping the project's type values. "
                    : "Each family is opened, cleaned and loaded back, keeping the project's type values; one that has one of the "
                      + "model's old parameters too loses it as well. ")
                + KeptWhereUsed(one, false)
                + " Undo puts the model's back in one step, and each family's in one of its own."
                + (families == 0
                    ? ""
                    : " Schedules and view filters are asked about for the model's, not the families': check those afterwards.");
        }

        // The guard (Yehia, 2026-12-06: "the guard should instead simply rename the family parameter and retain the value", then
        // "Pleas just make it rename it to the parameter name with prefix"): an old parameter the family uses itself isn't
        // removed, as its formulas and dimensions would go with it; it becomes the database's parameter of its name.
        private static string KeptWhereUsed(bool one, bool oneFamily) =>
            "Where " + (oneFamily ? "the family" : "a family") + (one ? " uses it itself" : " uses one itself")
            + ", in a formula, a dimension or a nested element, it's renamed instead, to the database's name with its prefix, and "
            + "keeps its values.";

        // "15 old parameters", "40 old parameters from 6 families", "15 old parameters from the model and 40 from 6 families".
        private static string DeletedCount(ParameterDeleteResult result)
        {
            if (result.FromFamilies == 0)
                return OldParameters(result.Deleted.Count);
            string families = " from " + Families(result.Families);
            return result.Deleted.Count == 0
                ? OldParameters(result.FromFamilies) + families
                : OldParameters(result.Deleted.Count) + " from the model and "
                  + result.FromFamilies.ToString(CultureInfo.InvariantCulture) + families;
        }

        // "1 old parameter", "15 old parameters".
        private static string OldParameters(int count) =>
            count.ToString(CultureInfo.InvariantCulture) + (count == 1 ? " old parameter" : " old parameters");

        // "a family", "6 families".
        private static string Families(int count) =>
            count == 1 ? "a family" : count.ToString(CultureInfo.InvariantCulture) + " families";

        /// <summary>E.g. "Missing · 3".</summary>
        public static string TabLabel(ParameterFilter filter, int count)
        {
            string name = filter == ParameterFilter.OtherGuid ? "Other GUID" : filter.ToString();
            return name + " · " + count.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>E.g. "38 of 42 ready".</summary>
        public static string Summary(ParameterCheck check) =>
            check.ReadyCount.ToString(CultureInfo.InvariantCulture) + " of "
            + check.Rows.Count.ToString(CultureInfo.InvariantCulture) + " ready";

        public static string AddButton(ParameterCheck check)
        {
            int count = check.ToAdd.Count;
            if (count == 0)
                return "Nothing to add";
            return "Add " + count.ToString(CultureInfo.InvariantCulture) + (count == 1 ? " missing parameter" : " missing parameters");
        }

        /// <summary>E.g. "Replace 2…"; empty when there's nothing Replace can swap.</summary>
        public static string ReplaceButton(ParameterCheck check)
        {
            int count = check.ToReplace.Count;
            return count == 0 ? "" : "Replace " + count.ToString(CultureInfo.InvariantCulture) + "…";
        }

        /// <summary>The question Replace asks first: its title.</summary>
        public static string ReplaceTitle(ParameterCheck check)
        {
            int count = check.ToReplace.Count;
            return count == 1
                ? "Replace “" + check.ToReplace[0].Old.Name + "”?"
                : "Replace " + count.ToString(CultureInfo.InvariantCulture) + " parameters?";
        }

        /// <summary>The question Replace asks first: what it does, and which parameters.</summary>
        public static string ReplaceQuestion(ParameterCheck check)
        {
            var names = new List<string>();
            foreach (ParameterToReplace item in check.ToReplace)
            {
                if (names.Count == NamesListed)
                {
                    names.Add("and " + (check.ToReplace.Count - NamesListed).ToString(CultureInfo.InvariantCulture) + " more");
                    break;
                }
                names.Add("• " + item.Old.Name);
            }
            return "Revit can't change a parameter's GUID. Replacing deletes the model's parameter of the same name, "
                + "with its values in every element and on every category, and adds the database's from the master "
                + "file in its place:\n\n" + string.Join("\n", names) + "\n\n"
                + "Tags show the new parameters once their tag families use the master file's. The values come back "
                + "from the MH database when they're applied. Undo puts everything back.";
        }

        /// <summary>
        /// Replace's second question, asked when schedules or view filters use some of the model's parameters
        /// (Yehia, 2026-11-22): its title. Delete old parameters asks it too, with Delete for Replace (P4c).
        /// </summary>
        public static string ReplaceUsedTitle(ReplaceUses uses)
        {
            if (uses == null) throw new ArgumentNullException(nameof(uses));
            if (uses.Problem != null)
                return "Revit couldn't check the schedules and view filters";

            IReadOnlyList<ModelBinding> used = uses.UsedParameters;
            string users = Users(uses);
            string verb = uses.OnlyDeletes ? "Delete" : "Replace";
            return used.Count == 1
                ? verb + " “" + used[0].Name + "” although " + users + " it?"
                : verb + " " + used.Count.ToString(CultureInfo.InvariantCulture) + " parameters that " + users + "?";
        }

        /// <summary>Replace's second question: where each parameter is used, and what replacing (or deleting) does there.</summary>
        public static string ReplaceUsedQuestion(ReplaceUses uses)
        {
            if (uses == null) throw new ArgumentNullException(nameof(uses));
            string what =
                (uses.OnlyDeletes ? "Deleting" : "Replacing")
                + " a parameter takes it out of the schedules and view filters that use it: the schedules lose "
                + "its column, and the view filters can no longer filter by it. Add the new parameter to them by hand "
                + "afterwards, and check the views that use those filters. Undo puts everything back.";
            if (uses.Problem != null)
                return "Revit couldn't tell which schedules and view filters use these parameters (" + uses.Problem + ").\n\n" + what;

            IReadOnlyList<ModelBinding> used = uses.UsedParameters;
            var lines = new List<string>();
            foreach (ModelBinding parameter in used)
            {
                if (lines.Count == NamesListed)
                {
                    lines.Add("and " + (used.Count - NamesListed).ToString(CultureInfo.InvariantCulture) + " more");
                    break;
                }
                lines.Add("• " + parameter.Name + ": " + Places(uses.UsesOf(parameter)));
            }
            return string.Join("\n", lines) + "\n\n" + what;
        }

        /// <summary>
        /// Replace's second question: its answers, in order. Replace them too, then either replace only the
        /// others or, when all are in use, keep them. Cancel is the dialog's own. Delete old parameters' say Delete,
        /// and nothing about the link: it never fills the old names.
        /// </summary>
        public static IReadOnlyList<ReplaceUsedAnswer> ReplaceUsedAnswers(ReplaceUses uses)
        {
            if (uses == null) throw new ArgumentNullException(nameof(uses));
            int used = uses.UsedParameters.Count;
            int others = uses.OtherParameters.Count;
            bool one = used == 1;
            bool deletes = uses.OnlyDeletes;
            string verb = deletes ? "Delete" : "Replace";
            if (others == 0)
            {
                // When Revit couldn't tell, no schedule or view filter is known to use them.
                string loses = uses.Problem != null
                    ? (one ? "Any schedules and view filters that use it lose it until you add the new one."
                           : "Any schedules and view filters that use them lose them until you add the new ones.")
                    : (one ? "Its schedules and view filters lose it until you add the new one."
                           : "Their schedules and view filters lose them until you add the new ones.");
                string keep = deletes
                    ? (one ? "Leave the old parameter as it is." : "Leave the old parameters as they are.")
                    : (one ? "Leave the model's parameter as it is; the link leaves it empty."
                           : "Leave the model's parameters as they are; the link leaves them empty.");
                return new[]
                {
                    new ReplaceUsedAnswer(ReplaceChoice.ReplaceAll, verb + (one ? " it anyway" : " them anyway"), loses),
                    new ReplaceUsedAnswer(ReplaceChoice.Cancel, one ? "Keep it" : "Keep them", keep),
                };
            }
            string leave = one
                ? "Leave the one in use as it is"
                : "Leave the " + used.ToString(CultureInfo.InvariantCulture) + " in use as they are";
            return new[]
            {
                new ReplaceUsedAnswer(ReplaceChoice.ReplaceAll,
                    verb + " all " + (used + others).ToString(CultureInfo.InvariantCulture),
                    one ? "Also the one in use: its schedules and view filters lose it until you add the new one."
                        : "Also the " + used.ToString(CultureInfo.InvariantCulture) + " in use: their schedules and view "
                          + "filters lose them until you add the new ones."),
                new ReplaceUsedAnswer(ReplaceChoice.ReplaceOthers,
                    others == 1 ? verb + " only the other one" : verb + " only the other " + others.ToString(CultureInfo.InvariantCulture),
                    deletes ? leave + "." : leave + (one ? "; the link leaves it empty." : "; the link leaves them empty.")),
            };
        }

        /// <summary>
        /// The list Replace shows when Revit deletes other elements with some of the model's parameters
        /// (Yehia, 2026-11-22): its title, e.g. "Replacing “Dicke” also deletes 3 elements", or "Deleting “Typ” …".
        /// </summary>
        public static string DeletionTitle(ReplaceDeletions deletions)
        {
            if (deletions == null) throw new ArgumentNullException(nameof(deletions));
            return Doing(deletions) + " also deletes " + Elements(deletions.Elements.Count);
        }

        /// <summary>The list's window title: "Replace parameters", or "Delete old parameters".</summary>
        public static string DeletionWindowTitle(ReplaceDeletions deletions)
        {
            if (deletions == null) throw new ArgumentNullException(nameof(deletions));
            return deletions.OnlyDeletes ? "Delete old parameters" : "Replace parameters";
        }

        // "Replacing “Dicke”", or "Replacing 3 parameters": the parameters Revit deletes other elements with. "Deleting …"
        // for the old names.
        internal static string Doing(ReplaceDeletions deletions)
        {
            IReadOnlyList<ModelBinding> deleting = deletions.DeletingParameters;
            string what = deleting.Count == 1
                ? "“" + deleting[0].Name + "”"
                : deleting.Count.ToString(CultureInfo.InvariantCulture) + " parameters";
            return (deletions.OnlyDeletes ? "Deleting " : "Replacing ") + what;
        }

        // "To replace", or "To delete the old parameters": what to do after going through the elements.
        internal static string ToGoOn(ReplaceDeletions deletions) =>
            deletions.OnlyDeletes ? "To delete the old parameters" : "To replace";

        /// <summary>The list's explanation, over the elements.</summary>
        public static string DeletionIntro(ReplaceDeletions deletions)
        {
            if (deletions == null) throw new ArgumentNullException(nameof(deletions));
            bool one = deletions.DeletingParameters.Count == 1;
            string text = one
                ? "Revit can't delete this parameter on its own: it deletes the elements below with it. Check them "
                  + "before you go on; Undo puts everything back."
                : "Revit can't delete these parameters on their own: it deletes the elements below with them. Check "
                  + "them before you go on; Undo puts everything back.";
            int others = deletions.OtherParameters.Count;
            if (others == 1)
                text += " The other parameter goes on its own.";
            else if (others > 1)
                text += " The other " + others.ToString(CultureInfo.InvariantCulture) + " parameters go on their own.";
            return text;
        }

        /// <summary>
        /// The list's button that goes ahead, e.g. "Delete 3 elements and replace", or "Delete 3 elements and the 15
        /// parameters" for the old names.
        /// </summary>
        public static string DeleteAndReplaceButton(ReplaceDeletions deletions)
        {
            if (deletions == null) throw new ArgumentNullException(nameof(deletions));
            string elements = "Delete " + Elements(deletions.Elements.Count);
            if (!deletions.OnlyDeletes)
                return elements + " and replace";
            int parameters = deletions.DeletingParameters.Count + deletions.OtherParameters.Count;
            return elements + (parameters == 1
                ? " and the parameter"
                : " and the " + parameters.ToString(CultureInfo.InvariantCulture) + " parameters");
        }

        /// <summary>The list's button for the parameters that go on their own; empty when there are none.</summary>
        public static string DeletionOthersButton(ReplaceDeletions deletions)
        {
            if (deletions == null) throw new ArgumentNullException(nameof(deletions));
            int others = deletions.OtherParameters.Count;
            string verb = deletions.OnlyDeletes ? "Delete" : "Replace";
            return others == 0 ? ""
                : others == 1 ? verb + " only the other one"
                : verb + " only the other " + others.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// The list's button that keeps the list open beside Revit, with Show on each element (step 16, Yehia, 2026-12-05):
        /// "Go through them in Revit".
        /// </summary>
        public static string GoThroughButton(ReplaceDeletions deletions)
        {
            if (deletions == null) throw new ArgumentNullException(nameof(deletions));
            return deletions.Elements.Count == 1 ? "Go through it in Revit" : "Go through them in Revit";
        }

        /// <summary>Beside that button: what it does, and for how many elements Show can do something.</summary>
        public static string GoThroughNote(ReplaceDeletions deletions)
        {
            if (deletions == null) throw new ArgumentNullException(nameof(deletions));
            int total = deletions.Elements.Count;
            int shown = deletions.Elements.Count(element => element.Show != DeletedElementShow.None);
            string with = shown == 0
                ? (total == 1 ? ". No view shows the element, so the list says where it is."
                    : ". No view shows these elements, so the list says where each one is.")
                : shown == total
                    ? (total == 1 ? ", with Show for the element." : ", with Show for each element.")
                    : ", with Show for " + shown.ToString(CultureInfo.InvariantCulture) + " of the "
                      + total.ToString(CultureInfo.InvariantCulture) + " elements.";
            return "Keeps this list open beside Revit" + with + " Check parameters closes.";
        }

        /// <summary>That button's tooltip: nothing goes, and how to go on afterwards.</summary>
        public static string GoThroughTip(ReplaceDeletions deletions)
        {
            if (deletions == null) throw new ArgumentNullException(nameof(deletions));
            return "Nothing is deleted. " + ToGoOn(deletions) + ", open Check parameters again.";
        }

        /// <summary>For the banner after replacing only the others: a sentence for each parameter left.</summary>
        public static IReadOnlyList<string> LeftForDeletions(ReplaceDeletions deletions)
        {
            if (deletions == null) throw new ArgumentNullException(nameof(deletions));
            return deletions.DeletingParameters
                .Select(parameter => parameter.Name + ": left as it is, as Revit would delete other elements with it.")
                .ToList();
        }

        internal static string Elements(int count) =>
            count.ToString(CultureInfo.InvariantCulture) + (count == 1 ? " element" : " elements");

        /// <summary>For the banner after "Replace only the others": a sentence for each parameter left in use.</summary>
        public static IReadOnlyList<string> LeftInUse(ReplaceUses uses)
        {
            if (uses == null) throw new ArgumentNullException(nameof(uses));
            return uses.UsedParameters
                .Select(parameter => parameter.Name + ": left as it is, as schedules or view filters use it.")
                .ToList();
        }

        // E.g. "a schedule uses", "2 schedules and a view filter use": the second question's subject and verb.
        private static string Users(ReplaceUses uses)
        {
            int schedules = PlaceCount(uses, ParameterUseKind.Schedule);
            int filters = PlaceCount(uses, ParameterUseKind.ViewFilter);
            var places = new List<string>();
            if (schedules > 0)
                places.Add(schedules == 1 ? "a schedule" : schedules.ToString(CultureInfo.InvariantCulture) + " schedules");
            if (filters > 0)
                places.Add(filters == 1 ? "a view filter" : filters.ToString(CultureInfo.InvariantCulture) + " view filters");
            return string.Join(" and ", places) + (schedules + filters == 1 ? " uses" : " use");
        }

        // Schedules (or view filters) using any of the parameters, each counted once by its name.
        private static int PlaceCount(ReplaceUses uses, ParameterUseKind kind) =>
            uses.UsedParameters.SelectMany(uses.UsesOf).Where(use => use.Kind == kind)
                .Select(use => use.Name).Distinct(StringComparer.Ordinal).Count();

        // E.g. "schedules “Wandliste” and “Mengen”; view filter “Dicke > 30”".
        private static string Places(IReadOnlyList<ParameterUse> uses)
        {
            var parts = new List<string>();
            AddPlaces(parts, uses, ParameterUseKind.Schedule, "schedule", "schedules");
            AddPlaces(parts, uses, ParameterUseKind.ViewFilter, "view filter", "view filters");
            return string.Join("; ", parts);
        }

        private static void AddPlaces(List<string> parts, IReadOnlyList<ParameterUse> uses, ParameterUseKind kind, string one, string many)
        {
            List<string> names = uses.Where(use => use.Kind == kind)
                .Select(use => "“" + use.Name + "”").Distinct(StringComparer.Ordinal).ToList();
            if (names.Count == 0)
                return;
            string listed = names.Count <= PlacesListed
                ? JoinWithAnd(names)
                : string.Join(", ", names.Take(PlacesListed)) + " and "
                  + (names.Count - PlacesListed).ToString(CultureInfo.InvariantCulture) + " more";
            parts.Add((names.Count == 1 ? one : many) + " " + listed);
        }

        // "A", "A and B", "A, B and C".
        private static string JoinWithAnd(IReadOnlyList<string> items) =>
            items.Count == 1 ? items[0] : string.Join(", ", items.Take(items.Count - 1)) + " and " + items[items.Count - 1];

        /// <summary>The status as the pill shows it.</summary>
        public static string State(ParameterState state)
        {
            switch (state)
            {
                case ParameterState.Missing: return "Missing";
                case ParameterState.CantAdd: return "Can't add";
                case ParameterState.OtherGuid: return "Other GUID";
                case ParameterState.Added: return "Added";
                default: return "Ready";
            }
        }
    }
}
