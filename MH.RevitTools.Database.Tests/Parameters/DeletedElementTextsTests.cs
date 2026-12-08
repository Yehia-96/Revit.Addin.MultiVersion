using System;
using MH.RevitTools.Database.Link;
using MH.RevitTools.Database.Parameters;

namespace MH.RevitTools.Database.Tests.Parameters;

/// <summary>The words of the list that stays open beside Revit with the elements Replace would delete (step 16).</summary>
public sealed class DeletedElementTextsTests
{
    private const string GenericModels = "OST_GenericModel";

    private static readonly LinkParameter Dicke = Parameter(61, "Dicke");
    private static readonly LinkParameter Breite = Parameter(62, "Breite");

    private static readonly MasterParameterFile File = MasterFileText.Read(MasterFileText.With(
        (Dicke.Guid, "Dicke", "LENGTH"), (Breite.Guid, "Breite", "LENGTH")));

    // The model has both with other GUIDs: Dicke is its element 501, Breite 502.
    private static readonly ParameterCheck Check = ParameterCheck.Run(
        new[] { Dicke, Breite }, File, new[] { Other("Dicke", 501), Other("Breite", 502) });

    private static readonly DeletedElement Wall = new(501, 9001, "Wand", "Walls", canBeShown: true);
    private static readonly DeletedElement Tag = new(501, 9002, "Tag", "Wall Tags", "sheet", "A101", ownerViewId: 7001);
    private static readonly DeletedElement InSchedule = new(502, 9003, null, "Element", "schedule", "Wandliste", ownerViewId: 7002);
    private static readonly DeletedElement Schedule = new(502, 9004, "Wandliste", "Schedule", isView: true);
    private static readonly DeletedElement Filter = new(502, 9005, "Dicke > 30", DeletedElement.ViewFilterKind);

    [Fact]
    public void Title_SaysWhatReplacingWouldDelete()
    {
        Assert.Equal("Replacing “Dicke” would also delete 2 elements", DeletedElementTexts.Title(Deletions(Wall, Tag)));
        Assert.Equal("Replacing 2 parameters would also delete 1 element",
            DeletedElementTexts.Title(Deletions(Filter, new DeletedElement(501, 9005, "Dicke > 30", DeletedElement.ViewFilterKind))));
    }

    [Fact]
    public void Intro_SaysNothingWent_WhatShowDoes_AndHowToReplace()
    {
        string all = DeletedElementTexts.Intro(Deletions(Wall, Tag));
        string some = DeletedElementTexts.Intro(Deletions(Wall, Filter));

        Assert.Equal("Nothing was deleted. Show selects an element and zooms to it, opening the view it belongs to. "
            + "Revit can be used while this list is open. To replace, open Check parameters again.", all);
        Assert.Equal("Nothing was deleted. Show selects an element and zooms to it, opening the view it belongs to. "
            + "Where there's no Show, the line under the name says where it is. "
            + "Revit can be used while this list is open. To replace, open Check parameters again.", some);
    }

    [Fact]
    public void Intro_WhenNoViewShowsAny_SaysTheListSaysWhereTheyAre()
    {
        Assert.StartsWith("Nothing was deleted. No view shows these elements: the line under each name says where it is.",
            DeletedElementTexts.Intro(Deletions(Filter, new DeletedElement(501, 9006, null, null))));
        Assert.StartsWith("Nothing was deleted. No view shows this element: the line under its name says where it is.",
            DeletedElementTexts.Intro(Deletions(Filter)));
    }

    [Fact]
    public void AnElement_IsNamedWithItsId_OrByItsIdAlone()
    {
        Assert.Equal("“Wand” (9001)", DeletedElementTexts.Label(Wall));
        Assert.Equal("element 9003", DeletedElementTexts.Label(InSchedule));
    }

    [Fact]
    public void ShowsTip_SaysWhatShowDoes_ForEachPlace()
    {
        Assert.Equal("Selects it and zooms to it in the 3D view of the listed elements", DeletedElementTexts.ShowTip(Wall));
        Assert.Equal("Opens sheet “A101”, selects it and zooms to it", DeletedElementTexts.ShowTip(Tag));
        Assert.Equal("Opens schedule “Wandliste”. Revit can't zoom inside a schedule.", DeletedElementTexts.ShowTip(InSchedule));
        Assert.Equal("Opens it", DeletedElementTexts.ShowTip(Schedule));
        Assert.Equal("", DeletedElementTexts.ShowTip(Filter));
    }

    [Fact]
    public void AfterShow_TheLineSaysWhatHappened()
    {
        Assert.Equal("Selected “Wand” (9001) and zoomed to it, in “MH Replace - elements it would delete”.",
            DeletedElementTexts.Shown(Wall, " MH Replace - elements it would delete "));
        Assert.Equal("Opened schedule “Wandliste”, which element 9003 belongs to. Revit can't zoom inside a schedule.",
            DeletedElementTexts.OpenedSchedule(InSchedule));
        Assert.Equal("Opened “Wandliste” (9004).", DeletedElementTexts.OpenedItself(Schedule));
        Assert.StartsWith("Showing “Wand” (9001)… If nothing happens,", DeletedElementTexts.Waiting(Wall));
    }

    [Fact]
    public void WhenShowCant_TheLineSaysWhy()
    {
        Assert.Equal("“Wand” (9001) isn't in the model any more: it was deleted since the list opened.", DeletedElementTexts.Gone(Wall));
        Assert.Equal("Element 9003 isn't in the model any more: it was deleted since the list opened.", DeletedElementTexts.Gone(InSchedule));
        Assert.Equal("The sheet “A101” isn't in the model any more.", DeletedElementTexts.ViewGone(Tag));
        Assert.Equal("Switch to “1761-01 Ulm” first: this list is about that model.", DeletedElementTexts.OtherModel("1761-01 Ulm"));
        Assert.Equal("Revit didn't open “A101”: The view is a template.", DeletedElementTexts.NotOpened("A101", "The view is a template."));
        Assert.Equal("Opened “A101”, but Revit didn't zoom to “Tag” (9002): Revit gave no reason.",
            DeletedElementTexts.NotZoomed(Tag, "A101", " "));
        Assert.Equal("Revit couldn't show “Wand” (9001): Out of memory.", DeletedElementTexts.Failed(Wall, "Out of memory"));
        Assert.Equal("The model this list is about was closed, so there's nothing to show.", DeletedElementTexts.ModelClosed);
        Assert.Equal("The list didn't open", DeletedElementTexts.ListNotOpenedTitle);
        Assert.Equal("Nothing was deleted. Revit said: Out of memory. Open Check parameters again to try once more.",
            DeletedElementTexts.ListNotOpened("Out of memory"));
    }

    [Fact]
    public void WhenTheListOpens_TheLineSaysWhichViewOpened_OrWhyNone()
    {
        Assert.Equal("Opened “MH Replace - elements it would delete”, which shows only the 2 model elements of the list.",
            DeletedElementTexts.ModelViewOpened("MH Replace - elements it would delete", 2));
        Assert.Equal("Opened “MH Replace - elements it would delete”, which shows only the model element of the list.",
            DeletedElementTexts.ModelViewOpened("MH Replace - elements it would delete", 1));
        Assert.Equal("No 3D view of the model elements was made: The model has no 3D view type. "
            + "Show then asks Revit to find a view that shows them.", DeletedElementTexts.NoModelView("The model has no 3D view type"));
        Assert.Equal("Revit didn't open “MH Replace - elements it would delete”: The document is read-only. "
            + "It's in the Project Browser under 3D Views.",
            DeletedElementTexts.ModelViewNotOpened("MH Replace - elements it would delete", "The document is read-only"));
    }

    [Fact]
    public void CopyTheList_GivesEveryElementWithItsHeadings_TabSeparated()
    {
        ReplaceDeletions deletions = Deletions(Wall, InSchedule, new DeletedElement(502, 9001, "Wand", "Walls", canBeShown: true),
            new DeletedElement(502, 9007, "Say \"hi\"\tthere", "Text Notes", "view", "Ebene 0"));

        Assert.Equal(
            "Element\tWhere\tKind\tID\tGoes with\r\n"
            + "Wand\t\tWalls\t9001\tDicke, Breite\r\n"
            + "(no name)\tIn schedule “Wandliste”\tElement\t9003\tBreite\r\n"
            + "\"Say \"\"hi\"\"\tthere\"\tIn view “Ebene 0”\tText Notes\t9007\tBreite\r\n",
            DeletedElementTexts.ToTable(deletions));
        Assert.Equal("Copied 3 rows. Paste them into Excel.", DeletedElementTexts.Copied(3));
        Assert.Equal("Copied 1 row. Paste it into Excel.", DeletedElementTexts.Copied(1));
    }

    [Fact]
    public void CopyTheList_SaysWhatRevitMakesOfWhatNoViewShows()
    {
        ReplaceDeletions deletions = Deletions(new DeletedElement(502, 9008, null, null, revitRecord: "Element, no category, goes with family “Tür”"));

        Assert.Equal(
            "Element\tWhere\tKind\tID\tGoes with\r\n"
            + "(no name)\tNot shown in any view (Revit: Element, no category, goes with family “Tür”)\tElement\t9008\tBreite\r\n",
            DeletedElementTexts.ToTable(deletions));
    }

    // Delete old parameters (P4c) goes through the same list: its words say Delete, and the view is named for it.
    [Fact]
    public void ForTheOldNames_TheWindowSaysDelete()
    {
        ParameterToReplace typ = ParameterToReplace.DeleteOnly(Other("Typ", 501));
        ReplaceDeletions deletions = ReplaceDeletions.Found(new[] { typ }, new[] { Wall, Tag });

        Assert.Equal("Deleting “Typ” would also delete 2 elements", DeletedElementTexts.Title(deletions));
        Assert.EndsWith("Revit can be used while this list is open. To delete the old parameters, open Check parameters again.",
            DeletedElementTexts.Intro(deletions));
        Assert.Equal("Elements that would go with the old parameters", DeletedElementTexts.WindowTitle(deletions));
        Assert.Equal("MH Delete old parameters - elements it would delete", DeletedElementTexts.ViewName(deletions));
        Assert.Equal("Elements Replace would delete", DeletedElementTexts.WindowTitle(Deletions(Wall)));
        Assert.Equal("MH Replace - elements it would delete", DeletedElementTexts.ViewName(Deletions(Wall)));
    }

    private static ReplaceDeletions Deletions(params DeletedElement[] elements) => ReplaceDeletions.Found(Check.ToReplace, elements);

    private static LinkParameter Parameter(int id, string name) =>
        new(id, Guid.NewGuid(), name, "BAU", "GEO", name, "Double", "m", new[] { GenericModels });

    private static ModelBinding Other(string name, long id) => new(name, Guid.NewGuid(), true, new[] { GenericModels }, id);
}
