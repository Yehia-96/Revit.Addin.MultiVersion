using System;
using MH.RevitTools.Database.Link;
using MH.RevitTools.Database.Parameters;

namespace MH.RevitTools.Database.Tests.Parameters;

/// <summary>
/// The database's parameter an old one becomes where its family uses it itself (the guard; Yehia, 2026-12-06: "Pleas just make
/// it rename it to the parameter name with prefix").
/// </summary>
public sealed class OldParameterTargetTests
{
    private const string GenericModels = "OST_GenericModel";
    private const string Framing = "OST_StructuralFraming";

    private static readonly LinkParameter Laenge = Parameter(1, "PRI", "ABM", "Länge", GenericModels);
    private static readonly LinkParameter Breite = Parameter(2, "PRI", "ABM", "Breite", GenericModels);

    [Fact]
    public void TheOneOfItsPlainName_WithOrWithoutASetInBrackets_WhateverItsCase()
    {
        LinkParameter[] database = { Breite, Laenge };

        OldParameterTarget plain = OldParameterTarget.Find(database, "Länge", GenericModels);

        Assert.Same(Laenge, plain.Parameter);
        Assert.Null(plain.WhyNot);
        Assert.Same(Laenge, OldParameterTarget.Find(database, "Länge (Abmessungen)", GenericModels).Parameter);
        Assert.Same(Laenge, OldParameterTarget.Find(database, " länge ", GenericModels).Parameter);
    }

    // A database name may have brackets of its own: the whole name goes first.
    [Fact]
    public void ItsWholeName_BeforeThePlainPart()
    {
        LinkParameter dickeMm = Parameter(12, "PRI", "ABM", "Dicke (mm)", GenericModels);
        LinkParameter dicke = Parameter(13, "BAU", "GEO", "Dicke", GenericModels);
        LinkParameter[] database = { dicke, dickeMm };

        Assert.Same(dickeMm, OldParameterTarget.Find(database, "Dicke (mm)", GenericModels).Parameter);
        Assert.Same(dicke, OldParameterTarget.Find(database, "Dicke (Geometrie)", GenericModels).Parameter);
        Assert.Same(dicke, OldParameterTarget.Find(database, "Dicke", GenericModels).Parameter);
    }

    // One of its name is it, whatever the family's category: the database has no other it could be.
    [Fact]
    public void TheOnlyOneOfItsName_EvenOnAnotherCategory()
    {
        Assert.Same(Laenge, OldParameterTarget.Find(new[] { Laenge }, "Länge", Framing).Parameter);
        Assert.Same(Laenge, OldParameterTarget.Find(new[] { Laenge }, "Länge", null).Parameter);
    }

    [Fact]
    public void OfSeveral_TheFamilysCategoryDecides()
    {
        LinkParameter priTyp = Parameter(3, "PRI", "BES", "Typ", GenericModels);
        LinkParameter bauTyp = Parameter(4, "BAU", "SPE", "Typ", Framing, "OST_Walls");
        LinkParameter[] database = { priTyp, bauTyp };

        Assert.Same(bauTyp, OldParameterTarget.Find(database, "Typ", Framing).Parameter);
        Assert.Same(priTyp, OldParameterTarget.Find(database, "Typ (Bauteilinformation)", " ost_genericmodel ").Parameter);
    }

    // A family is never a material (Yehia, 2026-12-05: Typ is PRI-BES-Typ or MAT-SON-Typ).
    [Fact]
    public void OneOnMaterialsOnly_IsLeftOut()
    {
        LinkParameter priTyp = Parameter(3, "PRI", "BES", "Typ", GenericModels);
        LinkParameter matTyp = Parameter(5, "MAT", "SON", "Typ", LinkParameter.MaterialsCategory);
        LinkParameter both = Parameter(6, "PRI", "BES", "Material", GenericModels, LinkParameter.MaterialsCategory);

        Assert.Same(priTyp, OldParameterTarget.Find(new[] { matTyp, priTyp }, "Typ", Framing).Parameter);
        Assert.Same(both, OldParameterTarget.Find(new[] { both }, "Material", GenericModels).Parameter);

        OldParameterTarget onlyMaterials = OldParameterTarget.Find(new[] { matTyp }, "Typ", GenericModels);
        Assert.Null(onlyMaterials.Parameter);
        Assert.Equal("the database has it on materials only", onlyMaterials.WhyNot);
    }

    [Fact]
    public void OfSeveral_NoneOrMoreThanOneOnTheCategory_IsNone_AndNamesThem()
    {
        LinkParameter priLaenge = Parameter(7, "PRI", "ABM", "Länge", GenericModels, Framing);
        LinkParameter bauLaenge = Parameter(8, "BAU", "GEO", "Länge", GenericModels);
        LinkParameter[] database = { priLaenge, bauLaenge };

        OldParameterTarget noneOn = OldParameterTarget.Find(database, "Länge", "OST_Walls");
        OldParameterTarget twoOn = OldParameterTarget.Find(database, "Länge", GenericModels);
        OldParameterTarget unknown = OldParameterTarget.Find(database, "Länge", "");

        Assert.Null(noneOn.Parameter);
        Assert.Equal("the database has several of that name, none of them on the family's category: “BAU-GEO-Länge”, “PRI-ABM-Länge”",
            noneOn.WhyNot);
        Assert.Null(twoOn.Parameter);
        Assert.Equal("the database has several of that name on the family's category: “BAU-GEO-Länge”, “PRI-ABM-Länge”", twoOn.WhyNot);
        Assert.Equal(noneOn.WhyNot, unknown.WhyNot);
        Assert.Same(priLaenge, OldParameterTarget.Find(database, "Länge", Framing).Parameter);
    }

    [Fact]
    public void TheSameParameterTwice_IsOne()
    {
        Assert.Same(Laenge, OldParameterTarget.Find(new[] { Laenge, Laenge, null }, "Länge", Framing).Parameter);
    }

    // The views give a parameter no category it couldn't go on: it's on elements then, as before.
    [Fact]
    public void OneWithoutCategories_IsOnElements()
    {
        LinkParameter noCategory = Parameter(14, "PRI", "ABM", "Tiefe");
        LinkParameter matTiefe = Parameter(15, "MAT", "ABM", "Tiefe", LinkParameter.MaterialsCategory);

        Assert.Same(noCategory, OldParameterTarget.Find(new[] { matTiefe, noCategory }, "Tiefe", GenericModels).Parameter);
    }

    // Its name never changed, so a family's Bauteil_ID is never old.
    [Fact]
    public void BauteilId_IsNoneOfThem()
    {
        var bauteilId = new LinkParameter(9, Guid.NewGuid(), "Bauteil_ID", "IDE", "KAT", "Bauteil_ID", "String", null, new[] { GenericModels });

        OldParameterTarget found = OldParameterTarget.Find(new[] { bauteilId }, "Bauteil_ID", GenericModels);

        Assert.Null(found.Parameter);
        Assert.Equal("the database has no parameter of that name", found.WhyNot);
        Assert.Equal(found.WhyNot, OldParameterTarget.Find(new[] { Laenge }, "Höhe", GenericModels).WhyNot);
        Assert.Equal(found.WhyNot, OldParameterTarget.Find(new[] { Laenge }, null, GenericModels).WhyNot);

        var unnamed = new LinkParameter(11, Guid.NewGuid(), "PRI-ABM-", "PRI", "ABM", "", "Double", "m", new[] { GenericModels });
        Assert.Null(OldParameterTarget.Find(new[] { unnamed }, " ", GenericModels).Parameter);
    }

    // Revit finds the database's parameter in the master file by its GUID only.
    [Fact]
    public void OneWithoutAGuid_IsNone()
    {
        var noGuid = new LinkParameter(10, Guid.Empty, "PRI-ABM-Höhe", "PRI", "ABM", "Höhe", "Double", "m", new[] { GenericModels });

        OldParameterTarget found = OldParameterTarget.Find(new[] { noGuid }, "Höhe", GenericModels);

        Assert.Null(found.Parameter);
        Assert.Equal("the database gives “PRI-ABM-Höhe” no GUID", found.WhyNot);
    }

    [Fact]
    public void NeedsTheDatabasesParameters()
    {
        Assert.Throws<ArgumentNullException>(() => OldParameterTarget.Find(null, "Länge", GenericModels));
    }

    private static LinkParameter Parameter(int id, string set, string group, string name, params string[] categories) =>
        new LinkParameter(id, Guid.NewGuid(), set + "-" + group + "-" + name, set, group, name, "Double", "m", categories);
}
