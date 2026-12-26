using Revit.Addin._2027.Services.Planungsdatenbank;

namespace MH.RevitTools.Database.Tests.ExcelImport;

/// <summary>
/// Revit's own English and German names of its disciplines and data types, from the files Revit installs (PARAMETER_PREFIXES.md,
/// P8), so the Parameterliste can use either language whatever language Revit runs in.
/// </summary>
public sealed class RevitTypeNamesTests
{
    // As Revit's dialogs show them; Last, not Kraft, and Stabdurchmesser, not Eisendurchmesser.
    [Theory]
    [InlineData("autodesk.spec:discipline-1.0.0", "Common", "Allgemein")]
    [InlineData("autodesk.spec.discipline:hvac-1.0.0", "HVAC", "HLK")]
    [InlineData("autodesk.spec.discipline:piping-1.0.0", "Piping", "Rohre")]
    [InlineData("autodesk.spec.discipline:structural-1.0.0", "Structural", "Tragwerk")]
    [InlineData("autodesk.spec.discipline:electrical-1.0.0", "Electrical", "Elektro")]
    [InlineData("autodesk.spec.aec:length-2.0.1", "Length", "Länge")]
    [InlineData("autodesk.spec.aec.structural:force-2.0.0", "Force", "Last")]
    [InlineData("autodesk.spec.aec.structural:mass-2.0.0", "Mass", "Masse")]
    [InlineData("autodesk.spec.aec.structural:barDiameter-2.0.0", "Bar Diameter", "Stabdurchmesser")]
    [InlineData("autodesk.spec.aec.electrical:apparentPower-2.0.0", "Apparent Power", "Scheinleistung")]
    [InlineData("autodesk.spec.aec.piping:pipeSize-2.0.0", "Pipe Size", "Rohrdimension")]
    [InlineData("autodesk.spec:spec.int64-2.0.0", "Integer", "Ganzzahl")]
    [InlineData("autodesk.spec:spec.bool-1.0.0", "Yes/No", "Ja/Nein")]
    [InlineData("autodesk.spec.aec:multilineText-2.0.0", "Multiline Text", "Mehrzeiliger Text")]
    public void Of_GivesTheEnglishNameFirst_ThenTheGerman(string typeId, string english, string german)
    {
        Assert.Equal(new[] { english, german }, RevitTypeNames.Of(typeId));
    }

    // Once, where both languages say the same.
    [Theory]
    [InlineData("autodesk.spec:spec.string-2.0.0", "Text")]
    [InlineData("autodesk.spec.string:url-2.0.0", "URL")]
    public void Of_GivesANameOnce_WhenBothLanguagesHaveIt(string typeId, string name)
    {
        Assert.Equal(new[] { name }, RevitTypeNames.Of(typeId));
    }

    [Theory]
    [InlineData("autodesk.spec.aec:length")]
    [InlineData("autodesk.spec.aec:length-2.0.0")]
    [InlineData("autodesk.spec.aec:length-3.1.4")]
    public void Of_FindsAnIdWithAnyVersion_OrNone(string typeId)
    {
        Assert.Equal("Length", RevitTypeNames.Of(typeId)[0]);
    }

    [Theory]
    [InlineData("autodesk.spec.aec:noSuchType-1.0.0")]
    [InlineData("")]
    [InlineData(null)]
    public void Of_GivesNoNames_ForAnIdItHasnt(string typeId)
    {
        Assert.Empty(RevitTypeNames.Of(typeId));
    }

    [Theory]
    [InlineData("autodesk.spec.aec:length-2.0.1", "autodesk.spec.aec:length")]
    [InlineData("autodesk.spec:spec.int64-2.0.0", "autodesk.spec:spec.int64")]
    [InlineData("autodesk.spec.aec:length", "autodesk.spec.aec:length")]
    [InlineData("autodesk.spec.aec:cable-tray", "autodesk.spec.aec:cable-tray")]
    [InlineData(" autodesk.spec:discipline-1.0.0 ", "autodesk.spec:discipline")]
    public void Bare_TakesOffTheVersionOnly(string typeId, string bare)
    {
        Assert.Equal(bare, RevitTypeNames.Bare(typeId));
    }

    [Fact]
    public void CommonDiscipline_IsCommon()
    {
        Assert.Equal(new[] { "Common", "Allgemein" }, RevitTypeNames.Of(RevitTypeNames.CommonDiscipline));
    }
}
