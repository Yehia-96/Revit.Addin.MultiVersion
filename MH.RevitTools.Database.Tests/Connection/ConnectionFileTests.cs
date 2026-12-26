using System;
using System.IO;
using MH.RevitTools.Database.Connection;

namespace MH.RevitTools.Database.Tests.Connection;

public sealed class ConnectionFileTests : IDisposable
{
    private const string FakePassword = "fake-password-for-tests";

    private readonly string _folder =
        Path.Combine(Path.GetTempPath(), "MH.RevitTools.Database.Tests", Guid.NewGuid().ToString("N"));

    public ConnectionFileTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string WriteFile(string json)
    {
        string path = Path.Combine(_folder, "database.json");
        File.WriteAllText(path, json);
        return path;
    }

    [Fact]
    public void DefaultPath_IsTheProgramDataConnectionFile()
    {
        string expected = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "MH", "RevitTools", "database.json");

        Assert.Equal(expected, ConnectionFile.DefaultPath);
    }

    [Fact]
    public void Read_OfficeFile_ReturnsSqlLoginSettings()
    {
        string path = WriteFile($$"""
            {
              "server": "sql.example.local,1433",
              "database": "MH_Database",
              "login": "revit_reader",
              "password": "{{FakePassword}}",
              "encrypt": true,
              "trustServerCertificate": true
            }
            """);

        ConnectionFileResult result = ConnectionFile.Read(path);

        Assert.True(result.IsLoaded);
        Assert.Null(result.Problem);
        Assert.Equal(path, result.Source);
        ConnectionSettings settings = result.Settings;
        Assert.Equal("sql.example.local,1433", settings.Server);
        Assert.Equal("MH_Database", settings.Database);
        Assert.False(settings.WindowsSignIn);
        Assert.Equal("revit_reader", settings.Login);
        Assert.Equal(FakePassword, settings.Password);
        Assert.True(settings.Encrypt);
        Assert.True(settings.TrustServerCertificate);
    }

    [Fact]
    public void Read_DevFile_UsesWindowsSignInWithoutLogin()
    {
        string path = WriteFile("""
            {
              "server": "(localdb)\\MSSQLLocalDB",
              "database": "MH_Database",
              "windowsSignIn": true
            }
            """);

        ConnectionFileResult result = ConnectionFile.Read(path);

        Assert.True(result.IsLoaded);
        Assert.Equal(@"(localdb)\MSSQLLocalDB", result.Settings.Server);
        Assert.True(result.Settings.WindowsSignIn);
        Assert.Null(result.Settings.Login);
        Assert.Null(result.Settings.Password);
    }

    [Fact]
    public void Read_WithoutEncryptionKeys_EncryptsAndChecksTheCertificate()
    {
        string path = WriteFile("""{ "server": "s", "database": "d", "windowsSignIn": true }""");

        ConnectionSettings settings = ConnectionFile.Read(path).Settings;

        Assert.True(settings.Encrypt);
        Assert.False(settings.TrustServerCertificate);
    }

    [Fact]
    public void Read_TrimsServerAndDatabase()
    {
        string path = WriteFile("""{ "server": "  s  ", "database": " d ", "windowsSignIn": true }""");

        ConnectionSettings settings = ConnectionFile.Read(path).Settings;

        Assert.Equal("s", settings.Server);
        Assert.Equal("d", settings.Database);
    }

    [Fact]
    public void Read_IgnoresKeysItDoesNotKnow()
    {
        string path = WriteFile("""{ "server": "s", "database": "d", "windowsSignIn": true, "comment": "dev PC" }""");

        Assert.True(ConnectionFile.Read(path).IsLoaded);
    }

    [Fact]
    public void Read_KeysInAnotherCase_AreAccepted()
    {
        string path = WriteFile("""{ "Server": "s", "DATABASE": "d", "WindowsSignIn": true }""");

        ConnectionFileResult result = ConnectionFile.Read(path);

        Assert.True(result.IsLoaded);
        Assert.Equal("s", result.Settings.Server);
    }

    [Fact]
    public void Read_SameKeyTwiceInDifferentCase_SaysSoInsteadOfPickingOne()
    {
        string path = WriteFile("""{ "server": "s", "Server": "t", "database": "d", "windowsSignIn": true }""");

        ConnectionFileResult result = ConnectionFile.Read(path);

        Assert.False(result.IsLoaded);
        Assert.Contains("\"server\" more than once", result.Problem);
    }

    [Fact]
    public void Read_HugeFile_IsRejectedUnread()
    {
        string path = WriteFile("{ \"comment\": \"" + new string('x', 70 * 1024) + "\" }");

        ConnectionFileResult result = ConnectionFile.Read(path);

        Assert.False(result.IsLoaded);
        Assert.Contains("too big", result.Problem);
    }

    [Fact]
    public void Read_MissingFile_NamesTheFile()
    {
        string path = Path.Combine(_folder, "database.json");

        ConnectionFileResult result = ConnectionFile.Read(path);

        Assert.False(result.IsLoaded);
        Assert.Null(result.Settings);
        Assert.Contains(path, result.Problem);
    }

    [Fact]
    public void Read_InvalidJson_GivesThePositionButNotTheText()
    {
        string path = WriteFile($$"""
            {
              "server": "s",
              "database": "d",
              "login": "revit_reader",
              "password": "{{FakePassword}}
            }
            """);

        ConnectionFileResult result = ConnectionFile.Read(path);

        Assert.False(result.IsLoaded);
        Assert.Contains("isn't valid JSON", result.Problem);
        Assert.Contains("line", result.Problem);
        Assert.DoesNotContain(FakePassword, result.Problem);
    }

    [Fact]
    public void Read_ValueOfTheWrongKind_NamesTheKeyButNotTheValue()
    {
        string path = WriteFile("""{ "server": "s", "database": "d", "windowsSignIn": "sometimes" }""");

        ConnectionFileResult result = ConnectionFile.Read(path);

        Assert.False(result.IsLoaded);
        Assert.Contains("windowsSignIn", result.Problem);
        Assert.DoesNotContain("sometimes", result.Problem);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("null")]
    public void Read_EmptyFile_SaysSo(string content)
    {
        string path = WriteFile(content);

        ConnectionFileResult result = ConnectionFile.Read(path);

        Assert.False(result.IsLoaded);
        Assert.Contains("empty", result.Problem);
    }

    [Theory]
    [InlineData("""{ "database": "d", "windowsSignIn": true }""", "\"server\"")]
    [InlineData("""{ "server": " ", "database": "d", "windowsSignIn": true }""", "\"server\"")]
    [InlineData("""{ "server": "s", "windowsSignIn": true }""", "\"database\"")]
    [InlineData("""{ "server": "s", "database": "d" }""", "\"login\"")]
    [InlineData("""{ "server": "s", "database": "d", "windowsSignIn": false, "password": "x" }""", "\"login\"")]
    public void Read_MissingKey_NamesTheKey(string json, string expectedKey)
    {
        string path = WriteFile(json);

        ConnectionFileResult result = ConnectionFile.Read(path);

        Assert.False(result.IsLoaded);
        Assert.Contains(expectedKey, result.Problem);
    }

    // As it ships with the add-in: Revit asks for the password.
    [Theory]
    [InlineData("""{ "server": "s", "database": "d", "login": "revit_reader" }""")]
    [InlineData("""{ "server": "s", "database": "d", "login": "revit_reader", "password": "" }""")]
    [InlineData("""{ "server": "s", "database": "d", "login": "revit_reader", "password": null }""")]
    public void Read_LoginWithoutAPassword_NeedsOne(string json)
    {
        ConnectionFileResult result = ConnectionFile.Read(WriteFile(json));

        Assert.True(result.IsLoaded);
        Assert.Null(result.Problem);
        Assert.True(result.Settings.NeedsPassword);
        Assert.Equal("revit_reader", result.Settings.Login);
        Assert.True(result.Settings.Encrypt);
        Assert.False(result.IsSavedPasswordRefused);
    }

    [Fact]
    public void Read_MasterParameterFile_FillsInEnvironmentVariables()
    {
        string path = WriteFile("""
            {
              "server": "(localdb)\\MSSQLLocalDB",
              "database": "MH_Database",
              "windowsSignIn": true,
              "masterParameterFile": " %LOCALAPPDATA%\\MH Database Studio\\MH_Parameter.txt "
            }
            """);

        ConnectionFileResult result = ConnectionFile.Read(path);

        Assert.True(result.IsLoaded);
        string expected = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MH Database Studio", "MH_Parameter.txt");
        Assert.Equal(expected, result.MasterParameterFile);
    }

    [Theory]
    [InlineData("""{ "server": "s", "database": "d", "windowsSignIn": true }""")]
    [InlineData("""{ "server": "s", "database": "d", "windowsSignIn": true, "masterParameterFile": " " }""")]
    [InlineData("""{ "server": "s", "database": "d", "windowsSignIn": true, "masterParameterFile": null }""")]
    public void Read_WithoutMasterParameterFile_StillLoads(string json)
    {
        ConnectionFileResult result = ConnectionFile.Read(WriteFile(json));

        Assert.True(result.IsLoaded);
        Assert.Null(result.MasterParameterFile);
    }

    // Since step 14 it only counts instead of Studio's setting, for Check parameters: the database link keeps working, and
    // Check parameters says what's wrong.
    [Theory]
    [InlineData("""{ "server": "s", "database": "d", "windowsSignIn": true, "masterParameterFile": 5 }""", "something other than text")]
    [InlineData("""{ "server": "s", "database": "d", "windowsSignIn": true, "masterParameterFile": "C:\\a", "MasterParameterFile": "C:\\b" }""", "more than once")]
    public void Read_MasterParameterFileThatIsWrong_KeepsTheLink_AndSaysWhatsWrong(string json, string said)
    {
        string path = WriteFile(json);

        ConnectionFileResult result = ConnectionFile.Read(path);

        Assert.True(result.IsLoaded, result.Problem);
        Assert.Null(result.MasterParameterFile);
        Assert.Contains("\"masterParameterFile\"", result.MasterParameterFileProblem);
        Assert.Contains(said, result.MasterParameterFileProblem);
        Assert.StartsWith("The connection file " + path + " ", result.MasterParameterFileProblem);
        Assert.Null(result.ProductFilesRootProblem);
    }

    [Fact]
    public void Read_GoodMasterParameterFile_HasNoProblem()
    {
        ConnectionFileResult result = ConnectionFile.Read(WriteFile(
            """{ "server": "s", "database": "d", "windowsSignIn": true, "masterParameterFile": "C:\\a\\MH_Parameter.txt" }"""));

        Assert.Equal(@"C:\a\MH_Parameter.txt", result.MasterParameterFile);
        Assert.Null(result.MasterParameterFileProblem);
    }

    [Fact]
    public void MasterParameterFile_AndItsProblem_StayWithThePassword()
    {
        ConnectionFileResult wrong = ConnectionFile.Read(WriteFile("""{ "server": "s", "database": "d", "login": "l", "masterParameterFile": 5 }"""));

        Assert.NotNull(wrong.MasterParameterFileProblem);
        Assert.Equal(wrong.MasterParameterFileProblem, wrong.WithPassword(FakePassword).MasterParameterFileProblem);
        Assert.Equal(wrong.MasterParameterFileProblem, wrong.WithRefusedPassword().MasterParameterFileProblem);

        ConnectionFileResult right = ConnectionFile.Read(WriteFile("""{ "server": "s", "database": "d", "login": "l", "masterParameterFile": "C:\\a.txt" }"""));

        Assert.Equal(@"C:\a.txt", right.WithPassword(FakePassword).MasterParameterFile);
        Assert.Equal(@"C:\a.txt", right.WithRefusedPassword().MasterParameterFile);
    }

    [Fact]
    public void Read_ProductFilesRoot_FillsInEnvironmentVariables()
    {
        string path = WriteFile("""
            {
              "server": "(localdb)\\MSSQLLocalDB",
              "database": "MH_Database",
              "windowsSignIn": true,
              "productFilesRoot": " %LOCALAPPDATA%\\Test share\\PLDB\\01.Datenbank\\01.Daten\\01.Produkt "
            }
            """);

        ConnectionFileResult result = ConnectionFile.Read(path);

        Assert.True(result.IsLoaded);
        string expected = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Test share", "PLDB", "01.Datenbank", "01.Daten", "01.Produkt");
        Assert.Equal(expected, result.ProductFilesRoot);
    }

    [Theory]
    [InlineData("""{ "server": "s", "database": "d", "windowsSignIn": true }""")]
    [InlineData("""{ "server": "s", "database": "d", "windowsSignIn": true, "productFilesRoot": " " }""")]
    [InlineData("""{ "server": "s", "database": "d", "windowsSignIn": true, "productFilesRoot": null }""")]
    public void Read_WithoutProductFilesRoot_StillLoads(string json)
    {
        ConnectionFileResult result = ConnectionFile.Read(WriteFile(json));

        Assert.True(result.IsLoaded);
        Assert.Null(result.ProductFilesRoot);
    }

    // It's only for the Families tab, so the database link keeps working, and the tab says what's wrong.
    [Theory]
    [InlineData("""{ "server": "s", "database": "d", "windowsSignIn": true, "productFilesRoot": true }""", "something other than text")]
    [InlineData("""{ "server": "s", "database": "d", "windowsSignIn": true, "productFilesRoot": ["C:\\a"] }""", "something other than text")]
    [InlineData("""{ "server": "s", "database": "d", "windowsSignIn": true, "productFilesRoot": "C:\\a", "ProductFilesRoot": "C:\\b" }""", "more than once")]
    public void Read_ProductFilesRootThatIsWrong_KeepsTheLink_AndSaysWhatsWrong(string json, string said)
    {
        string path = WriteFile(json);

        ConnectionFileResult result = ConnectionFile.Read(path);

        Assert.True(result.IsLoaded, result.Problem);
        Assert.Null(result.Problem);
        Assert.Null(result.ProductFilesRoot);
        Assert.Contains("\"productFilesRoot\"", result.ProductFilesRootProblem);
        Assert.Contains(said, result.ProductFilesRootProblem);
        Assert.StartsWith("The connection file " + path + " ", result.ProductFilesRootProblem);
    }

    [Fact]
    public void Read_GoodProductFilesRoot_HasNoProblem()
    {
        ConnectionFileResult result = ConnectionFile.Read(WriteFile(
            """{ "server": "s", "database": "d", "windowsSignIn": true, "productFilesRoot": "C:\\a" }"""));

        Assert.Null(result.ProductFilesRootProblem);
    }

    [Fact]
    public void ProductFilesRootProblem_StaysWithThePassword()
    {
        ConnectionFileResult result = ConnectionFile.Read(WriteFile(
            """{ "server": "s", "database": "d", "login": "l", "productFilesRoot": 5 }"""));

        Assert.NotNull(result.ProductFilesRootProblem);
        Assert.Equal(result.ProductFilesRootProblem, result.WithPassword(FakePassword).ProductFilesRootProblem);
        Assert.Equal(result.ProductFilesRootProblem, result.WithRefusedPassword().ProductFilesRootProblem);
    }

    // The password is entered in Revit and kept for the connection; the product files' folder stays as the file says.
    [Fact]
    public void ProductFilesRoot_StaysWithThePassword()
    {
        ConnectionFileResult result = ConnectionFile.Read(WriteFile("""
            { "server": "s", "database": "d", "login": "l", "productFilesRoot": "\\\\server\\share\\01.Produkt" }
            """));

        Assert.Equal(@"\\server\share\01.Produkt", result.WithPassword(FakePassword).ProductFilesRoot);
        Assert.Equal(@"\\server\share\01.Produkt", result.WithRefusedPassword().ProductFilesRoot);
    }
}
