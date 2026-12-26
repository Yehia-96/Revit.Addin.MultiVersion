using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using MH.RevitTools.Database.Changes;
using MH.RevitTools.Database.Connection;
using MH.RevitTools.Database.Link;
using MH.RevitTools.Database.Studio;

namespace MH.RevitTools.Database.Tests.Link;

/// <summary>
/// The reader over the real revit views in the local dev MH_Database, which Studio's migrations
/// AddRevitLink and AddRevitObjectMaterials made, and AddRevitStudioSettings (step 14). Only reads. Depends on the
/// dev data of one project, the one the Planungsdatenbank was imported into: objects
/// with Bauteil-IDs, materials, what BT-1101-01 is made of, and Studio's history of all of them.
/// </summary>
[Trait("Category", "LocalMhDatabase")]
public sealed class SqlLinkDatabaseLocalMhTests
{
    private static readonly ConnectionSettings LocalMhDatabase = TestLocalDb.Settings("MH_Database");

    // By its id, as a linked model has it: its number and name are Yehia's to change in Studio, e.g. to a test model's (1761-01 Ulm
    // at first, 1800-01 Tunnel Hegne since 2026-12-08).
    private const int TestProjectId = 13;

    private readonly SqlLinkDatabase Database = new(LocalMhDatabase);

    private LinkProject TestProject
    {
        get
        {
            LinkProject project = Database.GetProjects().SingleOrDefault(p => p.ProjectId == TestProjectId);
            Assert.True(project != null, "Dev has no project " + TestProjectId + " any more: name the one with the Planungsdatenbank's data here.");
            return project;
        }
    }

    private LinkProjectData ReadTestProject() => Database.GetProjectData(TestProject.ProjectId);

    [Fact]
    public void Projects_IncludeTheTestProject_WithItsNumberAndName()
    {
        Assert.InRange(TestProject.Number, 1, 9999);
        Assert.InRange(TestProject.SubNumber, 0, 99);
        Assert.False(string.IsNullOrWhiteSpace(TestProject.Name));
    }

    [Fact]
    public void Stamp_IsSteadyWhileNothingChanges()
    {
        long stamp = Database.GetStamp(TestProject.ProjectId).Value;

        Assert.Equal(stamp, Database.GetStamp(TestProjectId));
        Assert.Equal(stamp, ReadTestProject().Stamp);
    }

    [Fact]
    public void Parameters_HaveTheirOwnGuid_AndARevitNameNoOtherHasOnTheirCategory()
    {
        LinkProjectData data = ReadTestProject();

        Assert.All(data.Parameters, p =>
        {
            Assert.NotEqual(Guid.Empty, p.Guid);
            Assert.False(string.IsNullOrWhiteSpace(p.RevitName), "Parameter " + p.ParameterId + " has no Revit name.");
        });
        Assert.Equal(data.Parameters.Count, data.Parameters.Select(p => p.Guid).Distinct().Count());

        // Revit can't tell two parameters apart on one category if they share a name.
        var clashes = data.Parameters
            .SelectMany(p => p.Categories.Select(category => (category, name: p.RevitName.ToUpperInvariant())))
            .GroupBy(pair => pair)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key);
        Assert.Empty(clashes);
    }

    // Studio's step 22 (2026-12-04): a Revit name is the set, group and name, but Bauteil_ID's, which stays as it is.
    [Fact]
    public void RevitNames_AreSetGroupAndName_ButBauteilIds()
    {
        LinkProjectData data = ReadTestProject();

        Assert.Equal("Bauteil_ID", Assert.Single(data.Parameters, ChangeFinder.IsIdentity).RevitName);
        Assert.All(data.Parameters.Where(p => !ChangeFinder.IsIdentity(p)), p => Assert.Equal(
            (p.SetCode + "-" + p.GroupCode + "-" + p.Name.Trim()).Normalize(), p.RevitName.Normalize()));
    }

    // Studio's AddParameterPset (2026-12-05): the Parameterliste's Parameter-ID, five digits, and its IFC Pset, for the IFC
    // export's file (PARAMETER_PREFIXES.md, P6). Most parameters have one; a few have none, as in the sheet.
    [Fact]
    public void Parameters_HaveTheSheetsParameterId_AndMostAPset()
    {
        LinkProjectData data = ReadTestProject();

        Assert.All(data.Parameters.Where(p => p.Code != null), p => Assert.Matches("^[0-9]{5}$", p.Code));
        Assert.Contains(data.Parameters, p => p.Code != null && p.Pset != null);
        Assert.All(data.Parameters.Where(p => p.Pset != null), p => Assert.Equal(p.Pset.Trim(), p.Pset));
    }

    // Studio's AddRevitDataTypes (2026-12-22, P8): a parameter has both or neither, neither while its Datentyp is one of the
    // list's own.
    [Fact]
    public void Parameters_HaveADisciplineWithEachRevitDataType()
    {
        LinkProjectData data = ReadTestProject();

        Assert.All(data.Parameters, p => Assert.Equal(p.RevitDataType == null, p.Discipline == null));
    }

    [Fact]
    public void GetParameters_IsTheDictionary_EachOnARevitCategory()
    {
        var parameters = Database.GetParameters();

        Assert.Equal(ReadTestProject().Parameters.Count, parameters.Count);
        Assert.All(parameters, p => Assert.NotEmpty(p.Categories));
    }

    [Fact]
    public void ObjectValues_UseBauteilIdsBuiltFromTheCatalog_OnePerObject()
    {
        LinkProjectData data = ReadTestProject();

        Assert.Contains(data.ObjectValues, v => v.BauteilId == "BT-1101-01");
        Assert.Contains(data.ObjectValues, v => v.BauteilId == "ET-2101-01");

        // Two objects with the same Bauteil-ID would give one value twice; Revit couldn't tell them apart.
        var duplicates = data.ObjectValues.GroupBy(v => (v.BauteilId, v.ParameterId)).Where(g => g.Count() > 1).Select(g => g.Key);
        Assert.Empty(duplicates);
    }

    [Fact]
    public void ObjectValues_KeepPlaceholdersAndUnits()
    {
        LinkProjectData data = ReadTestProject();

        LinkParameter dicke = data.Parameters.Single(p => p.SetCode == "BAU" && p.GroupCode == "GEO" && p.Name == "Dicke");
        Assert.Equal("m", dicke.Unit);
        Assert.Equal(new[] { "OST_GenericModel" }, dicke.Categories);
        Assert.True(dicke.IsOnElements);
        Assert.False(dicke.IsOnMaterials);
        Assert.Equal("[Modeller]", data.ObjectValues.Single(v => v.BauteilId == "BT-1101-01" && v.ParameterId == dicke.ParameterId).Value);
    }

    [Fact]
    public void ObjectValues_SayWhoChangedThemAndWhen()
    {
        LinkObjectValue[] values = ReadTestProject().ObjectValues.Where(v => v.BauteilId == "BT-1101-01").ToArray();

        Assert.NotEmpty(values);
        Assert.All(values, v =>
        {
            Assert.NotNull(v.ChangedAtUtc);
            Assert.False(string.IsNullOrWhiteSpace(v.ChangedBy));
        });
    }

    [Fact]
    public void Materials_MatchTheMaterialIdsTheObjectsPointAt()
    {
        LinkProjectData data = ReadTestProject();

        // A project's own material has its number in the Material-ID, so the ID changes with it.
        string concrete = "MB-" + TestProject.Number.ToString("0000") + "-" + TestProject.SubNumber.ToString("00") + "-BET-0031";
        Assert.Contains(data.Materials, m => m.MaterialId == concrete && m.GroupCode == "BET");

        // Objects point at materials by Material-ID, e.g. BAU-SPE-Betonstahl Mat.-ID.
        var materialIdPattern = new Regex(@"^[A-Z]{2}-\d{4}-\d{2}-[A-Z]{2,3}-\d{4}$");
        var pointedAt = data.ObjectValues.Select(v => v.Value).Where(value => value != null && materialIdPattern.IsMatch(value)).ToList();
        Assert.NotEmpty(pointedAt);
        Assert.All(pointedAt, id => Assert.Contains(data.Materials, m => m.MaterialId == id));
        Assert.All(data.MaterialValues, v => Assert.Contains(data.Materials, m => m.MaterialId == v.MaterialId));
    }

    // Step 12: among its values, each material's own fields.
    [Fact]
    public void MaterialValues_HaveTheMaterialsOwnFields_OnceEach()
    {
        LinkProjectData data = ReadTestProject();
        string Value(LinkMaterial material, string setCode, string groupCode, string name)
        {
            LinkParameter parameter = data.Parameters.Single(p => p.SetCode == setCode && p.GroupCode == groupCode && p.Name == name);
            Assert.True(parameter.IsOnMaterials);
            return data.MaterialValues.Single(v => v.MaterialId == material.MaterialId && v.ParameterId == parameter.ParameterId).Value;
        }

        Assert.All(data.Materials, material =>
        {
            Assert.Equal(material.MaterialId, Value(material, "IDE", "KAT", "Material-ID"));
            Assert.Equal(material.Name, Value(material, "MAT", "BES", "Materialname"));
            Assert.Equal(material.Group, Value(material, "MAT", "KAT", "Materialgruppe"));
            Assert.Equal(material.GroupCode.Trim(), Value(material, "IDE", "KAT", "Materialgruppen-ID"), ignoreCase: true);
            Assert.EndsWith("-" + int.Parse(Value(material, "MAT", "KAT", "Materialnummer")).ToString("0000"), material.MaterialId);
            Assert.StartsWith(Value(material, "IDE", "KAT", "Materialkategorie-ID") + "-", material.MaterialId);
        });
        Assert.All(data.MaterialValues.GroupBy(v => (v.MaterialId, v.ParameterId)), rows => Assert.Single(rows));
    }

    [Fact]
    public void ObjectMaterials_NameTheMaterial_AndSayWhoSetItAndWhen()
    {
        LinkProjectData data = ReadTestProject();

        Assert.Contains(data.ObjectMaterials, m => m.BauteilId == "BT-1101-01");
        Assert.All(data.ObjectMaterials, m =>
        {
            Assert.Matches(@"^[A-Z]{2}-\d{4}-\d{2}$", m.BauteilId);
            Assert.False(string.IsNullOrWhiteSpace(m.MaterialName), m.BauteilId + " is made of a material without a name.");
            Assert.NotNull(m.ChangedAtUtc);
            Assert.False(string.IsNullOrWhiteSpace(m.ChangedBy), "Nobody set what " + m.BauteilId + " is made of.");
            // The project's own is in the project's list, under the same name.
            LinkMaterial own = data.Materials.SingleOrDefault(material => material.MaterialId == m.MaterialId);
            Assert.True(own == null || own.Name == m.MaterialName, m.BauteilId + ": " + m.MaterialName);
        });
    }

    // Step 14. Dev's Settings page stores neither path (2026-12-01), so both are in Studio's development share, which Studio
    // makes at start and writes the master file into after signing in.
    [Fact]
    public void StudioSettings_LeadToStudiosFolderAndMasterFile()
    {
        StudioSettings stored = Database.GetStudioSettings();
        string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        string root = StudioPaths.AsStudioHasIt(stored.ProductFilesRoot, StudioPaths.ProductFilesBelowShare, LocalMhDatabase.Server, localAppData);
        string masterFile = StudioPaths.AsStudioHasIt(
            stored.RevitSharedParameterFile, StudioPaths.MasterFileBelowShare, LocalMhDatabase.Server, localAppData);

        Assert.True(Directory.Exists(root), root);
        Assert.True(File.Exists(masterFile), masterFile);
    }
}
