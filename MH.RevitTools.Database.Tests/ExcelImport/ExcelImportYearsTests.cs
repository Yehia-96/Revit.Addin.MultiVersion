using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Revit.Addin._2027.Services.Planungsdatenbank;

namespace MH.RevitTools.Database.Tests.ExcelImport;

/// <summary>The Excel import is one feature in three projects: its shared files differ in the year only.</summary>
public sealed class ExcelImportYearsTests
{
    private static readonly string[] Years = { "2024", "2026", "2027" };

    private static string Folder(string year) => Path.Combine(AppContext.BaseDirectory, "ExcelImport", year);

    private static string Read(string year, string file) =>
        File.ReadAllText(Path.Combine(Folder(year), file)).Replace("\r\n", "\n").Replace("_" + year, "_YEAR");

    public static IEnumerable<object[]> Files() =>
        from year in new[] { "2024", "2026" }
        from file in Directory.GetFiles(Folder("2027"), "*.cs.txt").Select(Path.GetFileName)
        select new object[] { year, file };

    [Theory]
    [MemberData(nameof(Files))]
    public void EveryYearHasTheSame(string year, string file) => Assert.Equal(Read("2027", file), Read(year, file));

    // So that the test above can't pass on nothing.
    [Theory]
    [InlineData("ProjectParameterBinder.cs.txt")]
    [InlineData("SharedParameterSeeder.cs.txt")]
    [InlineData("SeedMaterialParameters.cs.txt")]
    [InlineData("ParameterRun.cs.txt")]
    [InlineData("SharedParameterNames.cs.txt")]
    [InlineData("WorkbookFile.cs.txt")]
    [InlineData("WorkbookLoader.cs.txt")]
    [InlineData("PlanungsdatenbankParser.cs.txt")]
    [InlineData("ParameterGuids.cs.txt")]
    [InlineData("ParameterList.cs.txt")]
    [InlineData("ParameterListRow.cs.txt")]
    [InlineData("ParameterListResult.cs.txt")]
    [InlineData("SheetColumns.cs.txt")]
    [InlineData("OwnParameterFile.cs.txt")]
    [InlineData("PlanungsdatenbankParameterFile.cs.txt")]
    [InlineData("PreviousNames.cs.txt")]
    [InlineData("PreviousParameterTexts.cs.txt")]
    [InlineData("PreviousParameters.cs.txt")]
    [InlineData("PreviousParameterRemoval.cs.txt")]
    [InlineData("WorkbookDates.cs.txt")]
    [InlineData("IfcPsetFile.cs.txt")]
    [InlineData("SheetGrid.cs.txt")]
    [InlineData("PrefixedNames.cs.txt")]
    [InlineData("ParametersToAdd.cs.txt")]
    [InlineData("ExcelTableRows.cs.txt")]
    [InlineData("RevitTypeCatalog.cs.txt")]
    [InlineData("UnitSymbols.cs.txt")]
    [InlineData("ListedTypes.cs.txt")]
    [InlineData("RevitTypesFromRevit.cs.txt")]
    [InlineData("RevitTypeNames.cs.txt")]
    [InlineData("TypeTrials.cs.txt")]
    [InlineData("TypeTrialFile.cs.txt")]
    public void TheFileIsAmongThem(string file) => Assert.Contains(file, Directory.GetFiles(Folder("2027")).Select(Path.GetFileName));

    // 2024's project lists its files.
    [Theory]
    [InlineData(@"Helpers\ProjectParameterBinder.cs")]
    [InlineData(@"Services\ParameterRun.cs")]
    [InlineData(@"Services\SharedParameterNames.cs")]
    [InlineData(@"Services\Planungsdatenbank\WorkbookFile.cs")]
    [InlineData(@"Services\Planungsdatenbank\ParameterGuids.cs")]
    [InlineData(@"Services\Planungsdatenbank\ParameterList.cs")]
    [InlineData(@"Services\Planungsdatenbank\ParameterListRow.cs")]
    [InlineData(@"Services\Planungsdatenbank\ParameterListResult.cs")]
    [InlineData(@"Services\Planungsdatenbank\SheetColumns.cs")]
    [InlineData(@"Services\Planungsdatenbank\OwnParameterFile.cs")]
    [InlineData(@"Helpers\PlanungsdatenbankParameterFile.cs")]
    [InlineData(@"Services\Planungsdatenbank\PreviousNames.cs")]
    [InlineData(@"Services\Planungsdatenbank\PreviousParameterTexts.cs")]
    [InlineData(@"Helpers\PreviousParameters.cs")]
    [InlineData(@"Helpers\PreviousParameterRemoval.cs")]
    [InlineData(@"Services\Planungsdatenbank\WorkbookDates.cs")]
    [InlineData(@"Services\Planungsdatenbank\IfcPsetFile.cs")]
    [InlineData(@"Services\Planungsdatenbank\PrefixedNames.cs")]
    [InlineData(@"Services\Planungsdatenbank\ParametersToAdd.cs")]
    [InlineData(@"Tables\Services\ExcelTableRows.cs")]
    [InlineData(@"Services\Planungsdatenbank\RevitTypeCatalog.cs")]
    [InlineData(@"Services\Planungsdatenbank\UnitSymbols.cs")]
    [InlineData(@"Services\Planungsdatenbank\ListedTypes.cs")]
    [InlineData(@"Services\Planungsdatenbank\RevitTypesFromRevit.cs")]
    [InlineData(@"Services\Planungsdatenbank\RevitTypeNames.cs")]
    [InlineData(@"Services\Planungsdatenbank\TypeTrials.cs")]
    [InlineData(@"Services\Planungsdatenbank\TypeTrialFile.cs")]
    public void The2024Project_HasTheFile(string file) =>
        Assert.Contains("<Compile Include=\"" + file + "\" />", File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "AddinUpdate", "2024", "Revit.Addin.2024.csproj.txt")));

    // One type Revit can't read back makes all of a shared parameter file unreadable, and every later run fails on it (2026-12-22):
    // so each type a workbook names is tried first, the add-in's own file is opened before it's used, and one that new parameters
    // made unreadable goes back to what it was. The files are the same in every year (EveryYearHasTheSame).
    [Fact]
    public void AFileRevitCantRead_IsntMade_AndIsntUsed()
    {
        Assert.Contains("type => Trials.Passes(type.TypeId, typeId => TypeTrialFile.ComesBack(app, typeId))", Read("2027", "RevitTypesFromRevit.cs.txt"));
        Assert.Contains("if (there && CanRead(app, path)) return path;", Read("2027", "PlanungsdatenbankParameterFile.cs.txt"));

        string seeder = Read("2027", "SharedParameterSeeder.cs.txt");
        Assert.Contains("missing = names.Missing(NamesIn(OpenAgain(app, spPath, before)));", seeder);
        Assert.Contains("OwnParameterFile.PutBack(path, before)", seeder);
    }

    // A value of another kind than the parameter isn't written, or Parameter.SetMultiple throws and nothing of the run is: a
    // Bauteilnummer that a family has as a text, or Revit's own "Typ".
    [Theory]
    [InlineData("2024")]
    [InlineData("2026")]
    [InlineData("2027")]
    public void OnlyWhatFitsIsWritten(string year)
    {
        string text = Read(year, Path.Combine("Own", "SeedProjectElementsParameters.cs.txt"));
        string meta = Read(year, Path.Combine("Own", "ParamMetaData.cs.txt"));

        // Each value goes through ValueFor, which fits it; converted by itself, one that doesn't fit would be written.
        Assert.Equal(2, text.Split("ParamMetaData.ValueFor(").Length);
        Assert.DoesNotContain("ParamMetaData.ConvertValue(", text);
        Assert.Contains("return Fitting(parameter, ConvertValue(doc, meta, raw), raw);", meta);
        Assert.Contains("public static ParameterValue Fitting(", meta);
    }

    // The Revit data type the Parameterliste's Datentyp names under its Disziplin makes the parameter, and its values are
    // converted from the unit its Einheit chose (PARAMETER_PREFIXES.md, P8); for the list's own, as [double], Datentyp and
    // Einheit decide as before. ListedTypesTests has the rule; the years' own files have to use it.
    [Theory]
    [InlineData("2024")]
    [InlineData("2026")]
    [InlineData("2027")]
    public void EveryYear_TakesTheTypeTheListNames(string year)
    {
        string meta = Read(year, Path.Combine("Own", "ParamMetaData.cs.txt"));

        Assert.Contains("get { return Spec ?? SpecMap(Datatype, Unit); }", meta);
        Assert.Contains("public static ParameterValue ConvertValue(Document doc, ParamMetaData meta, string raw)", meta);
    }

    // A [double] in [N] or [kN] is Revit's Last, in [kg] or [t] its Masse, as the IFC session's table has them (MH-PSETS.md, its
    // reply of 2026-12-19), and the values are converted from that unit.
    [Theory]
    [InlineData("2024")]
    [InlineData("2026")]
    [InlineData("2027")]
    public void EveryYear_MakesForceAndMass(string year)
    {
        string meta = Read(year, Path.Combine("Own", "ParamMetaData.cs.txt"));

        Assert.Contains("case \"n\":\n                        case \"kn\":\n                            return SpecTypeId.Force;", meta);
        Assert.Contains("case \"kg\":\n                        case \"t\":\n                            return SpecTypeId.Mass;", meta);
        Assert.Contains("spec == SpecTypeId.Force || spec == SpecTypeId.Mass;", meta);
        Assert.Contains("case \"kn\": return UnitTypeId.Kilonewtons;", meta);
        Assert.Contains("case \"t\": return UnitTypeId.Tonnes;", meta);
    }

    // An Einheit such as [grad] or [t] means the same beside one of Revit's data types (UnitSymbols) as beside a [double].
    [Theory]
    [InlineData("2024")]
    [InlineData("2026")]
    [InlineData("2027")]
    public void EveryYear_ReadsTheListsUnitsAlike_BesideACodeAndARevitType(string year)
    {
        string meta = Read(year, Path.Combine("Own", "ParamMetaData.cs.txt"));
        string cases = meta.Split("ForgeTypeId SourceUnit(string unit)")[1].Split("default: return null;")[0];
        RevitUnit[] shown =
        {
            new("grad", "Gradians"), new("T", "usTonnesMass"), new("m", "Meters"), new("cm", "Centimeters"), new("mm", "Millimeters"),
            new("m²", "SquareMeters"), new("m³", "CubicMeters"), new("°", "Degrees"), new("N", "Newtons"), new("kN", "Kilonewtons"),
            new("kg", "Kilograms"), new("t", "Tonnes"),
        };

        var written = new List<string>();
        int read = 0;
        foreach (Match match in Regex.Matches(cases, "case \"([^\"]+)\":(?: return UnitTypeId\\.(\\w+);)?"))
        {
            written.Add(match.Groups[1].Value);
            if (!match.Groups[2].Success) continue;
            Assert.All(written, unit => Assert.Equal(match.Groups[2].Value, UnitSymbols.Find("[" + unit + "]", shown)?.UnitId));
            read += written.Count;
            written.Clear();
        }
        Assert.Equal(13, read);
    }

    // P8 lets the Parameterliste name another type for a parameter a model has already, which keeps its own: a value converted for
    // the new type would go in wrong, unseen. And a Ja/Nein takes "Ja" for yes.
    [Theory]
    [InlineData("2024")]
    [InlineData("2026")]
    [InlineData("2027")]
    public void EveryYear_PutsAValueIn_ForTheTypeTheParameterHas(string year)
    {
        string meta = Read(year, Path.Combine("Own", "ParamMetaData.cs.txt"));
        string elements = Read(year, Path.Combine("Own", "SeedProjectElementsParameters.cs.txt"));

        Assert.Contains("return ParamMetaData.ValueFor(projectDoc, parameter, meta, value);", elements);
        Assert.Contains("ForgeTypeId own = parameter.Definition.GetDataType();", meta);
        Assert.Contains("Helpers.SeedMaterialParameters.TryParseBoolLike(raw, out yes)", meta);
        Assert.Contains("if (parameter.StorageType == StorageType.Double && own != meta.DataTypeRevit)", meta);
        Assert.Contains("|| !UnitUtils.IsValidUnit(own, unit)) return null;", meta);
        // A measure whose row has no unit Revit takes isn't guessed to be in the project's.
        Assert.Contains("if (meta.SpecUnit == null || !double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out value))", meta);
        // The Material-Bauteilliste states no unit, and goes by as it always did.
        Assert.Contains("bool statesUnits = meta.Spec != null || meta.Unit != null;", meta);
    }

    // A Planungsdatenbank's matched element gets every parameter of the Objektdatenbank, into its family or onto its category
    // alike (PARAMETER_PREFIXES.md, step P7); the Material-Bauteilliste's its row's, as always. ParametersToAddTests has the rule.
    [Theory]
    [InlineData("2024")]
    [InlineData("2026")]
    [InlineData("2027")]
    public void EveryYear_GivesAPlanungsdatenbanksElementEveryParameter(string year)
    {
        string text = Read(year, Path.Combine("Own", "SeedProjectElementsParameters.cs.txt"));

        Assert.Contains("bool everyParameter = keyFormat == ExcelFormat.Planungsdatenbank;", text);
        Assert.Equal(3, text.Split("ParametersToAdd.For(expectedParams.Keys, parameterMeta.Keys, ExcelParser.ParametersToIgnore, everyParameter)").Length);
        Assert.DoesNotContain("foreach (string paramName in expectedParams.Keys)", text);
    }

    // So every matched family gets them all: a parameter the family refuses is said and the others still go in, and the family
    // is closed whatever happens, rather than one refusal ending the run with a family left open.
    [Theory]
    [InlineData("2024")]
    [InlineData("2026")]
    [InlineData("2027")]
    public void EveryYear_SaysWhatAFamilyRefuses_AndGoesOn(string year)
    {
        string text = Read(year, Path.Combine("Own", "SeedProjectElementsParameters.cs.txt"));

        Assert.Matches(@"try\s*\{\s*fm\.AddParameter\(extDef, meta\.GroupNameRevit, true\);\s*addedCount\+\+;\s*\}\s*catch \(Exception ex\) when \(IsRevitRefusal\(ex\)\)", text);
        Assert.Matches(@"finally\s*\{\s*//[^\n]*\n\s*famDoc\.Close\(false\);", text);
        Assert.Equal(2, text.Split("famDoc.Close(false);").Length);
    }

    // Revit's ReInsert takes a parameter, with its values, off the categories it isn't given. One place calls it, and gives it all.
    [Theory]
    [InlineData("SeedMaterialParameters.cs.txt")]
    [InlineData(@"Own\SeedProjectElementsParameters.cs.txt")]
    public void OnlyTheBinder_BindsParameters(string file)
    {
        foreach (string year in Years)
        {
            string text = Read(year, file.Replace('\\', Path.DirectorySeparatorChar));
            Assert.DoesNotContain("Insert(def", text);
            Assert.Contains("ProjectParameterBinder.Add(", text);
        }
    }
}
