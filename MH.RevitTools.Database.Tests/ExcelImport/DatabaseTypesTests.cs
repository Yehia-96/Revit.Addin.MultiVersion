using System;
using System.Collections.Generic;
using System.Linq;
using MH.RevitTools.Database.Link;
using Revit.Addin._2027.DatabaseLink;
using Revit.Addin._2027.Services.Planungsdatenbank;

namespace MH.RevitTools.Database.Tests.ExcelImport;

/// <summary>
/// The MH database's parameters as the Parameterliste's rows, and the Revit data types they name (PARAMETER_PREFIXES.md, P8):
/// chosen as the Excel import chooses the workbook's, and Revit's types asked only when a parameter names one.
/// </summary>
public sealed class DatabaseTypesTests
{
    private const string GenericModels = "OST_GenericModel";

    private static LinkParameter Parameter(string name, string dataType, string unit, string discipline = null, string revitDataType = null,
        params string[] categories) =>
        new(61, Guid.NewGuid(), "BAU-GEO-" + name, "BAU", "GEO", name, dataType, unit,
            categories.Length == 0 ? new[] { GenericModels } : categories, "00061", "Bauteilinformation", discipline, revitDataType);

    private static RevitTypeCatalog NotRead() => throw new InvalidOperationException("Revit's types were read.");

    // All of dev's parameters until a workbook that names types is imported there. Integer and Url are Revit's too when a sheet
    // writes them without brackets, as the database does its codes: they aren't here.
    [Fact]
    public void Of_ParametersWithTheListsOwnDataTypes_NamesNone_AndRevitIsntAsked()
    {
        ListedTypes types = DatabaseTypes.Of(
            new[]
            {
                Parameter("Dicke", "Double", "m"), Parameter("Nummer", "Integer", null), Parameter("Link", "Url", null),
                Parameter("Norm", "String", null), Parameter("Ort", "Coordinates", null),
            }, NotRead);

        Assert.Same(ListedTypes.None, types);
    }

    // As Studio gives them: by Revit's German names, whichever language Revit runs in, and the unit without brackets.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Of_ChoosesTheTypeUnderItsDiscipline_AndTheUnitOfItsValues(bool german)
    {
        int reads = 0;
        ListedTypes types = DatabaseTypes.Of(
            new[]
            {
                Parameter("Leistung", "Double", "kVA", "Elektro", "Scheinleistung"),
                Parameter("Dicke", "Double", "m", "Allgemein", "Länge"),
                Parameter("Breite", "Double", "m"), Parameter("Nummer", "Integer", null), Parameter("Link", "Url", null),
            },
            () =>
            {
                reads++;
                return german ? RevitTypesAsShown.German : RevitTypesAsShown.English;
            });

        Assert.Equal(1, reads);
        Assert.Equal(2, types.Found);
        RevitTypeChoice leistung = types.For("BAU-GEO-Leistung");
        Assert.Equal(RevitTypesAsShown.ApparentPower, leistung.Type.TypeId);
        Assert.Equal("kVA", leistung.Unit.Symbol);
        Assert.Equal(RevitTypesAsShown.Length, types.For("BAU-GEO-Dicke").Type.TypeId);
        Assert.Equal(RevitTypesAsShown.Meters, types.For("BAU-GEO-Dicke").Unit.UnitId);
        Assert.All(new[] { "BAU-GEO-Breite", "BAU-GEO-Nummer", "BAU-GEO-Link" }, code => Assert.Null(types.For(code)));
    }

    // One added in Studio, which Revit doesn't know, and one it can't read back: as the import makes them.
    [Fact]
    public void Of_TakesATypeRevitCantUse_AsText()
    {
        ListedTypes types = DatabaseTypes.Of(
            new[] { Parameter("Klasse", "Double", "m", "Tragwerk", "Betonklasse"), Parameter("Dicke", "Double", "m", "Allgemein", "Länge") },
            () => RevitTypesAsShown.ThatReadsBack(type => type.TypeId != RevitTypesAsShown.Length));

        Assert.Same(RevitTypeChoice.Text, types.For("BAU-GEO-Klasse"));
        Assert.Same(RevitTypeChoice.Text, types.For("BAU-GEO-Dicke"));
    }

    // Taken as text then, a length would go into the IFC as one, though the model has it as a length: so nothing is made of it.
    [Fact]
    public void Of_Fails_WhenRevitCantGiveItsTypes()
    {
        LinkParameter[] parameters = { Parameter("Dicke", "Double", "m", "Allgemein", "Länge") };

        Assert.Equal("Revit's types were read.",
            Assert.Throws<InvalidOperationException>(() => DatabaseTypes.Of(parameters, NotRead)).Message);
        Assert.Equal("Revit gave none of its data types.", Assert.Throws<InvalidOperationException>(() =>
            DatabaseTypes.Of(parameters, () => new RevitTypeCatalog(Array.Empty<RevitType>(), "Allgemein"))).Message);
        Assert.Throws<InvalidOperationException>(() => DatabaseTypes.Of(parameters, () => null));
    }

    [Fact]
    public void RowOf_IsTheSheetsRow_WithTheNamedTypeAsItsDatentyp()
    {
        ParameterListRow typed = DatabaseTypes.RowOf(
            Parameter("Ho\u0308he", "Double", "mm", "Rohre", "Rohrdimension", GenericModels, LinkParameter.MaterialsCategory));
        ParameterListRow own = DatabaseTypes.RowOf(Parameter("Ort", "Coordinates", null));

        Assert.Equal("BAU-GEO-Höhe", typed.RevitName);
        Assert.Equal("Rohrdimension", typed.DataType);
        Assert.Equal("Rohre", typed.Discipline);
        Assert.Equal("mm", typed.Unit);
        Assert.Equal("Nr 00061", typed.Where);
        Assert.Equal("Bauteilinformation", typed.Pset);
        Assert.Equal(new[] { GenericModels, "Material" }, typed.Category.Split(';'));
        Assert.Equal("gpx", own.DataType);
        Assert.Equal("", own.Discipline);
    }
}
