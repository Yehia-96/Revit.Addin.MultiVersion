using Revit.Addin._2027.Services.Planungsdatenbank;

namespace MH.RevitTools.Database.Tests.ExcelImport;

/// <summary>Which of the Parameterliste's parameters a column of the Objektdatenbank or the Materialdatenbank holds values for.</summary>
public sealed class SheetColumnsTests
{
    private static ParameterListRow Listed(string psetId, string groupId, string name, string category) =>
        new ParameterListRow(7, "1", psetId, "", groupId, "", name, category, ParameterList.RevitName(psetId, groupId, name), "[string]", "[-]", "");

    private static readonly ParameterListResult List = new ParameterListResult(
        new[]
        {
            Listed("BAU", "GEO", "Dicke", "Allgemeines Modell"),
            Listed("MAT", "KUN", "Kategorie", "Material"),
            Listed("MAT", "BOD", "Kategorie", "Material"),
        },
        new string[0], new string[0]);

    [Fact]
    public void Listed_IsTheParameter_TheColumnsRowsName()
    {
        ParameterListRow dicke = SheetColumns.Listed("Objektdatenbank", "Dicke", "BAU", "GEO", List, out string problem);

        Assert.Null(problem);
        Assert.Equal("BAU-GEO-Dicke", dicke.RevitName);
    }

    // The Materialdatenbank has Kategorie twice, told apart by their groups.
    [Theory]
    [InlineData("KUN", "MAT-KUN-Kategorie")]
    [InlineData("BOD", "MAT-BOD-Kategorie")]
    public void Listed_TellsRepeatedHeadersApart(string groupId, string revitName) =>
        Assert.Equal(revitName, SheetColumns.Listed("Materialdatenbank", "Kategorie", "MAT", groupId, List, out _).RevitName);

    // The list's spelling is the one the GUID is made from.
    [Fact]
    public void Listed_FindsTheName_InAnyCase_WithTheListsSpelling() =>
        Assert.Equal("BAU-GEO-Dicke", SheetColumns.Listed("Objektdatenbank", "dicke", "bau", "geo", List, out _).RevitName);

    [Theory]
    [InlineData("", "GEO")]
    [InlineData("BAU", " ")]
    public void Listed_LeavesOutAColumn_WithoutItsPrefixes(string psetId, string groupId)
    {
        Assert.Null(SheetColumns.Listed("Objektdatenbank", "Dicke", psetId, groupId, List, out string problem));
        Assert.Contains("Objektdatenbank", problem);
        Assert.Contains("\"Dicke\"", problem);
        Assert.Contains("Pset-ID or Parametergruppen-ID", problem);
    }

    [Fact]
    public void Listed_LeavesOutAColumn_TheListHasnt()
    {
        Assert.Null(SheetColumns.Listed("Objektdatenbank", "Neigung", "BAU", "GEO", List, out string problem));
        Assert.Contains("\"BAU-GEO-Neigung\"", problem);
        Assert.Contains("Parameterliste", problem);
    }

    [Fact]
    public void Named_IsNull_ForANameTheListHasnt() => Assert.Null(List.Named("BAU-GEO-Neigung"));
}
