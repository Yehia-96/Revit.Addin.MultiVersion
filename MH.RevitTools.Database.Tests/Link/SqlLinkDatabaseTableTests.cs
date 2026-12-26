using System;
using System.Linq;
using MH.RevitTools.Database.Link;

namespace MH.RevitTools.Database.Tests.Link;

/// <summary>The revit views and the reader together, over stand-in tables with known rows.</summary>
[Trait("Category", "LocalDB")]
public sealed class SqlLinkDatabaseTableTests : IClassFixture<StandInDatabaseFixture>
{
    // Five history rows that count (the login row doesn't); the newest is 6.
    private const long ExpectedStamp = 5L * 4294967296 + 6;

    private readonly SqlLinkDatabase _database;

    public SqlLinkDatabaseTableTests(StandInDatabaseFixture fixture) =>
        _database = new SqlLinkDatabase(fixture.Database.Settings);

    [Fact]
    public void GetProjects_ListsEveryProjectByNumber()
    {
        var projects = _database.GetProjects();

        Assert.Equal(new[] { 1760, 1761 }, projects.Select(p => p.Number));
        LinkProject ulm = projects[1];
        Assert.Equal(13, ulm.ProjectId);
        Assert.Equal(1, ulm.SubNumber);
        Assert.Equal("Ulm", ulm.Name);
    }

    [Fact]
    public void GetStamp_ComesFromTheHistory_AndIsTheSameForEveryProject()
    {
        Assert.Equal(ExpectedStamp, _database.GetStamp(13));
        Assert.Equal(ExpectedStamp, _database.GetStamp(1));
    }

    // Step 14: as stored, untrimmed; the add-in trims, and takes Studio's default for what isn't stored.
    [Fact]
    public void GetStudioSettings_GivesTheTwoPathsAsStored()
    {
        StudioSettings settings = _database.GetStudioSettings();

        Assert.Equal(@" \\server\PLDB\01.Datenbank\01.Daten\01.Produkt ", settings.ProductFilesRoot);
        Assert.Null(settings.RevitSharedParameterFile);
    }

    [Fact]
    public void UnknownProject_HasNoStampAndNoData()
    {
        Assert.Null(_database.GetStamp(999));
        Assert.Null(_database.GetProjectData(999));
    }

    [Fact]
    public void GetProjectData_ReadsOnlyParametersThatGoToRevit()
    {
        LinkProjectData data = _database.GetProjectData(13);

        Assert.Equal(ExpectedStamp, data.Stamp);
        Assert.Equal(new[] { 8, 61, 140 }, data.Parameters.Select(p => p.ParameterId).OrderBy(id => id));

        // A Revit category the views don't map yet: the parameter comes through without a category,
        // so Check parameters can report it. Without one it counts as on elements, as before P4.
        LinkParameter wall = data.Parameters.Single(p => p.ParameterId == 8);
        Assert.Empty(wall.Categories);
        Assert.True(wall.IsOnElements);
        Assert.False(wall.IsOnMaterials);
        Assert.Null(wall.Code);
        Assert.Null(wall.Pset);

        LinkParameter dicke = data.Parameters.Single(p => p.ParameterId == 61);
        Assert.Equal(new Guid("3f1c2a6e-8b4d-4c1e-9a7f-61d1c4e0a061"), dicke.Guid);
        Assert.Equal("BAU", dicke.SetCode);
        Assert.Equal("GEO", dicke.GroupCode);
        Assert.Equal("Double", dicke.DataType);
        Assert.Equal("m", dicke.Unit);
        Assert.Equal(new[] { "OST_GenericModel" }, dicke.Categories);
        Assert.True(dicke.IsOnElements);
        Assert.False(dicke.IsOnMaterials);
        Assert.Equal("00061", dicke.Code);              // for the IFC export's file (P6)
        Assert.Equal("Bauteilinformation", dicke.Pset); // trimmed by the view

        LinkParameter bezeichnung = data.Parameters.Single(p => p.ParameterId == 140);
        Assert.Null(bezeichnung.Unit);
        Assert.Equal("00140", bezeichnung.Code);
        Assert.Null(bezeichnung.Pset);                  // a blank one is none
        Assert.Equal(new[] { "OST_Materials" }, bezeichnung.Categories);
        Assert.True(bezeichnung.IsOnMaterials);
        Assert.False(bezeichnung.IsOnElements);
    }

    // Studio's AddRevitDataTypes (P8): the data type the Parameterliste names, and its discipline; neither for one of the
    // list's own, as Dicke's [double].
    [Fact]
    public void GetProjectData_GivesEachParametersRevitDataType_WithItsDiscipline()
    {
        LinkProjectData data = _database.GetProjectData(13);

        LinkParameter wall = data.Parameters.Single(p => p.ParameterId == 8);
        Assert.Equal("Allgemein", wall.Discipline);
        Assert.Equal("Länge", wall.RevitDataType);
        Assert.Equal("Double", wall.DataType);
        Assert.Equal("cm", wall.Unit);
        LinkParameter dicke = data.Parameters.Single(p => p.ParameterId == 61);
        Assert.Null(dicke.Discipline);
        Assert.Null(dicke.RevitDataType);
        Assert.Equal("Länge", _database.GetParameters().Single(p => p.ParameterId == 8).RevitDataType);
    }

    [Fact]
    public void GetParameters_IsTheSameDictionaryAsInTheProjectData()
    {
        var parameters = _database.GetParameters();

        Assert.Equal(new[] { 8, 61, 140 }, parameters.Select(p => p.ParameterId).OrderBy(id => id));
        LinkParameter dicke = parameters.Single(p => p.ParameterId == 61);
        Assert.Equal(new Guid("3f1c2a6e-8b4d-4c1e-9a7f-61d1c4e0a061"), dicke.Guid);
        Assert.Equal(new[] { "OST_GenericModel" }, dicke.Categories);
        Assert.Empty(parameters.Single(p => p.ParameterId == 8).Categories);
    }

    [Fact]
    public void GetProjectData_GivesTheRevitNameTrimmed()
    {
        LinkProjectData data = _database.GetProjectData(13);

        Assert.Equal("BAU-GEO-Dicke", data.Parameters.Single(p => p.ParameterId == 61).RevitName);
        Assert.Equal("MAT-BES-Bezeichnung", data.Parameters.Single(p => p.ParameterId == 140).RevitName);
        Assert.Equal("BAU-GEO-Wandstärke", data.Parameters.Single(p => p.ParameterId == 8).RevitName);
    }

    // Studio's step 22 (RevitViewsNeedTheRevitName): until a parameter has a Revit name, it isn't for Revit.
    [Fact]
    public void AParameterWithoutARevitName_IsLeftOut_WithItsValues()
    {
        LinkProjectData data = _database.GetProjectData(13);

        Assert.DoesNotContain(data.Parameters, p => p.ParameterId == 9);
        Assert.DoesNotContain(data.ObjectValues, v => v.ParameterId == 9);
        Assert.DoesNotContain(_database.GetParameters(), p => p.ParameterId == 9);
    }

    [Fact]
    public void GetProjectData_KeysValuesByBauteilIdsBuiltLikeStudio()
    {
        LinkProjectData data = _database.GetProjectData(13);

        Assert.Equal(
            new[] { ("BT-1101-01", 61, "0.3"), ("ET-2101-12", 61, "[Modeller]") },
            data.ObjectValues.Select(v => (v.BauteilId, v.ParameterId, v.Value)).OrderBy(v => v.BauteilId));
    }

    [Fact]
    public void GetProjectData_SaysWhoChangedAValueLastAndWhen()
    {
        LinkProjectData data = _database.GetProjectData(13);

        LinkObjectValue changed = data.ObjectValues.Single(v => v.BauteilId == "BT-1101-01");
        Assert.Equal(new DateTime(2026, 11, 18, 14, 28, 0), changed.ChangedAtUtc);
        Assert.Equal(DateTimeKind.Utc, changed.ChangedAtUtc.Value.Kind);
        Assert.Equal("B. Tester", changed.ChangedBy);

        LinkObjectValue unchanged = data.ObjectValues.Single(v => v.BauteilId == "ET-2101-12");
        Assert.Null(unchanged.ChangedAtUtc);
        Assert.Null(unchanged.ChangedBy);
    }

    [Fact]
    public void GetProjectData_ReadsTheProjectsMaterialsWithIdsBuiltLikeStudio()
    {
        LinkProjectData data = _database.GetProjectData(13);

        LinkMaterial material = Assert.Single(data.Materials);
        Assert.Equal("MB-1761-01-BET-0031", material.MaterialId);
        Assert.Equal("31-Beton, C35/45", material.Name);
        Assert.Equal("BET", material.GroupCode);
        Assert.Equal("Beton", material.Group);
        Assert.Null(material.SurfacePattern);
        Assert.Equal("Ortbeton - bewehrt", material.CutPattern);

        LinkMaterialValue value = Assert.Single(data.MaterialValues);
        Assert.Equal("MB-1761-01-BET-0031", value.MaterialId);
        Assert.Equal(140, value.ParameterId);
        Assert.Equal("C35/45", value.Value);
        Assert.Equal(new DateTime(2026, 11, 18, 15, 0, 0), value.ChangedAtUtc);
        Assert.Equal("A. Tester", value.ChangedBy);
    }

    // The project's own, a global one, another project's and one without a full ID; not one for an object without a
    // Bauteil-ID, nor for one without a material.
    [Fact]
    public void GetProjectData_ReadsWhatEachObjectIsMadeOf()
    {
        LinkProjectData data = _database.GetProjectData(13);

        Assert.Equal(
            new[]
            {
                ("BT-1101-01", "MB-1761-01-BET-0031", "31-Beton, C35/45"),
                ("BT-1102-01", null, "Ohne Nummer"),
                ("BT-1104-01", "MB-1760-01-BET-0001", "1-Beton"),
                ("ET-2101-12", "MP-9999-99-BET-0007", "Produkt"),
            },
            data.ObjectMaterials.Select(m => (m.BauteilId, m.MaterialId, m.MaterialName)).OrderBy(m => m.BauteilId, StringComparer.Ordinal));
    }

    [Fact]
    public void GetProjectData_SaysWhoSetAnObjectsMaterialLastAndWhen()
    {
        LinkProjectData data = _database.GetProjectData(13);

        LinkObjectMaterial set = data.ObjectMaterials.Single(m => m.BauteilId == "BT-1101-01");
        Assert.Equal(new DateTime(2026, 11, 18, 18, 0, 0), set.ChangedAtUtc);
        Assert.Equal(DateTimeKind.Utc, set.ChangedAtUtc.Value.Kind);
        Assert.Equal("B. Tester", set.ChangedBy);

        LinkObjectMaterial without = data.ObjectMaterials.Single(m => m.BauteilId == "ET-2101-12");
        Assert.Null(without.ChangedAtUtc);
        Assert.Null(without.ChangedBy);
    }
}
