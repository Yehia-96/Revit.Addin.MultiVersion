using System;
using System.IO;
using System.Text;
using Revit.Addin._2027.Services.Planungsdatenbank;

namespace MH.RevitTools.Database.Tests.ExcelImport;

/// <summary>The add-in's own shared parameter file, which the Planungsdatenbank's parameters are made in (decision 12).</summary>
public sealed class OwnParameterFileTests
{
    [Fact]
    public void In_IsUnderMhRevitTools() =>
        Assert.Equal(Path.Combine(@"C:\Users\Someone\AppData\Local", "MH", "RevitTools", "MH Parameterliste.txt"),
            OwnParameterFile.In(@"C:\Users\Someone\AppData\Local"));

    [Fact]
    public void DefaultPath_IsInTheUsersLocalAppData() =>
        Assert.Equal(OwnParameterFile.In(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)), OwnParameterFile.DefaultPath);

    // As Revit and Studio write one: UTF-16 with its mark, lines ending in CR LF.
    [Fact]
    public void Create_MakesItEmpty_AsRevitWritesOne_FolderAndAll()
    {
        string folder = Folder();
        try
        {
            string path = OwnParameterFile.In(folder);

            OwnParameterFile.Create(path);

            byte[] bytes = File.ReadAllBytes(path);
            Assert.Equal(new byte[] { 0xFF, 0xFE }, new[] { bytes[0], bytes[1] });
            Assert.Equal(new[]
            {
                "# This is a Revit shared parameter file.",
                "# Do not edit manually.",
                "*META\tVERSION\tMINVERSION",
                "META\t2\t1",
                "*GROUP\tID\tNAME",
                "*PARAM\tGUID\tNAME\tDATATYPE\tDATACATEGORY\tGROUP\tVISIBLE\tDESCRIPTION\tUSERMODIFIABLE\tHIDEWHENNOVALUE",
                "",
            }, File.ReadAllText(path, Encoding.Unicode).Split("\r\n"));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    [Fact]
    public void Create_LeavesOneThatsThere()
    {
        string folder = Folder();
        try
        {
            string path = OwnParameterFile.In(folder);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, "made before");

            OwnParameterFile.Create(path);

            Assert.Equal("made before", File.ReadAllText(path));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    private static string Folder() => Path.Combine(Path.GetTempPath(), "MH.RevitTools.Tests." + Guid.NewGuid().ToString("N"));
}
