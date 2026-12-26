using System;
using System.Collections.Generic;
using Revit.Addin._2027.Services.Planungsdatenbank;

namespace MH.RevitTools.Database.Tests.ExcelImport;

/// <summary>
/// The names Hide Elements (Show by ID) and the Einbauteile table read: the prefixed one first, then the plain one an older model
/// has (PARAMETER_PREFIXES.md, step P2b, "Names written into the code"); and the key the table tells an element by, its
/// Bauteil_ID, else its Bauteilnummer (step P2d), where Hide Elements reads the Bauteil_ID alone.
/// </summary>
public sealed class PrefixedNamesTests
{
    // The rows of the Parameterliste they're read as. Typ, Beschreibung and Norm are the product's: no data sheet has BAU-SPE-Typ
    // or BAU-SPE-Norm.
    [Theory]
    [InlineData("Bauteilnummer", "BAU-KAT-Bauteilnummer")]
    [InlineData("Bauteilgruppe", "BAU-KAT-Bauteilgruppe")]
    [InlineData("Bauteil", "BAU-KAT-Bauteil")]
    [InlineData("Teilelement", "BAU-KAT-Teilelement")]
    [InlineData("Ort", "BAU-ORT-Ort")]
    [InlineData("Typ", "PRI-BES-Typ")]
    [InlineData("Beschreibung", "PRI-BES-Beschreibung")]
    [InlineData("Norm", "PRI-BES-Produktnorm")]
    public void Of_GivesThePrefixedName_ThenThePlainOne(string plain, string prefixed) =>
        Assert.Equal(new[] { prefixed, plain }, PrefixedNames.Of(plain));

    // Material is no parameter of the list (the schedule reads whatever the family calls Material), and a prefixed name is
    // read as it is.
    [Theory]
    [InlineData("Material")]
    [InlineData("BAU-KAT-Bauteilnummer")]
    public void Of_ReadsAnotherName_AsItIs(string name) => Assert.Equal(new[] { name }, PrefixedNames.Of(name));

    // No prefix (decision 15); a modeller may have typed it with a hyphen, as the import also takes it (ElementKey).
    [Theory]
    [InlineData("Bauteil_ID")]
    [InlineData("Bauteil-ID")]
    [InlineData("bauteil_id")]
    [InlineData(" Bauteil-ID ")]
    public void Of_ReadsTheBauteilId_AsTypedEitherWay(string name) =>
        Assert.Equal(new[] { "Bauteil_ID", "Bauteil-ID" }, PrefixedNames.Of(name));

    [Fact]
    public void Of_KnowsTheName_InAnyCase() =>
        Assert.Equal(new[] { "BAU-KAT-Bauteilnummer", "bauteilnummer" }, PrefixedNames.Of("bauteilnummer"));

    // A schedule's column or a template without a name: nothing is looked up, so Revit never gets a null name.
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void WithoutAName_NothingIsRead(string name)
    {
        var asked = new List<string>();

        Assert.Empty(PrefixedNames.Of(name));
        Assert.Null(PrefixedNames.FirstValue(name, candidate => { asked.Add(candidate); return "x"; }));
        Assert.Null(PrefixedNames.First(name, candidate => { asked.Add(candidate); return new object(); }));
        Assert.Empty(asked);
    }

    [Fact]
    public void FirstValue_TakesThePrefixedOne_WhenItHasAValue() =>
        Assert.Equal("1101", PrefixedNames.FirstValue("Bauteilnummer", ValuesOf(("BAU-KAT-Bauteilnummer", "1101"), ("Bauteilnummer", "999"))));

    // A model the import hasn't converted yet has the plain one only; one where the new parameter is still empty, both.
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void FirstValue_TakesThePlainOne_WhenThePrefixedOneGivesNothing(string prefixedValue) =>
        Assert.Equal("999", PrefixedNames.FirstValue("Bauteilnummer", ValuesOf(("BAU-KAT-Bauteilnummer", prefixedValue), ("Bauteilnummer", "999"))));

    [Fact]
    public void FirstValue_IsNull_WhenNeitherGivesAValue() =>
        Assert.Null(PrefixedNames.FirstValue("Bauteilnummer", ValuesOf(("BAU-KAT-Bauteilnummer", ""), ("Teilelement", "links"))));

    [Fact]
    public void FirstValue_ReadsAnotherName_Once()
    {
        var asked = new List<string>();
        string value = PrefixedNames.FirstValue("Material", name => { asked.Add(name); return "Beton"; });

        Assert.Equal("Beton", value);
        Assert.Equal(new[] { "Material" }, asked);
    }

    [Fact]
    public void First_FindsThePrefixedOne_BeforeThePlainOne()
    {
        var found = new object();
        var asked = new List<string>();
        object first = PrefixedNames.First("Ort", name => { asked.Add(name); return name == "BAU-ORT-Ort" ? found : new object(); });

        Assert.Same(found, first);
        Assert.Equal(new[] { "BAU-ORT-Ort" }, asked);
    }

    [Fact]
    public void First_FindsThePlainOne_WhenThereIsNoPrefixedOne()
    {
        var found = new object();
        Assert.Same(found, PrefixedNames.First("Bauteil", name => name == "Bauteil" ? found : null));
    }

    [Fact]
    public void First_IsNull_WhenNothingIsFound() => Assert.Null(PrefixedNames.First<object>("Bauteil", name => null));

    // Hide Elements by Bauteil_ID: the Bauteil_ID alone, as typed either way, never the Bauteilnummer (Yehia, 2026-12-04: "If not
    // then always use Bauteil_ID").
    [Fact]
    public void FirstValue_OfTheBauteilId_TakesItTypedWithAHyphen() =>
        Assert.Equal("BT-1101-01", PrefixedNames.FirstValue("Bauteil_ID", ValuesOf(("Bauteil-ID", "BT-1101-01"), ("BAU-KAT-Bauteilnummer", "1101"))));

    [Fact]
    public void FirstValue_OfTheBauteilId_NeverTakesTheBauteilnummer() =>
        Assert.Null(PrefixedNames.FirstValue("Bauteil_ID", ValuesOf(("Bauteil_ID", " "), ("BAU-KAT-Bauteilnummer", "1101"), ("Bauteilnummer", "1101"))));

    // BT-1101-01, the workbook's first row: its Bauteil_ID is the key, whatever its Bauteilnummer.
    [Fact]
    public void KeyOf_IsTheBauteilId() =>
        Assert.Equal("BT-1101-01", PrefixedNames.KeyOf(ValuesOf(("Bauteil_ID", "BT-1101-01"), ("BAU-KAT-Bauteilnummer", "1101"))));

    [Fact]
    public void KeyOf_IsTheBauteilId_TypedWithAHyphen() =>
        Assert.Equal("BT-1101-01", PrefixedNames.KeyOf(ValuesOf(("Bauteil-ID", "BT-1101-01"), ("BAU-KAT-Bauteilnummer", "1101"))));

    // A model set up from the Material-Bauteilliste has no Bauteil_ID: its Bauteilnummer, the plain one, or a converted model's.
    [Theory]
    [InlineData("Bauteilnummer")]
    [InlineData("BAU-KAT-Bauteilnummer")]
    public void KeyOf_IsTheBauteilnummer_WithoutABauteilId(string name) =>
        Assert.Equal("1101", PrefixedNames.KeyOf(ValuesOf(("Bauteil_ID", " "), (name, "1101"))));

    [Fact]
    public void KeyOf_IsTrimmed() => Assert.Equal("BT-1101-01", PrefixedNames.KeyOf(ValuesOf(("Bauteil_ID", " BT-1101-01 "))));

    [Fact]
    public void KeyOf_IsNull_WithNeither() => Assert.Null(PrefixedNames.KeyOf(ValuesOf(("Bauteil", "Bodenplatte"))));

    [Fact]
    public void KeyOf_NeedsAWayToRead() => Assert.Throws<ArgumentNullException>(() => PrefixedNames.KeyOf(null));

    private static Func<string, string> ValuesOf(params (string Name, string Value)[] values)
    {
        var byName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, value) in values) byName[name] = value;
        return name => byName.TryGetValue(name, out string value) ? value : null;
    }
}
