using MH.RevitTools.Database.Parameters;

namespace MH.RevitTools.Database.Tests.Parameters;

/// <summary>
/// Whether a family's formula names an old parameter, so Delete old parameters renames it instead of removing it (the guard;
/// Yehia, 2026-12-06: "the guard should instead simply rename the family parameter and retain the value").
/// </summary>
public sealed class FormulaTextTests
{
    [Theory]
    [InlineData("Länge * 2", "Länge")]
    [InlineData("if(Länge > 1000 mm, 1, 2)", "Länge")]
    [InlineData("(Breite+Länge)/2", "Länge")]
    [InlineData("Länge", " Länge ")]
    [InlineData("size_lookup(Tabelle, \"Höhe\", 100 mm, Typ)", "Typ")]
    [InlineData("Dicke (Geometrie) * 2", "Dicke (Geometrie)")]
    [InlineData("Typ_A + Typ", "Typ")]
    public void Mentions_FindsAWholeName(string formula, string name) => Assert.True(FormulaText.Mentions(formula, name));

    // In doubt it counts: keeping one too many does no harm.
    [Theory]
    [InlineData("Länge Gesamt - 10 mm", "Länge")]
    [InlineData("if(x, \"Länge\", \"Breite\")", "Länge")]
    [InlineData("länge * 2", "Länge")]
    public void Mentions_CountsWhatMightBeIt(string formula, string name) => Assert.True(FormulaText.Mentions(formula, name));

    [Theory]
    [InlineData("Typ_A * 2", "Typ")]
    [InlineData("BauTyp + 1", "Typ")]
    [InlineData("Typ2 + 1", "Typ")]
    [InlineData("Längen * 2", "Länge")]
    [InlineData("", "Länge")]
    [InlineData(null, "Länge")]
    [InlineData("Länge * 2", "")]
    [InlineData("Länge * 2", null)]
    public void Mentions_SkipsPartsOfOtherNames_AndNothing(string formula, string name) =>
        Assert.False(FormulaText.Mentions(formula, name));

    [Fact]
    public void Mentions_ReadsAnUmlaut_WhicheverWayItsWritten()
    {
        const string Decomposed = "Länge";

        Assert.True(FormulaText.Mentions(Decomposed + " * 2", "Länge"));
        Assert.True(FormulaText.Mentions("Länge * 2", Decomposed));
    }
}
