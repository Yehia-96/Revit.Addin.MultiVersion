using System.Linq;
using Revit.Addin._2027.Services.Planungsdatenbank;

namespace MH.RevitTools.Database.Tests.ExcelImport;

/// <summary>The names 5.3.x gave a sheet's columns, which converting a model finds its old parameters by.</summary>
public sealed class PreviousNamesTests
{
    private static PreviousNames.Column Column(string header, string set, string group, bool isIdentity = false) =>
        new PreviousNames.Column(header, set, group, isIdentity);

    [Fact]
    public void AHeaderTheSheetHasOnce_KeepsItsName() =>
        Assert.Equal(new[] { "Dicke", "Breite" },
            PreviousNames.Of(new[] { Column("Dicke", "Bauteilinformation", "Geometrie"), Column("Breite", "Bauteilinformation", "Geometrie") }));

    // Today's Objektdatenbank has Beschreibung in two Parametersets. A repeat is told in any case, and each keeps its own.
    [Fact]
    public void AHeaderTheSheetHasTwice_HasItsParametersetInBrackets() =>
        Assert.Equal(new[] { "Beschreibung (Bauteilinformation)", "beschreibung (Produktinformation)" },
            PreviousNames.Of(new[]
            {
                Column("Beschreibung", "Bauteilinformation", "Spezifisch"),
                Column("beschreibung", "Produktinformation", "Beschreibung"),
            }));

    // Today's Materialdatenbank has Kategorie twice in the set Material: the second took its group as well.
    [Fact]
    public void TheSecondOfOneSet_HasItsGroupToo() =>
        Assert.Equal(new[] { "Kategorie (Material)", "Kategorie (Material / Boden)" },
            PreviousNames.Of(new[] { Column("Kategorie", "Material", "Kunststoff"), Column("Kategorie", "Material", "Boden") }));

    // 5.3.x skipped a third that was still taken.
    [Fact]
    public void OneStillTaken_HasNone() =>
        Assert.Equal(new[] { "Kategorie (Material)", "Kategorie (Material / Boden)", null },
            PreviousNames.Of(new[]
            {
                Column("Kategorie", "Material", "Kunststoff"),
                Column("Kategorie", "Material", "Boden"),
                Column("Kategorie", "Material", "Boden"),
            }));

    // Material-ID is the Materialdatenbank's key, not a parameter; it still counted for the repeats.
    [Fact]
    public void AnIdentityColumn_HasNone_ButCountsForTheRepeats() =>
        Assert.Equal(new[] { null, "Material-ID (Material)" },
            PreviousNames.Of(new[] { Column("Material-ID", "IDentifier", "Kategorisierung", isIdentity: true), Column("Material-ID", "Material", "Kategorisierung") }));

    [Fact]
    public void WithoutAParameterset_TheHeaderStaysAsItIs() =>
        Assert.Equal(new[] { "Ort", "Ort (Adresse)" },
            PreviousNames.Of(new[] { Column("Ort", "", "Ort"), Column("Ort", "Adresse", "Ort") }));

    [Fact]
    public void Of_KeepsTheColumnsOrder() =>
        Assert.Equal(3, PreviousNames.Of(new[] { Column("A", "", ""), Column("B", "", ""), Column("C", "", "") }).Count(name => name != null));
}
