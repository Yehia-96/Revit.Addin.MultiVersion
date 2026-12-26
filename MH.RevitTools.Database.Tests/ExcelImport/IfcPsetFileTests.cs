using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Revit.Addin._2027.Services.Planungsdatenbank;

namespace MH.RevitTools.Database.Tests.ExcelImport;

/// <summary>
/// The IFC export's property set file, which the import writes from the Parameterliste (PARAMETER_PREFIXES.md, step P2c: the
/// IFC export session's A1, as its MH-PSETS.md, sections 2 and 3, describes the file).
/// </summary>
public sealed class IfcPsetFileTests
{
    private const string Element = "Allgemeines Modell";
    private const string Material = "Material";
    private const string Writer = "MH RevitTools 5.4.0.0";
    private const string Workbook = @"C:\Daten\Planungsdatenbank.xlsx";
    private const string Header =
        "# MH IFC property sets, written by MH RevitTools 5.4.0.0 on 2026-12-03 14:05\r\n" +
        "# from C:\\Daten\\Planungsdatenbank.xlsx (last changed 2026-12-02 17:40), sheet Parameterliste\r\n";

    private static readonly DateTime Written = new(2026, 12, 3, 14, 5, 0);
    private static readonly DateTime Saved = new(2026, 12, 2, 17, 40, 0);

    // A row of the Parameterliste as the list reads it, its Revit column right; Nr is the sheet's row less 6.
    private static ParameterListRow Row(int sheetRow, string psetId, string groupId, string name, string type, string unit,
        string category, string pset, string sheetRevitName = null) =>
        new(sheetRow, (sheetRow - 6).ToString(), psetId, "", groupId, "", name, category,
            sheetRevitName ?? ParameterList.RevitName(psetId, groupId, name), type, unit, pset);

    private static ParameterListResult ListOf(ParameterListRow identity, params ParameterListRow[] rows) =>
        new(rows, Array.Empty<string>(), Array.Empty<string>(), identity);

    private static IfcPsetFile Made(params ParameterListRow[] rows) => MadeWith(null, rows);

    private static IfcPsetFile MadeWith(ParameterListRow identity, params ParameterListRow[] rows) =>
        IfcPsetFile.From(ListOf(identity, rows), Writer, Written, Workbook, Saved);

    private static void WriteFor(ParameterListResult list, string path, List<string> problems, List<string> notes) =>
        IfcPsetFile.WriteFor(list, path, Writer, Written, Workbook, Saved, problems, notes);

    private static readonly ParameterListRow Dicke = Row(7, "BAU", "GEO", "Dicke", "[double]", "[m]", Element, "Bauteilinformation");

    // The blocks and lines below the header, with "→" for a tab.
    private static string[] Body(IfcPsetFile file)
    {
        Assert.StartsWith(Header, file.Text);
        return file.Text.Substring(Header.Length).Split("\r\n").Where(line => line.Length > 0)
            .Select(line => line.Replace('\t', '→')).ToArray();
    }

    // MH-PSETS.md, section 2: today's rows, with the manager's planned split.
    [Fact]
    public void From_WritesTheIfcSessionsExample()
    {
        IfcPsetFile file = Made(
            Row(7, "IDE", "KAT", "Bauteil_ID", "[string]", "[-]", Element, "IDentifier"),
            Row(8, "IDE", "KAT", "Status_ID", "[integer]", "[-]", Element, "IDentifier"),
            Row(9, "IDE", "KAT", "Produkt-ID", "[string]", "[-]", Element, "IDentifier"),
            Row(10, "PRI", "ZUL", "Zulassungsnummer", "[string]", "[-]", Element, "Produktinformation – Zulassung"),
            Row(11, "PRI", "ZUL", "Gültigkeit", "[date]", "[-]", Element, "Produktinformation – Zulassung"),
            Row(12, "PRI", "ZUL", "Aktualität", "[boolean]", "[-]", Element, "Produktinformation – Zulassung"),
            Row(13, "PRI", "ZUL", "Ordner", "[string]", "[-]", Element, "Produktinformation – Zulassung"),
            Row(14, "PRI", "ZUL", "link", "[url]", "[-]", Element, "Produktinformation – Zulassung"),
            Row(15, "BAU", "GEO", "Dicke", "[double]", "[m]", Element, "Bauteilinformation"),
            Row(16, "IDE", "KAT", "Material-ID", "[string]", "[-]", Material, "IDentifier"),
            Row(17, "MAT", "BOD", "Kategorie", "[string]", "[-]", Material, "Material – Boden"));

        Assert.Equal(Header +
            "PropertySet:\tIDentifier\tI\tIfcElement\r\n" +
            "\tBauteil_ID\tText\tBauteil_ID\r\n" +
            "\tStatus_ID\tInteger\tIDE-KAT-Status_ID\r\n" +
            "\tProdukt-ID\tText\tIDE-KAT-Produkt-ID\r\n" +
            "PropertySet:\tProduktinformation – Zulassung\tI\tIfcElement\r\n" +
            "\tZulassungsnummer\tText\tPRI-ZUL-Zulassungsnummer\r\n" +
            "\tGültigkeit\tDate\tPRI-ZUL-Gültigkeit\r\n" +
            "\tAktualität\tBoolean\tPRI-ZUL-Aktualität\r\n" +
            "\tOrdner\tText\tPRI-ZUL-Ordner\r\n" +
            "\tlink\tURIReference\tPRI-ZUL-link\r\n" +
            "PropertySet:\tBauteilinformation\tI\tIfcElement\r\n" +
            "\tDicke\tLength\tBAU-GEO-Dicke\r\n" +
            "PropertySet:\tIDentifier\tI\tIfcMaterial\r\n" +
            "\tMaterial-ID\tText\tIDE-KAT-Material-ID\r\n" +
            "PropertySet:\tMaterial – Boden\tI\tIfcMaterial\r\n" +
            "\tKategorie\tText\tMAT-BOD-Kategorie\r\n", file.Text);
        Assert.Empty(file.Problems);
        Assert.Empty(file.Notes);
    }

    // The elements' blocks come first, then the materials', each in the list's order.
    [Fact]
    public void From_PutsTheElementsBlocksFirst()
    {
        IfcPsetFile file = Made(
            Row(7, "MAT", "BES", "Materialname", "[string]", "[-]", Material, "Material"),
            Row(8, "BAU", "GEO", "Dicke", "[double]", "[m]", Element, "Bauteilinformation"));

        Assert.Equal(new[]
        {
            "PropertySet:→Bauteilinformation→I→IfcElement", "→Dicke→Length→BAU-GEO-Dicke",
            "PropertySet:→Material→I→IfcMaterial", "→Materialname→Text→MAT-BES-Materialname",
        }, Body(file));
    }

    [Theory]
    [InlineData("[string]", "[-]", "Text")]
    [InlineData("[gpx]", "[-]", "Text")]
    [InlineData("[integer]", "[-]", "Integer")]
    [InlineData("[double]", "[m]", "Length")]
    [InlineData("[double]", "[mm]", "Length")]
    [InlineData("[double]", "[cm]", "Length")]
    [InlineData("[double]", "[-]", "Real")]
    [InlineData("[double]", "", "Real")]
    [InlineData("[boolean]", "[-]", "Boolean")]
    [InlineData("[url]", "[-]", "URIReference")]
    [InlineData("[date]", "[-]", "Date")]
    [InlineData("[Date]", "", "Date")]
    // The IFC session's table (MH-PSETS.md, its reply of 2026-12-19).
    [InlineData("[double]", "[m²]", "Area")]
    [InlineData("[double]", "[m2]", "Area")]
    [InlineData("[double]", "[m³]", "Volume")]
    [InlineData("[double]", "[m3]", "Volume")]
    [InlineData("[double]", "[°]", "PlaneAngle")]
    [InlineData("[double]", "[grad]", "PlaneAngle")]
    [InlineData("[double]", "[N]", "Force")]
    [InlineData("[double]", "[kN]", "Force")]
    [InlineData("[double]", "[kg]", "Mass")]
    [InlineData("[double]", "[t]", "Mass")]
    public void From_GivesEachDataTypeItsIfcType(string type, string unit, string ifcType)
    {
        IfcPsetFile file = Made(Row(7, "BAU", "SPE", "Wert", type, unit, Element, "Bauteilinformation"));

        Assert.Equal("→Wert→" + ifcType + "→BAU-SPE-Wert", Body(file)[1]);
    }

    // Another unit would need its own IFC type, and the table has none yet: until both sides add it, it's listed.
    [Theory]
    [InlineData("[m/s]")]
    [InlineData("[kW]")]
    [InlineData("[%]")]
    public void From_LeavesOutANumber_InAUnitTheIfcHasNoTypeFor(string unit)
    {
        IfcPsetFile file = Made(
            Row(7, "BAU", "GEO", "Wert", "[double]", unit, Element, "Bauteilinformation"),
            Row(8, "BAU", "GEO", "Dicke", "[double]", "[m]", Element, "Bauteilinformation"));

        Assert.Equal(new[] { "PropertySet:→Bauteilinformation→I→IfcElement", "→Dicke→Length→BAU-GEO-Dicke" }, Body(file));
        string problem = Assert.Single(file.Problems);
        Assert.StartsWith("Parameterliste, row 7 (Nr 1): \"BAU-GEO-Wert\" isn't in the IFC: ", problem);
        Assert.Contains(unit, problem);
    }

    // A row whose Datentyp is one of Revit's data types (P8): by what the type holds, a measure by its Einheit as a [double]'s.
    [Theory]
    [InlineData("Text", "[-]", "", "Text")]
    [InlineData("Mehrzeiliger Text", "[-]", "", "Text")]
    [InlineData("URL", "[-]", "", "URIReference")]
    [InlineData("Ganzzahl", "[-]", "", "Integer")]
    [InlineData("Yes/No", "[-]", "", "Boolean")]
    [InlineData("Zahl", "[-]", "", "Real")]
    [InlineData("Länge", "[m]", "", "Length")]
    [InlineData("Length", "[mm]", "Common", "Length")]
    [InlineData("Fläche", "[m²]", "", "Area")]
    [InlineData("Winkel", "[°]", "", "PlaneAngle")]
    [InlineData("Winkel", "[grad]", "", "PlaneAngle")]
    [InlineData("Last", "[kN]", "Tragwerk", "Force")]
    [InlineData("Stabdurchmesser", "[mm]", "Tragwerk", "Length")]
    [InlineData("Pipe Size", "[mm]", "Piping", "Length")]
    // Made as Allgemein / Text, as Revit hasn't it.
    [InlineData("Zeichenkette", "[-]", "", "Text")]
    [InlineData("Stabdurchmesser", "[mm]", "", "Text")]
    public void From_GivesRevitsDataTypes_TheirIfcType(string dataType, string unit, string discipline, string ifcType)
    {
        ParameterListResult list = ListOf(null, Typed(Row(7, "BAU", "SPE", "Wert", dataType, unit, Element, "Bauteilinformation"), discipline));

        IfcPsetFile file = IfcPsetFile.From(list, Writer, Written, Workbook, Saved, ListedTypes.Of(list, () => RevitTypesAsShown.German));

        Assert.Equal("→Wert→" + ifcType + "→BAU-SPE-Wert", Body(file)[1]);
        Assert.Empty(file.Problems);
    }

    [Fact]
    public void From_LeavesOutOneOfRevitsMeasures_InAUnitTheIfcHasNoTypeFor()
    {
        ParameterListResult list = ListOf(null,
            Typed(Row(7, "BAU", "SPE", "Leistung", "Scheinleistung", "[kVA]", Element, "Bauteilinformation"), "Elektro"));

        IfcPsetFile file = IfcPsetFile.From(list, Writer, Written, Workbook, Saved, ListedTypes.Of(list, () => RevitTypesAsShown.German));

        Assert.Empty(Body(file));
        Assert.Contains("the IFC export has no type for Scheinleistung in [kVA]", Assert.Single(file.Problems));
    }

    // Made with its type, but the import writes no values: nothing to give the IFC, and a Länge in [kg] or a Last in [t] would go
    // there as a mass.
    [Theory]
    [InlineData("Länge", "[kg]", "")]
    [InlineData("Last", "[t]", "Tragwerk")]
    [InlineData("Länge", "", "")]
    [InlineData("Apparent Power", "[-]", "Electrical")]
    public void From_LeavesOutOneOfRevitsMeasures_WhoseEinheitRevitHasntForIt(string dataType, string unit, string discipline)
    {
        ParameterListResult list = ListOf(null, Typed(Row(7, "BAU", "SPE", "Wert", dataType, unit, Element, "Bauteilinformation"), discipline));

        IfcPsetFile file = IfcPsetFile.From(list, Writer, Written, Workbook, Saved, ListedTypes.Of(list, () => RevitTypesAsShown.German));

        Assert.Empty(Body(file));
        string problem = Assert.Single(file.Problems);
        Assert.Equal("Parameterliste, row 7 (Nr 1): \"BAU-SPE-Wert\" isn't in the IFC: it has no Einheit that Revit has for " + dataType + ".",
            problem);
    }

    // The row with a Disziplin, as the list reads it.
    private static ParameterListRow Typed(ParameterListRow row, string discipline) =>
        new(row.SheetRow, row.Number, row.PsetId, row.ParameterSet, row.GroupId, row.Group, row.Name, row.Category, row.SheetRevitName,
            row.DataType, row.Unit, row.Pset, discipline);

    // An empty Pset keeps a parameter out of the IFC, as meant (MH-PSETS.md, section 6): a note, not a problem.
    [Fact]
    public void From_LeavesOutAParameterWithoutAPset_InANote()
    {
        IfcPsetFile file = Made(
            Row(7, "IDE", "DAR", "Darstellung-ID", "[string]", "[-]", Element, ""),
            Row(8, "BAU", "GEO", "Dicke", "[double]", "[m]", Element, "Bauteilinformation"));

        Assert.Equal(new[] { "PropertySet:→Bauteilinformation→I→IfcElement", "→Dicke→Length→BAU-GEO-Dicke" }, Body(file));
        Assert.Empty(file.Problems);
        string note = Assert.Single(file.Notes);
        Assert.Contains("1 parameter(s) have no Pset", note);
        Assert.Contains("IDE-DAR-Darstellung-ID", note);
    }

    // Decision 6: in a Pset a name once. Until the manager's split, today's Produktinformation has Ordner from three groups.
    [Fact]
    public void From_LeavesOutANameItsPsetHasAlready_InAnyCase()
    {
        IfcPsetFile file = Made(
            Row(7, "PRI", "DAT", "Ordner", "[string]", "[-]", Element, "Produktinformation"),
            Row(8, "PRI", "BIM", "ordner", "[string]", "[-]", Element, "Produktinformation"),
            Row(9, "PRI", "BIM", "link", "[url]", "[-]", Element, "Produktinformation"));

        Assert.Equal(new[]
        {
            "PropertySet:→Produktinformation→I→IfcElement", "→Ordner→Text→PRI-DAT-Ordner", "→link→URIReference→PRI-BIM-link",
        }, Body(file));
        Assert.Equal("Parameterliste, row 8 (Nr 2): \"PRI-BIM-ordner\" isn't in the IFC: the Pset \"Produktinformation\" for " +
            "elements has \"Ordner\" already (\"PRI-DAT-Ordner\", row 7 (Nr 1)).", Assert.Single(file.Problems));
    }

    // Each in its own Pset, or on the other side, a name may come again: the IFC session's own example has two IDentifier.
    [Fact]
    public void From_TakesANameAgain_InAnotherPsetOrOnTheOtherSide()
    {
        IfcPsetFile file = Made(
            Row(7, "PRI", "DAT", "Ordner", "[string]", "[-]", Element, "Produktinformation – Datenblatt"),
            Row(8, "PRI", "BIM", "Ordner", "[string]", "[-]", Element, "Produktinformation – BIM-Dateien"),
            Row(9, "MAT", "KAT", "Typ", "[string]", "[-]", Material, "Typen"),
            Row(10, "PRI", "BES", "Typ", "[string]", "[-]", Element, "Typen"));

        Assert.Empty(file.Problems);
        Assert.Equal(8, Body(file).Length);
    }

    [Theory]
    [InlineData("Pset_MHAllgemein")]
    [InlineData("pset_mhallgemein")]
    public void From_LeavesOutAPsetNamedLikeBuildingSmarts(string pset)
    {
        IfcPsetFile file = Made(
            Row(7, "BAU", "GEO", "Dicke", "[double]", "[m]", Element, pset),
            Row(8, "BAU", "SPE", "Beschreibung", "[string]", "[-]", Element, "Bauteilinformation"));

        Assert.Equal(new[] { "PropertySet:→Bauteilinformation→I→IfcElement", "→Beschreibung→Text→BAU-SPE-Beschreibung" }, Body(file));
        Assert.Contains("starts with Pset_", Assert.Single(file.Problems));
    }

    // The export's reader takes no block of that name from the file: the whole block would be lost there, unsaid here.
    [Theory]
    [InlineData("ProjectNavigation")]
    [InlineData("projectnavigation")]
    public void From_LeavesOutTheIfcExportsOwnPset(string pset)
    {
        IfcPsetFile file = Made(
            Row(7, "IDE", "NAV", "Ebene", "[string]", "[-]", Element, pset),
            Row(8, "BAU", "SPE", "Beschreibung", "[string]", "[-]", Element, "Bauteilinformation"));

        Assert.Equal(new[] { "PropertySet:→Bauteilinformation→I→IfcElement", "→Beschreibung→Text→BAU-SPE-Beschreibung" }, Body(file));
        Assert.Equal("Parameterliste, row 7 (Nr 1): \"IDE-NAV-Ebene\" isn't in the IFC: its Pset \"" + pset + "\" is the IFC " +
            "export's own.", Assert.Single(file.Problems));
    }

    // MH-PSETS.md, section 2: a row whose Kategorie names both goes in both blocks.
    [Fact]
    public void From_PutsAParameterForBothSides_InBothBlocks()
    {
        IfcPsetFile file = Made(Row(7, "IDE", "KAT", "Projekt-ID", "[string]", "[-]", "Allgemeines Modell; Material", "IDentifier"));

        Assert.Equal(new[]
        {
            "PropertySet:→IDentifier→I→IfcElement", "→Projekt-ID→Text→IDE-KAT-Projekt-ID",
            "PropertySet:→IDentifier→I→IfcMaterial", "→Projekt-ID→Text→IDE-KAT-Projekt-ID",
        }, Body(file));
    }

    // Revit finds a property set by its name in any case, so two such names are one Pset, the first one's spelling.
    [Fact]
    public void From_TakesPsetsOfOneNameInAnyCase_AsOne()
    {
        IfcPsetFile file = Made(
            Row(7, "IDE", "KAT", "Status_ID", "[integer]", "[-]", Element, "IDentifier"),
            Row(8, "IDE", "KAT", "Produkt-ID", "[string]", "[-]", Element, "Identifier"));

        Assert.Equal(new[]
        {
            "PropertySet:→IDentifier→I→IfcElement", "→Status_ID→Integer→IDE-KAT-Status_ID", "→Produkt-ID→Text→IDE-KAT-Produkt-ID",
        }, Body(file));
    }

    // Decision 15: Bauteil_ID, whatever the sheet's Revit column says, in its place in the sheet.
    [Fact]
    public void From_TakesBauteilId_WhenOnlyItsRevitColumnKeptItOutOfTheList()
    {
        ParameterListRow bauteilId = Row(7, "IDE", "KAT", "Bauteil_ID", "[string]", "[-]", Element, "IDentifier", "IDE-KAT-Bauteil_ID");

        IfcPsetFile file = MadeWith(bauteilId,
            Row(8, "IDE", "KAT", "Status_ID", "[integer]", "[-]", Element, "IDentifier"),
            Row(9, "BAU", "GEO", "Dicke", "[double]", "[m]", Element, "Bauteilinformation"));

        Assert.Equal(new[]
        {
            "PropertySet:→IDentifier→I→IfcElement", "→Bauteil_ID→Text→Bauteil_ID", "→Status_ID→Integer→IDE-KAT-Status_ID",
            "PropertySet:→Bauteilinformation→I→IfcElement", "→Dicke→Length→BAU-GEO-Dicke",
        }, Body(file));
        Assert.Empty(file.Problems);
    }

    [Fact]
    public void From_TakesBauteilIdOnce_WhenTheListHasIt()
    {
        ParameterListRow bauteilId = Row(7, "IDE", "KAT", "Bauteil_ID", "[string]", "[-]", Element, "IDentifier");

        IfcPsetFile file = MadeWith(bauteilId, bauteilId);

        Assert.Equal(new[] { "PropertySet:→IDentifier→I→IfcElement", "→Bauteil_ID→Text→Bauteil_ID" }, Body(file));
        Assert.Empty(file.Problems);
    }

    // By its Revit name, whichever row the list holds.
    [Fact]
    public void From_TakesBauteilIdOnce_WhenTheListHasARowOfItsName()
    {
        IfcPsetFile file = MadeWith(
            Row(7, "IDE", "KAT", "Bauteil_ID", "[string]", "[-]", Element, "IDentifier", "IDE-KAT-Bauteil_ID"),
            Row(8, "IDE", "KAT", "Bauteil_ID", "[string]", "[-]", Element, "IDentifier"));

        Assert.Equal(new[] { "PropertySet:→IDentifier→I→IfcElement", "→Bauteil_ID→Text→Bauteil_ID" }, Body(file));
        Assert.Empty(file.Problems);
    }

    // A tab or a line break would break the line. The Revit name gets a tab only through its Pset-ID or group ID.
    [Theory]
    [InlineData("BAU", "Dic\tke", "Bauteilinformation")]
    [InlineData("BAU", "Dic\nke", "Bauteilinformation")]
    [InlineData("BAU", "Dicke", "Bauteil\r\ninformation")]
    [InlineData("B\tAU", "Dicke", "Bauteilinformation")]
    public void From_LeavesOutWhatTheFileCantHold(string psetId, string name, string pset)
    {
        IfcPsetFile file = Made(Row(7, psetId, "GEO", name, "[double]", "[m]", Element, pset));

        Assert.Empty(Body(file));
        Assert.EndsWith("has a tab or a line break, which the file can't hold.", Assert.Single(file.Problems));
    }

    // The export's reader would take the line for a comment, or for a block of its own, and lose the parameter.
    [Theory]
    [InlineData("#Dicke")]
    [InlineData("PropertySet:Dicke")]
    [InlineData("propertyset: Dicke")]
    public void From_LeavesOutANameTheFileWouldReadAsANoteOrAPset(string name)
    {
        IfcPsetFile file = Made(Row(7, "BAU", "GEO", name, "[double]", "[m]", Element, "Bauteilinformation"));

        Assert.Empty(Body(file));
        Assert.EndsWith("its name starts with # or PropertySet:, so the file would read it as a note or a Pset.",
            Assert.Single(file.Problems));
    }

    [Fact]
    public void From_WritesOnlyTheHeader_WhenNoParameterHasAPset()
    {
        IfcPsetFile file = Made(Row(7, "BAU", "GEO", "Dicke", "[double]", "[m]", Element, ""));

        Assert.Equal(Header, file.Text);
    }

    [Fact]
    public void From_EndsEveryLineInCrLf()
    {
        IfcPsetFile file = Made(Row(7, "BAU", "GEO", "Dicke", "[double]", "[m]", Element, "Bauteilinformation"));

        Assert.EndsWith("\r\n", file.Text);
        Assert.Equal(file.Text.Split('\n').Length, file.Text.Split("\r\n").Length);
    }

    // The export's reader (MhPsetFileReader in the IFC session's code): its notes above the first block; a block line has four
    // fields, PropertySet:, a Pset that's neither buildingSMART's nor the export's own, I and a side; once per side and Pset in
    // any case; a property line three, none empty, with an IFC type, each name once in its block in any case.
    [Fact]
    public void From_WritesOnlyLinesTheExportsReaderTakes()
    {
        IfcPsetFile file = MadeWith(
            Row(7, "IDE", "KAT", "Bauteil_ID", "[string]", "[-]", Element, "IDentifier", "IDE-KAT-Bauteil_ID"),
            Row(8, "IDE", "KAT", "Status_ID", "[integer]", "[-]", Element, "IDentifier"),
            Row(9, "IDE", "KAT", "Projekt-ID", "[string]", "[-]", "Allgemeines Modell; Material", "IDentifier"),
            Row(10, "PRI", "DAT", "Ordner", "[string]", "[-]", Element, "Produktinformation"),
            Row(11, "PRI", "BIM", "ORDNER", "[string]", "[-]", Element, "produktinformation"),
            Row(12, "BAU", "GEO", "Fläche", "[double]", "[m²]", Element, "Bauteilinformation"),
            Row(13, "BAU", "GEO", "Dicke", "[double]", "[mm]", Element, "Bauteilinformation"),
            Row(14, "IDE", "NAV", "Ebene", "[string]", "[-]", Element, "ProjectNavigation"),
            Row(15, "PRI", "HER", "Hersteller", "[string]", "[-]", Element, "Pset_ManufacturerTypeInformation"),
            Row(16, "BAU", "SPE", "#Notiz", "[string]", "[-]", Element, "Bauteilinformation"),
            Row(17, "BAU", "SPE", "PropertySet:", "[string]", "[-]", Element, "Bauteilinformation"),
            Row(18, "BAU", "SPE", "Zeile\nzwei", "[string]", "[-]", Element, "Bauteil\tinformation"),
            Row(19, "MAT", "BOD", "Kategorie", "[string]", "[-]", Material, "Material – Boden"),
            Row(20, "IDE", "DAR", "Darstellung-ID", "[string]", "[-]", Element, ""));

        string[] types = { "Text", "Integer", "Length", "Real", "Boolean", "URIReference", "Date", "Area", "Volume", "PlaneAngle", "Force", "Mass" };
        var blocks = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int properties = 0;
        string[] lines = file.Text.Split("\r\n");
        Assert.Equal("", lines[^1]);
        foreach (string line in lines[..^1].Select(each => each.TrimStart(' ', '\t')))
        {
            string[] fields = line.Split('\t');
            if (line.StartsWith('#'))
            {
                Assert.Empty(blocks);
            }
            else if (line.StartsWith("PropertySet:", StringComparison.Ordinal))
            {
                Assert.Equal(4, fields.Length);
                Assert.Equal("PropertySet:", fields[0]);
                Assert.NotEmpty(fields[1]);
                Assert.False(fields[1].StartsWith("Pset_", StringComparison.OrdinalIgnoreCase), line);
                Assert.NotEqual("projectnavigation", fields[1].ToLowerInvariant());
                Assert.Equal("I", fields[2]);
                Assert.Contains(fields[3], new[] { "IfcElement", "IfcMaterial" });
                Assert.True(blocks.Add(fields[3] + "|" + fields[1]), "A block again: " + line);
                names.Clear();
            }
            else
            {
                Assert.NotEmpty(blocks);
                Assert.Equal(3, fields.Length);
                Assert.All(fields, field => Assert.NotEmpty(field));
                Assert.Contains(fields[1], types);
                Assert.True(names.Add(fields[0]), "A name again in its block: " + line);
                properties++;
            }
        }

        // Fläche in [m²] is an Area since the IFC session's table (2026-12-19).
        Assert.Equal(5, blocks.Count);
        Assert.Equal(8, properties);
        Assert.Equal(6, file.Problems.Count);
        Assert.Single(file.Notes);
    }

    [Fact]
    public void In_IsBesideTheAddinsSharedParameterFile() =>
        Assert.Equal(Path.Combine(Path.GetDirectoryName(OwnParameterFile.In(@"C:\Users\Someone\AppData\Local")), "MH IFC Psets.txt"),
            IfcPsetFile.In(@"C:\Users\Someone\AppData\Local"));

    [Fact]
    public void DefaultPath_IsInTheUsersLocalAppData() =>
        Assert.Equal(IfcPsetFile.In(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)), IfcPsetFile.DefaultPath);

    // MH-PSETS.md, section 2: UTF-8 with its mark.
    [Fact]
    public void Write_MakesIt_FolderAndAll_InUtf8WithItsMark()
    {
        string folder = Folder();
        try
        {
            string path = IfcPsetFile.In(folder);
            IfcPsetFile file = Made(Row(7, "PRI", "ZUL", "Gültigkeit", "[date]", "[-]", Element, "Produktinformation – Zulassung"));

            file.Write(path);

            byte[] bytes = File.ReadAllBytes(path);
            Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, bytes.Take(3).ToArray());
            Assert.Equal(file.Text, new UTF8Encoding(false).GetString(bytes, 3, bytes.Length - 3));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    // It takes the old one's place, and nothing is left beside it.
    [Fact]
    public void Write_ReplacesTheOneThere_LeavingNothingElse()
    {
        string folder = Folder();
        try
        {
            string path = IfcPsetFile.In(folder);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, "made before");
            IfcPsetFile file = Made(Row(7, "BAU", "GEO", "Dicke", "[double]", "[m]", Element, "Bauteilinformation"));

            file.Write(path);

            Assert.Equal(file.Text, File.ReadAllText(path, Encoding.UTF8));
            Assert.Equal(new[] { path }, Directory.GetFiles(Path.GetDirectoryName(path)));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    // As while the export reads it: the one there stays whole, and nothing is left beside it.
    [Fact]
    public void Write_LeavesTheOneThere_WhenItCantTakeItsPlace()
    {
        string folder = Folder();
        try
        {
            string path = MadeBefore(folder);
            IfcPsetFile file = Made(Dicke);

            Exception error;
            using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
                error = Record.Exception(() => file.Write(path));

            Assert.True(error is IOException || error is UnauthorizedAccessException, error?.ToString() ?? "No error.");
            Assert.Equal("made before", File.ReadAllText(path));
            Assert.Equal(new[] { path }, Directory.GetFiles(Path.GetDirectoryName(path)));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    // A broken or missing sheet gives no parameters: the export keeps its property sets, even with Bauteil_ID's row at hand.
    [Fact]
    public void WriteFor_LeavesTheFileAsItIs_WhenTheListGaveNoParameters()
    {
        string folder = Folder();
        try
        {
            string path = MadeBefore(folder);
            var problems = new List<string>();
            var notes = new List<string>();

            WriteFor(ListOf(Row(7, "IDE", "KAT", "Bauteil_ID", "[string]", "[-]", Element, "IDentifier", "IDE-KAT-Bauteil_ID")),
                path, problems, notes);

            Assert.Equal("made before", File.ReadAllText(path));
            Assert.Empty(problems);
            Assert.Equal("The IFC property set file " + path + " stays as it was: the Parameterliste gave no parameters.",
                Assert.Single(notes));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    [Fact]
    public void WriteFor_WritesTheFile_AndAddsWhatItLeftOut()
    {
        string folder = Folder();
        try
        {
            string path = MadeBefore(folder);
            ParameterListResult list = ListOf(null, Dicke,
                Row(8, "BAU", "GEO", "Geschwindigkeit", "[double]", "[m/s]", Element, "Bauteilinformation"),
                Row(9, "IDE", "DAR", "Darstellung-ID", "[string]", "[-]", Element, ""));
            var problems = new List<string> { "From the load." };
            var notes = new List<string>();

            WriteFor(list, path, problems, notes);

            IfcPsetFile made = IfcPsetFile.From(list, Writer, Written, Workbook, Saved);
            Assert.Equal(made.Text, File.ReadAllText(path, Encoding.UTF8));
            Assert.Equal(new[] { "From the load." }.Concat(made.Problems), problems);
            Assert.Equal(made.Notes.Concat(new[] { "IFC property sets written to " + path + "." }), notes);
            Assert.Single(made.Problems);
            Assert.Single(made.Notes);
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    [Fact]
    public void WriteFor_SaysSo_WhenTheFileCantBeWritten()
    {
        string folder = Folder();
        try
        {
            string path = MadeBefore(folder);
            var problems = new List<string>();
            var notes = new List<string>();

            using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
                WriteFor(ListOf(null, Dicke), path, problems, notes);

            Assert.Equal("made before", File.ReadAllText(path));
            Assert.StartsWith("The IFC property set file " + path + " couldn't be written, so the IFC export still has the one " +
                "before: ", Assert.Single(problems));
            Assert.Empty(notes);
            Assert.Equal(new[] { path }, Directory.GetFiles(Path.GetDirectoryName(path)));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    // Windows may give no %LOCALAPPDATA%: the file isn't put wherever the current folder is.
    [Fact]
    public void WriteFor_SaysSo_WhenThePathHasNoFolder()
    {
        string path = IfcPsetFile.In(string.Empty);
        var problems = new List<string>();
        var notes = new List<string>();

        WriteFor(ListOf(null, Dicke), path, problems, notes);

        Assert.False(File.Exists(path));
        Assert.Equal("The IFC property set file " + path + " couldn't be written, so the IFC export still has the one before: " +
            "it has no folder, as Windows gave no %LOCALAPPDATA%.", Assert.Single(problems));
        Assert.Empty(notes);
    }

    private static string Folder() => Path.Combine(Path.GetTempPath(), "MH.RevitTools.Tests." + Guid.NewGuid().ToString("N"));

    // The file at its place in the folder, with "made before" in it.
    private static string MadeBefore(string folder)
    {
        string path = IfcPsetFile.In(folder);
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllText(path, "made before");
        return path;
    }
}
