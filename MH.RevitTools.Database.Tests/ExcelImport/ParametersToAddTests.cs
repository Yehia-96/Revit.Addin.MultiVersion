using System;
using System.Collections.Generic;
using System.Linq;
using Revit.Addin._2027.Services.Planungsdatenbank;

namespace MH.RevitTools.Database.Tests.ExcelImport;

/// <summary>
/// The parameters Add Parameters gives a matched element (PARAMETER_PREFIXES.md, step P7): a Planungsdatenbank's element every
/// parameter of the Objektdatenbank, whether its row has a value for it or not; the Material-Bauteilliste's its row's columns,
/// as always. Only which ones: the values stay the row's, and an empty cell or [Modeller] isn't in the row.
/// </summary>
public sealed class ParametersToAddTests
{
    private const string Bauteil = "BAU-KAT-Bauteil";
    private const string Dicke = "BAU-GEO-Dicke";
    private const string Ort = "BAU-ORT-Ort";

    private static readonly ICollection<string> NoneLeftAlone = new HashSet<string>();

    // The workbook's parameters by name, in any case, as the parser keeps them.
    private static ICollection<string> Defined(params string[] names)
    {
        var definitions = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
        foreach (string name in names)
            definitions.Add(name, new object());
        return definitions.Keys;
    }

    // They go into a set, so their order doesn't count.
    private static void Gives(IEnumerable<string> expected, IEnumerable<string> names) =>
        Assert.Equal(expected.OrderBy(name => name, StringComparer.Ordinal), names.OrderBy(name => name, StringComparer.Ordinal));

    // BT-1101-01's row has no Dicke (an empty cell, or [Modeller]) and no Ort: its element gets them all the same.
    [Fact]
    public void APlanungsdatenbanksElement_GetsEveryParameter_ThoughItsRowHasNoValueForIt() =>
        Gives(new[] { Bauteil, Dicke, Ort },
            ParametersToAdd.For(new[] { Bauteil }, Defined(Bauteil, Dicke, Ort), NoneLeftAlone, everyParameter: true));

    [Fact]
    public void APlanungsdatenbankRowWithoutAnyValue_StillGivesEveryParameter() =>
        Gives(new[] { Bauteil, Dicke, Ort },
            ParametersToAdd.For(new string[0], Defined(Bauteil, Dicke, Ort), NoneLeftAlone, everyParameter: true));

    [Fact]
    public void TheMaterialBauteillistesElement_GetsItsRowsColumns_AsAlways() =>
        Gives(new[] { Bauteil, Ort },
            ParametersToAdd.For(new[] { Ort, Bauteil }, Defined(Bauteil, Dicke, Ort), NoneLeftAlone, everyParameter: false));

    // The Material-Bauteilliste's "Modeller" row: what it names is never added, either way.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void OneTheWorkbookLeavesToTheModeller_IsNeverAdded(bool everyParameter) =>
        Gives(new[] { Bauteil, Ort },
            ParametersToAdd.For(new[] { Bauteil, Dicke, Ort }, Defined(Bauteil, Dicke, Ort), new HashSet<string> { Dicke }, everyParameter));

    // Those to leave alone are compared as their own set compares them, where every parameter is given too.
    [Fact]
    public void OneLeftAlone_InAnotherCase_IsLeftAlone_WhereEveryParameterIsGiven() =>
        Gives(new[] { Bauteil },
            ParametersToAdd.For(new string[0], Defined(Bauteil, Dicke), new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "bau-geo-dicke" },
                everyParameter: true));

    // A column without a parameter (one the Parameterliste hasn't): there's nothing to add it from.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AColumnWithoutAParameter_IsNeverAdded(bool everyParameter) =>
        Gives(new[] { Bauteil }, ParametersToAdd.For(new[] { Bauteil, "Bemerkung" }, Defined(Bauteil), NoneLeftAlone, everyParameter));

    // The row's names are the parameters' as the workbook compares them, in any case.
    [Fact]
    public void ARowsColumn_IsItsParameter_InAnyCase() =>
        Gives(new[] { "bau-kat-bauteil" },
            ParametersToAdd.For(new[] { "bau-kat-bauteil" }, Defined(Bauteil), NoneLeftAlone, everyParameter: false));

    // The workbook's own spelling, where every parameter is given.
    [Fact]
    public void EveryParameter_IsNamedAsTheWorkbookNamesIt() =>
        Gives(new[] { Bauteil }, ParametersToAdd.For(new[] { "bau-kat-bauteil" }, Defined(Bauteil), NoneLeftAlone, everyParameter: true));

    [Fact]
    public void NeedsTheRow_TheParameters_AndThoseToLeaveAlone()
    {
        Assert.Throws<ArgumentNullException>(() => ParametersToAdd.For(null, Defined(Bauteil), NoneLeftAlone, true));
        Assert.Throws<ArgumentNullException>(() => ParametersToAdd.For(new[] { Bauteil }, null, NoneLeftAlone, true));
        Assert.Throws<ArgumentNullException>(() => ParametersToAdd.For(new[] { Bauteil }, Defined(Bauteil), null, true));
    }
}
