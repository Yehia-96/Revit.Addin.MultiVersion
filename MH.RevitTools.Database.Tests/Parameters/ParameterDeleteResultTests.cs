using System;
using MH.RevitTools.Database.Parameters;

namespace MH.RevitTools.Database.Tests.Parameters;

/// <summary>What Delete old parameters did (P4c), in the model and in families.</summary>
public sealed class ParameterDeleteResultTests
{
    [Fact]
    public void WithProblem_KeepsWhatWasDeleted()
    {
        ParameterDeleteResult result = new ParameterDeleteResult(new[] { "Typ" }, null, 4, 2).WithProblem("Dicke: left as it is.");

        Assert.Equal(new[] { "Typ" }, result.Deleted);
        Assert.Equal(new[] { "Dicke: left as it is." }, result.Problems);
        Assert.Equal(4, result.FromFamilies);
        Assert.Equal(2, result.Families);
    }

    [Fact]
    public void Failed_DeletedNothing_AndSaysWhy()
    {
        ParameterDeleteResult result = ParameterDeleteResult.Failed("Revit couldn't start the change. Nothing was deleted.");

        Assert.Empty(result.Deleted);
        Assert.Equal(new[] { "Revit couldn't start the change. Nothing was deleted." }, result.Problems);
        Assert.Equal(0, result.Count);
    }

    [Fact]
    public void WithoutLists_HasEmptyOnes()
    {
        var result = new ParameterDeleteResult(null, null);

        Assert.Empty(result.Deleted);
        Assert.Empty(result.Problems);
        Assert.Equal(0, result.FromFamilies);
        Assert.Equal(0, result.Families);
    }

    [Fact]
    public void Then_AddsTheFamiliesToTheModels()
    {
        var model = new ParameterDeleteResult(new[] { "Typ", "Dicke" }, new[] { "Breite: left as it is." });
        var families = new ParameterDeleteResult(null, new[] { "Konsole: it couldn't be loaded back, so it keeps its old parameters." }, 5, 2);

        ParameterDeleteResult both = model.Then(families);

        Assert.Equal(new[] { "Typ", "Dicke" }, both.Deleted);
        Assert.Equal(new[] { "Breite: left as it is.", "Konsole: it couldn't be loaded back, so it keeps its old parameters." },
            both.Problems);
        Assert.Equal(5, both.FromFamilies);
        Assert.Equal(2, both.Families);
        Assert.Equal(7, both.Count);
        Assert.Throws<ArgumentNullException>(() => model.Then(null));
    }

    // The guard (Yehia, 2026-12-06: "the guard should instead simply rename the family parameter and retain the value", then
    // "Pleas just make it rename it to the parameter name with prefix").
    [Fact]
    public void TheRenamed_AreCarriedThrough_ButDontCountAsDeleted()
    {
        var laenge = new RenamedFamilyParameter("Anker", "Länge", "PRI-ABM-Länge");
        var material = new RenamedFamilyParameter("Konsole", "Material", "PRI-BES-Material");
        var model = new ParameterDeleteResult(new[] { "Typ" }, null);
        var families = new ParameterDeleteResult(null, null, 2, 1, new[] { laenge, null, material });

        ParameterDeleteResult both = model.Then(families).WithProblem("Dicke: left as it is.");

        Assert.Equal(new[] { laenge, material }, both.Renamed);
        Assert.Equal(3, both.Count);
        Assert.Empty(model.Renamed);
        Assert.Equal(new[] { laenge, material }, families.Then(model).Renamed);
    }

    [Fact]
    public void ARenamedOne_NeedsBothNames_AndTrimsThem()
    {
        var renamed = new RenamedFamilyParameter(null, " Länge (Abmessungen) ", " PRI-ABM-Länge ");

        Assert.Equal("", renamed.FamilyName);
        Assert.Equal("Länge (Abmessungen)", renamed.OldName);
        Assert.Equal("PRI-ABM-Länge", renamed.NewName);
        Assert.Throws<ArgumentException>(() => new RenamedFamilyParameter("Anker", " ", "PRI-ABM-Länge"));
        Assert.Throws<ArgumentException>(() => new RenamedFamilyParameter("Anker", "Länge", null));
    }

    [Fact]
    public void EachFamilyCounted_GaveAtLeastOneParameter()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ParameterDeleteResult(null, null, -1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ParameterDeleteResult(null, null, 1, 2));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ParameterDeleteResult(null, null, 0, -1));
    }
}
