using System;
using System.Collections.Generic;
using Revit.Addin._2027.Services.Planungsdatenbank;

namespace MH.RevitTools.Database.Tests.ExcelImport;

/// <summary>
/// The Parameterliste's Datentyp and Disziplin pick one of Revit's data types as Revit's parameter dialog has them, in English or
/// German (PARAMETER_PREFIXES.md, P8); one that can't be is made as Allgemein / Text, with why (Yehia, 2026-12-19).
/// </summary>
public sealed class RevitTypeCatalogTests
{
    private static ParameterListRow Row(string dataType, string unit, string discipline = "", string name = "Dicke") =>
        new(8, "100", "BAU", "Bauteilinformation", "GEO", "Geometrie", name, "Allgemeines Modell",
            ParameterList.RevitName("BAU", "GEO", name), dataType, unit, "Bauteilinformation", discipline);

    private static RevitTypeChoice Chosen(ParameterListRow row, RevitTypeCatalog catalog = null)
    {
        RevitTypeChoice choice = (catalog ?? RevitTypesAsShown.German).Choose(row, out string problem);
        Assert.Null(problem);
        Assert.False(choice.IsFallback);
        return choice;
    }

    // Made as text, and why, naming the row.
    private static string AsText(ParameterListRow row, RevitTypeCatalog catalog = null)
    {
        RevitTypeChoice choice = (catalog ?? RevitTypesAsShown.German).Choose(row, out string problem);
        Assert.Same(RevitTypeChoice.Text, choice);
        Assert.Contains("BAU-GEO-Dicke", problem);
        Assert.Contains("row 8 (Nr 100)", problem);
        return problem;
    }

    [Fact]
    public void Choose_TakesTheDatentyp_UnderItsDisziplin()
    {
        RevitTypeChoice choice = Chosen(Row("Länge", "[m]", "Allgemein"));

        Assert.Equal(RevitTypesAsShown.Length, choice.Type.TypeId);
        Assert.Equal(RevitTypeKind.Measure, choice.Kind);
        Assert.Equal("m", choice.Unit.Symbol);
        Assert.Equal(RevitTypesAsShown.Meters, choice.Unit.UnitId);
    }

    // As Revit's dialog starts with Allgemein.
    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Choose_TakesAllgemein_ForAnEmptyDisziplin(string discipline)
    {
        Assert.Equal(RevitTypesAsShown.Length, Chosen(Row("Länge", "[m]", discipline)).Type.TypeId);
    }

    // Either language for either column, whichever language Revit runs in, in any case.
    [Theory]
    [InlineData(true, "Länge", "Allgemein")]
    [InlineData(true, "Length", "Common")]
    [InlineData(true, "Length", "Allgemein")]
    [InlineData(true, "länge", "COMMON")]
    [InlineData(false, "Länge", "Allgemein")]
    [InlineData(false, "Length", "Common")]
    [InlineData(false, "LENGTH", "")]
    public void Choose_TakesEnglishOrGerman(bool german, string dataType, string discipline)
    {
        RevitTypeCatalog catalog = german ? RevitTypesAsShown.German : RevitTypesAsShown.English;

        Assert.Equal(RevitTypesAsShown.Length, Chosen(Row(dataType, "[m]", discipline), catalog).Type.TypeId);
    }

    // The type by the name the running Revit shows, whatever the row calls it.
    [Fact]
    public void Choose_GivesTheTypeAsRevitShowsIt()
    {
        Assert.Equal("Länge", Chosen(Row("Length", "[m]")).Type.Name);
        Assert.Equal("Length", Chosen(Row("Länge", "[m]"), RevitTypesAsShown.English).Type.Name);
    }

    // Revit has Geschwindigkeit in HLK and in Rohre, among others: the Disziplin says which.
    [Theory]
    [InlineData("Geschwindigkeit", "HLK", RevitTypesAsShown.HvacVelocity)]
    [InlineData("Geschwindigkeit", "Rohre", RevitTypesAsShown.PipingVelocity)]
    [InlineData("Velocity", "HVAC", RevitTypesAsShown.HvacVelocity)]
    [InlineData("Velocity", "Piping", RevitTypesAsShown.PipingVelocity)]
    public void Choose_TellsTheDisciplinesApart_WhenTwoHaveTheName(string dataType, string discipline, string typeId)
    {
        Assert.Equal(typeId, Chosen(Row(dataType, "[m/s]", discipline)).Type.TypeId);
    }

    [Theory]
    [InlineData("Scheinleistung", "Elektro", "[VA]")]
    [InlineData("Apparent Power", "Electrical", "[kVA]")]
    [InlineData("Rohrdimension", "Rohre", "[mm]")]
    [InlineData("Pipe Size", "Piping", "[mm]")]
    [InlineData("Last", "Tragwerk", "[kN]")]
    [InlineData("Force", "Structural", "[N]")]
    public void Choose_TakesTheTypesOfEachDisziplin(string dataType, string discipline, string unit)
    {
        Assert.Equal(RevitTypeKind.Measure, Chosen(Row(dataType, unit, discipline)).Kind);
    }

    [Theory]
    [InlineData("Text", "Text")]
    [InlineData("Mehrzeiliger Text", "Text")]
    [InlineData("Multiline Text", "Text")]
    [InlineData("URL", "Url")]
    [InlineData("Ganzzahl", "Integer")]
    [InlineData("Integer", "Integer")]
    [InlineData("Ja/Nein", "YesNo")]
    [InlineData("Yes/No", "YesNo")]
    [InlineData("Zahl", "Number")]
    public void Choose_TakesATypeWithoutUnits_WithoutAUnit(string dataType, string kind)
    {
        RevitTypeChoice choice = Chosen(Row(dataType, "[-]"));

        Assert.Equal(kind, choice.Kind.ToString());
        Assert.Null(choice.Unit);
    }

    // A number holds its value as written, whatever Einheit the row has.
    [Fact]
    public void Choose_GivesANumberNoUnit_EvenBesideOne()
    {
        Assert.Null(Chosen(Row("Zahl", "[m]")).Unit);
    }

    [Theory]
    [InlineData("Tragwerk", "Stabdurchmesser", "[mm]", "mm")]
    [InlineData("Allgemein", "Fläche", "[m2]", "m²")]
    [InlineData("Allgemein", "Fläche", "[m²]", "m²")]
    [InlineData("Allgemein", "Winkel", "[grad]", "°")]
    [InlineData("Tragwerk", "Last", "[kN]", "kN")]
    [InlineData("Structural", "Force", "[KN]", "kN")]
    public void Choose_FindsTheUnit_ByItsSymbol(string discipline, string dataType, string unit, string symbol)
    {
        Assert.Equal(symbol, Chosen(Row(dataType, unit, discipline)).Unit.Symbol);
        Assert.Equal(symbol, Chosen(Row(dataType, unit, discipline), RevitTypesAsShown.English).Unit.Symbol);
    }

    // A load in tonnes: Revit's T is the US ton-force, so its values stay out, and the problem names units that work.
    [Fact]
    public void Choose_FindsNoUnit_ForALastInT_AndNamesRevitsForces()
    {
        RevitTypeChoice choice = RevitTypesAsShown.German.Choose(Row("Last", "[t]", "Tragwerk"), out string problem);

        Assert.Equal("Last", choice.Type.Name);
        Assert.Null(choice.Unit);
        Assert.EndsWith("has the Einheit \"[t]\", which Revit hasn't for Last: the parameter is made, but as Last it gets no values. " +
            "Revit's units for Last are: N, kN, Tf.", problem);
    }

    [Fact]
    public void Choose_MakesText_ForADisziplinRevitHasnt_AndNamesRevits()
    {
        string problem = AsText(Row("Länge", "[m]", "Geometrie"));

        Assert.Contains("\"Geometrie\"", problem);
        Assert.Contains("so it's made as Allgemein / Text.", problem);
        Assert.Contains("Allgemein (Common), Elektro (Electrical), HLK (HVAC), Rohre (Piping), Tragwerk (Structural)", problem);
    }

    // Stabdurchmesser is Tragwerk's: under Allgemein it isn't found, and the problem says where it is.
    [Fact]
    public void Choose_MakesText_ForATypeOfAnotherDisziplin_AndSaysWhose()
    {
        string problem = AsText(Row("Stabdurchmesser", "[mm]", "Allgemein"));

        Assert.EndsWith("has the Datentyp \"Stabdurchmesser\", which Revit hasn't under Allgemein, so it's made as Allgemein / Text. " +
            "Revit has it under Tragwerk.", problem);
    }

    // Allgemein's as Revit shows them, but Material, which the add-in can't fill.
    [Fact]
    public void Choose_MakesText_ForANameRevitHasntAnywhere_AndNamesTheDisziplinsTypes()
    {
        string problem = AsText(Row("Zeichenkette", "[-]"));

        Assert.EndsWith("has the Datentyp \"Zeichenkette\", which Revit hasn't under Allgemein, so it's made as Allgemein / Text. " +
            "Revit's data types under Allgemein are: Fläche, Ganzzahl, Ja/Nein, Länge, Mehrzeiliger Text, Text, URL, Winkel, Zahl.", problem);
    }

    // Revit has up to 46 in one: named with every row, a few wrong ones would fill the screen.
    [Fact]
    public void Choose_NamesADisziplinsTypes_Once()
    {
        var listed = new HashSet<string>();
        string Problem(string discipline)
        {
            RevitTypesAsShown.German.Choose(Row("Zeichenkette", "[-]", discipline), out string problem, listed);
            return problem;
        }

        Assert.Contains("Revit's data types under Allgemein are: ", Problem(""));
        Assert.EndsWith("so it's made as Allgemein / Text.", Problem("Common"));
        Assert.Contains("Revit's data types under Rohre are: Geschwindigkeit, Rohrdimension.", Problem("Piping"));
        Assert.EndsWith("so it's made as Allgemein / Text.", Problem("Rohre"));
    }

    // Made with the type Revit has there, and what keeps its values out. As text it would stay text once the Einheit is filled
    // in, as a parameter's type can't change.
    private static string Unfilled(ParameterListRow row, string typeId)
    {
        RevitTypeChoice choice = RevitTypesAsShown.German.Choose(row, out string problem);
        Assert.False(choice.IsFallback);
        Assert.Equal(typeId, choice.Type.TypeId);
        Assert.Null(choice.Unit);
        Assert.Contains("BAU-GEO-Dicke", problem);
        Assert.Contains("the parameter is made, but", problem);
        Assert.DoesNotContain("made as", problem);
        return problem;
    }

    [Fact]
    public void Choose_TakesATypeThatHoldsAnElement_AndSaysItCantBeFilled()
    {
        Assert.Contains("an element of the model", Unfilled(Row("Material", "[-]"), "autodesk.spec.aec:material-1.0.0"));
    }

    // Yehia's own example, on a row without an Einheit: Apparent Power under Electrical all the same.
    [Theory]
    [InlineData("Apparent Power", "Electrical", "[-]", "has \"[-]\"")]
    [InlineData("Scheinleistung", "Elektro", "", "has none")]
    public void Choose_TakesAMeasureWithoutAUnit_AndSaysItsValuesNeedOne(string dataType, string discipline, string unit, string says)
    {
        string problem = Unfilled(Row(dataType, unit, discipline), RevitTypesAsShown.ApparentPower);

        // The Datentyp as the row has it, so it can be found there.
        Assert.Contains("has the Datentyp \"" + dataType + "\", whose values need an Einheit, and the row " + says, problem);
        Assert.Contains("Revit's units for Scheinleistung are: VA, kVA.", problem);
    }

    [Fact]
    public void Choose_TakesTheType_WhenRevitHasntTheEinheitForIt_AndNamesItsUnits()
    {
        string problem = Unfilled(Row("Länge", "[kg]"), RevitTypesAsShown.Length);

        Assert.Contains("the Einheit \"[kg]\", which Revit hasn't for Länge", problem);
        Assert.Contains("Revit's units for Länge are: m, mm.", problem);
    }

    // As for Stationen on 2026-12-22, whose units Revit shows without one: "Revit's units for Stationing are: ."
    [Fact]
    public void Choose_SaysSo_WhenRevitShowsNoSymbolForTheUnits()
    {
        var unnamed = new RevitTypeCatalog(
            new[] { new RevitType("Allgemein", "Länge", "one", RevitTypeKind.Measure, Array.Empty<RevitUnit>()) }, "Allgemein");

        Assert.False(unnamed.Choose(Row("Länge", "[m]"), out string problem).IsFallback);
        Assert.EndsWith("as Länge it gets no values. Revit shows no symbol for its units, so a workbook can't name one.", problem);
    }

    [Fact]
    public void Choose_MakesText_ForANameTheDisziplinHasTwice()
    {
        var meter = new RevitUnit("m", RevitTypesAsShown.Meters);
        var twice = new RevitTypeCatalog(new[]
        {
            new RevitType("Allgemein", "Länge", "one", RevitTypeKind.Measure, new[] { meter }),
            new RevitType("Allgemein", "Länge", "two", RevitTypeKind.Measure, new[] { meter }),
        }, "Allgemein");

        Assert.Contains("twice", AsText(Row("Länge", "[m]"), twice));
    }

    // Revit writes some type into a shared parameter file and can't open the file afterwards (2026-12-22). Nothing can be of such a
    // type, so its parameter is made as that of a type Revit hasn't is.
    [Fact]
    public void Choose_MakesText_ForATypeRevitCantReadBack()
    {
        RevitTypeCatalog catalog = RevitTypesAsShown.ThatReadsBack(type => type.TypeId != RevitTypesAsShown.Length);

        Assert.EndsWith("has the Datentyp \"Length\", which Revit can't read back from a shared parameter file, so it's made as Allgemein / Text.",
            AsText(Row("Length", "[m]"), catalog));
        Assert.Equal(RevitTypesAsShown.ApparentPower, Chosen(Row("Scheinleistung", "[VA]", "Elektro"), catalog).Type.TypeId);
    }

    // Trying one writes a file, so only the types a workbook uses are.
    [Fact]
    public void Choose_TriesTheTypeItTakes_AndNoOther()
    {
        var tried = new List<string>();
        RevitTypeCatalog catalog = RevitTypesAsShown.ThatReadsBack(type =>
        {
            tried.Add(type.TypeId);
            return true;
        });

        Chosen(Row("Länge", "[m]"), catalog);
        AsText(Row("Zeichenkette", "[-]"), catalog);
        AsText(Row("Länge", "[m]", "Elektro"), catalog);

        Assert.Equal(new[] { RevitTypesAsShown.Length }, tried);
    }

    // In an English Revit the problem names Revit's Common as it shows it.
    [Fact]
    public void Choose_SaysAsRevitShowsIt_WhatItsMadeAs()
    {
        Assert.Contains("so it's made as Common / Text.", AsText(Row("Zeichenkette", "[-]"), RevitTypesAsShown.English));
    }

    [Fact]
    public void Text_IsAFallback_OfTextKind()
    {
        Assert.True(RevitTypeChoice.Text.IsFallback);
        Assert.Equal(RevitTypeKind.Text, RevitTypeChoice.Text.Kind);
        Assert.Null(RevitTypeChoice.Text.Type);
        Assert.Null(RevitTypeChoice.Text.Unit);
    }

    [Fact]
    public void Disciplines_AreRevitsOnce_InOrder_WithTheirOtherNames()
    {
        Assert.Equal(new[] { "Allgemein (Common)", "Elektro (Electrical)", "HLK (HVAC)", "Rohre (Piping)", "Tragwerk (Structural)" },
            RevitTypesAsShown.German.Disciplines);
        Assert.Equal(new[] { "Common (Allgemein)", "Electrical (Elektro)", "HVAC (HLK)", "Piping (Rohre)", "Structural (Tragwerk)" },
            RevitTypesAsShown.English.Disciplines);
    }
}

/// <summary>Finding a workbook's unit, such as [mm], among Revit's for a type.</summary>
public sealed class UnitSymbolsTests
{
    private static readonly RevitUnit[] Units =
    {
        new("m", "meters"), new("mm", "millimeters"), new("m²", "squareMeters"), new("m³", "cubicMeters"), new("°", "degrees"),
    };

    [Theory]
    [InlineData("[mm]", "mm")]
    [InlineData("mm", "mm")]
    [InlineData(" [ m ] ", "m")]
    [InlineData("[m2]", "m²")]
    [InlineData("[m3]", "m³")]
    [InlineData("[grad]", "°")]
    public void Find_TakesTheSymbol_AndTheWorkbooksOtherSpellings(string unit, string symbol)
    {
        Assert.Equal(symbol, UnitSymbols.Find(unit, Units).Symbol);
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("[-]")]
    [InlineData("-")]
    [InlineData("[]")]
    [InlineData("[cm]")]
    public void Find_GivesNone_ForNoUnitOrOneNotAmongThem(string unit)
    {
        Assert.Null(UnitSymbols.Find(unit, Units));
    }

    // Mega and milli differ in case only, so a case-blind match counts only when one unit fits.
    [Fact]
    public void Find_IgnoresCase_OnlyWhenOneUnitFits()
    {
        RevitUnit[] newtons = { new("MN", "meganewtons"), new("mN", "millinewtons"), new("kN", "kilonewtons") };

        Assert.Equal("meganewtons", UnitSymbols.Find("[MN]", newtons).UnitId);
        Assert.Equal("millinewtons", UnitSymbols.Find("[mN]", newtons).UnitId);
        Assert.Null(UnitSymbols.Find("[mn]", newtons));
        Assert.Equal("kilonewtons", UnitSymbols.Find("[KN]", newtons).UnitId);

        // Without an m too: two fit, so it's neither.
        RevitUnit[] alike = { new("Pa", "pascals"), new("pA", "picoamperes") };
        Assert.Equal("pascals", UnitSymbols.Find("[Pa]", alike).UnitId);
        Assert.Null(UnitSymbols.Find("[PA]", alike));
    }

    // A German and an English Revit show some units otherwise: the workbook's own mean the same in both.
    [Theory]
    [InlineData("[grad]")]
    [InlineData("[Grad]")]
    [InlineData("[°]")]
    public void Find_TakesGradForDegrees_NeverForRevitsGradians(string unit)
    {
        Assert.Equal("degrees", UnitSymbols.Find(unit, RevitUnits.EnglishAngle).UnitId);
        Assert.Equal("degrees", UnitSymbols.Find(unit, RevitUnits.GermanAngle).UnitId);
    }

    [Theory]
    [InlineData("[t]")]
    [InlineData("[T]")]
    public void Find_TakesTForTheMetricTon_NeverForTheUsOne(string unit)
    {
        Assert.Equal("tonnes", UnitSymbols.Find(unit, RevitUnits.EnglishMass).UnitId);
        Assert.Equal("tonnes", UnitSymbols.Find(unit, RevitUnits.GermanMass).UnitId);
    }

    // A mass isn't a force: 10 t would go in as 89 kN, Revit's T being the US ton-force.
    [Theory]
    [InlineData("[t]")]
    [InlineData("[T]")]
    [InlineData("[kg]")]
    public void Find_GivesNone_ForAMassUnderAForce(string unit)
    {
        Assert.Null(UnitSymbols.Find(unit, RevitUnits.EnglishForce));
        Assert.Null(UnitSymbols.Find(unit, RevitUnits.GermanForce));
    }

    [Fact]
    public void Find_TakesRevitsMetricTonForce_AsRevitShowsIt()
    {
        Assert.Equal("tonnesForce", UnitSymbols.Find("[Tf]", RevitUnits.EnglishForce).UnitId);
        Assert.Equal("tonnesForce", UnitSymbols.Find("[tf]", RevitUnits.GermanForce).UnitId);
    }

    // Revit calls the US ton Tons, and Tonnen in German: in a workbook that's the metric one, so it's asked for as [t].
    [Theory]
    [InlineData("[Tonnen]")]
    [InlineData("[Tons]")]
    [InlineData("[ST]")]
    public void Find_GivesNone_ForTheUsTon(string unit)
    {
        Assert.Null(UnitSymbols.Find(unit, RevitUnits.EnglishMass));
        Assert.Null(UnitSymbols.Find(unit, RevitUnits.GermanMass));
        Assert.Null(UnitSymbols.Find(unit, RevitUnits.EnglishForce));
        Assert.Null(UnitSymbols.Find(unit, RevitUnits.GermanForce));
    }

    // Revit has the one of each: taken for the other, a value would be wrong a thousand million times over.
    [Theory]
    [InlineData("[mPa]", "MPa")]
    [InlineData("[mN/m²]", "MN/m²")]
    [InlineData("[mW]", "MW")]
    [InlineData("[MV]", "mV")]
    public void Find_NeverTakesMilliForMega(string unit, string symbol)
    {
        Assert.Null(UnitSymbols.Find(unit, new[] { new RevitUnit(symbol, "other") }));
    }

    [Theory]
    [InlineData("[Mpa]", "MPa")]
    [InlineData("[KVA]", "kVA")]
    [InlineData("[l/s]", "L/s")]
    [InlineData("[KN/m²]", "kN/m²")]
    public void Find_TakesAnotherCase_WhenOneUnitFits(string unit, string symbol)
    {
        Assert.Equal(symbol, UnitSymbols.Find(unit, new[] { new RevitUnit("m", "meters"), new RevitUnit(symbol, "one") }).Symbol);
    }

    // As a German and an English Revit show the same unit.
    [Theory]
    [InlineData("[J/(kg·°C)]", "J/(kg · ° C)")]
    [InlineData("[kgCO₂e/m²]", "kg CO₂e/m²")]
    [InlineData("[kN / m²]", "kN/m²")]
    public void Find_LeavesSpacesOut(string unit, string symbol)
    {
        Assert.Equal("one", UnitSymbols.Find(unit, new[] { new RevitUnit(symbol, "one") }).UnitId);
    }

    // What a problem offers instead has to work: each finds its own unit.
    [Fact]
    public void Writable_LeavesOutWhatMeansAnotherUnitInAWorkbook()
    {
        Assert.Equal(new[] { "°", "rad" }, UnitSymbols.Writable(RevitUnits.EnglishAngle));
        Assert.Equal(new[] { "°", "rad", "gon" }, UnitSymbols.Writable(RevitUnits.GermanAngle));
        Assert.Equal(new[] { "kg", "t", "lbm", "lb" }, UnitSymbols.Writable(RevitUnits.GermanMass));
        Assert.Equal(new[] { "N", "kN", "daN", "MN", "kip", "kgf", "Tf", "lbf", "lb" }, UnitSymbols.Writable(RevitUnits.EnglishForce));
    }
}

/// <summary>Revit 2027's units for Winkel, Masse and Last, from its own files, as an English and a German Revit show them.</summary>
internal static class RevitUnits
{
    internal static readonly RevitUnit[] EnglishAngle = { new("°", "degrees"), new("rad", "radians"), new("grad", "gradians") };
    internal static readonly RevitUnit[] GermanAngle = { new("°", "degrees"), new("rad", "radians"), new("gon", "gradians") };

    internal static readonly RevitUnit[] EnglishMass = Mass("Tons");
    internal static readonly RevitUnit[] GermanMass = Mass("Tonnen");
    internal static readonly RevitUnit[] EnglishForce = Force("Tons");
    internal static readonly RevitUnit[] GermanForce = Force("Tonnen");

    private static RevitUnit[] Mass(string usTons) => new RevitUnit[]
    {
        new("kg", "kilograms"), new("t", "tonnes"), new("lbm", "poundsMass"), new("lb", "poundsMass"),
        new("ST", "autodesk.unit.unit:usTonnesMass-1.0.1"), new("T", "autodesk.unit.unit:usTonnesMass-1.0.1"),
        new(usTons, "autodesk.unit.unit:usTonnesMass-1.0.1"),
    };

    private static RevitUnit[] Force(string usTons) => new RevitUnit[]
    {
        new("N", "newtons"), new("kN", "kilonewtons"), new("daN", "dekanewtons"), new("MN", "meganewtons"), new("kip", "kips"),
        new("kgf", "kilogramsForce"), new("Tf", "tonnesForce"), new("lbf", "poundsForce"), new("lb", "poundsForce"),
        new("STf", "autodesk.unit.unit:usTonnesForce-1.0.1"), new("Tonsf", "autodesk.unit.unit:usTonnesForce-1.0.1"),
        new("ST", "autodesk.unit.unit:usTonnesForce-1.0.1"), new("T", "autodesk.unit.unit:usTonnesForce-1.0.1"),
        new(usTons, "autodesk.unit.unit:usTonnesForce-1.0.1"),
    };
}

/// <summary>
/// Some of Revit's data types as a German or an English Revit gives them: by Revit's ids, each with the name the running Revit
/// shows and Revit's English and German names besides (<see cref="RevitTypeNames"/>), as the add-in reads them when it runs.
/// </summary>
internal static class RevitTypesAsShown
{
    internal const string Length = "autodesk.spec.aec:length-2.0.1";
    internal const string HvacVelocity = "autodesk.spec.aec.hvac:velocity-2.0.0";
    internal const string PipingVelocity = "autodesk.spec.aec.piping:velocity-2.0.0";
    internal const string ApparentPower = "autodesk.spec.aec.electrical:apparentPower-2.0.0";
    internal const string Meters = "autodesk.unit.unit:meters-1.0.1";

    private const string Common = "autodesk.spec:discipline-1.0.0";
    private const string Electrical = "autodesk.spec.discipline:electrical-1.0.0";
    private const string Hvac = "autodesk.spec.discipline:hvac-1.0.0";
    private const string Piping = "autodesk.spec.discipline:piping-1.0.0";
    private const string Structural = "autodesk.spec.discipline:structural-1.0.0";

    internal static readonly RevitTypeCatalog German = Catalog(german: true);
    internal static readonly RevitTypeCatalog English = Catalog(german: false);

    /// <summary>The German one, of a Revit that reads back only the types this says so of.</summary>
    internal static RevitTypeCatalog ThatReadsBack(Func<RevitType, bool> readsBack) => Catalog(german: true, readsBack);

    private static RevitTypeCatalog Catalog(bool german, Func<RevitType, bool> readsBack = null)
    {
        RevitUnit meter = new("m", Meters), millimeter = new("mm", "autodesk.unit.unit:millimeters-1.0.1");
        RevitUnit perSecond = new("m/s", "autodesk.unit.unit:metersPerSecond-1.0.1");

        RevitType Type(string discipline, string typeId, RevitTypeKind kind, params RevitUnit[] units) =>
            new(Shown(discipline, german), Shown(typeId, german), typeId, kind, units,
                RevitTypeNames.Of(discipline), RevitTypeNames.Of(typeId));

        return new RevitTypeCatalog(new[]
        {
            Type(Common, "autodesk.spec:spec.string-2.0.0", RevitTypeKind.Text),
            Type(Common, "autodesk.spec.aec:multilineText-2.0.0", RevitTypeKind.Text),
            Type(Common, "autodesk.spec.string:url-2.0.0", RevitTypeKind.Url),
            Type(Common, "autodesk.spec:spec.int64-2.0.0", RevitTypeKind.Integer),
            Type(Common, "autodesk.spec:spec.bool-1.0.0", RevitTypeKind.YesNo),
            Type(Common, "autodesk.spec.aec:number-2.0.0", RevitTypeKind.Number),
            Type(Common, Length, RevitTypeKind.Measure, meter, millimeter),
            Type(Common, "autodesk.spec.aec:area-2.0.0", RevitTypeKind.Measure, new RevitUnit("m²", "autodesk.unit.unit:squareMeters-1.0.1")),
            Type(Common, "autodesk.spec.aec:angle-2.0.0", RevitTypeKind.Measure, new RevitUnit("°", "autodesk.unit.unit:degrees-1.0.1"),
                new RevitUnit(german ? "gon" : "grad", "autodesk.unit.unit:gradians-1.0.1")),
            Type(Common, "autodesk.spec.aec:material-1.0.0", RevitTypeKind.Other),
            Type(Electrical, ApparentPower, RevitTypeKind.Measure,
                new RevitUnit("VA", "autodesk.unit.unit:voltAmperes-1.0.1"), new RevitUnit("kVA", "autodesk.unit.unit:kilovoltAmperes-1.0.1")),
            Type(Structural, "autodesk.spec.aec.structural:barDiameter-2.0.0", RevitTypeKind.Measure, meter, millimeter),
            Type(Structural, "autodesk.spec.aec.structural:force-2.0.0", RevitTypeKind.Measure,
                new RevitUnit("N", "autodesk.unit.unit:newtons-1.0.1"), new RevitUnit("kN", "autodesk.unit.unit:kilonewtons-1.0.1"),
                new RevitUnit("Tf", "autodesk.unit.unit:tonnesForce-1.0.1"), new RevitUnit("T", "autodesk.unit.unit:usTonnesForce-1.0.1")),
            Type(Hvac, HvacVelocity, RevitTypeKind.Measure, perSecond),
            Type(Piping, PipingVelocity, RevitTypeKind.Measure, perSecond),
            Type(Piping, "autodesk.spec.aec.piping:pipeSize-2.0.0", RevitTypeKind.Measure, millimeter),
        }, Shown(Common, german), readsBack);
    }

    // The name a German or an English Revit shows: Revit's own, from its name files.
    private static string Shown(string typeId, bool german)
    {
        IReadOnlyList<string> names = RevitTypeNames.Of(typeId);
        Assert.NotEmpty(names);
        return german ? names[^1] : names[0];
    }
}
