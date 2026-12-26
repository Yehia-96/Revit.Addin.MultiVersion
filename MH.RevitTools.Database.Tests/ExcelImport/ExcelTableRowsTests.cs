using System;
using System.Collections.Generic;
using System.Linq;
using Revit.Addin._2027.Tables.Models;
using Revit.Addin._2027.Tables.Services;

namespace MH.RevitTools.Database.Tests.ExcelImport;

/// <summary>
/// The rows the Einbauteile table adds from the loaded workbook (PARAMETER_PREFIXES.md, steps P2b and P2d): each goes by its key,
/// a Planungsdatenbank's Bauteil_ID with prefixed names, or a Material-Bauteilliste's Bauteilnummer with plain ones.
/// </summary>
public sealed class ExcelTableRowsTests
{
    // As the Einbauteile template has them.
    private const string SortName = "Bauteil_ID";
    private const string GroupName = "Bauteilgruppe";

    private static readonly TableColumn[] Columns =
    {
        new TableColumn("Bauteil-ID", "Bauteil_ID", 25.0),
        new TableColumn("Bauteil, Teilelement", new[] { "Bauteil", "Teilelement" }, 49.6),
        new TableColumn("Typ", "Typ", 29.8),
        new TableColumn("Beschreibung", "Beschreibung", 120.6),
        new TableColumn("Material", "Material", 29.8),
        new TableColumn("Norm", "Norm", 25.0),
    };

    // BT-1101-01, the first row of that day's workbook (the one to go by, Yehia, 2026-12-04), as the reader keeps it: its "-" and
    // empty cells aren't there.
    private static Dictionary<string, string> Bodenplatte() => new(StringComparer.OrdinalIgnoreCase)
    {
        ["IDE-KAT-Bauteilkategorie_ID"] = "BT",
        ["BAU-KAT-Bauteilnummer"] = "1101",
        ["BAU-KAT-Bauteilunternummer"] = "1",
        ["BAU-KAT-Bauteilgruppe"] = "Konstruktion",
        ["BAU-KAT-Bauteil"] = "Bodenplatte",
        ["PRI-BES-Beschreibung"] = "bes",
    };

    // Made up for these tests: an Einbauteil with its product's values, of one Bauteilnummer and one of its Teilelemente.
    private static Dictionary<string, string> Rinne(string unternummer = "1", string teilelement = "links") => new(StringComparer.OrdinalIgnoreCase)
    {
        ["IDE-KAT-Bauteilkategorie_ID"] = "ET",
        ["BAU-KAT-Bauteilnummer"] = "2001",
        ["BAU-KAT-Bauteilunternummer"] = unternummer,
        ["BAU-KAT-Bauteilgruppe"] = "Entwässerung",
        ["BAU-KAT-Bauteil"] = "Schlitzrinne",
        ["BAU-KAT-Teilelement"] = teilelement,
        ["PRI-BES-Typ"] = "Multiline V100",
        ["PRI-BES-Beschreibung"] = "Rinne mit Stegrost",
        ["PRI-BES-Produktnorm"] = "DIN EN 1433",
    };

    [Fact]
    public void APlanungsdatenbankRow_GoesByItsBauteilId()
    {
        var rows = Rows();
        Add(rows, new[] { "BT-1101-01" }, Workbook(("BT-1101-01", Bodenplatte())));

        TableRow row = Assert.Single(Assert.Single(rows, section => section.Key == "Konstruktion").Value).Value;
        Assert.Equal("BT-1101-01", row.SortKey);
        Assert.Equal("BT-1101-01", row.Cells["Bauteil-ID"]);
        Assert.Equal("Bodenplatte", row.Cells["Bauteil, Teilelement"]);
        Assert.Equal("bes", row.Cells["Beschreibung"]);
        Assert.Equal(string.Empty, row.Cells["Typ"]);
        Assert.Equal(string.Empty, row.Cells["Material"]);
        Assert.Equal(string.Empty, row.Cells["Norm"]);
    }

    [Fact]
    public void TheProductsValues_AreReadByTheirPrefixedNames()
    {
        var rows = Rows();
        Add(rows, new[] { "ET-2001-01" }, Workbook(("ET-2001-01", Rinne())));

        TableRow row = rows["Entwässerung"]["ET-2001-01"];
        Assert.Equal("Schlitzrinne, links", row.Cells["Bauteil, Teilelement"]);
        Assert.Equal("Multiline V100", row.Cells["Typ"]);
        Assert.Equal("Rinne mit Stegrost", row.Cells["Beschreibung"]);
        Assert.Equal("DIN EN 1433", row.Cells["Norm"]);
    }

    // Two Teilelemente of one Bauteilnummer are two rows. Before P2d the table had a row per Bauteilnummer, so the second was missing.
    [Fact]
    public void TwoTeilelementeOfOneBauteilnummer_GiveTwoRows()
    {
        var rows = Rows();
        Add(rows, new[] { "ET-2001-01", "ET-2001-02" },
            Workbook(("ET-2001-01", Rinne()), ("ET-2001-02", Rinne("2", "rechts"))));

        Assert.Equal(new[] { "ET-2001-01", "ET-2001-02" }, rows["Entwässerung"].Keys.OrderBy(key => key));
        Assert.Equal("Schlitzrinne, rechts", rows["Entwässerung"]["ET-2001-02"].Cells["Bauteil, Teilelement"]);
    }

    // As before P2b: keyed by its Bauteilnummer, which its values don't have; the key column shows it, as a model from that
    // workbook has no Bauteil_ID.
    [Fact]
    public void AMaterialBauteillisteRow_GoesByItsKey_WithThePlainValues()
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Bauteilgruppe"] = "Fugen", ["Bauteil"] = "Fugenband", ["Typ"] = "FA 240", ["Beschreibung"] = "innen", ["Norm"] = "DIN 18197",
        };
        var rows = Rows();
        Add(rows, new[] { " 1101 " }, Workbook(("1101", values)));

        TableRow row = rows["Fugen"]["1101"];
        Assert.Equal("1101", row.Cells["Bauteil-ID"]);
        Assert.Equal("Fugenband", row.Cells["Bauteil, Teilelement"]);
        Assert.Equal("FA 240", row.Cells["Typ"]);
        Assert.Equal("innen", row.Cells["Beschreibung"]);
        Assert.Equal("DIN 18197", row.Cells["Norm"]);
    }

    // A model on its way: the new parameter there but empty, the old one still with its value.
    [Fact]
    public void APlainValue_IsTaken_WhenThePrefixedOneIsEmpty()
    {
        Dictionary<string, string> values = Rinne();
        values["PRI-BES-Typ"] = " ";
        values["Typ"] = "V100 alt";
        var rows = Rows();
        Add(rows, new[] { "ET-2001-01" }, Workbook(("ET-2001-01", values)));

        Assert.Equal("V100 alt", rows["Entwässerung"]["ET-2001-01"].Cells["Typ"]);
    }

    // The model's row of that Bauteil_ID, in whichever section, wins.
    [Fact]
    public void TheModelsRow_Wins()
    {
        var modelled = new TableRow { SortKey = "BT-1101-01" };
        var rows = Rows();
        rows["Sonstiges"] = new Dictionary<string, TableRow>(StringComparer.OrdinalIgnoreCase) { ["BT-1101-01"] = modelled };

        Add(rows, new[] { "BT-1101-01" }, Workbook(("BT-1101-01", Bodenplatte())));

        Assert.Same(modelled, Assert.Single(Assert.Single(rows).Value).Value);
    }

    // What's left out are the model's keys, Bauteil_IDs as the Excel rows' are.
    [Fact]
    public void ABauteilIdLeftOut_StaysOut()
    {
        var rows = Rows();
        Add(rows, new[] { "BT-1101-01" }, Workbook(("BT-1101-01", Bodenplatte())), new[] { "bt-1101-01" });

        Assert.Empty(rows);
    }

    // Leaving out its Bauteilnummer doesn't leave out a Bauteil_ID.
    [Fact]
    public void ABauteilnummerLeftOut_DoesntLeaveOutItsBauteilIds()
    {
        var rows = Rows();
        Add(rows, new[] { "BT-1101-01" }, Workbook(("BT-1101-01", Bodenplatte())), new[] { "1101" });

        Assert.Single(rows["Konstruktion"]);
    }

    [Fact]
    public void AKeyPickedTwice_GivesOneRow()
    {
        var rows = Rows();
        Add(rows, new[] { "BT-1101-01", " BT-1101-01" }, Workbook(("BT-1101-01", Bodenplatte())));

        Assert.Single(rows["Konstruktion"]);
    }

    [Fact]
    public void ARowWithoutAGroup_GoesUnderOhneGruppe()
    {
        Dictionary<string, string> values = Bodenplatte();
        values.Remove("BAU-KAT-Bauteilgruppe");
        var rows = Rows();
        Add(rows, new[] { "BT-1101-01" }, Workbook(("BT-1101-01", values)));

        Assert.Equal(new[] { "(Ohne Gruppe)" }, rows.Keys);
    }

    [Fact]
    public void AKeyTheWorkbookDoesntHave_IsPassedOver()
    {
        var rows = Rows();
        Add(rows, new[] { "BT-9999-01", "", null }, Workbook(("BT-1101-01", Bodenplatte())));

        Assert.Empty(rows);
    }

    private static Dictionary<string, Dictionary<string, TableRow>> Rows() => new(StringComparer.OrdinalIgnoreCase);

    private static IReadOnlyDictionary<string, Dictionary<string, string>> Workbook(params (string Key, Dictionary<string, string> Values)[] rows) =>
        rows.ToDictionary(row => row.Key, row => row.Values, StringComparer.OrdinalIgnoreCase);

    private static void Add(Dictionary<string, Dictionary<string, TableRow>> rows, IEnumerable<string> keys,
        IReadOnlyDictionary<string, Dictionary<string, string>> workbook, IEnumerable<string> leftOut = null) =>
        ExcelTableRows.Add(rows, SortName, GroupName, Columns, keys, workbook,
            new HashSet<string>(leftOut ?? Enumerable.Empty<string>(), StringComparer.OrdinalIgnoreCase));
}
