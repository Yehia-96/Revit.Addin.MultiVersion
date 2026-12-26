using System;
using Revit.Addin._2027.Services.Planungsdatenbank;

namespace MH.RevitTools.Database.Tests.ExcelImport;

/// <summary>The GUID every tool makes from a parameter's Revit name: PARAMETER_PREFIXES.md, "GUIDs".</summary>
public sealed class ParameterGuidsTests
{
    // The ones every tool's tests check, Studio's too.
    [Theory]
    [InlineData("IDE-KAT-Bauteil_ID", "36bfd310-9565-5201-8be1-edfdd05656c6")]
    [InlineData("IDE-KAT-Status_ID", "64523a21-483e-5aab-b710-46fe26bfb9e9")]
    [InlineData("BAU-GEO-Dicke", "30e2099e-430f-5c4a-920f-5f4562347aab")]
    [InlineData("BAU-SPE-Betonstahl Güte", "baaa0722-9f61-5b58-bf03-0708792f1b0d")]
    [InlineData("PER-KAT-Straße", "e045fd33-0369-5a0c-b92f-8b2f12fba20d")]
    [InlineData("Bauteil_ID", "1efa5ed2-da86-565e-80b2-005624701028")]
    public void For_GivesTheAgreedGuid(string revitName, string guid) => Assert.Equal(guid, ParameterGuids.For(revitName).ToString());

    // The method itself, in the standard's namespace for DNS names: what Python's uuid5(NAMESPACE_DNS, "python.org") gives.
    [Fact]
    public void NameBased_IsVersion5OfTheStandard() =>
        Assert.Equal("886313e1-3b8a-5372-9b90-0c9aee199e5d",
            ParameterGuids.NameBased(new Guid("6ba7b810-9dad-11d1-80b4-00c04fd430c8"), "python.org").ToString());

    // Another namespace would give every parameter another GUID.
    [Fact]
    public void TheNamespace_IsMhs() => Assert.Equal("a1954e5b-cfc2-407e-8091-8d7479c4e753", ParameterGuids.Namespace.ToString());

    [Fact]
    public void For_LeavesOutSpacesAtEitherEnd() => Assert.Equal(ParameterGuids.For("BAU-GEO-Dicke"), ParameterGuids.For(" BAU-GEO-Dicke\t"));

    [Fact]
    public void For_KeepsTheCase() => Assert.NotEqual(ParameterGuids.For("BAU-GEO-Dicke"), ParameterGuids.For("BAU-GEO-dicke"));

    // An ü written as u and its two dots is the same name as the one ü.
    [Fact]
    public void For_TakesTheComposedForm() =>
        Assert.Equal(ParameterGuids.For("BAU-SPE-Betonstahl Güte"), ParameterGuids.For("BAU-SPE-Betonstahl Güte"));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void For_RefusesABlankName(string revitName) => Assert.Throws<ArgumentException>(() => ParameterGuids.For(revitName));

    // Version 5, and the standard's variant.
    [Fact]
    public void For_IsVersion5()
    {
        string guid = ParameterGuids.For("BAU-GEO-Dicke").ToString();

        Assert.Equal('5', guid[14]);
        Assert.Contains(guid[19], "89ab");
    }
}
