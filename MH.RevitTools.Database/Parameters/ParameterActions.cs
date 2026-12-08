using System;
using System.Collections.Generic;
using MH.RevitTools.Database.Link;

namespace MH.RevitTools.Database.Parameters
{
    /// <summary>
    /// What the Check parameters dialog asks of Revit, as callbacks the command supplies: read the model's
    /// project parameters and its families' shared ones, add or replace parameters, delete the old names in the model and in
    /// families, find where those to replace or delete are used and what Revit deletes with them, ask before replacing or
    /// deleting, and name a category. Keeps the dialog free of the Revit API, so it can be drawn and tried without Revit.
    /// </summary>
    public sealed class ParameterActions
    {
        public ParameterActions(
            Func<IReadOnlyList<ModelBinding>> scanModel,
            Func<IReadOnlyList<FamilySharedParameters>> scanFamilies,
            Func<IReadOnlyList<ParameterToAdd>, ParameterAddResult> add,
            Func<IReadOnlyList<ParameterToReplace>, ReplaceUses> findUses,
            Func<IReadOnlyList<ParameterToReplace>, ReplaceDeletions> findDeletions,
            Func<IReadOnlyList<ParameterToReplace>, IReadOnlyCollection<long>, ParameterAddResult> replace,
            Func<IReadOnlyList<ParameterToReplace>, IReadOnlyCollection<long>, ParameterDeleteResult> deleteOld,
            Func<IReadOnlyList<FamilySharedParameters>, IReadOnlyList<LinkParameter>, ParameterDeleteResult> deleteOldInFamilies,
            Action<ReplaceDeletions> goThrough,
            Func<string, string, bool> confirm,
            Func<ParameterCheck, bool> confirmDeleteOld,
            Func<ReplaceUses, ReplaceChoice> askAboutUses,
            Func<string, string> categoryLabel)
        {
            ScanModel = scanModel ?? throw new ArgumentNullException(nameof(scanModel));
            ScanFamilies = scanFamilies ?? throw new ArgumentNullException(nameof(scanFamilies));
            Add = add ?? throw new ArgumentNullException(nameof(add));
            FindUses = findUses ?? throw new ArgumentNullException(nameof(findUses));
            FindDeletions = findDeletions ?? throw new ArgumentNullException(nameof(findDeletions));
            Replace = replace ?? throw new ArgumentNullException(nameof(replace));
            DeleteOld = deleteOld ?? throw new ArgumentNullException(nameof(deleteOld));
            DeleteOldInFamilies = deleteOldInFamilies ?? throw new ArgumentNullException(nameof(deleteOldInFamilies));
            GoThrough = goThrough ?? throw new ArgumentNullException(nameof(goThrough));
            Confirm = confirm ?? throw new ArgumentNullException(nameof(confirm));
            ConfirmDeleteOld = confirmDeleteOld ?? throw new ArgumentNullException(nameof(confirmDeleteOld));
            AskAboutUses = askAboutUses ?? throw new ArgumentNullException(nameof(askAboutUses));
            CategoryLabel = categoryLabel ?? throw new ArgumentNullException(nameof(categoryLabel));
        }

        /// <summary>Reads the model's project parameters again; called on Revit's thread.</summary>
        public Func<IReadOnlyList<ModelBinding>> ScanModel { get; }

        /// <summary>
        /// Reads the shared parameters of the families placed with a Bauteil_ID (<see cref="FamilySharedParameters"/>); called on
        /// Revit's thread.
        /// </summary>
        public Func<IReadOnlyList<FamilySharedParameters>> ScanFamilies { get; }

        /// <summary>Binds missing parameters; called on Revit's thread.</summary>
        public Func<IReadOnlyList<ParameterToAdd>, ParameterAddResult> Add { get; }

        /// <summary>Finds the schedules and view filters that use the model's parameters Replace would delete; on Revit's thread.</summary>
        public Func<IReadOnlyList<ParameterToReplace>, ReplaceUses> FindUses { get; }

        /// <summary>Finds what else Revit deletes with the model's parameters, without changing the model; on Revit's thread.</summary>
        public Func<IReadOnlyList<ParameterToReplace>, ReplaceDeletions> FindDeletions { get; }

        /// <summary>
        /// Swaps Other GUID parameters for the database's, deleting at most the given other elements with them
        /// (the ones the user agreed to); called on Revit's thread.
        /// </summary>
        public Func<IReadOnlyList<ParameterToReplace>, IReadOnlyCollection<long>, ParameterAddResult> Replace { get; }

        /// <summary>
        /// Deletes the model's parameters with 5.3.x's old names, deleting at most the given other elements with them
        /// (the ones the user agreed to); nothing is bound in their place (P4c). Called on Revit's thread.
        /// </summary>
        public Func<IReadOnlyList<ParameterToReplace>, IReadOnlyCollection<long>, ParameterDeleteResult> DeleteOld { get; }

        /// <summary>
        /// Removes the given old parameters from each family, by their GUIDs, and loads it back with the project's type values
        /// kept: each family is a step of its own in Revit's Undo (P4c, families too). One a family uses itself becomes the
        /// database's parameter of its name instead, of those given (<see cref="OldParameterTarget"/>), and keeps its values.
        /// Called on Revit's thread.
        /// </summary>
        public Func<IReadOnlyList<FamilySharedParameters>, IReadOnlyList<LinkParameter>, ParameterDeleteResult> DeleteOldInFamilies { get; }

        /// <summary>
        /// Keeps the elements Replace, or deleting the old names, would delete, to go through one by one in Revit once the
        /// dialog has closed (step 16). Called on Revit's thread; the dialog closes right after.
        /// </summary>
        public Action<ReplaceDeletions> GoThrough { get; }

        /// <summary>Asks Replace's first question (title, text); true means go ahead.</summary>
        public Func<string, string, bool> Confirm { get; }

        /// <summary>
        /// Asks Delete old parameters' first question, with <see cref="ParameterCheckTexts.DeleteOldTitle"/> and the texts
        /// after it; true means go ahead.
        /// </summary>
        public Func<ParameterCheck, bool> ConfirmDeleteOld { get; }

        /// <summary>Asks once more when schedules or view filters use some of the parameters to replace.</summary>
        public Func<ReplaceUses, ReplaceChoice> AskAboutUses { get; }

        /// <summary>Revit's name for a BuiltInCategory name, e.g. "Generic Models".</summary>
        public Func<string, string> CategoryLabel { get; }
    }
}
