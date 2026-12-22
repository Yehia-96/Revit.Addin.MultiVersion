using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using MH.RevitTools.Database.Link;
using Revit.Addin._2027.DatabaseLink;
using Revit.Addin._2027.Services.Planungsdatenbank;

namespace MH.RevitTools.Database.Tests.ExcelImport;

/// <summary>
/// The IFC export's property sets from the MH database, which the Database pane writes with the Excel import's writer
/// (PARAMETER_PREFIXES.md, P6): the same lines as the workbook's file for the same parameters, in a file of its own.
/// </summary>
public sealed class DatabaseIfcPsetsTests
{
    private const string Writer = "MH RevitTools 5.4.0.0";
    private const string Database = "CADSQL · MH_Database";
    private const string GenericModels = "OST_GenericModel";
    private const string Element = "Allgemeines Modell";

    private static readonly DateTime Written = new(2026, 12, 5, 14, 3, 0);
    private static readonly DateTime Read = new(2026, 12, 5, 14, 2, 0);

    private static LinkParameter Parameter(int id, string set, string group, string name, string type, string unit, string code,
        string pset, params string[] categories) =>
        new(id, Guid.NewGuid(), name == "Bauteil_ID" ? name : set + "-" + group + "-" + name, set, group, name, type, unit,
            categories.Length == 0 ? new[] { GenericModels } : categories, code, pset);

    private static readonly LinkParameter BauteilId = Parameter(97, "IDE", "KAT", "Bauteil_ID", "String", null, "00001", "IDentifier");
    private static readonly LinkParameter Dicke = Parameter(61, "BAU", "GEO", "Dicke", "Double", "m", "00025", "Bauteilinformation");
    private static readonly LinkParameter Koordinaten =
        Parameter(130, "BAU", "GEO", "Koordinaten", "Coordinates", null, "00030", "Bauteilinformation");
    private static readonly LinkParameter Adresse = Parameter(63, "ADR", "KAT", "Adresse-ID", "String", null, "00063", null);
    private static readonly LinkParameter Festigkeit =
        Parameter(120, "MAT", "BET", "Festigkeitsklasse", "String", null, "00090", "Materialinformation", LinkParameter.MaterialsCategory);
    private static readonly LinkParameter Norm =
        Parameter(121, "PRI", "BES", "Norm", "String", null, "00095", "Produktinformation", GenericModels, LinkParameter.MaterialsCategory);

    // The same parameters as the Parameterliste has them, the Nr the sheet's row less 6.
    private static ParameterListRow Row(int sheetRow, string psetId, string groupId, string name, string type, string unit,
        string category, string pset) =>
        new(sheetRow, (sheetRow - 6).ToString("00000"), psetId, "", groupId, "", name, category,
            ParameterList.RevitName(psetId, groupId, name), type, unit, pset);

    private static readonly ParameterListRow[] Sheet =
    {
        Row(7, "IDE", "KAT", "Bauteil_ID", "[string]", "[-]", Element, "IDentifier"),
        Row(31, "BAU", "GEO", "Dicke", "[double]", "[m]", Element, "Bauteilinformation"),
        Row(36, "BAU", "GEO", "Koordinaten", "[gpx]", "[-]", Element, "Bauteilinformation"),
        Row(69, "ADR", "KAT", "Adresse-ID", "[string]", "[-]", Element, ""),
        Row(96, "MAT", "BET", "Festigkeitsklasse", "[string]", "[-]", "Material", "Materialinformation"),
        Row(101, "PRI", "BES", "Norm", "[string]", "[-]", Element + "; Material", "Produktinformation"),
    };

    // The lines below the two first ones.
    private static string BodyOf(string text) => string.Join("\r\n", text.Split("\r\n").Skip(2));

    private static IReadOnlyList<string> WriteFor(string path, params LinkParameter[] parameters) =>
        WriteFor(path, ListedTypes.None, parameters);

    private static IReadOnlyList<string> WriteFor(string path, ListedTypes types, params LinkParameter[] parameters) =>
        DatabaseIfcPsets.WriteFor(parameters, path, Writer, Written, Database, Read, types, out _, out _);

    // Yehia, 2026-12-05: the export chooses which file to read; both say the same for the same parameters.
    [Fact]
    public void TheFile_HasTheWorkbooksLines_ForTheSameParameters_InTheSheetsOrder()
    {
        string folder = Folder();
        try
        {
            string path = DatabaseIfcPsets.In(folder);
            IfcPsetFile workbooks = IfcPsetFile.From(new ParameterListResult(Sheet, new string[0], new string[0]), Writer, Written,
                @"C:\Daten\Planungsdatenbank.xlsx", Read);

            IReadOnlyList<string> said = WriteFor(path, Norm, Festigkeit, Adresse, Koordinaten, Dicke, BauteilId);

            string text = File.ReadAllText(path, Encoding.UTF8);
            Assert.Equal(BodyOf(workbooks.Text), BodyOf(text));
            Assert.Contains("PropertySet:\tIDentifier\tI\tIfcElement\r\n\tBauteil_ID\tText\tBauteil_ID\r\n", text);
            Assert.Contains("\tKoordinaten\tText\tBAU-GEO-Koordinaten\r\n", text);
            Assert.Contains("PropertySet:\tProduktinformation\tI\tIfcMaterial\r\n\tNorm\tText\tPRI-BES-Norm\r\n", text);
            Assert.Equal("IFC property sets from the MH database written to " + path + ".", said[0]);
            Assert.Equal(
                "IFC property sets: 1 parameter(s) have no Pset, so they aren't in the IFC: ADR-KAT-Adresse-ID.", Assert.Single(said.Skip(1)));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    // P8: with Revit's data types too, each parameter has the IFC type the workbook's file gives it, and what can't go in there
    // doesn't here. The database says only Double of a length and of an apparent power, whatever their units.
    [Fact]
    public void TheFile_HasTheWorkbooksLines_ForParametersOfRevitsDataTypes()
    {
        (string Name, string DataType, string Unit, string Discipline, string RevitDataType)[] all =
        {
            ("Dicke", "Double", "m", "Allgemein", "Länge"),
            ("Nummer", "Integer", null, "Allgemein", "Ganzzahl"),
            ("Durchmesser", "Double", "mm", "Rohre", "Rohrdimension"),
            ("Faktor", "Double", "m", "Allgemein", "Zahl"),
            ("Hinweis", "String", null, "Allgemein", "Mehrzeiliger Text"),
            ("Geprüft", "Boolean", null, "Allgemein", "Ja/Nein"),
            ("Klasse", "Double", "m", "Tragwerk", "Betonklasse"),
            ("Leistung", "Double", "kVA", "Elektro", "Scheinleistung"),
            ("Gewicht", "Double", "kg", "Allgemein", "Länge"),
            ("Winkel", "Double", null, "Allgemein", "Winkel"),
            ("Baustoff", "String", null, "Allgemein", "Material"),
            // The list's own beside them, as the database writes those: without the sheet's brackets they'd be Revit's too.
            ("Anzahl", "Integer", null, null, null),
            ("Seite", "Url", null, null, null),
        };
        LinkParameter[] parameters = all.Select((each, i) => new LinkParameter(200 + i, Guid.NewGuid(), "BAU-GEO-" + each.Name, "BAU", "GEO",
            each.Name, each.DataType, each.Unit, new[] { GenericModels }, (100 + i).ToString("00000"), "Bauteilinformation", each.Discipline,
            each.RevitDataType)).ToArray();
        var sheet = new ParameterListResult(all.Select((each, i) => new ParameterListRow(106 + i, (100 + i).ToString("00000"), "BAU", "", "GEO",
            "", each.Name, Element, "BAU-GEO-" + each.Name, each.RevitDataType ?? "[" + each.DataType.ToLowerInvariant() + "]",
            "[" + (each.Unit ?? "-") + "]", "Bauteilinformation", each.Discipline)), new string[0], new string[0]);
        string folder = Folder();
        try
        {
            string path = DatabaseIfcPsets.In(folder);
            IfcPsetFile workbooks = IfcPsetFile.From(sheet, Writer, Written, @"C:\Daten\Planungsdatenbank.xlsx", Read,
                ListedTypes.Of(sheet, () => RevitTypesAsShown.German));

            ListedTypes types = DatabaseTypes.Of(parameters, () => RevitTypesAsShown.German);
            IReadOnlyList<string> said = WriteFor(path, types, parameters);

            string text = File.ReadAllText(path, Encoding.UTF8);
            Assert.Equal(BodyOf(workbooks.Text), BodyOf(text));
            Assert.Equal(
                "PropertySet:\tBauteilinformation\tI\tIfcElement\r\n"
                + "\tDicke\tLength\tBAU-GEO-Dicke\r\n"
                + "\tNummer\tInteger\tBAU-GEO-Nummer\r\n"
                + "\tDurchmesser\tLength\tBAU-GEO-Durchmesser\r\n"
                + "\tFaktor\tReal\tBAU-GEO-Faktor\r\n"
                + "\tHinweis\tText\tBAU-GEO-Hinweis\r\n"
                + "\tGeprüft\tBoolean\tBAU-GEO-Geprüft\r\n"
                + "\tKlasse\tText\tBAU-GEO-Klasse\r\n"
                + "\tAnzahl\tInteger\tBAU-GEO-Anzahl\r\n"
                + "\tSeite\tURIReference\tBAU-GEO-Seite\r\n",
                BodyOf(text));
            // Why a parameter is text, or gets no values, and then what isn't in the file.
            Assert.StartsWith("MH database, Parameterliste, Nr 00106: \"BAU-GEO-Klasse\" has the Datentyp \"Betonklasse\", which Revit "
                + "hasn't under Tragwerk, so it's made as Allgemein / Text.", said[1]);
            Assert.Equal(types.Problems.Select(problem => "MH database, " + problem).Concat(new[]
            {
                "MH database, Nr 00107: \"BAU-GEO-Leistung\" isn't in the IFC: the IFC export has no type for Scheinleistung in kVA.",
                "MH database, Nr 00108: \"BAU-GEO-Gewicht\" isn't in the IFC: it has no Einheit that Revit has for Länge.",
                "MH database, Nr 00109: \"BAU-GEO-Winkel\" isn't in the IFC: it has no Einheit that Revit has for Winkel.",
                "MH database, Nr 00110: \"BAU-GEO-Baustoff\" isn't in the IFC: the IFC export has no type for Material.",
            }), said.Skip(1));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    [Fact]
    public void TheFile_NamesTheDatabase_AndWhenItWasRead_InUtf8WithItsMark()
    {
        string folder = Folder();
        try
        {
            string path = DatabaseIfcPsets.In(folder);

            WriteFor(path, Dicke);

            byte[] bytes = File.ReadAllBytes(path);
            Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, bytes.Take(3).ToArray());
            Assert.StartsWith(
                "# MH IFC property sets, written by MH RevitTools 5.4.0.0 on 2026-12-05 14:03\r\n"
                + "# from the MH database CADSQL · MH_Database (read 2026-12-05 14:02)\r\n"
                + "PropertySet:\tBauteilinformation\tI\tIfcElement\r\n",
                File.ReadAllText(path, Encoding.UTF8));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    // So the export's "the file changed" means a change: not each time the pane reads the database.
    [Fact]
    public void TheFile_IsWrittenAgain_OnlyWhenItsPropertySetsChange()
    {
        string folder = Folder();
        try
        {
            string path = DatabaseIfcPsets.In(folder);
            WriteFor(path, Dicke, BauteilId);
            string first = File.ReadAllText(path, Encoding.UTF8);

            IReadOnlyList<string> again = DatabaseIfcPsets.WriteFor(new[] { BauteilId, Dicke }, path, Writer, Written.AddHours(1),
                Database, Read.AddHours(1), ListedTypes.None, out bool tryAgain, out IReadOnlyList<IfcPsetChange> none);

            Assert.Equal("The IFC property set file " + path + " stays as it was: its property sets are the same.", again[0]);
            Assert.False(tryAgain);
            Assert.Empty(none);
            Assert.Equal(first, File.ReadAllText(path, Encoding.UTF8));

            LinkParameter moved = Parameter(61, "BAU", "GEO", "Dicke", "Double", "m", "00025", "Geometrie");
            IReadOnlyList<string> changed = WriteFor(path, moved, BauteilId);

            Assert.Equal("IFC property sets from the MH database written to " + path + ".", changed[0]);
            Assert.Contains("PropertySet:\tGeometrie\tI\tIfcElement\r\n\tDicke\tLength\tBAU-GEO-Dicke\r\n", File.ReadAllText(path, Encoding.UTF8));
            Assert.Equal(new[] { path }, Directory.GetFiles(Path.GetDirectoryName(path)));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    // The export would drop every property set it had from it.
    [Fact]
    public void TheFile_StaysAsItWas_WhenTheDatabaseGivesNoParameters_OrNoneWithAPset()
    {
        string folder = Folder();
        try
        {
            string path = DatabaseIfcPsets.In(folder);

            Assert.Equal(new[] { "The IFC property set file " + path + " stays as it was: the MH database gave no parameters." },
                WriteFor(path));
            Assert.Equal(new[] { "The IFC property set file " + path + " stays as it was: no parameter in the MH database has a Pset." },
                WriteFor(path, Adresse));
            Assert.False(File.Exists(path));
        }
        finally
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }
    }

    // The same rows left out as from the workbook, said with the database's Parameter-ID.
    [Fact]
    public void WhatsLeftOut_IsSaid_WithTheParameterId()
    {
        LinkParameter ordner = Parameter(30, "PRI", "DAT", "Ordner", "String", null, "00025", "Dateien");
        LinkParameter materialOrdner = Parameter(31, "MAT", "DAT", "Ordner", "String", null, "00040", "Dateien");
        LinkParameter wall = Parameter(32, "BAU", "GEO", "Wandtyp", "String", null, "00041", "Pset_WallCommon");
        LinkParameter speed = Parameter(33, "BAU", "GEO", "Geschwindigkeit", "Double", "m/s", "00042", "Bauteilinformation");
        var renamed = new LinkParameter(34, Guid.NewGuid(), "BAU-GEO-Höhe alt", "BAU", "GEO", "Höhe", "Double", "m",
            new[] { GenericModels }, "00043", "Bauteilinformation");
        var noCategory = new LinkParameter(35, Guid.NewGuid(), "BAU-GEO-Länge", "BAU", "GEO", "Länge", "Double", "m",
            null, "00044", "Bauteilinformation");
        string folder = Folder();
        try
        {
            IReadOnlyList<string> said = WriteFor(DatabaseIfcPsets.In(folder), materialOrdner, ordner, wall, speed, renamed, noCategory);

            Assert.Equal(new[]
            {
                "MH database, Nr 00043: \"BAU-GEO-Höhe alt\" isn't in the IFC: its Revit name isn't its set, group and name " +
                    "(\"BAU-GEO-Höhe\").",
                "MH database, Nr 00044: \"BAU-GEO-Länge\" isn't in the IFC: it has no Revit category the database's views know.",
                "MH database, Nr 00040: \"MAT-DAT-Ordner\" isn't in the IFC: the Pset \"Dateien\" for elements has \"Ordner\" " +
                    "already (\"PRI-DAT-Ordner\", Nr 00025).",
                "MH database, Nr 00041: \"BAU-GEO-Wandtyp\" isn't in the IFC: its Pset \"Pset_WallCommon\" starts with Pset_, which " +
                    "is buildingSMART's.",
                "MH database, Nr 00042: \"BAU-GEO-Geschwindigkeit\" isn't in the IFC: the IFC export has no type for Double in m/s.",
            }, said.Skip(1));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    [Fact]
    public void ListOf_PutsThoseWithoutAParameterIdLast_AndNamesInTheComposedForm()
    {
        LinkParameter withoutCode = Parameter(5, "BAU", "GEO", "Breite", "Double", "m", null, null);
        var decomposed = new LinkParameter(6, Guid.NewGuid(), "BAU-GEO-Ho\u0308he", "BAU", "GEO", "Ho\u0308he", "Double", "m",
            new[] { GenericModels }, "00026", "Bauteilinformation");

        ParameterListResult list = DatabaseIfcPsets.ListOf(new[] { withoutCode, Dicke, decomposed });

        Assert.Equal(new[] { "BAU-GEO-Dicke", "BAU-GEO-Höhe", "BAU-GEO-Breite" }, list.Parameters.Select(p => p.RevitName));
        Assert.Equal("Höhe", list.Parameters[1].Name);
        Assert.Equal(new[] { "Nr 00025", "Nr 00026", "without a Nr" }, list.Parameters.Select(p => p.Where));
        Assert.Empty(list.Problems);
    }

    // As when Studio's Revit names aren't the rule's for a while: the export would lose every property set the file has.
    [Fact]
    public void TheFile_StaysAsItWas_WhenNoParameterWithAPset_CanGoIntoTheIfc()
    {
        var renamed = new LinkParameter(34, Guid.NewGuid(), "Höhe", "BAU", "GEO", "Höhe", "Double", "m",
            new[] { GenericModels }, "00043", "Bauteilinformation");
        LinkParameter wall = Parameter(32, "BAU", "GEO", "Wandtyp", "String", null, "00041", "Pset_WallCommon");
        string folder = Folder();
        try
        {
            string path = DatabaseIfcPsets.In(folder);

            IReadOnlyList<string> said = DatabaseIfcPsets.WriteFor(new[] { renamed, wall, Adresse }, path, Writer, Written, Database,
                Read, ListedTypes.None, out bool tryAgain, out _);

            Assert.False(File.Exists(path));
            Assert.False(tryAgain);
            Assert.Equal(new[]
            {
                "The IFC property set file " + path + " stays as it was: none of the MH database's parameters with a Pset can go " +
                    "into the IFC.",
                "MH database, Nr 00043: \"Höhe\" isn't in the IFC: its Revit name isn't its set, group and name (\"BAU-GEO-Höhe\").",
                "MH database, Nr 00041: \"BAU-GEO-Wandtyp\" isn't in the IFC: its Pset \"Pset_WallCommon\" starts with Pset_, which " +
                    "is buildingSMART's.",
                "IFC property sets: 1 parameter(s) have no Pset, so they aren't in the IFC: ADR-KAT-Adresse-ID.",
            }, said);
        }
        finally
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }
    }

    // Windows may give no %LOCALAPPDATA%: the file isn't put wherever the current folder is. The pane tries again next time.
    [Fact]
    public void TheFile_SaysSo_WhenThePathHasNoFolder_AndAsksToTryAgain()
    {
        string path = DatabaseIfcPsets.In(string.Empty);

        IReadOnlyList<string> said = DatabaseIfcPsets.WriteFor(new[] { Dicke }, path, Writer, Written, Database, Read, ListedTypes.None,
            out bool tryAgain, out _);

        Assert.False(File.Exists(path));
        Assert.True(tryAgain);
        Assert.Equal("The IFC property set file " + path + " couldn't be written, so the IFC export still has the one before: " +
            "it has no folder, as Windows gave no %LOCALAPPDATA%.", said[0]);
    }

    [Fact]
    public void AWrittenFile_IsntTriedAgain()
    {
        string folder = Folder();
        try
        {
            DatabaseIfcPsets.WriteFor(new[] { Dicke }, DatabaseIfcPsets.In(folder), Writer, Written, Database, Read, ListedTypes.None,
                out bool tryAgain, out _);

            Assert.False(tryAgain);
            Assert.True(File.Exists(DatabaseIfcPsets.In(folder)));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    // Yehia, 2026-12-06: "a section that gives feedback of the Pset, if the Pset has changed for some parameters, it states them".
    [Fact]
    public void ANewFile_SaysWhichParametersPropertySetsItChanged_ForThePaneAndTheTrace()
    {
        LinkParameter moved = Parameter(61, "BAU", "GEO", "Dicke", "Double", "m", "00025", "Geometrie");
        string folder = Folder();
        try
        {
            string path = DatabaseIfcPsets.In(folder);
            WriteFor(path, Dicke, Koordinaten, Adresse);

            IReadOnlyList<string> said = DatabaseIfcPsets.WriteFor(new[] { moved, Koordinaten, BauteilId, Adresse }, path, Writer,
                Written.AddHours(1), Database, Read.AddHours(1), ListedTypes.None, out bool tryAgain, out IReadOnlyList<IfcPsetChange> changes);

            Assert.False(tryAgain);
            // In the new file's order: by Parameter-ID, Bauteil_ID's 00001 first.
            Assert.Equal(new[] { "Bauteil_ID: (none) → IDentifier", "BAU-GEO-Dicke: Bauteilinformation → Geometrie" },
                changes.Select(change => change.Parameter + ": " + (change.From ?? "(none)") + " → " + (change.To ?? "(none)")));
            Assert.Equal(new[]
            {
                "IFC property sets from the MH database written to " + path + ".",
                "IFC property set of \"Bauteil_ID\": now in IDentifier.",
                "IFC property set of \"BAU-GEO-Dicke\": Bauteilinformation → Geometrie.",
                "IFC property sets: 1 parameter(s) have no Pset, so they aren't in the IFC: ADR-KAT-Adresse-ID.",
            }, said);
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    // The export had nothing from the database before: the pane would list every parameter.
    [Fact]
    public void TheFirstFile_ChangesNothing()
    {
        string folder = Folder();
        try
        {
            string path = DatabaseIfcPsets.In(folder);

            IReadOnlyList<string> said = DatabaseIfcPsets.WriteFor(new[] { Dicke, BauteilId }, path, Writer, Written, Database, Read,
                ListedTypes.None, out bool tryAgain, out IReadOnlyList<IfcPsetChange> changes);

            Assert.Equal(new[] { "IFC property sets from the MH database written to " + path + "." }, said);
            Assert.False(tryAgain);
            Assert.Empty(changes);
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    // As when the IFC export has it open: it still has the one before, and the next check tries again.
    [Fact]
    public void AFileThatCouldntBeWritten_ChangesNothing()
    {
        LinkParameter moved = Parameter(61, "BAU", "GEO", "Dicke", "Double", "m", "00025", "Geometrie");
        string folder = Folder();
        try
        {
            string path = DatabaseIfcPsets.In(folder);
            WriteFor(path, Dicke);
            string before = File.ReadAllText(path, Encoding.UTF8);

            bool tryAgain;
            IReadOnlyList<IfcPsetChange> changes;
            using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                DatabaseIfcPsets.WriteFor(new[] { moved }, path, Writer, Written.AddHours(1), Database, Read.AddHours(1),
                    ListedTypes.None, out tryAgain, out changes);
            }

            Assert.True(tryAgain);
            Assert.Empty(changes);
            Assert.Equal(before, File.ReadAllText(path, Encoding.UTF8));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    [Fact]
    public void In_IsBesideTheImportsFile()
    {
        Assert.Equal(Path.Combine(Path.GetDirectoryName(IfcPsetFile.In(@"C:\Users\Someone\AppData\Local")), "MH IFC Psets (database).txt"),
            DatabaseIfcPsets.In(@"C:\Users\Someone\AppData\Local"));
        Assert.Equal(DatabaseIfcPsets.In(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)),
            DatabaseIfcPsets.DefaultPath);
    }

    private static string Folder() => Path.Combine(Path.GetTempPath(), "MH.RevitTools.Tests." + Guid.NewGuid().ToString("N"));
}
