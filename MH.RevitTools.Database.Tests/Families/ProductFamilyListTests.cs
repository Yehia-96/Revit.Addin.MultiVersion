using System.Linq;
using MH.RevitTools.Database.Families;
using MH.RevitTools.Database.Studio;

namespace MH.RevitTools.Database.Tests.Families;

/// <summary>The Families tab's search box.</summary>
public sealed class ProductFamilyListTests
{
    private static string[] Families(FamilyFolder folder) => folder.Families.Select(family => family.Name).ToArray();

    private static string[] Names(System.Collections.Generic.IEnumerable<FamilyFolder> folders) => folders.Select(folder => folder.Name).ToArray();

    [Fact]
    public void TheTestShare_CountsItsFamiliesAndProducts()
    {
        ProductFamilyList list = FamilyLists.TestShare();

        Assert.Equal(5, list.FamilyCount);
        Assert.Equal(4, list.ProductCount);
        Assert.Equal(4, list.Companies[0].FamilyCount);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Search_BlankText_GivesTheListAsItIs(string text)
    {
        ProductFamilyList list = FamilyLists.TestShare();

        Assert.Same(list, list.Search(text));
    }

    [Fact]
    public void Search_CompanysName_KeepsAllItHas()
    {
        ProductFamilyList found = FamilyLists.TestShare().Search("aco");

        Assert.Equal(new[] { "ACO_P" }, Names(found.Companies));
        Assert.Equal(4, found.FamilyCount);
        Assert.Equal(3, found.ProductCount);
        Assert.Equal("aco", found.SearchText);
    }

    [Fact]
    public void Search_ProductsName_KeepsAllItHas()
    {
        ProductFamilyList found = FamilyLists.TestShare().Search("09999");

        FamilyFolder product = Assert.Single(Assert.Single(found.Companies).Folders);
        Assert.Equal("ACO_P-WAS-09999-8888", product.Name);
        Assert.Equal(2, product.FamilyCount);
    }

    [Fact]
    public void Search_FamilysName_KeepsThatFamily_InItsProductAndFolder()
    {
        ProductFamilyList found = FamilyLists.TestShare().Search("heber");

        FamilyFolder product = Assert.Single(Assert.Single(found.Companies).Folders);
        Assert.Equal("ACO_P-WAS-09999-8888", product.Name);
        Assert.Empty(product.Families);
        FamilyFolder folder = Assert.Single(product.Folders);
        Assert.Equal("Einbauteile", folder.Name);
        Assert.Equal(new[] { "Massivwand - Heber" }, Families(folder));
        Assert.Equal(1, found.FamilyCount);
    }

    [Fact]
    public void Search_FoldersName_KeepsAllInIt()
    {
        ProductFamilyList found = FamilyLists.TestShare().Search("einbau");

        FamilyFolder product = Assert.Single(Assert.Single(found.Companies).Folders);
        Assert.Empty(product.Families);
        Assert.Equal(new[] { "Massivwand - Heber" }, Families(Assert.Single(product.Folders)));
    }

    [Fact]
    public void Search_KeepsEveryMatch_AcrossCompanies()
    {
        ProductFamilyList found = FamilyLists.TestShare().Search("wand");

        Assert.Equal(new[] { "ACO_P", "KNAUF" }, Names(found.Companies));
        Assert.Equal(2, found.FamilyCount);
    }

    [Theory]
    [InlineData("HOHLKÖRPER", 1)]
    [InlineData("hohlkorper", 1)]
    [InlineData("ROUTEN-ANALYSE", 2)]
    public void Search_IgnoresCaseAndAccents(string text, int families)
    {
        ProductFamilyList found = FamilyLists.TestShare().Search(text);

        Assert.Equal(families, found.FamilyCount);
    }

    [Fact]
    public void Search_NothingMatches_GivesNoCompanies_WithTheText()
    {
        ProductFamilyList found = FamilyLists.TestShare().Search("xyz");

        Assert.True(found.IsRead);
        Assert.Empty(found.Companies);
        Assert.Equal("xyz", found.SearchText);
    }

    [Fact]
    public void Search_TrimsTheText()
    {
        Assert.Equal("heber", FamilyLists.TestShare().Search("  heber ").SearchText);
    }

    [Fact]
    public void Search_KeepsTheRoot_AndHowManyFoldersCouldntBeRead()
    {
        ProductFamilyList found = FamilyLists.TestShare(unreadableFolders: 2).Search("heber");

        Assert.Equal(FamilyLists.Root, found.Root);
        Assert.Equal(2, found.UnreadableFolders);
    }

    [Fact]
    public void Search_KeepsWhereTheRootIsSet()
    {
        ProductFamilyList list = ProductFamilyList.Read(FamilyLists.Root, FamilyLists.TestShare().Companies, 0, PathOrigin.ConnectionFile);

        Assert.Equal(PathOrigin.ConnectionFile, list.Search("heber").RootOrigin);
        Assert.Equal(PathOrigin.Studio, FamilyLists.TestShare().Search("heber").RootOrigin);
    }

    [Fact]
    public void Search_AListThatWaitsForThePassword_GivesItBack()
    {
        ProductFamilyList waiting = ProductFamilyFolders.Read(SettingPath.Unknown("No password.", true));

        Assert.Same(waiting, waiting.Search("heber"));
        Assert.True(waiting.NeedsPassword);
    }

    [Fact]
    public void Search_LeavesTheWholeListAsItWas()
    {
        ProductFamilyList list = FamilyLists.TestShare();

        list.Search("heber");

        Assert.Equal(5, list.FamilyCount);
        Assert.Null(list.SearchText);
        Assert.Equal(new[] { "Unidirektionale Anzeige bei der Routen-Analyse" }, Families(list.Companies[0].Folders[2]));
    }

    [Fact]
    public void StartsAllOpen_UpTo30Families_OrWhenSearched()
    {
        ProductFamilyList Of(int families) => ProductFamilyList.Read(FamilyLists.Root, new[]
        {
            FamilyLists.Folder(FamilyFolderKind.Company, "ACO_P", new[]
            {
                FamilyLists.Product("ACO_P-WAS-00001-001", Enumerable.Range(1, families).Select(n => "Rinne " + n).ToArray()),
            }),
        }, 0);

        Assert.True(Of(30).StartsAllOpen);
        Assert.False(Of(31).StartsAllOpen);
        Assert.True(Of(31).Search("rinne").StartsAllOpen);
        Assert.True(Of(31).Search("nichts").StartsAllOpen);
    }

    [Fact]
    public void Search_AListThatCouldntBeRead_GivesItBack()
    {
        ProductFamilyList failed = ProductFamilyFolders.Read((string)null);

        Assert.Same(failed, failed.Search("heber"));
    }
}
