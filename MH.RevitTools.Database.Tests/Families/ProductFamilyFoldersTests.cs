using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using MH.RevitTools.Database.Families;
using MH.RevitTools.Database.Studio;
using MH.RevitTools.Database.Tests.AddinUpdate;

namespace MH.RevitTools.Database.Tests.Families;

/// <summary>
/// The product folders as Studio makes them, &lt;root&gt;\&lt;Firmen-ID&gt;\&lt;Produkt-ID&gt;\ with ZUL, DAT, CAD, BIM, FOT and
/// _Archiv, and what the Families tab lists of them. Any file will do for a family here.
/// </summary>
public sealed class ProductFamilyFoldersTests : IDisposable
{
    private static readonly string[] StudiosFolders = { "ZUL", "DAT", "CAD", "BIM", "FOT", "_Archiv" };

    private readonly string _root =
        Path.Combine(Path.GetTempPath(), "MH.RevitTools.Database.Tests", Guid.NewGuid().ToString("N"), "01.Produkt");

    public ProductFamilyFoldersTests() => Directory.CreateDirectory(_root);

    public void Dispose() => PluginUpdateTests.Remove(Path.GetDirectoryName(_root));

    // A product's folder with Studio's six folders in it.
    private string Product(string company, string product)
    {
        string folder = Path.Combine(_root, company, product);
        foreach (string inner in StudiosFolders)
            Directory.CreateDirectory(Path.Combine(folder, inner));
        return folder;
    }

    private static string Put(string folder, string file)
    {
        string path = Path.Combine(folder, file);
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllText(path, "family");
        return path;
    }

    private ProductFamilyList Read() => ProductFamilyFolders.Read(_root);

    private static string[] Names(FamilyFolder folder) => folder.Families.Select(family => family.Name).ToArray();

    [Fact]
    public void Read_ListsCompany_Product_AndTheFamiliesInItsBimFolder()
    {
        string product = Product("ACO_P", "ACO_P-WAS-00001-001");
        string family = Put(product, @"BIM\Personeninhalte bei der Routen-Analyse.rfa");

        ProductFamilyList list = Read();

        Assert.True(list.IsRead, list.Problem);
        Assert.Equal(_root, list.Root);
        FamilyFolder company = Assert.Single(list.Companies);
        Assert.Equal(FamilyFolderKind.Company, company.Kind);
        Assert.Equal("ACO_P", company.Name);
        Assert.Equal(Path.Combine(_root, "ACO_P"), company.FullPath);
        FamilyFolder listed = Assert.Single(company.Folders);
        Assert.Equal(FamilyFolderKind.Product, listed.Kind);
        Assert.Equal("ACO_P-WAS-00001-001", listed.Name);
        Assert.Equal(product, listed.FullPath);
        ProductFamily found = Assert.Single(listed.Families);
        Assert.Equal("Personeninhalte bei der Routen-Analyse", found.Name);
        Assert.Equal(family, found.FullPath);
        Assert.Equal(1, list.FamilyCount);
        Assert.Equal(1, list.ProductCount);
        Assert.Equal(0, list.UnreadableFolders);
        Assert.Null(list.SearchText);
    }

    // Studio's other folders hold approvals, datasheets, CAD files and photos, and _Archiv what's been replaced.
    [Theory]
    [InlineData("ZUL")]
    [InlineData("DAT")]
    [InlineData("CAD")]
    [InlineData("FOT")]
    [InlineData("_Archiv")]
    [InlineData("")]
    public void Read_TakesFamiliesFromBimOnly(string folder)
    {
        Put(Product("ACO_P", "ACO_P-WAS-11111-123"), Path.Combine(folder, "Runder Abzugskörper.rfa"));

        ProductFamilyList list = Read();

        Assert.True(list.IsRead, list.Problem);
        Assert.Empty(list.Companies);
    }

    [Fact]
    public void Read_LeavesOutRevitsBackupCopies_OfAFamilyBesideThem()
    {
        string product = Product("ACO_P", "ACO_P-WAS-00001-001");
        Put(product, @"BIM\Rinne.rfa");
        Put(product, @"BIM\Rinne.0001.rfa");
        Put(product, @"BIM\Rinne.0002.RFA");

        FamilyFolder listed = Read().Companies.Single().Folders.Single();

        Assert.Equal(new[] { "Rinne" }, Names(listed));
    }

    // "Name.2024.rfa" is a family of its own, as long as there's no "Name.rfa" beside it that it could be the copy of.
    [Fact]
    public void Read_KeepsAFamilyThatOnlyLooksLikeABackupCopy()
    {
        Put(Product("ACO_P", "ACO_P-WAS-00001-001"), @"BIM\Rinne.2024.rfa");

        FamilyFolder listed = Read().Companies.Single().Folders.Single();

        Assert.Equal(new[] { "Rinne.2024" }, Names(listed));
    }

    [Fact]
    public void Read_TakesFamilyFilesOnly()
    {
        string product = Product("ACO_P", "ACO_P-WAS-00001-001");
        Put(product, @"BIM\Rinne.rfa");
        Put(product, @"BIM\Rinne.rvt");
        Put(product, @"BIM\Rinne.rft");
        Put(product, @"BIM\Rinne.ifc");
        Put(product, @"BIM\Rinne.rfa.bak");
        Put(product, @"BIM\Rinne.rfab");
        Put(product, @"BIM\Einbau.RFA");

        FamilyFolder listed = Read().Companies.Single().Folders.Single();

        Assert.Equal(new[] { "Einbau", "Rinne" }, Names(listed));
    }

    [Fact]
    public void Read_ShowsFoldersInsideBim_AsFolders()
    {
        string product = Product("ACO_P", "ACO_P-WAS-09999-8888");
        Put(product, @"BIM\Unidirektionale Anzeige bei der Routen-Analyse.rfa");
        string inner = Put(product, @"BIM\Einbauteile\Massivwand - Heber.rfa");
        Directory.CreateDirectory(Path.Combine(product, "BIM", "Leer"));

        FamilyFolder listed = Read().Companies.Single().Folders.Single();

        Assert.Equal(new[] { "Unidirektionale Anzeige bei der Routen-Analyse" }, Names(listed));
        FamilyFolder folder = Assert.Single(listed.Folders);
        Assert.Equal(FamilyFolderKind.Folder, folder.Kind);
        Assert.Equal("Einbauteile", folder.Name);
        Assert.Equal(Path.GetDirectoryName(inner), folder.FullPath);
        Assert.Equal(new[] { "Massivwand - Heber" }, Names(folder));
        Assert.Equal(2, listed.FamilyCount);
    }

    [Fact]
    public void Read_GoesEightFoldersDeepInsideBim()
    {
        string product = Product("ACO_P", "ACO_P-WAS-00001-001");
        Put(product, @"BIM\1\2\3\4\5\6\7\8\tief.rfa");
        Put(product, @"BIM\1\2\3\4\5\6\7\8\9\zu tief.rfa");

        ProductFamilyList list = Read();

        Assert.Equal(1, list.FamilyCount);
    }

    [Fact]
    public void Read_LeavesOutProductsAndCompaniesWithoutFamilies()
    {
        Put(Product("ACO_P", "ACO_P-WAS-00001-001"), @"BIM\Rinne.rfa");
        Product("ACO_P", "ACO_P-WAS-11111-123");
        Product("ACO_P", "ACO_P-WAS--");
        Product("KNAUF", "KNAUF-TRO-00001-001");
        Directory.CreateDirectory(Path.Combine(_root, "LEER"));
        File.WriteAllText(Path.Combine(_root, "Liesmich.rfa"), "not in a product's folder");

        ProductFamilyList list = Read();

        FamilyFolder company = Assert.Single(list.Companies);
        Assert.Equal("ACO_P", company.Name);
        Assert.Equal(new[] { "ACO_P-WAS-00001-001" }, company.Folders.Select(product => product.Name));
    }

    // A product folder Studio hasn't completed yet has no BIM folder. That's no folder that couldn't be read.
    [Fact]
    public void Read_ProductWithoutBimFolder_IsLeftOut_WithoutComplaint()
    {
        Directory.CreateDirectory(Path.Combine(_root, "ACO_P", "ACO_P-WAS-00001-001"));
        Put(Product("ACO_P", "ACO_P-ERD-01443-002"), @"BIM\Hohlkörperdecke.rfa");

        ProductFamilyList list = Read();

        Assert.Equal(new[] { "ACO_P-ERD-01443-002" }, list.Companies.Single().Folders.Select(product => product.Name));
        Assert.Equal(0, list.UnreadableFolders);
    }

    [Fact]
    public void Read_SortsByName_IgnoringCase()
    {
        Put(Product("KNAUF", "KNAUF-TRO-00002-001"), @"BIM\b.rfa");
        Put(Product("ACO_P", "ACO_P-WAS-00001-001"), @"BIM\Zulauf.rfa");
        Put(Product("ACO_P", "ACO_P-WAS-00001-001"), @"BIM\abdeckung.rfa");
        Put(Product("ACO_P", "ACO_P-ERD-01443-002"), @"BIM\a.rfa");
        Put(Product("KNAUF", "KNAUF-TRO-00001-001"), @"BIM\a.rfa");

        ProductFamilyList list = Read();

        Assert.Equal(new[] { "ACO_P", "KNAUF" }, list.Companies.Select(company => company.Name));
        Assert.Equal(new[] { "ACO_P-ERD-01443-002", "ACO_P-WAS-00001-001" }, list.Companies[0].Folders.Select(product => product.Name));
        Assert.Equal(new[] { "abdeckung", "Zulauf" }, Names(list.Companies[0].Folders[1]));
        Assert.Equal(new[] { "KNAUF-TRO-00001-001", "KNAUF-TRO-00002-001" }, list.Companies[1].Folders.Select(product => product.Name));
    }

    // Here, a BIM that's a file, which Windows can't open as a folder: the rest is still listed, and the tab says how many weren't.
    [Fact]
    public void Read_FolderThatCantBeRead_IsCounted_AndTheRestListed()
    {
        string broken = Path.Combine(_root, "ACO_P", "ACO_P-WAS-11111-123");
        Directory.CreateDirectory(broken);
        File.WriteAllText(Path.Combine(broken, "BIM"), "not a folder");
        Put(Product("ACO_P", "ACO_P-WAS-00001-001"), @"BIM\Rinne.rfa");

        ProductFamilyList list = Read();

        Assert.True(list.IsRead, list.Problem);
        Assert.Equal(1, list.FamilyCount);
        Assert.Equal(1, list.UnreadableFolders);
    }

    [Fact]
    public void Read_TrimsTheRoot()
    {
        Put(Product("ACO_P", "ACO_P-WAS-00001-001"), @"BIM\Rinne.rfa");

        ProductFamilyList list = ProductFamilyFolders.Read("  " + _root + "  ");

        Assert.Equal(_root, list.Root);
        Assert.Equal(1, list.FamilyCount);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Read_WithoutRoot_SaysWhereItsSet(string root)
    {
        ProductFamilyList list = ProductFamilyFolders.Read(root);

        Assert.False(list.IsRead);
        Assert.Null(list.Root);
        Assert.Equal(FamilyListTexts.NoRoot, list.Problem);
        Assert.Empty(list.Companies);
    }

    // It would depend on where Revit happens to be.
    [Theory]
    [InlineData("01.Produkt", PathOrigin.Studio)]
    [InlineData(@"\01.Produkt", PathOrigin.ConnectionFile)]
    [InlineData(@"C:01.Produkt", PathOrigin.Studio)]
    public void Read_RootThatIsNoFullPath_SaysSo(string root, PathOrigin origin)
    {
        ProductFamilyList list = ProductFamilyFolders.Read(root, origin);

        Assert.Equal(FamilyListTexts.NotAFullPath(root, origin), list.Problem);
        Assert.Equal(origin, list.RootOrigin);
    }

    [Fact]
    public void Read_MissingRoot_SaysSo()
    {
        string missing = Path.Combine(_root, "nicht da");

        ProductFamilyList list = ProductFamilyFolders.Read(missing);

        Assert.Equal(FamilyListTexts.NotThere(missing), list.Problem);
        Assert.Equal(missing, list.Root);
    }

    // A share that's down can take half a minute to say so. The tab doesn't wait that long.
    [Fact]
    public void Read_RootThatDoesntAnswer_SaysSo_InTime()
    {
        const string share = @"\\server\share\01.Produkt";
        var watch = Stopwatch.StartNew();

        ProductFamilyList list = ProductFamilyFolders.Read(share, PathOrigin.Studio, TimeSpan.FromMilliseconds(100), _ =>
        {
            Thread.Sleep(3000);
            return true;
        });

        Assert.Equal(FamilyListTexts.NotAnswering(share), list.Problem);
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(2), watch.Elapsed.ToString());
    }

    [Theory]
    [InlineData(PathOrigin.Studio)]
    [InlineData(PathOrigin.ConnectionFile)]
    public void Read_TheFolderThatCounts_SaysWhereItsSet(PathOrigin origin)
    {
        Put(Product("ACO_P", "ACO_P-WAS-00001-001"), @"BIM\Rinne.rfa");

        ProductFamilyList list = ProductFamilyFolders.Read(SettingPath.Known(_root, origin));

        Assert.Equal(_root, list.Root);
        Assert.Equal(origin, list.RootOrigin);
        Assert.Equal(1, list.FamilyCount);
        Assert.False(list.NeedsPassword);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Read_AFolderThatIsntKnown_SaysWhy_AndWhetherThePasswordIsMissing(bool needsPassword)
    {
        ProductFamilyList list = ProductFamilyFolders.Read(SettingPath.Unknown("Nobody knows.", needsPassword));

        Assert.False(list.IsRead);
        Assert.Null(list.Root);
        Assert.Equal("Nobody knows.", list.Problem);
        Assert.Equal(needsPassword, list.NeedsPassword);
        Assert.Empty(list.Companies);
    }

    [Fact]
    public void Read_AMissingFolderThatCounts_KeepsWhereItsSet()
    {
        string missing = Path.Combine(_root, "nicht da");

        ProductFamilyList list = ProductFamilyFolders.Read(SettingPath.Known(missing, PathOrigin.ConnectionFile));

        Assert.Equal(FamilyListTexts.NotThere(missing), list.Problem);
        Assert.Equal(PathOrigin.ConnectionFile, list.RootOrigin);
    }

    // A loop of links between folders inside BIM ends where reading ends anyway, eight folders deep.
    [Fact]
    public void Read_FollowsLinksToFolders()
    {
        string product = Product("ACO_P", "ACO_P-WAS-00001-001");
        string elsewhere = Path.Combine(Path.GetDirectoryName(_root), "Bibliothek");
        Put(elsewhere, "Rinne.rfa");
        string link = Path.Combine(product, "BIM", "Verknüpft");
        try
        {
            Directory.CreateSymbolicLink(link, elsewhere);
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
        {
            // Windows lets only some accounts make links: nothing to see here then.
            return;
        }

        FamilyFolder listed = Read().Companies.Single().Folders.Single();

        FamilyFolder folder = Assert.Single(listed.Folders);
        Assert.Equal("Verknüpft", folder.Name);
        Assert.Equal(new[] { "Rinne" }, Names(folder));
    }

    [Fact]
    public void Read_WithoutTheFolderThatCounts_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => ProductFamilyFolders.Read((SettingPath)null));
    }

    [Fact]
    public void Read_RootWhoseAnswerFails_CountsAsNotThere()
    {
        const string share = @"\\server\share\01.Produkt";

        ProductFamilyList list = ProductFamilyFolders.Read(share, PathOrigin.Studio, TimeSpan.FromSeconds(1), _ => throw new IOException("gone"));

        Assert.Equal(FamilyListTexts.NotThere(share), list.Problem);
    }
}
