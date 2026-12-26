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

    // One Revit can't read any more makes way for a new one, and stays beside it to be looked at: the last such one.
    [Fact]
    public void SetAside_KeepsTheFile_BesideWhereItWas()
    {
        string folder = Folder();
        try
        {
            string path = OwnParameterFile.In(folder);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string aside = Path.Combine(Path.GetDirectoryName(path), "MH Parameterliste (unreadable).txt");

            foreach (string unreadable in new[] { "the first", "the second" })
            {
                File.WriteAllText(path, unreadable);

                OwnParameterFile.SetAside(path);

                Assert.False(File.Exists(path));
                Assert.Equal(unreadable, File.ReadAllText(aside));
            }
            Assert.Equal("MH Parameterliste (unreadable).txt", OwnParameterFile.UnreadableFileName);
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    // Revit couldn't open it with the new parameters in it: byte for byte what it was, and the message says so.
    [Fact]
    public void PutBack_MakesItWhatItWas()
    {
        string folder = Folder();
        try
        {
            string path = OwnParameterFile.In(folder);
            OwnParameterFile.Create(path);
            byte[] before = File.ReadAllBytes(path);
            File.AppendAllText(path, "what Revit can't read, and longer than it was", Encoding.Unicode);

            string how = OwnParameterFile.PutBack(path, before);

            Assert.Equal(before, File.ReadAllBytes(path));
            Assert.Equal("so none of them was kept, and the file is as it was before.", how);
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    // One that can't be written now, as the antivirus has it open, stays unreadable: the next run offers a new one. The message
    // is still about the file, not only about why it couldn't be put back.
    [Fact]
    public void PutBack_SaysWhenItCant_RatherThanThrow()
    {
        string folder = Folder();
        try
        {
            string path = OwnParameterFile.In(folder);
            OwnParameterFile.Create(path);
            byte[] before = File.ReadAllBytes(path);

            string how;
            using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                how = OwnParameterFile.PutBack(path, before);

            Assert.StartsWith("and the file couldn't be put back as it was (", how);
            Assert.EndsWith("). The next time, the add-in offers to make a new one.", how);
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    private static string Folder() => Path.Combine(Path.GetTempPath(), "MH.RevitTools.Tests." + Guid.NewGuid().ToString("N"));
}
