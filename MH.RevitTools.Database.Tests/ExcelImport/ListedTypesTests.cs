using System;
using Revit.Addin._2027.Services.Planungsdatenbank;

namespace MH.RevitTools.Database.Tests.ExcelImport;

/// <summary>
/// The Revit data types the Parameterliste's Datentyp names (PARAMETER_PREFIXES.md, P8): each chosen once for both sheets, one
/// that can't be made as Allgemein / Text (Yehia, 2026-12-19), the list's own, as [double], left to their Einheit as before, and
/// Revit's types read only when a row names one.
/// </summary>
public sealed class ListedTypesTests
{
    private static ParameterListRow Row(string name, string dataType, string unit, string discipline = "") =>
        new(8, "100", "BAU", "Bauteilinformation", "GEO", "Geometrie", name, "Allgemeines Modell",
            ParameterList.RevitName("BAU", "GEO", name), dataType, unit, "Bauteilinformation", discipline);

    private static ParameterListResult List(params ParameterListRow[] rows) =>
        new(rows, Array.Empty<string>(), Array.Empty<string>());

    private static RevitTypeCatalog NotRead() => throw new InvalidOperationException("Revit's types were read.");

    // A colleague's workbook with the list's own data types only: nothing changes, and Revit isn't asked.
    [Fact]
    public void Of_AListOfItsOwnDataTypes_LeavesEveryTypeToDatentypAndEinheit()
    {
        ListedTypes types = ListedTypes.Of(List(Row("Dicke", "[double]", "[m]"), Row("Nummer", "[integer]", "[-]", "Allgemein")), NotRead);

        Assert.Same(ListedTypes.None, types);
        Assert.Equal(0, types.Found);
        Assert.Equal(0, types.AsText);
        Assert.Empty(types.Problems);
        Assert.Null(types.For("BAU-GEO-Dicke"));
        Assert.Null(types.For("BAU-GEO-Nummer"));
    }

    [Fact]
    public void Of_ReadsNoTypes_ForNoList()
    {
        Assert.Same(ListedTypes.None, ListedTypes.Of(null, NotRead));
    }

    [Fact]
    public void Of_ChoosesEachNamedType_OnceForBothSheets_AndLeavesTheRestToDatentypAndEinheit()
    {
        int reads = 0;
        ListedTypes types = ListedTypes.Of(
            List(Row("Dicke", "Länge", "[m]"), Row("Beschreibung", "[string]", "[-]"), Row("Breite", "Length", "[m]", "Common")),
            () =>
            {
                reads++;
                return RevitTypesAsShown.German;
            });

        Assert.Equal(1, reads);
        Assert.Equal(2, types.Found);
        Assert.Equal(0, types.AsText);
        Assert.Empty(types.Problems);
        Assert.Equal(RevitTypesAsShown.Length, types.For("BAU-GEO-Dicke").Type.TypeId);
        Assert.Equal(RevitTypesAsShown.Length, types.For("bau-geo-breite").Type.TypeId);
        Assert.Null(types.For("BAU-GEO-Beschreibung"));
    }

    // Made, as text, rather than left out (Yehia, 2026-12-19); the problem says why, once.
    [Fact]
    public void Of_MakesAParameterWhoseTypeCantBeFound_AsText_AndSaysWhyOnce()
    {
        ListedTypes types = ListedTypes.Of(
            List(Row("Dicke", "Stabdurchmesser", "[mm]"), Row("Breite", "Länge", "[m]")),
            () => RevitTypesAsShown.German);

        Assert.Same(RevitTypeChoice.Text, types.For("BAU-GEO-Dicke"));
        Assert.Contains("\"Stabdurchmesser\"", Assert.Single(types.Problems));
        Assert.Equal(1, types.Found);
        Assert.Equal(1, types.AsText);
    }

    [Fact]
    public void Of_NamesADisziplinsTypes_OnceForAllItsRows()
    {
        ListedTypes types = ListedTypes.Of(
            List(Row("Dicke", "Zeichenkette", "[-]"), Row("Breite", "Zeichen", "[-]", "Common"), Row("Leistung", "Kraft", "[kN]", "Elektro")),
            () => RevitTypesAsShown.German);

        Assert.Collection(types.Problems,
            dicke => Assert.Contains("Revit's data types under Allgemein are: ", dicke),
            breite => Assert.EndsWith("so it's made as Allgemein / Text.", breite),
            leistung => Assert.Contains("Revit's data types under Elektro are: Scheinleistung.", leistung));
    }

    // Its type is there, so it's made with it; only its values wait for the Einheit, which the problem says.
    [Fact]
    public void Of_KeepsATypeWhoseValuesCantBeWritten_AndSaysWhy()
    {
        ListedTypes types = ListedTypes.Of(List(Row("Leistung", "Apparent Power", "[-]", "Electrical")), () => RevitTypesAsShown.German);

        Assert.Equal(RevitTypesAsShown.ApparentPower, types.For("BAU-GEO-Leistung").Type.TypeId);
        Assert.Null(types.For("BAU-GEO-Leistung").Unit);
        Assert.Equal(1, types.Found);
        Assert.Equal(0, types.AsText);
        // "As Scheinleistung": a model that has the parameter from before, as a whole number say, still gets its values.
        Assert.Contains("the parameter is made, but as Scheinleistung it gets no values.", Assert.Single(types.Problems));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Of_MakesEveryNamedType_AsText_WhenRevitCantGiveItsTypes(bool throws)
    {
        ListedTypes types = ListedTypes.Of(
            List(Row("Dicke", "Länge", "[m]"), Row("Breite", "Länge", "[m]"), Row("Beschreibung", "[string]", "[-]")),
            () => throws ? throw new InvalidOperationException("No API context.") : new RevitTypeCatalog(Array.Empty<RevitType>(), "Allgemein"));

        Assert.Equal(0, types.Found);
        Assert.Equal(2, types.AsText);
        Assert.Same(RevitTypeChoice.Text, types.For("BAU-GEO-Dicke"));
        Assert.Same(RevitTypeChoice.Text, types.For("BAU-GEO-Breite"));
        Assert.Null(types.For("BAU-GEO-Beschreibung"));
        string problem = Assert.Single(types.Problems);
        Assert.Contains("the 2 parameters whose Datentyp names one are made as Allgemein / Text.", problem);
        Assert.Contains(throws ? "No API context." : "Revit gave none", problem);
    }

    [Fact]
    public void Of_SaysOneParameter_WhenRevitCantGiveItsTypes()
    {
        ListedTypes types = ListedTypes.Of(List(Row("Dicke", "Länge", "[m]")), NotRead);

        Assert.Contains("the parameter whose Datentyp names one is made as Allgemein / Text.", Assert.Single(types.Problems));
    }
}
