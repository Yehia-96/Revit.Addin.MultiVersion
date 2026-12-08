using System;
using System.Linq;
using MH.RevitTools.Database.Link;
using MH.RevitTools.Database.Parameters;

namespace MH.RevitTools.Database.Tests.Parameters;

public sealed class ParameterCheckTests
{
    private const string GenericModels = "OST_GenericModel";
    private const string Materials = "OST_Materials";

    private static readonly LinkParameter Dicke = new(61, new Guid("3f1c2a6e-8b4d-4c1e-9a7f-61d1c4e0a061"),
        "Dicke", "BAU", "GEO", "Dicke", "Double", "m", new[] { GenericModels });

    private static readonly LinkParameter BauteilId = new(10, new Guid("8a0b1c2d-3e4f-4a5b-8c6d-008e9f0a1b2c"),
        "Bauteil_ID", "IDE", "KAT", "Bauteil_ID", "String", null, new[] { GenericModels });

    private static readonly LinkParameter Bezeichnung = new(140, new Guid("0c5e9b7a-2d3f-4a8b-b1c6-140d2e3f4a5b"),
        "Bezeichnung (Material)", "MAT", "BES", "Bezeichnung", "String", null, new[] { Materials });

    private static readonly LinkParameter[] Dictionary = { Dicke, BauteilId, Bezeichnung };

    private static readonly MasterParameterFile FullFile = MasterFileText.Read(MasterFileText.With(
        (Dicke.Guid, "Dicke", "LENGTH"), (BauteilId.Guid, "Bauteil_ID", "TEXT"), (Bezeichnung.Guid, "Bezeichnung (Material)", "TEXT")));

    private static ModelBinding Bound(string name, Guid? guid, params string[] categories) => new(name, guid, true, categories);

    private static ParameterCheckRow RowOf(ParameterCheck check, LinkParameter parameter) =>
        Assert.Single(check.Rows, r => r.Parameter == parameter);

    [Fact]
    public void EmptyModel_EverythingIsMissing_AndAddBindsEachOnItsCategory()
    {
        ParameterCheck check = ParameterCheck.Run(Dictionary, FullFile, Array.Empty<ModelBinding>());

        Assert.Null(check.FileProblem);
        Assert.All(check.Rows, r => Assert.Equal(ParameterState.Missing, r.State));
        Assert.Equal(3, check.ToAdd.Count);
        ParameterToAdd dicke = Assert.Single(check.ToAdd, a => a.Parameter == Dicke);
        Assert.Equal(new[] { GenericModels }, dicke.Categories);
        Assert.False(dicke.ExtendsBinding);
        Assert.Equal(PaletteGroup.Geometry, dicke.Group);
        Assert.Equal(PaletteGroup.IdentityData, Assert.Single(check.ToAdd, a => a.Parameter == Bezeichnung).Group);
    }

    [Fact]
    public void ParameterBoundByItsGuid_IsReady_EvenUnderAnotherName()
    {
        ParameterCheck check = ParameterCheck.Run(Dictionary, FullFile, new[] { Bound("Dicke (alt)", Dicke.Guid, GenericModels) });

        ParameterCheckRow row = RowOf(check, Dicke);
        Assert.Equal(ParameterState.Ready, row.State);
        Assert.Equal("Dicke (alt)", row.NameInRevit);
        Assert.Equal("The database calls it “Dicke” now.", row.Note);
        Assert.DoesNotContain(check.ToAdd, a => a.Parameter == Dicke);
    }

    [Fact]
    public void SameNameWithAnotherGuid_IsOtherGuid_AndLeftAlone()
    {
        ParameterCheck check = ParameterCheck.Run(Dictionary, FullFile, new[] { Bound("dicke", Guid.NewGuid(), GenericModels) });

        ParameterCheckRow row = RowOf(check, Dicke);
        Assert.Equal(ParameterState.OtherGuid, row.State);
        Assert.Equal("dicke", row.NameInRevit);
        Assert.Contains("other GUID", row.Note);
        Assert.DoesNotContain(check.ToAdd, a => a.Parameter == Dicke);
    }

    [Fact]
    public void OtherGuid_CanBeReplaced_WhenTheDatabasesParameterCanBeAdded()
    {
        var old = new ModelBinding("Dicke", Guid.NewGuid(), true, new[] { GenericModels, "OST_Walls" }, 4711);

        ParameterCheck check = ParameterCheck.Run(Dictionary, FullFile, new[] { old });

        ParameterCheckRow row = RowOf(check, Dicke);
        Assert.True(row.CanBeReplaced);
        Assert.Same(old, row.Clash);
        Assert.Equal("Same name, other GUID: left empty unless you replace it.", row.Note);
        ParameterToReplace swap = Assert.Single(check.ToReplace);
        Assert.Same(old, swap.Old);
        Assert.Equal(4711, swap.Old.ElementId);
        Assert.Same(Dicke, swap.Add.Parameter);
        Assert.Equal(new[] { GenericModels }, swap.Add.Categories);
        Assert.False(swap.Add.ExtendsBinding);
        Assert.Equal(PaletteGroup.Geometry, swap.Add.Group);
    }

    [Fact]
    public void OtherGuid_WhenTheDatabasesParameterIsElsewhereInTheModel_ReplaceExtendsIt()
    {
        var model = new[] { Bound("Dicke", Guid.NewGuid(), GenericModels), Bound("Dicke", Dicke.Guid, "OST_Walls") };

        ParameterCheck check = ParameterCheck.Run(Dictionary, FullFile, model);

        ParameterToReplace swap = Assert.Single(check.ToReplace);
        Assert.True(swap.Add.ExtendsBinding);
        Assert.Equal(new[] { GenericModels }, swap.Add.Categories);
    }

    [Fact]
    public void OneModelParameterInTheWayOfTwo_IsReplacedForBoth()
    {
        // Studio allows one name once per category, so two database parameters may share it on two categories.
        var onObjects = new LinkParameter(1, Guid.NewGuid(), "Kategorie", "BAU", "KAT", "Kategorie", "String", null, new[] { GenericModels });
        var onMaterials = new LinkParameter(2, Guid.NewGuid(), "Kategorie", "MAT", "KAT", "Kategorie", "String", null, new[] { Materials });
        MasterParameterFile file = MasterFileText.Read(MasterFileText.With((onObjects.Guid, "Kategorie", "TEXT"), (onMaterials.Guid, "Kategorie", "TEXT")));
        var old = new ModelBinding("Kategorie", Guid.NewGuid(), true, new[] { GenericModels, Materials }, 99);

        ParameterCheck check = ParameterCheck.Run(new[] { onObjects, onMaterials }, file, new[] { old });

        Assert.Equal(2, check.ToReplace.Count);
        Assert.All(check.ToReplace, swap => Assert.Same(old, swap.Old));
        Assert.Equal(new[] { onObjects, onMaterials }, check.ToReplace.Select(s => s.Add.Parameter));
    }

    [Fact]
    public void OtherGuid_CantBeReplaced_WhenTheMasterFileLacksTheDatabasesParameter()
    {
        MasterParameterFile file = MasterFileText.Read(MasterFileText.With((BauteilId.Guid, "Bauteil_ID", "TEXT")));

        ParameterCheck check = ParameterCheck.Run(Dictionary, file, new[] { Bound("Dicke", Guid.NewGuid(), GenericModels) });

        ParameterCheckRow row = RowOf(check, Dicke);
        Assert.Equal(ParameterState.OtherGuid, row.State);
        Assert.False(row.CanBeReplaced);
        Assert.StartsWith("Same name, other GUID: left empty. It can't be replaced: not in MH_Parameter.txt yet", row.Note);
        Assert.Empty(check.ToReplace);
    }

    [Fact]
    public void SameNameNotShared_IsOtherGuid_Too()
    {
        ParameterCheck check = ParameterCheck.Run(Dictionary, FullFile, new[] { Bound("Dicke", null, GenericModels) });

        ParameterCheckRow row = RowOf(check, Dicke);
        Assert.Equal(ParameterState.OtherGuid, row.State);
        Assert.Contains("isn't shared", row.Note);
    }

    // Bauteil_ID goes by its name, whatever its GUID, and is never replaced (PARAMETER_PREFIXES.md, decision 15).
    [Theory]
    [InlineData("Bauteil_ID", true)]
    [InlineData("Bauteil-ID", true)]
    [InlineData("Bauteil_ID", false)]
    public void TheModelsOwnBauteilId_IsReadyByItsName_AndNeverReplaced(string name, bool isShared)
    {
        Guid? guid = isShared ? Guid.NewGuid() : null;

        ParameterCheck check = ParameterCheck.Run(Dictionary, FullFile, new[] { Bound(name, guid, GenericModels) });

        ParameterCheckRow row = RowOf(check, BauteilId);
        Assert.Equal(ParameterState.Ready, row.State);
        Assert.Equal(name, row.NameInRevit);
        Assert.Equal("Found by its name; Bauteil_ID is never replaced.", row.Note);
        Assert.False(row.CanBeReplaced);
        Assert.Null(row.Clash);
        Assert.Empty(check.ToReplace);
        Assert.DoesNotContain(check.ToAdd, a => a.Parameter == BauteilId);
    }

    // The pane and the import read it by exactly these names, so only these count; never Replace for it either way.
    [Fact]
    public void ANameThePaneWouldntRead_IsntTakenForTheModelsBauteilId()
    {
        ParameterCheck check = ParameterCheck.Run(Dictionary, FullFile, new[] { Bound("bauteil_id", Guid.NewGuid(), GenericModels) });

        Assert.Equal(ParameterState.Missing, RowOf(check, BauteilId).State);
        Assert.Empty(check.ToReplace);
    }

    // The database's own name with spaces around it is still Bauteil_ID's: Replace would delete the model's with its values.
    [Fact]
    public void TheDatabasesBauteilId_WithSpacesAroundItsName_IsStillFoundByName()
    {
        var spaced = new LinkParameter(BauteilId.ParameterId, BauteilId.Guid, " Bauteil_ID ", "IDE", "KAT", " Bauteil_ID ", "String", null, new[] { GenericModels });

        ParameterCheck check = ParameterCheck.Run(new[] { spaced }, FullFile, new[] { Bound("Bauteil_ID", Guid.NewGuid(), GenericModels) });

        Assert.Equal(ParameterState.Ready, Assert.Single(check.Rows).State);
        Assert.Empty(check.ToReplace);
    }

    // 5.3.x named a parameter by its plain name, or with its set in brackets where a sheet had the name twice. The Excel
    // import converts them; Check parameters only points there.
    [Fact]
    public void FiveThreeNames_AreFound_AsTheOldNamesOfTheDatabasesParameters()
    {
        var dicke = new LinkParameter(61, Guid.NewGuid(), "BAU-GEO-Dicke", "BAU", "GEO", "Dicke", "Double", "m", new[] { GenericModels });
        var beschreibung = new LinkParameter(62, Guid.NewGuid(), "BAU-SPE-Beschreibung", "BAU", "SPE", "Beschreibung", "String", null, new[] { GenericModels });
        var bauteilId = new LinkParameter(10, Guid.NewGuid(), "Bauteil_ID", "IDE", "KAT", "Bauteil_ID", "String", null, new[] { GenericModels });
        var model = new[]
        {
            Bound("Dicke", Guid.NewGuid(), GenericModels),
            Bound("Beschreibung (Bauteilinformation)", Guid.NewGuid(), GenericModels),
            Bound("BAU-GEO-Dicke", Guid.NewGuid(), GenericModels),       // the new name with another GUID: Other GUID
            Bound("Beschreibung (alt)", beschreibung.Guid, GenericModels), // the database's GUID: Ready
            Bound("Bauteil_ID", Guid.NewGuid(), GenericModels),          // never changed
            Bound("bauteil_id", Guid.NewGuid(), "OST_Walls"),
            Bound("Notiz", Guid.NewGuid(), GenericModels),               // no database parameter of that name
            Bound("Beschreibung", null, GenericModels),                  // not shared
        };

        ParameterCheck check = ParameterCheck.Run(new[] { dicke, beschreibung, bauteilId }, null, model);

        Assert.Equal(new[] { "Beschreibung (Bauteilinformation)", "Dicke" }, check.OldNames.Select(b => b.Name));
        Assert.Empty(ParameterCheck.Run(new[] { dicke, beschreibung, bauteilId }, null, Array.Empty<ModelBinding>()).OldNames);

        // Delete old parameters (P4c) deletes exactly those, with nothing bound in their place.
        Assert.Equal(check.OldNames, check.ToDeleteOld.Select(item => item.Old));
        Assert.All(check.ToDeleteOld, item => Assert.True(item.OnlyDeletes));
        Assert.All(check.ToDeleteOld, item => Assert.Null(item.Add));
        Assert.Empty(ParameterCheck.Run(new[] { dicke, beschreibung, bauteilId }, null, Array.Empty<ModelBinding>()).ToDeleteOld);
    }

    [Fact]
    public void OldNames_AreOnlyDeleted_WhileAddCanPutTheNewOnesIn()
    {
        var breite = new LinkParameter(62, Guid.NewGuid(), "BAU-GEO-Breite", "BAU", "GEO", "Breite", "Double", "m", new[] { GenericModels });
        MasterParameterFile file = MasterFileText.Read(MasterFileText.With((breite.Guid, "BAU-GEO-Breite", "LENGTH")));
        var model = new[] { Bound("Breite", Guid.NewGuid(), GenericModels) };

        Assert.True(ParameterCheck.Run(new[] { breite }, file, model).CanDeleteOld);
        ParameterCheck unread = ParameterCheck.Run(new[] { breite }, null, model);
        Assert.Single(unread.ToDeleteOld);   // still named in the hint
        Assert.False(unread.CanDeleteOld);   // but Add couldn't follow
        Assert.False(ParameterCheck.Run(new[] { breite }, MasterFileText.Read("not a shared parameter file"), model).CanDeleteOld);
        Assert.False(ParameterCheck.Run(new[] { breite }, file, Array.Empty<ModelBinding>()).CanDeleteOld);
    }

    // A family's own shared parameters go by the model's rule (Yehia, 2026-12-05: "Please make it so it deletes also family
    // parameters"). What the model has bound shows on its instances too, and goes with the model's.
    [Fact]
    public void FamiliesOldNames_GoByTheModelsRule_LeavingWhatTheModelHasBound()
    {
        var dicke = new LinkParameter(61, Guid.NewGuid(), "BAU-GEO-Dicke", "BAU", "GEO", "Dicke", "Double", "m", new[] { GenericModels });
        var typ = new LinkParameter(63, Guid.NewGuid(), "PRI-BES-Typ", "PRI", "BES", "Typ", "String", null, new[] { GenericModels });
        var bauteilId = new LinkParameter(10, Guid.NewGuid(), "Bauteil_ID", "IDE", "KAT", "Bauteil_ID", "String", null, new[] { GenericModels });
        LinkParameter[] dictionary = { dicke, typ, bauteilId };
        Guid oldDicke = Guid.NewGuid();
        var model = new[] { Bound("Dicke", oldDicke, GenericModels), Bound("BAU-GEO-Dicke", dicke.Guid, GenericModels) };
        var families = new[]
        {
            Family(12, "Konsole",
                ("Typ", Guid.NewGuid()),             // old
                ("Dicke (Geometrie)", Guid.NewGuid()), // old, with its set in brackets
                ("Dicke", oldDicke),                 // the model's, bound: goes with the model's
                ("BAU-GEO-Dicke", dicke.Guid),       // the database's
                ("Bauteil_ID", Guid.NewGuid()),      // never
                ("Hersteller", Guid.NewGuid())),     // no database parameter of that name
            Family(14, "anker", ("PRI-BES-Typ", Guid.NewGuid())),  // the new name with another GUID: not old
            Family(13, "Abstandhalter", ("typ", Guid.NewGuid())),
        };

        ParameterCheck check = ParameterCheck.Run(dictionary, null, model, null, families);

        Assert.Equal(new[] { "Abstandhalter", "Konsole" }, check.OldInFamilies.Select(f => f.FamilyName));
        Assert.Equal(new[] { "typ" }, check.OldInFamilies[0].Parameters.Select(p => p.Name));
        Assert.Equal(new[] { "Dicke (Geometrie)", "Typ" }, check.OldInFamilies[1].Parameters.Select(p => p.Name));
        Assert.Equal(12, check.OldInFamilies[1].FamilyId);
        Assert.Equal(new[] { "Dicke" }, check.OldNames.Select(b => b.Name));
        Assert.Equal(4, check.OldCount);
        Assert.True(check.HasOldNames);

        // Once the model's "Dicke" is gone, the family's copy of it is the family's own.
        ParameterCheck after = ParameterCheck.Run(dictionary, null, new[] { model[1] }, null, families);
        Assert.Equal(new[] { "Dicke", "Dicke (Geometrie)", "Typ" }, after.OldInFamilies[1].Parameters.Select(p => p.Name));
        Assert.Empty(after.OldNames);
    }

    [Fact]
    public void FamiliesOldNames_AreDeleted_LikeTheModels_OnlyWhileAddCanPutTheNewOnesIn()
    {
        var breite = new LinkParameter(62, Guid.NewGuid(), "BAU-GEO-Breite", "BAU", "GEO", "Breite", "Double", "m", new[] { GenericModels });
        MasterParameterFile file = MasterFileText.Read(MasterFileText.With((breite.Guid, "BAU-GEO-Breite", "LENGTH")));
        var families = new[] { Family(12, "Konsole", ("Breite", Guid.NewGuid()), ("Breite", Guid.NewGuid())) };

        ParameterCheck check = ParameterCheck.Run(new[] { breite }, file, Array.Empty<ModelBinding>(), null, families);

        Assert.Empty(check.ToDeleteOld);
        Assert.Equal(2, check.OldCount);
        Assert.True(check.CanDeleteOld);
        Assert.False(ParameterCheck.Run(new[] { breite }, null, Array.Empty<ModelBinding>(), null, families).CanDeleteOld);
        Assert.Empty(ParameterCheck.Run(new[] { breite }, file, Array.Empty<ModelBinding>()).OldInFamilies);
        Assert.False(ParameterCheck.Run(new[] { breite }, file, Array.Empty<ModelBinding>()).HasOldNames);
    }

    private static FamilySharedParameters Family(long id, string name, params (string Name, Guid Guid)[] parameters) =>
        new(id, name, parameters.Select(p => new SharedParameterName(p.Name, p.Guid)));

    [Fact]
    public void AReplaceNeedsTheDatabasesParameter_ADeletionHasNone()
    {
        ModelBinding old = Bound("Dicke", Guid.NewGuid(), GenericModels);

        Assert.Throws<ArgumentNullException>(() => new ParameterToReplace(old, null));
        Assert.Throws<ArgumentNullException>(() => ParameterToReplace.DeleteOnly(null));
        Assert.True(ParameterToReplace.DeleteOnly(old).OnlyDeletes);
        Assert.Same(old, ParameterToReplace.DeleteOnly(old).Old);
    }

    [Fact]
    public void BauteilIdByItsGuid_IsReady_AsAnyOther()
    {
        ParameterCheck check = ParameterCheck.Run(Dictionary, FullFile, new[] { Bound("Bauteil_ID", BauteilId.Guid, GenericModels) });

        ParameterCheckRow row = RowOf(check, BauteilId);
        Assert.Equal(ParameterState.Ready, row.State);
        Assert.Equal("", row.Note);
    }

    [Fact]
    public void TheModelsOwnBauteilId_OnOtherCategoriesOnly_GetsNoSecondOne()
    {
        ParameterCheck check = ParameterCheck.Run(Dictionary, FullFile, new[] { Bound("Bauteil_ID", Guid.NewGuid(), "OST_Walls") });

        ParameterCheckRow row = RowOf(check, BauteilId);
        Assert.Equal(ParameterState.CantAdd, row.State);
        Assert.Equal("Bauteil_ID", row.NameInRevit);
        Assert.Equal("The model's own Bauteil_ID isn't on this category: add the category to it in Manage → Project Parameters.", row.Note);
        Assert.DoesNotContain(check.ToAdd, a => a.Parameter == BauteilId);
        Assert.Empty(check.ToReplace);
    }

    [Fact]
    public void BauteilIdByItsGuid_OnOtherCategoriesOnly_IsMissing_AndAddExtendsItsBinding()
    {
        ParameterCheck check = ParameterCheck.Run(Dictionary, FullFile, new[] { Bound("Bauteil_ID", BauteilId.Guid, "OST_Walls") });

        Assert.Equal(ParameterState.Missing, RowOf(check, BauteilId).State);
        ParameterToAdd add = Assert.Single(check.ToAdd, a => a.Parameter == BauteilId);
        Assert.Equal(new[] { GenericModels }, add.Categories);
        Assert.True(add.ExtendsBinding);
    }

    [Fact]
    public void NoBauteilIdInTheModel_IsMissing_AndAddedWithTheDatabasesGuid()
    {
        ParameterCheck check = ParameterCheck.Run(Dictionary, FullFile, new[] { Bound("Bauteilnummer", Guid.NewGuid(), GenericModels) });

        Assert.Equal(ParameterState.Missing, RowOf(check, BauteilId).State);
        ParameterToAdd add = Assert.Single(check.ToAdd, a => a.Parameter == BauteilId);
        Assert.False(add.ExtendsBinding);
    }

    [Fact]
    public void SameNameOnAnotherCategory_DoesNotClash()
    {
        ParameterCheck check = ParameterCheck.Run(Dictionary, FullFile, new[] { Bound("Dicke", Guid.NewGuid(), "OST_Walls") });

        Assert.Equal(ParameterState.Missing, RowOf(check, Dicke).State);
    }

    [Fact]
    public void ParameterOnOtherCategoriesOnly_IsMissing_AndAddExtendsItsBinding()
    {
        ParameterCheck check = ParameterCheck.Run(Dictionary, FullFile, new[] { Bound("Dicke", Dicke.Guid, "OST_Walls") });

        Assert.Equal(ParameterState.Missing, RowOf(check, Dicke).State);
        ParameterToAdd dicke = Assert.Single(check.ToAdd, a => a.Parameter == Dicke);
        Assert.Equal(new[] { GenericModels }, dicke.Categories);
        Assert.True(dicke.ExtendsBinding);
    }

    [Fact]
    public void TypeParameterOnOtherCategories_CantBeAdded()
    {
        ParameterCheck check = ParameterCheck.Run(Dictionary, FullFile, new[] { new ModelBinding("Dicke", Dicke.Guid, false, new[] { "OST_Walls" }) });

        ParameterCheckRow row = RowOf(check, Dicke);
        Assert.Equal(ParameterState.CantAdd, row.State);
        Assert.Contains("type parameter", row.Note);
        Assert.DoesNotContain(check.ToAdd, a => a.Parameter == Dicke);
    }

    [Fact]
    public void ParameterNotInTheMasterFileYet_CantBeAdded()
    {
        MasterParameterFile file = MasterFileText.Read(MasterFileText.With((Dicke.Guid, "Dicke", "LENGTH")));

        ParameterCheck check = ParameterCheck.Run(Dictionary, file, Array.Empty<ModelBinding>());

        ParameterCheckRow row = RowOf(check, BauteilId);
        Assert.Equal(ParameterState.CantAdd, row.State);
        Assert.Equal("Not in MH_Parameter.txt yet: Studio writes it a few seconds after a change.", row.Note);
        Assert.Equal(new[] { Dicke }, check.ToAdd.Select(a => a.Parameter));
    }

    [Fact]
    public void UnreadMasterFile_AddsNothing_AndSaysWhy()
    {
        MasterParameterFile file = MasterFileText.Read("not a shared parameter file");

        ParameterCheck check = ParameterCheck.Run(Dictionary, file, Array.Empty<ModelBinding>());

        Assert.Equal(file.Problem, check.FileProblem);
        Assert.All(check.Rows, r => Assert.Equal(ParameterState.CantAdd, r.State));
        Assert.Empty(check.ToAdd);
        Assert.Equal("The master shared parameter file wasn't read.",
            ParameterCheck.Run(Dictionary, null, Array.Empty<ModelBinding>()).FileProblem);
    }

    [Fact]
    public void MasterFileOfAnotherDatabase_AddsNothing_AndSaysSo()
    {
        MasterParameterFile otherDatabase = MasterFileText.Read(MasterFileText.With((Guid.NewGuid(), "Dicke", "LENGTH")));

        ParameterCheck check = ParameterCheck.Run(Dictionary, otherDatabase, Array.Empty<ModelBinding>());

        Assert.Contains("belongs to another database", check.FileProblem);
        Assert.Contains("\"masterParameterFile\"", check.FileProblem);
        Assert.Empty(check.ToAdd);
    }

    [Fact]
    public void JustAdded_ShowsAsAdded()
    {
        ParameterCheck check = ParameterCheck.Run(
            Dictionary, FullFile, new[] { Bound("Dicke", Dicke.Guid, GenericModels) }, new[] { Dicke.Guid });

        ParameterCheckRow row = RowOf(check, Dicke);
        Assert.Equal(ParameterState.Added, row.State);
        Assert.Equal("Added from the master file.", row.Note);
        Assert.True(row.IsReady);
    }

    [Fact]
    public void ParameterWithoutACategory_GetsARowSayingWhy()
    {
        var wall = new LinkParameter(8, Guid.NewGuid(), "Wandstärke", "BAU", "GEO", "Wandstärke", "Double", "cm", null);

        ParameterCheck check = ParameterCheck.Run(new[] { wall }, FullFile, Array.Empty<ModelBinding>());

        ParameterCheckRow row = Assert.Single(check.Rows);
        Assert.Equal(ParameterState.CantAdd, row.State);
        Assert.Equal("", row.Category);
        Assert.Contains("no Revit category", row.Note);
    }

    [Fact]
    public void Rows_ShowProblemsFirst_AndTheTabsCountThem()
    {
        var model = new[] { Bound("Bezeichnung (Material)", Bezeichnung.Guid, Materials), Bound("Dicke", Guid.NewGuid(), GenericModels) };

        ParameterCheck check = ParameterCheck.Run(Dictionary, FullFile, model);

        Assert.Equal(
            new[] { ParameterState.OtherGuid, ParameterState.Missing, ParameterState.Ready },
            check.Rows.Select(r => r.State));
        Assert.Equal(3, check.Count(ParameterFilter.All));
        Assert.Equal(1, check.Count(ParameterFilter.Missing));
        Assert.Equal(1, check.Count(ParameterFilter.OtherGuid));
        Assert.Equal(1, check.Count(ParameterFilter.Ready));
        Assert.Equal(1, check.ReadyCount);
        Assert.Equal(new[] { BauteilId }, check.Filter(ParameterFilter.Missing).Select(r => r.Parameter));
    }

    [Fact]
    public void Key_IsTheDictionarysFullName()
    {
        Assert.Equal("BAU-GEO-Dicke", ParameterCheck.KeyOf(Dicke));
        Assert.Equal("Notiz", ParameterCheck.KeyOf(new LinkParameter(7, Guid.NewGuid(), "Notiz", null, null, "Notiz", "String", null, null)));
    }
}
