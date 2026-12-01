using System;
using MH.RevitTools.Database.Families;
using MH.RevitTools.Database.Studio;

namespace MH.RevitTools.Database.Tests.Families;

/// <summary>The line under the Families tab's search box.</summary>
public sealed class FamilyListTextsTests
{
    [Fact]
    public void Summary_WholeList()
    {
        Assert.Equal("5 families in 4 products.", FamilyListTexts.Summary(FamilyLists.TestShare()));
    }

    [Fact]
    public void Summary_OneOfEach()
    {
        ProductFamilyList list = ProductFamilyList.Read(FamilyLists.Root, new[]
        {
            FamilyLists.Folder(FamilyFolderKind.Company, "ACO_P", new[] { FamilyLists.Product("ACO_P-WAS-00001-001", "Rinne") }),
        }, 0);

        Assert.Equal("1 family in 1 product.", FamilyListTexts.Summary(list));
    }

    [Fact]
    public void Summary_Search()
    {
        Assert.Equal("Matching \"heber\": 1 family in 1 product.", FamilyListTexts.Summary(FamilyLists.TestShare().Search("heber")));
    }

    [Fact]
    public void Summary_NothingMatches()
    {
        Assert.Equal("Nothing matches \"xyz\".", FamilyListTexts.Summary(FamilyLists.TestShare().Search("xyz")));
    }

    [Fact]
    public void Summary_NoFamiliesAtAll()
    {
        ProductFamilyList list = ProductFamilyList.Read(FamilyLists.Root, new FamilyFolder[0], 0);

        Assert.Equal("No product folder has a family in its BIM folder yet.", FamilyListTexts.Summary(list));
    }

    [Theory]
    [InlineData(1, "5 families in 4 products. 1 folder couldn't be read.")]
    [InlineData(2, "5 families in 4 products. 2 folders couldn't be read.")]
    public void Summary_SaysHowManyFoldersCouldntBeRead(int unreadable, string expected)
    {
        Assert.Equal(expected, FamilyListTexts.Summary(FamilyLists.TestShare(unreadable)));
    }

    [Fact]
    public void Summary_ListThatCouldntBeRead_SaysWhy()
    {
        Assert.Equal(FamilyListTexts.NoRoot, FamilyListTexts.Summary(ProductFamilyFolders.Read(" ")));
    }

    [Fact]
    public void Summary_WithoutList_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => FamilyListTexts.Summary(null));
    }

    // Where to put it right.
    [Fact]
    public void NotAFullPath_SaysWhereItsSet()
    {
        Assert.Equal(
            "The folder for product files, 01.Produkt, isn't a full path. Studio's setting, on Administration → Settings, needs one, "
            + @"like \\server\share\folder.",
            FamilyListTexts.NotAFullPath("01.Produkt", PathOrigin.Studio));
        Assert.Equal(
            "The folder for product files, 01.Produkt, isn't a full path. \"productFilesRoot\" in this computer's connection file needs one, "
            + @"like \\server\share\folder.",
            FamilyListTexts.NotAFullPath("01.Produkt", PathOrigin.ConnectionFile));
    }

    [Fact]
    public void From_SaysWhereTheFolderIsSet()
    {
        Assert.Equal(@"Folder set in Studio: C:\Test share\PLDB\01.Datenbank\01.Daten\01.Produkt", FamilyListTexts.From(FamilyLists.TestShare()));
        Assert.Equal(
            @"Folder set in this computer's connection file: C:\Test share\PLDB\01.Datenbank\01.Daten\01.Produkt",
            FamilyListTexts.From(ProductFamilyList.Read(FamilyLists.Root, new FamilyFolder[0], 0, PathOrigin.ConnectionFile)));
        Assert.Throws<ArgumentNullException>(() => FamilyListTexts.From(null));
    }

    [Fact]
    public void TheProblemsOfDragging_SayWhatToDo()
    {
        Assert.Equal(@"The family's file isn't there any more: C:\a\Rinne.rfa. Refresh reads the folders again.", FamilyListTexts.FileGone(@"C:\a\Rinne.rfa"));
        Assert.Equal("Revit didn't take the family: busy", FamilyListTexts.NotTaken("busy"));
        Assert.Equal("The product folders couldn't be read: gone", FamilyListTexts.ReadFailed("gone"));
    }
}
