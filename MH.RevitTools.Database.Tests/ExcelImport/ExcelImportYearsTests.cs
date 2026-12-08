using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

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
    public void The2024Project_HasTheFile(string file) =>
        Assert.Contains("<Compile Include=\"" + file + "\" />", File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "AddinUpdate", "2024", "Revit.Addin.2024.csproj.txt")));

    // A value of another kind than the parameter isn't written, or Parameter.SetMultiple throws and nothing of the run is: a
    // Bauteilnummer that a family has as a text, or Revit's own "Typ".
    [Theory]
    [InlineData("2024")]
    [InlineData("2026")]
    [InlineData("2027")]
    public void OnlyWhatFitsIsWritten(string year)
    {
        string text = Read(year, Path.Combine("Own", "SeedProjectElementsParameters.cs.txt"));

        Assert.Equal(2, text.Split("ParamMetaData.ConvertValue(").Length);
        Assert.Matches(@"ParamMetaData\.Fitting\(\s+parameter, ParamMetaData\.ConvertValue\(", text);
        Assert.Contains("public static ParameterValue Fitting(", Read(year, Path.Combine("Own", "ParamMetaData.cs.txt")));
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
