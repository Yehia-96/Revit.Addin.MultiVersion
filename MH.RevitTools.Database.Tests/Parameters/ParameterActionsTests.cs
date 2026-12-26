using System;
using System.Collections.Generic;
using MH.RevitTools.Database.Link;
using MH.RevitTools.Database.Parameters;

namespace MH.RevitTools.Database.Tests.Parameters;

/// <summary>
/// What Check parameters asks of Revit; Delete old parameters' callbacks (P4c) among them, the families' too.
/// </summary>
public sealed class ParameterActionsTests
{
    [Fact]
    public void NeedsDeleteOld_AndItsQuestion()
    {
        Assert.Equal("deleteOld", Assert.Throws<ArgumentNullException>(() => Make(withDeleteOld: false)).ParamName);
        Assert.Equal("confirmDeleteOld", Assert.Throws<ArgumentNullException>(() => Make(withConfirmDeleteOld: false)).ParamName);
    }

    [Fact]
    public void NeedsTheFamiliesScan_AndTheirCleaning()
    {
        Assert.Equal("scanFamilies", Assert.Throws<ArgumentNullException>(() => Make(withScanFamilies: false)).ParamName);
        Assert.Equal("deleteOldInFamilies",
            Assert.Throws<ArgumentNullException>(() => Make(withDeleteOldInFamilies: false)).ParamName);
    }

    [Fact]
    public void HandsOnDeleteOld_AndItsQuestion()
    {
        ParameterActions actions = Make();

        Assert.Equal(new[] { "Typ" }, actions.DeleteOld(Array.Empty<ParameterToReplace>(), Array.Empty<long>()).Deleted);
        Assert.True(actions.ConfirmDeleteOld(ParameterCheck.Run(Array.Empty<LinkParameter>(), null, Array.Empty<ModelBinding>())));
    }

    [Fact]
    public void HandsOnTheFamiliesScan_AndTheirCleaning()
    {
        ParameterActions actions = Make();

        Assert.Equal("Konsole", Assert.Single(actions.ScanFamilies()).FamilyName);
        Assert.Equal(3, actions.DeleteOldInFamilies(actions.ScanFamilies(), Array.Empty<LinkParameter>()).FromFamilies);
    }

    private static ParameterActions Make(
        bool withDeleteOld = true, bool withConfirmDeleteOld = true, bool withScanFamilies = true, bool withDeleteOldInFamilies = true)
    {
        Func<IReadOnlyList<ParameterToReplace>, IReadOnlyCollection<long>, ParameterDeleteResult> deleteOld =
            (toDelete, alsoDelete) => new ParameterDeleteResult(new[] { "Typ" }, null);
        Func<ParameterCheck, bool> confirmDeleteOld = check => true;
        Func<IReadOnlyList<FamilySharedParameters>> scanFamilies =
            () => new[] { new FamilySharedParameters(7, "Konsole", new[] { new SharedParameterName("Typ", Guid.NewGuid()) }) };
        Func<IReadOnlyList<FamilySharedParameters>, IReadOnlyList<LinkParameter>, ParameterDeleteResult> deleteOldInFamilies =
            (families, parameters) => new ParameterDeleteResult(null, null, 3, 1);
        return new ParameterActions(
            () => Array.Empty<ModelBinding>(),
            withScanFamilies ? scanFamilies : null,
            toAdd => new ParameterAddResult(null, null),
            swaps => ReplaceUses.Found(swaps, Array.Empty<ParameterUse>()),
            swaps => ReplaceDeletions.Found(swaps, Array.Empty<DeletedElement>()),
            (swaps, alsoDelete) => new ParameterAddResult(null, null),
            withDeleteOld ? deleteOld : null,
            withDeleteOldInFamilies ? deleteOldInFamilies : null,
            deletions => { },
            (title, question) => true,
            withConfirmDeleteOld ? confirmDeleteOld : null,
            uses => ReplaceChoice.Cancel,
            category => category);
    }
}
