using System;
using System.Linq;
using MH.RevitTools.Database.Link;
using MH.RevitTools.Database.Parameters;

namespace MH.RevitTools.Database.Tests.Parameters;

public sealed class ReplaceDeletionsTests
{
    private const string GenericModels = "OST_GenericModel";

    private static readonly LinkParameter Dicke = Parameter(61, "Dicke");
    private static readonly LinkParameter Breite = Parameter(62, "Breite");
    private static readonly LinkParameter Hoehe = Parameter(63, "Hoehe");

    private static readonly MasterParameterFile File = MasterFileText.Read(MasterFileText.With(
        (Dicke.Guid, "Dicke", "LENGTH"), (Breite.Guid, "Breite", "LENGTH"), (Hoehe.Guid, "Hoehe", "LENGTH")));

    // The model has all three with other GUIDs: Dicke is its element 501, Breite 502, Hoehe 503.
    private static readonly ParameterCheck Check = ParameterCheck.Run(
        new[] { Dicke, Breite, Hoehe }, File, new[] { Other("Dicke", 501), Other("Breite", 502), Other("Hoehe", 503) });

    [Fact]
    public void SplitsTheSwaps_ByWhetherRevitDeletesOtherElementsWithTheParameter()
    {
        ReplaceDeletions deletions = ReplaceDeletions.Found(Check.ToReplace, new[]
        {
            new DeletedElement(501, 9001, "Dicke > 30", "View filter"),
            new DeletedElement(501, 9002, "Wandliste", "Schedule"),
            new DeletedElement(503, 9003, "", null),
        });

        Assert.Equal(new[] { "Dicke", "Hoehe" }, deletions.Deleting.Select(s => s.Old.Name));
        Assert.Equal(new[] { "Breite" }, deletions.Others.Select(s => s.Old.Name));
        Assert.Equal(new long[] { 9001, 9002, 9003 }, deletions.Elements.Select(e => e.Id));
        Assert.Equal(new[] { "Dicke", "Dicke", "Hoehe" }, deletions.Elements.Select(deletions.ParametersOf));
        Assert.Equal("(no name)", deletions.Elements[2].Name);
        Assert.Equal("Element", deletions.Elements[2].Kind);
    }

    [Fact]
    public void AnElementTwoParametersTake_IsListedOnce_WithBoth_AndNeitherGoesOnItsOwn()
    {
        ReplaceDeletions deletions = ReplaceDeletions.Found(Check.ToReplace, new[]
        {
            new DeletedElement(501, 9001, "Dicke > 30", "View filter"),
            new DeletedElement(502, 9001, "Dicke > 30", "View filter"),
        });

        DeletedElement element = Assert.Single(deletions.Elements);
        Assert.Equal("Dicke, Breite", deletions.ParametersOf(element));
        Assert.Equal(new[] { "Dicke", "Breite" }, deletions.DeletingParameters.Select(p => p.Name));
        Assert.Equal(new[] { "Hoehe" }, deletions.Others.Select(s => s.Old.Name));
        Assert.Equal("Replacing 2 parameters also deletes 1 element", ParameterCheckTexts.DeletionTitle(deletions));
        Assert.Equal("Replace only the other one", ParameterCheckTexts.DeletionOthersButton(deletions));
    }

    [Fact]
    public void NeverListsAParameterBeingReplaced()
    {
        ReplaceDeletions deletions = ReplaceDeletions.Found(Check.ToReplace, new[]
        {
            new DeletedElement(501, 9001, "Dicke > 30", "View filter"),
            new DeletedElement(501, 503, "Hoehe", "Parameter"),
        });

        Assert.Equal(new long[] { 9001 }, deletions.Elements.Select(e => e.Id));
        Assert.DoesNotContain(503L, deletions.AllowedFor(ReplaceChoice.ReplaceAll));
    }

    [Fact]
    public void GroupsTheElements_ByTheirParametersPlace_HoweverTheyWereFound()
    {
        ReplaceDeletions deletions = ReplaceDeletions.Found(Check.ToReplace, new[]
        {
            new DeletedElement(503, 9003, "C", "View filter"),
            new DeletedElement(501, 9001, "A", "View filter"),
            new DeletedElement(503, 9004, "D", "View filter"),
            new DeletedElement(501, 9002, "B", "View filter"),
        });

        Assert.Equal(new[] { "A", "B", "C", "D" }, deletions.Elements.Select(e => e.Name));
    }

    [Fact]
    public void ReplaceAll_MayDeleteTheListedElements_TheOthersNone()
    {
        ReplaceDeletions deletions = ReplaceDeletions.Found(Check.ToReplace, new[] { new DeletedElement(502, 9001, "Breit", "View filter") });

        Assert.Equal(3, deletions.Choose(ReplaceChoice.ReplaceAll).Count);
        Assert.Equal(new long[] { 9001 }, deletions.AllowedFor(ReplaceChoice.ReplaceAll));
        Assert.Equal(new[] { "Dicke", "Hoehe" }, deletions.Choose(ReplaceChoice.ReplaceOthers).Select(s => s.Old.Name));
        Assert.Empty(deletions.AllowedFor(ReplaceChoice.ReplaceOthers));
        Assert.Empty(deletions.Choose(ReplaceChoice.Cancel));
        Assert.Empty(deletions.AllowedFor(ReplaceChoice.Cancel));
    }

    [Fact]
    public void WhenRevitDeletesNothingElse_EverySwapGoesOnItsOwn()
    {
        ReplaceDeletions deletions = ReplaceDeletions.Found(Check.ToReplace, Array.Empty<DeletedElement>());

        Assert.Empty(deletions.Deleting);
        Assert.Equal(3, deletions.Others.Count);
        Assert.Empty(deletions.Elements);
    }

    [Fact]
    public void Texts_NameTheParameter_CountTheElements_AndOfferTheOthers()
    {
        ReplaceDeletions one = ReplaceDeletions.Found(Check.ToReplace, new[]
        {
            new DeletedElement(501, 9001, "Dicke > 30", "View filter"),
            new DeletedElement(501, 9002, "Wandliste", "Schedule"),
        });

        Assert.Equal("Replacing “Dicke” also deletes 2 elements", ParameterCheckTexts.DeletionTitle(one));
        Assert.Equal("Delete 2 elements and replace", ParameterCheckTexts.DeleteAndReplaceButton(one));
        Assert.Equal("Replace only the other 2", ParameterCheckTexts.DeletionOthersButton(one));
        Assert.StartsWith("Revit can't delete this parameter on its own: it deletes the elements below with it.", ParameterCheckTexts.DeletionIntro(one));
        Assert.EndsWith("Undo puts everything back. The other 2 parameters go on their own.", ParameterCheckTexts.DeletionIntro(one));
        Assert.Equal(new[] { "Dicke: left as it is, as Revit would delete other elements with it." }, ParameterCheckTexts.LeftForDeletions(one));
    }

    [Fact]
    public void Texts_ForSeveralParameters_AndNoOthers()
    {
        ReplaceDeletions all = ReplaceDeletions.Found(Check.ToReplace, new[]
        {
            new DeletedElement(501, 9001, "A", "View filter"),
            new DeletedElement(502, 9002, "B", "View filter"),
            new DeletedElement(503, 9003, "C", "View filter"),
        });
        ReplaceDeletions single = ReplaceDeletions.Found(Check.ToReplace, new[] { new DeletedElement(502, 9002, "B", "View filter") });

        Assert.Equal("Replacing 3 parameters also deletes 3 elements", ParameterCheckTexts.DeletionTitle(all));
        Assert.Equal("", ParameterCheckTexts.DeletionOthersButton(all));
        Assert.EndsWith("Check them before you go on; Undo puts everything back.", ParameterCheckTexts.DeletionIntro(all));
        Assert.Equal("Delete 1 element and replace", ParameterCheckTexts.DeleteAndReplaceButton(single));
    }

    [Fact]
    public void EachElementSaysWhereItIs()
    {
        Assert.Equal("In schedule “Wandliste”", new DeletedElement(501, 9001, null, "Element", "schedule", " Wandliste ").Note);
        Assert.Equal("In view “Ebene 0”", new DeletedElement(501, 9002, null, "Element", null, "Ebene 0").Note);
        Assert.Equal("In sheet “A101”", new DeletedElement(501, 9002, "Text", "Text Notes", "sheet", "A101", ownerViewId: 7001).Note);
        Assert.Equal("", new DeletedElement(501, 9003, "Wand", "Walls", canBeShown: true).Note);
        Assert.Equal("", new DeletedElement(501, 9005, "Wandliste", "Schedule", isView: true).Note);
        Assert.Equal("Not shown in any view", new DeletedElement(501, 9004, null, null).Note);
    }

    [Fact]
    public void WhatNoViewShows_SaysWhereRevitListsIt()
    {
        Assert.Equal("Find it under View → Filters", new DeletedElement(501, 9001, "Dicke > 30", DeletedElement.ViewFilterKind).Note);
        Assert.Equal("Find it under View → View Templates → Manage View Templates",
            new DeletedElement(501, 9002, "Grundriss", DeletedElement.ViewTemplateKind).Note);
        Assert.Equal("Find it under Manage → Global Parameters", new DeletedElement(501, 9003, "Achsmaß", DeletedElement.GlobalParameterKind).Note);
        Assert.Equal("Not shown in any view", new DeletedElement(501, 9004, "Dicke", "Parameter").Note);
    }

    // Yehia, 2026-12-08: some rows of Delete old parameters can't be found anywhere in Revit; what Revit itself makes of them
    // (its class, category, workset and family) says what they are.
    [Fact]
    public void WhatNoViewShows_SaysWhatRevitMakesOfIt()
    {
        DeletedElement record = new(501, 9004, null, null, revitRecord: " Element, no category, workset “Family: Tür” ");

        Assert.Equal("Element, no category, workset “Family: Tür”", record.RevitRecord);
        Assert.Equal("Not shown in any view (Revit: Element, no category, workset “Family: Tür”)", record.Note);
        Assert.Equal("", new DeletedElement(501, 9004, null, null).RevitRecord);
        Assert.Equal("", new DeletedElement(501, 9004, null, null, revitRecord: "  ").RevitRecord);
    }

    [Fact]
    public void WhereItIs_OrWhereRevitListsIt_SaysEnough()
    {
        Assert.Equal("In schedule “Wandliste”",
            new DeletedElement(501, 9001, null, "Element", "schedule", "Wandliste", revitRecord: "Element, no category").Note);
        Assert.Equal("Find it under View → Filters",
            new DeletedElement(501, 9002, "Dicke > 30", DeletedElement.ViewFilterKind, revitRecord: "ParameterFilterElement, no category").Note);
        Assert.Equal("", new DeletedElement(501, 9003, "Wand", "Walls", canBeShown: true, revitRecord: "Wall, category Walls (OST_Walls)").Note);
        Assert.Equal("", new DeletedElement(501, 9005, "Wandliste", "Schedule", isView: true, revitRecord: "ViewSchedule, no category").Note);
    }

    [Fact]
    public void Show_GoesBy_WhereTheElementIs()
    {
        DeletedElement wall = new(501, 9001, "Wand", "Walls", canBeShown: true);
        DeletedElement tag = new(501, 9002, "Tag", "Wall Tags", "view", "Ebene 0", ownerViewId: 7001);
        DeletedElement row = new(501, 9003, null, "Element", "schedule", "Wandliste", ownerViewId: 7002);
        DeletedElement schedule = new(501, 9004, "Wandliste", "Schedule", isView: true);
        DeletedElement filter = new(501, 9005, "Dicke > 30", DeletedElement.ViewFilterKind);
        DeletedElement unopenable = new(501, 9006, "Tag", "Wall Tags", "view", "Ebene 0");

        Assert.Equal(DeletedElementShow.In3DView, wall.Show);
        Assert.Equal(DeletedElementShow.InItsView, tag.Show);
        Assert.Equal(7001, tag.OwnerViewId);
        Assert.Equal("view", tag.OwnerViewKind);
        Assert.Equal("Ebene 0", tag.OwnerViewName);
        Assert.Equal(DeletedElementShow.ItsSchedule, row.Show);
        Assert.Equal(DeletedElementShow.Itself, schedule.Show);
        Assert.Equal(DeletedElementShow.None, filter.Show);
        // A view Revit can't open gives no Show, though the line under the name still says where the element is.
        Assert.Equal(DeletedElementShow.None, unopenable.Show);
        Assert.Equal("In view “Ebene 0”", unopenable.Note);
    }

    [Fact]
    public void AViewIdWithoutAView_IsDropped()
    {
        DeletedElement element = new(501, 9001, "Wand", "Walls", ownerViewId: 7001);

        Assert.Equal(0, element.OwnerViewId);
        Assert.Equal("", element.OwnerViewKind);
        Assert.Equal(DeletedElementShow.None, element.Show);
    }

    [Fact]
    public void GoThrough_SaysForHowManyShowCanDoSomething()
    {
        ReplaceDeletions some = ReplaceDeletions.Found(Check.ToReplace, new[]
        {
            new DeletedElement(501, 9001, "Wand", "Walls", canBeShown: true),
            new DeletedElement(501, 9002, "Dicke > 30", DeletedElement.ViewFilterKind),
            new DeletedElement(502, 9003, "Wandliste", "Schedule", isView: true),
        });
        ReplaceDeletions all = ReplaceDeletions.Found(Check.ToReplace, new[]
        {
            new DeletedElement(501, 9001, "Wand", "Walls", canBeShown: true),
            new DeletedElement(502, 9002, "Tag", "Wall Tags", "view", "Ebene 0", ownerViewId: 7001),
        });
        ReplaceDeletions one = ReplaceDeletions.Found(Check.ToReplace, new[] { new DeletedElement(501, 9001, "Wand", "Walls", canBeShown: true) });
        ReplaceDeletions none = ReplaceDeletions.Found(Check.ToReplace, new[]
        {
            new DeletedElement(501, 9002, null, null),
            new DeletedElement(502, 9003, "Dicke > 30", DeletedElement.ViewFilterKind),
        });
        ReplaceDeletions noneOfOne = ReplaceDeletions.Found(Check.ToReplace, new[] { new DeletedElement(501, 9002, null, null) });

        Assert.Equal("Go through them in Revit", ParameterCheckTexts.GoThroughButton(some));
        Assert.Equal("Go through it in Revit", ParameterCheckTexts.GoThroughButton(one));
        Assert.Equal("Keeps this list open beside Revit, with Show for 2 of the 3 elements. Check parameters closes.",
            ParameterCheckTexts.GoThroughNote(some));
        Assert.Equal("Keeps this list open beside Revit, with Show for each element. Check parameters closes.",
            ParameterCheckTexts.GoThroughNote(all));
        Assert.Equal("Keeps this list open beside Revit, with Show for the element. Check parameters closes.",
            ParameterCheckTexts.GoThroughNote(one));
        Assert.Equal("Keeps this list open beside Revit. No view shows these elements, so the list says where each one is. "
            + "Check parameters closes.", ParameterCheckTexts.GoThroughNote(none));
        Assert.Equal("Keeps this list open beside Revit. No view shows the element, so the list says where it is. "
            + "Check parameters closes.", ParameterCheckTexts.GoThroughNote(noneOfOne));
    }

    // Delete old parameters (P4c): the old names go through the same list, which then says Delete.
    [Fact]
    public void TheOldNames_GoTheSameWay_AndTheListSaysDelete()
    {
        ModelBinding typ = Other("Typ", 601);
        var old = new[] { typ, Other("Bauteil", 602), Other("Dicke", 603) }.Select(ParameterToReplace.DeleteOnly).ToList();

        ReplaceDeletions deletions = ReplaceDeletions.Found(old, new[]
        {
            new DeletedElement(601, 9001, "", null),
            new DeletedElement(601, 9002, "", null),
        });

        Assert.True(deletions.OnlyDeletes);
        Assert.Equal(new[] { typ }, deletions.DeletingParameters);
        Assert.Equal(old, deletions.Choose(ReplaceChoice.ReplaceAll));
        Assert.Equal(new long[] { 9001, 9002 }, deletions.AllowedFor(ReplaceChoice.ReplaceAll));
        Assert.Equal("Deleting “Typ” also deletes 2 elements", ParameterCheckTexts.DeletionTitle(deletions));
        Assert.Equal("Delete 2 elements and the 3 parameters", ParameterCheckTexts.DeleteAndReplaceButton(deletions));
        Assert.Equal("Delete only the other 2", ParameterCheckTexts.DeletionOthersButton(deletions));
        Assert.Equal("Delete old parameters", ParameterCheckTexts.DeletionWindowTitle(deletions));
        Assert.Equal("Nothing is deleted. To delete the old parameters, open Check parameters again.",
            ParameterCheckTexts.GoThroughTip(deletions));

        ReplaceDeletions single = ReplaceDeletions.Found(new[] { ParameterToReplace.DeleteOnly(typ) }, new[] { new DeletedElement(601, 9001, "", null) });
        Assert.Equal("Delete 1 element and the parameter", ParameterCheckTexts.DeleteAndReplaceButton(single));
    }

    [Fact]
    public void Replace_KeepsItsOwnWords()
    {
        ReplaceDeletions deletions = ReplaceDeletions.Found(Check.ToReplace, new[] { new DeletedElement(501, 9001, "", null) });

        Assert.False(deletions.OnlyDeletes);
        Assert.Equal("Replace parameters", ParameterCheckTexts.DeletionWindowTitle(deletions));
        Assert.Equal("Nothing is deleted. To replace, open Check parameters again.", ParameterCheckTexts.GoThroughTip(deletions));
        Assert.False(ReplaceDeletions.Found(Array.Empty<ParameterToReplace>(), Array.Empty<DeletedElement>()).OnlyDeletes);
    }

    private static LinkParameter Parameter(int id, string name) =>
        new(id, Guid.NewGuid(), name, "BAU", "GEO", name, "Double", "m", new[] { GenericModels });

    private static ModelBinding Other(string name, long id) => new(name, Guid.NewGuid(), true, new[] { GenericModels }, id);
}
