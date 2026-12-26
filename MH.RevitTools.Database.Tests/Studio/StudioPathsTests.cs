using System;
using System.IO;
using MH.RevitTools.Database.Connection;
using MH.RevitTools.Database.Link;
using MH.RevitTools.Database.Studio;

namespace MH.RevitTools.Database.Tests.Studio;

/// <summary>
/// Step 14: the two paths of Studio's Settings page, as they count on this PC. A line of the PC's own connection file
/// counts instead; otherwise Studio's setting does, and Studio's default where nothing is stored, as Studio has it.
/// </summary>
public sealed class StudioPathsTests : IDisposable
{
    private const string LocalAppData = @"C:\Users\someone\AppData\Local";
    private const string OfficeServer = "CADSQL.mh-frlg.local,1433";
    private const string OfficeRoot = @"\\CADSQL.mh-frlg.local\PLDB\01.Datenbank\01.Daten\01.Produkt";
    private const string OfficeMasterFile = @"\\CADSQL.mh-frlg.local\PLDB\01.Datenbank\MH_Parameter.txt";
    private const string DevelopmentShare = @"C:\Users\someone\AppData\Local\MH Database Studio\Development share\PLDB";

    private readonly string _folder =
        Path.Combine(Path.GetTempPath(), "MH.RevitTools.Database.Tests", Guid.NewGuid().ToString("N"));

    private int _reads;

    public StudioPathsTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    // A connection file with these lines after the connection's: the office's server, as the Windows user.
    private ConnectionFileResult File(string lines = "", string server = OfficeServer)
    {
        string path = Path.Combine(_folder, "database.json");
        System.IO.File.WriteAllText(path, "{ \"server\": " + Newtonsoft.Json.JsonConvert.ToString(server)
            + ", \"database\": \"MH_Database\", \"windowsSignIn\": true" + lines + " }");
        return ConnectionFile.Read(path);
    }

    // Counts what's asked of the database.
    private Func<StudioSettings> Stored(string productFilesRoot = null, string masterFile = null) => () =>
    {
        _reads++;
        return new StudioSettings(productFilesRoot, masterFile);
    };

    private static Func<StudioSettings> Failing(LinkDatabaseException error) => () => throw error;

    private SettingPath Root(ConnectionFileResult file, Func<StudioSettings> readStudio) =>
        StudioPaths.ProductFilesRoot(file, readStudio, LocalAppData);

    private SettingPath MasterFile(ConnectionFileResult file, Func<StudioSettings> readStudio) =>
        StudioPaths.MasterParameterFile(file, file.Settings, readStudio, LocalAppData);

    [Fact]
    public void StudiosStoredSetting_Counts_Trimmed()
    {
        SettingPath root = Root(File(), Stored(@"  \\server\share\01.Produkt "));

        Assert.True(root.IsKnown, root.Problem);
        Assert.Equal(@"\\server\share\01.Produkt", root.Path);
        Assert.Equal(PathOrigin.Studio, root.Origin);
        Assert.Equal(1, _reads);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void NothingStored_IsStudiosDefault_OnTheOfficesShare(string stored)
    {
        Assert.Equal(OfficeRoot, Root(File(), Stored(stored, stored)).Path);
        Assert.Equal(OfficeMasterFile, MasterFile(File(), Stored(stored, stored)).Path);
    }

    [Fact]
    public void NothingStored_OnLocalDb_IsStudiosDevelopmentShare()
    {
        ConnectionFileResult file = File(server: @"(localdb)\MSSQLLocalDB");

        Assert.Equal(DevelopmentShare + @"\01.Datenbank\01.Daten\01.Produkt", Root(file, Stored()).Path);
        Assert.Equal(DevelopmentShare + @"\01.Datenbank\MH_Parameter.txt", MasterFile(file, Stored()).Path);
    }

    [Fact]
    public void TheDatabaseGivingNothing_CountsAsNothingStored()
    {
        Assert.Equal(OfficeRoot, Root(File(), () => null).Path);
    }

    [Fact]
    public void ThePcsOwnLine_CountsInsteadOfStudios_AndTheDatabaseIsntAsked()
    {
        ConnectionFileResult file = File(""", "productFilesRoot": "C:\\Test share\\01.Produkt", "masterParameterFile": "C:\\Test share\\MH_Parameter.txt" """);

        SettingPath root = Root(file, Stored(@"\\server\share\01.Produkt"));
        SettingPath masterFile = MasterFile(file, Stored(masterFile: @"\\server\share\MH_Parameter.txt"));

        Assert.Equal(@"C:\Test share\01.Produkt", root.Path);
        Assert.Equal(PathOrigin.ConnectionFile, root.Origin);
        Assert.Equal(@"C:\Test share\MH_Parameter.txt", masterFile.Path);
        Assert.Equal(PathOrigin.ConnectionFile, masterFile.Origin);
        Assert.Equal(0, _reads);
    }

    // As in Studio, where a blank setting is its default: a blank line names nothing. The tab says where its folder is set.
    [Fact]
    public void ABlankLine_CountsAsNone_SoStudiosSettingDoes()
    {
        SettingPath root = Root(File(""", "productFilesRoot": "  " """), Stored(@"\\server\share\01.Produkt"));

        Assert.Equal(@"\\server\share\01.Produkt", root.Path);
        Assert.Equal(PathOrigin.Studio, root.Origin);
    }

    // It would be looked for wherever Revit happens to be.
    [Fact]
    public void AMasterFileThatIsNoFullPath_SaysWhereToPutItRight()
    {
        SettingPath studios = MasterFile(File(), Stored(masterFile: @"PLDB\MH_Parameter.txt"));
        SettingPath own = MasterFile(File(""", "masterParameterFile": "MH_Parameter.txt" """), Stored());

        Assert.False(studios.IsKnown);
        Assert.Equal(
            @"The master shared parameter file, PLDB\MH_Parameter.txt, isn't a full path. Studio's setting, on Administration → Settings, "
            + @"needs one, like \\server\share\MH_Parameter.txt.",
            studios.Problem);
        Assert.Contains("\"masterParameterFile\" in this computer's connection file", own.Problem);
        Assert.False(own.NeedsPassword);
    }

    // Taking Studio's setting instead would hide the mistake.
    [Fact]
    public void AWrongLine_SaysWhatsWrong_AndDoesntTakeStudiosSetting()
    {
        ConnectionFileResult file = File(""", "productFilesRoot": 5, "masterParameterFile": true """);

        SettingPath root = Root(file, Stored(@"\\server\share\01.Produkt"));
        SettingPath masterFile = MasterFile(file, Stored());

        Assert.False(root.IsKnown);
        Assert.Equal(file.ProductFilesRootProblem, root.Problem);
        Assert.Equal(file.MasterParameterFileProblem, masterFile.Problem);
        Assert.False(root.NeedsPassword);
        Assert.Equal(0, _reads);
    }

    [Fact]
    public void AConnectionFileThatCantBeUsed_SaysWhy()
    {
        ConnectionFileResult file = ConnectionFile.Read(Path.Combine(_folder, "nicht da.json"));

        SettingPath root = Root(file, Stored());

        Assert.Equal(file.Problem, root.Problem);
        Assert.Equal(0, _reads);
    }

    [Fact]
    public void WithoutThePassword_SaysSo_AndAsksForIt()
    {
        string path = Path.Combine(_folder, "database.json");
        System.IO.File.WriteAllText(path, """{ "server": "CADSQL.mh-frlg.local,1433", "database": "MH_Database", "login": "revit_reader" }""");

        SettingPath root = Root(ConnectionFile.Read(path), Stored());

        Assert.False(root.IsKnown);
        Assert.True(root.NeedsPassword);
        Assert.Equal(StudioPaths.NoPassword("the folder for product files"), root.Problem);
        Assert.Contains("database password hasn't been entered", root.Problem);
        Assert.Equal(0, _reads);
    }

    // Check parameters reads with the settings the sign-in completed, which may have the password the file read before lacked.
    [Fact]
    public void TheMasterFile_IsReadWithTheSettingsGiven()
    {
        string path = Path.Combine(_folder, "database.json");
        System.IO.File.WriteAllText(path, """{ "server": "CADSQL.mh-frlg.local,1433", "database": "MH_Database", "login": "revit_reader" }""");
        ConnectionFileResult file = ConnectionFile.Read(path);

        SettingPath masterFile = StudioPaths.MasterParameterFile(
            file, file.Settings.WithPassword("fake-password-for-tests"), Stored(masterFile: @"\\server\share\MH_Parameter.txt"), LocalAppData);

        Assert.Equal(@"\\server\share\MH_Parameter.txt", masterFile.Path);
        Assert.Equal(1, _reads);
    }

    [Fact]
    public void ADatabaseThatCantBeRead_SaysWhyAndWhatFor()
    {
        SettingPath root = Root(File(), Failing(new LinkDatabaseException("Can't reach CADSQL.")));

        Assert.False(root.IsKnown);
        Assert.False(root.NeedsPassword);
        Assert.Equal(
            "Studio's settings in the database say where the folder for product files is, and they couldn't be read: Can't reach CADSQL.",
            root.Problem);
    }

    [Fact]
    public void ARefusedPassword_AsksForItAgain()
    {
        SettingPath masterFile = MasterFile(File(), Failing(new LinkDatabaseException("refused", new InvalidOperationException(), true)));

        Assert.True(masterFile.NeedsPassword);
        Assert.Contains("the master shared parameter file", masterFile.Problem);
    }

    [Fact]
    public void AnyOtherFailure_IsntTakenForTheDatabases()
    {
        Assert.Throws<InvalidOperationException>(() => Root(File(), () => throw new InvalidOperationException("a bug")));
    }

    [Theory]
    [InlineData(@"(localdb)\MSSQLLocalDB", true)]
    [InlineData(@" (LocalDB)\v11.0 ", true)]
    [InlineData(@"np:\\.\pipe\LOCALDB#1A2B3C4D\tsql\query", true)]
    [InlineData("CADSQL.mh-frlg.local,1433", false)]
    [InlineData("localhost", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsLocalDb_AsStudioTellsIt(string server, bool expected)
    {
        Assert.Equal(expected, StudioPaths.IsLocalDb(server));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("AppData")]
    [InlineData(@"\Users\someone")]
    public void DevelopmentShare_WithoutAFullFolder_IsInTheTempFolder(string localAppData)
    {
        Assert.Equal(
            Path.Combine(Path.GetTempPath(), "MH Database Studio", "Development share", "PLDB"),
            StudioPaths.DevelopmentShare(localAppData));
    }

    [Fact]
    public void DevelopmentShare_IsInTheUsersLocalAppData()
    {
        Assert.Equal(DevelopmentShare, StudioPaths.DevelopmentShare(LocalAppData));
        Assert.Equal(@"\\pc\share\MH Database Studio\Development share\PLDB", StudioPaths.DevelopmentShare(@"\\pc\share"));
    }

    [Fact]
    public void WhatsNeeded_IsChecked()
    {
        Assert.Throws<ArgumentNullException>(() => StudioPaths.ProductFilesRoot(null, Stored()));
        Assert.Throws<ArgumentNullException>(() => StudioPaths.ProductFilesRoot(File(), null));
        Assert.Throws<ArgumentNullException>(() => StudioPaths.MasterParameterFile(null, null, Stored()));
    }

    [Fact]
    public void ASettingPath_HasAPath_OrSaysWhy()
    {
        Assert.Equal(@"C:\a", SettingPath.Known(@" C:\a ", PathOrigin.ConnectionFile).Path);
        Assert.Throws<ArgumentException>(() => SettingPath.Known(" ", PathOrigin.Studio));
        Assert.Throws<ArgumentException>(() => SettingPath.Unknown(null));
    }
}
