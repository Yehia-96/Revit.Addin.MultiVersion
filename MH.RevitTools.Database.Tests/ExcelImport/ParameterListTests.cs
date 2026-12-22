using System;
using System.Collections.Generic;
using System.Linq;
using Revit.Addin._2027.Services.Planungsdatenbank;

namespace MH.RevitTools.Database.Tests.ExcelImport;

/// <summary>
/// Reading the Planungsdatenbank's Parameterliste: one parameter per row, its Revit name by the rule, its GUID, and what's left
/// out and why (PARAMETER_PREFIXES.md).
/// </summary>
public sealed class ParameterListTests
{
    // Row 3 of the office's sheet (2026-12-02): which block each column is in. Column A is the label gutter.
    private static readonly string[] Blocks =
    {
        "Zusatzinfo:", "Datenbank", "Datenbank", "Datenbank", "Datenbank", "Datenbank", "Datenbank", "Datenbank", "Datenbank",
        "Datenbank", "Datenbank", "Datenbank", "Revit", "Revit", "Revit", "Revit", "Revit",
    };

    // Row 4: the titles.
    private static readonly string[] Titles =
    {
        "Parameterinfo:", "Prameter-ID", "Pset-ID", "Parameterset", "Parametergruppen-ID", "Parametergruppe", "Parametername",
        "Input obligat", "Datentyp", "Datenformat", "Einheit", "Wertvorgaben", "Kategorie", "Parametername", "Datentyp", "Einheit",
        "Parameterset, Pset, Bauteilliste",
    };

    // A parameter's row: Nr, Pset-ID, Parameterset, group ID, group, name, then the Revit block.
    private static string[] Row(string nr, string psetId, string set, string groupId, string group, string name, string type,
        string unit, string category, string revitName, string pset) =>
        new[] { "", nr, psetId, set, groupId, group, name, "1", type, "[*]", unit, "[*]", category, revitName, type, unit, pset };

    private static string[] Status(string nr) => Row(nr, "IDE", "IDentifier", "KAT", "Kategorisierung", "Status_ID", "[integer]",
        "[-]", "Allgemeines Modell", "IDE-KAT-Status_ID", "IDentifier");

    private static readonly string[] Dicke = Row("100", "BAU", "Bauteilinformation", "GEO", "Geometrie", "Dicke", "[double]", "[m]",
        "Allgemeines Modell", "BAU-GEO-Dicke", "Bauteilinformation");

    private static readonly string[] Materialname = Row("40", "MAT", "Material", "BES", "Beschreibung", "Materialname", "[string]",
        "[-]", "Material", "MAT-BES-Materialname", "Material");

    private static string[] BauteilId(string revitName) => Row("95", "IDE", "IDentifier", "KAT", "Kategorisierung", "Bauteil_ID",
        "[string]", "[-]", "Allgemeines Modell", revitName, "IDentifier");

    private static string[] With(string[] row, int column, string value)
    {
        string[] changed = (string[])row.Clone();
        changed[column - 1] = value;
        return changed;
    }

    private const int ParameterName = 7;

    // Columns M to Q: the Revit block.
    private const int Category = 13;
    private const int RevitName = 14;
    private const int RevitType = 15;

    [Fact]
    public void Read_GivesEachParameter_ItsRevitNameAndGuid()
    {
        ParameterListResult result = Sheet.Of(Status("1"), Dicke, Materialname).Read();

        Assert.Empty(result.Problems);
        Assert.Empty(result.Notes);
        Assert.Equal(new[] { "IDE-KAT-Status_ID", "BAU-GEO-Dicke", "MAT-BES-Materialname" }, result.Parameters.Select(p => p.RevitName));

        ParameterListRow dicke = result.Parameters[1];
        Assert.Equal("30e2099e-430f-5c4a-920f-5f4562347aab", dicke.Guid.ToString());
        Assert.Equal(8, dicke.SheetRow);
        Assert.Equal("100", dicke.Number);
        Assert.Equal("BAU", dicke.PsetId);
        Assert.Equal("Bauteilinformation", dicke.ParameterSet);
        Assert.Equal("GEO", dicke.GroupId);
        Assert.Equal("Geometrie", dicke.Group);
        Assert.Equal("Dicke", dicke.Name);
        Assert.Equal("Allgemeines Modell", dicke.Category);
        Assert.Equal("BAU-GEO-Dicke", dicke.SheetRevitName);
        Assert.Equal("[double]", dicke.DataType);
        Assert.Equal("[m]", dicke.Unit);
        Assert.Equal("Bauteilinformation", dicke.Pset);
        Assert.Equal("Material", result.Parameters[2].Category);
    }

    // Today's sheet has numbers without a parameter (2, 3, 6, 8 and 35).
    [Fact]
    public void Read_PassesOverNumbersWithoutAParameter()
    {
        ParameterListResult result = Sheet.Of(Status("1"), new[] { "", "2" }, new[] { "", "3" }, Dicke).Read();

        Assert.Equal(new[] { "IDE-KAT-Status_ID", "BAU-GEO-Dicke" }, result.Parameters.Select(p => p.RevitName));
        Assert.Empty(result.Problems);
        Assert.Empty(result.Notes);
    }

    [Theory]
    [InlineData("BAU", "GEO", "Dicke", "BAU-GEO-Dicke")]
    [InlineData(" BAU", "GEO ", " Dicke ", "BAU-GEO-Dicke")]
    [InlineData("IDE", "KAT", "Bauteil_ID", "Bauteil_ID")]
    [InlineData("IDE", "KAT", "Bauteil_IDs", "IDE-KAT-Bauteil_IDs")]
    public void RevitName_FollowsTheRule(string psetId, string groupId, string name, string revitName) =>
        Assert.Equal(revitName, ParameterList.RevitName(psetId, groupId, name));

    // Decision 15: Bauteil_ID keeps its plain name, with the rule's GUID for that name.
    [Fact]
    public void Read_KeepsBauteilIdPlain()
    {
        ParameterListRow bauteilId = Assert.Single(Sheet.Of(BauteilId("Bauteil_ID")).Read().Parameters);

        Assert.Equal("Bauteil_ID", bauteilId.RevitName);
        Assert.Equal("1efa5ed2-da86-565e-80b2-005624701028", bauteilId.Guid.ToString());
    }

    // Today's workbook has IDE-KAT-Bauteil_ID in column N, until the manager writes Bauteil_ID there.
    [Fact]
    public void Read_ListsBauteilId_WhileTheSheetHasItPrefixed()
    {
        ParameterListResult result = Sheet.Of(BauteilId("IDE-KAT-Bauteil_ID")).Read();

        Assert.Empty(result.Parameters);
        string problem = Assert.Single(result.Problems);
        Assert.Contains("row 7 (Nr 95)", problem);
        Assert.Contains("\"IDE-KAT-Bauteil_ID\"", problem);
        Assert.Contains("\"Bauteil_ID\"", problem);
    }

    // The IFC export's file takes Bauteil_ID whatever column N says (decision 15; PARAMETER_PREFIXES.md, step P2c).
    [Fact]
    public void Read_KeepsBauteilIdsRowForTheIfc_WhenOnlyItsRevitColumnIsWrong()
    {
        ParameterListResult result = Sheet.Of(Status("1"), BauteilId("IDE-KAT-Bauteil_ID")).Read();

        Assert.Single(result.Problems);
        Assert.DoesNotContain(result.Parameters, p => p.Name == "Bauteil_ID");
        Assert.NotNull(result.Identity);
        Assert.Equal("Bauteil_ID", result.Identity.RevitName);
        Assert.Equal("IDentifier", result.Identity.Pset);
        Assert.Equal(8, result.Identity.SheetRow);
    }

    [Fact]
    public void Read_GivesBauteilIdsRowAsItsIdentity_WhenItsRight()
    {
        ParameterListResult result = Sheet.Of(BauteilId("Bauteil_ID")).Read();

        Assert.Same(Assert.Single(result.Parameters), result.Identity);
    }

    [Theory]
    [InlineData(RevitType, "")]
    [InlineData(RevitType, "[float]")]
    [InlineData(Category, "Türen")]
    public void Read_HasNoIdentity_WhenBauteilIdsRowIsWrongOtherwise(int column, string value)
    {
        ParameterListResult result = Sheet.Of(With(BauteilId("IDE-KAT-Bauteil_ID"), column, value)).Read();

        Assert.Null(result.Identity);
        Assert.Empty(result.Parameters);
    }

    [Fact]
    public void Read_HasNoIdentity_WithoutBauteilId() => Assert.Null(Sheet.Of(Status("1"), Dicke).Read().Identity);

    // The row the list took, not one beside it that's only wrong in column N.
    [Fact]
    public void Read_GivesTheBauteilIdRowTheListTook_AsItsIdentity()
    {
        ParameterListResult result = Sheet.Of(BauteilId("IDE-KAT-Bauteil_ID"), BauteilId("Bauteil_ID")).Read();

        Assert.Same(Assert.Single(result.Parameters), result.Identity);
        Assert.Equal(8, result.Identity.SheetRow);
    }

    [Fact]
    public void Read_GivesTheFirstBauteilIdRow_WhenRowsAlikeHaveColumnNWrong()
    {
        ParameterListResult result = Sheet.Of(BauteilId("IDE-KAT-Bauteil_ID"), BauteilId("IDE-KAT-Bauteil_ID")).Read();

        Assert.Empty(result.Parameters);
        Assert.Equal(7, result.Identity.SheetRow);
    }

    // As the list takes none of two Bauteil_ID rows that differ, the IFC gets none either.
    [Theory]
    [InlineData("Bauteil_ID")]
    [InlineData("IDE-KAT-Bauteil_ID")]
    public void Read_HasNoIdentity_WhenTwoBauteilIdRowsDiffer(string revitName)
    {
        ParameterListResult result = Sheet.Of(BauteilId(revitName), With(BauteilId(revitName), RevitType, "[integer]")).Read();

        Assert.Empty(result.Parameters);
        Assert.Null(result.Identity);
    }

    [Theory]
    [InlineData("BAU-GEO-Dicke2")]
    [InlineData("BAU-GEO-dicke")]
    [InlineData("")]
    public void Read_LeavesOutARow_WhoseRevitNameIsntTheRules(string revitName)
    {
        ParameterListResult result = Sheet.Of(With(Dicke, RevitName, revitName), Status("1")).Read();

        Assert.Equal(new[] { "IDE-KAT-Status_ID" }, result.Parameters.Select(p => p.RevitName));
        string problem = Assert.Single(result.Problems);
        Assert.Contains("row 7 (Nr 100)", problem);
        Assert.Contains("\"BAU-GEO-Dicke\"", problem);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(5)]
    public void Read_LeavesOutARow_WithoutItsPrefixes(int column)
    {
        ParameterListResult result = Sheet.Of(With(Dicke, column, "")).Read();

        Assert.Empty(result.Parameters);
        Assert.Contains("Pset-ID or Parametergruppen-ID", Assert.Single(result.Problems));
    }

    [Theory]
    [InlineData("[float]")]
    [InlineData("")]
    public void Read_LeavesOutAnUnknownDataType(string type)
    {
        ParameterListResult result = Sheet.Of(With(Dicke, RevitType, type)).Read();

        Assert.Empty(result.Parameters);
        Assert.Contains("data type", Assert.Single(result.Problems));
    }

    [Theory]
    [InlineData("[String]")]
    [InlineData("integer")]
    [InlineData("[gpx]")]
    [InlineData("[url]")]
    [InlineData("[date]")]
    [InlineData("[boolean]")]
    public void Read_KnowsTheListsDataTypes(string type)
    {
        ParameterListResult result = Sheet.Of(With(Dicke, RevitType, type)).Read();

        Assert.Empty(result.Problems);
        Assert.Equal(type, Assert.Single(result.Parameters).DataType);
    }

    // A category gets into the list only once every tool knows it.
    [Theory]
    [InlineData("Türen")]
    [InlineData("")]
    public void Read_LeavesOutAnUnknownCategory(string category)
    {
        ParameterListResult result = Sheet.Of(With(Dicke, Category, category)).Read();

        Assert.Empty(result.Parameters);
        Assert.Contains("category", Assert.Single(result.Problems));
    }

    [Fact]
    public void Read_TakesTheCategory_InAnyCase() =>
        Assert.Empty(Sheet.Of(With(Dicke, Category, "allgemeines modell")).Read().Problems);

    // A parameter on more than one category has them all in its cell, with ";" between (PARAMETER_PREFIXES.md, "Categories").
    [Theory]
    [InlineData("Allgemeines Modell; Material")]
    [InlineData("Material ;Allgemeines Modell;")]
    public void Read_TakesSeveralCategories(string categories)
    {
        ParameterListResult result = Sheet.Of(With(Dicke, Category, categories)).Read();

        Assert.Empty(result.Problems);
        Assert.Equal(categories.Trim(), Assert.Single(result.Parameters).Category);
    }

    [Theory]
    [InlineData("Allgemeines Modell; Türen")]
    [InlineData(" ; ")]
    public void Read_LeavesOutSeveralCategories_WithOneItDoesntKnow(string categories)
    {
        ParameterListResult result = Sheet.Of(With(Dicke, Category, categories)).Read();

        Assert.Empty(result.Parameters);
        Assert.Contains("categor", Assert.Single(result.Problems));
    }

    // Decision 4: today's workbook has IDE-KAT-Status_ID in rows 7 and 82 (Nr 1 and 76), alike. It's one parameter.
    [Fact]
    public void Read_TakesAlikeRowsOnce()
    {
        ParameterListResult result = Sheet.Of(Status("1"), Dicke, Status("76")).Read();

        Assert.Equal(new[] { "IDE-KAT-Status_ID", "BAU-GEO-Dicke" }, result.Parameters.Select(p => p.RevitName));
        Assert.Equal(7, result.Parameters[0].SheetRow);
        Assert.Empty(result.Problems);
        string note = Assert.Single(result.Notes);
        Assert.Contains("row 7 (Nr 1) and row 9 (Nr 76)", note);
    }

    [Theory]
    [InlineData(RevitType, "[string]")]
    [InlineData(Category, "Material")]
    [InlineData(17, "Status")]
    public void Read_LeavesOutRowsOfOneName_ThatDiffer(int column, string value)
    {
        ParameterListResult result = Sheet.Of(Status("1"), With(Status("76"), column, value), Dicke).Read();

        Assert.Equal(new[] { "BAU-GEO-Dicke" }, result.Parameters.Select(p => p.RevitName));
        string problem = Assert.Single(result.Problems);
        Assert.Contains("\"IDE-KAT-Status_ID\"", problem);
        Assert.Contains("row 7 (Nr 1) and row 8 (Nr 76)", problem);
    }

    // Revit can't have both, and their GUIDs would differ.
    [Fact]
    public void Read_LeavesOutTwoSpellingsOfOneName()
    {
        string[] lower = With(With(Dicke, 7, "dicke"), RevitName, "BAU-GEO-dicke");

        ParameterListResult result = Sheet.Of(Dicke, lower, Status("1")).Read();

        Assert.Equal(new[] { "IDE-KAT-Status_ID" }, result.Parameters.Select(p => p.RevitName));
        Assert.Contains("upper and lower case", Assert.Single(result.Problems));
    }

    // An ü written as u and its two dots is the same name as the one ü, as the GUID takes it.
    [Fact]
    public void Read_TakesEachName_InUnicodesComposedForm()
    {
        string[] decomposed = Row("116", "BAU", "Bauteilinformation", "SPE", "Spezifisch", "Betonstahl Güte", "[string]", "[-]",
            "Allgemeines Modell", "BAU-SPE-Betonstahl Güte", "Bauteilinformation");
        string[] composed = With(decomposed, 7, "Betonstahl Güte");

        ParameterListResult result = Sheet.Of(decomposed, composed).Read();

        Assert.Empty(result.Problems);
        ParameterListRow guete = Assert.Single(result.Parameters);
        Assert.Equal("BAU-SPE-Betonstahl Güte", guete.RevitName);
        Assert.Equal("baaa0722-9f61-5b58-bf03-0708792f1b0d", guete.Guid.ToString());
        Assert.Single(result.Notes);
    }

    // The columns are found by their titles: a column put in front moves them all.
    [Fact]
    public void Read_FindsTheColumnsByTheirTitles()
    {
        ParameterListResult result = Sheet.Of(Status("1"), Dicke).WithColumnInFront().Read();

        Assert.Empty(result.Problems);
        Assert.Equal(new[] { "IDE-KAT-Status_ID", "BAU-GEO-Dicke" }, result.Parameters.Select(p => p.RevitName));
        Assert.Equal("Bauteilinformation", result.Parameters[1].Pset);
    }

    // "Revit" written once over its five columns, as in a merged cell.
    [Fact]
    public void Read_TakesTheRevitBlock_FromItsFirstCell()
    {
        string[] blocks = Blocks.Select((block, i) => i > Category - 1 ? "" : block).ToArray();

        ParameterListResult result = Sheet.Of(Dicke).WithBlocks(blocks).Read();

        Assert.Empty(result.Problems);
        Assert.Equal("BAU-GEO-Dicke", Assert.Single(result.Parameters).RevitName);
    }

    [Fact]
    public void Read_WithoutTitles_SaysSo()
    {
        ParameterListResult result = Sheet.Of(Dicke).WithTitles(Titles.Select(_ => "").ToArray()).Read();

        Assert.Empty(result.Parameters);
        Assert.Contains("no row of titles", Assert.Single(result.Problems));
    }

    [Fact]
    public void Read_WithoutRevitBlock_SaysSo()
    {
        ParameterListResult result = Sheet.Of(Dicke).WithBlocks(Blocks.Select(_ => "Datenbank").ToArray()).Read();

        Assert.Empty(result.Parameters);
        Assert.Contains("\"Revit\"", Assert.Single(result.Problems));
    }

    [Theory]
    [InlineData(3, "\"Pset-ID\"")]
    [InlineData(5, "\"Parametergruppen-ID\"")]
    [InlineData(7, "\"Parametername\"")]
    [InlineData(Category, "\"Kategorie\"")]
    [InlineData(RevitName, "\"Parametername\"")]
    [InlineData(RevitType, "\"Datentyp\"")]
    [InlineData(16, "\"Einheit\"")]
    public void Read_WithoutAColumnItNeeds_SaysSo(int column, string title)
    {
        ParameterListResult result = Sheet.Of(Dicke).WithTitles(With(Titles, column, "Sonstiges")).Read();

        Assert.Empty(result.Parameters);
        Assert.Contains(title, Assert.Single(result.Problems));
    }

    // The Pset only matters to the IFC; the number and the Parameterset only to messages.
    [Theory]
    [InlineData(2)]
    [InlineData(4)]
    [InlineData(6)]
    [InlineData(17)]
    public void Read_WithoutAColumnItCanDoWithout_ReadsOn(int column)
    {
        ParameterListResult result = Sheet.Of(Dicke).WithTitles(With(Titles, column, "")).Read();

        Assert.Empty(result.Problems);
        Assert.Equal("BAU-GEO-Dicke", Assert.Single(result.Parameters).RevitName);
    }

    // P8 (PARAMETER_PREFIXES.md): Datentyp (O) one of Revit's data types, in English or German, and the Disziplin in a column after
    // Q, under "Revit" as Q is.
    private static string[] Typed(string[] row, string dataType, string discipline) =>
        WithDiscipline(With(row, RevitType, dataType), discipline);

    private static string[] WithDiscipline(string[] row, string discipline) => row.Concat(new[] { discipline }).ToArray();

    // A colleague's workbook from before: every type comes from Datentyp and Einheit, as before, and nothing's said.
    [Fact]
    public void Read_ABookFromBefore_ReadsAsBefore()
    {
        ParameterListResult result = Sheet.Of(Status("1"), Dicke).Read();

        Assert.Empty(result.Problems);
        Assert.Empty(result.Notes);
        Assert.All(result.Parameters, parameter =>
        {
            Assert.False(parameter.NamesRevitType);
            Assert.Equal("", parameter.Discipline);
        });
    }

    [Fact]
    public void Read_TakesEachRowsDatentypAndDisziplin()
    {
        ParameterListResult result = Sheet.Of(Typed(Dicke, "Länge", "Allgemein"), WithDiscipline(Status("1"), ""))
            .WithDisciplineColumn().Read();

        Assert.Empty(result.Problems);
        Assert.Empty(result.Notes);
        ParameterListRow dicke = result.Parameters[0];
        Assert.Equal("Länge", dicke.DataType);
        Assert.Equal("Allgemein", dicke.Discipline);
        Assert.True(dicke.NamesRevitType);
        Assert.False(result.Parameters[1].NamesRevitType);
    }

    // Without the Disziplin, each of Revit's data types is looked up under Allgemein, as Revit's dialog starts with it.
    [Fact]
    public void Read_TakesRevitsDataTypes_WithoutTheDisziplin()
    {
        ParameterListResult result = Sheet.Of(With(Dicke, RevitType, "Length")).Read();

        Assert.Empty(result.Problems);
        Assert.Empty(result.Notes);
        ParameterListRow dicke = Assert.Single(result.Parameters);
        Assert.True(dicke.NamesRevitType);
        Assert.Equal("", dicke.Discipline);
    }

    // Where the manager puts it doesn't matter, as long as it's under "Revit".
    [Fact]
    public void Read_FindsTheDisziplin_ByItsTitle()
    {
        ParameterListResult result = Sheet.Of(Typed(Dicke, "Länge", "Allgemein")).WithDisciplineColumn().WithColumnInFront().Read();

        Assert.Equal("Allgemein", Assert.Single(result.Parameters).Discipline);
    }

    [Fact]
    public void Read_TakesTheDisziplin_OnlyUnderRevit_AndSaysSo()
    {
        string[] blocks = Blocks.Concat(new[] { "Datenbank" }).ToArray();

        ParameterListResult result = Sheet.Of(Typed(Dicke, "Länge", "Tragwerk")).WithDisciplineColumn().WithBlocks(blocks).Read();

        Assert.Equal("", Assert.Single(result.Parameters).Discipline);
        string problem = Assert.Single(result.Problems);
        Assert.Contains("\"Disziplin\" under \"Datenbank\"", problem);
        Assert.Contains("under Allgemein", problem);
    }

    // The office may keep a Disziplin of its own under "Datenbank": it matters only once a row names one of Revit's data types.
    [Fact]
    public void Read_SaysNothing_OfADisziplinUnderDatenbank_WhenNoRowNamesARevitType()
    {
        string[] blocks = Blocks.Concat(new[] { "Datenbank" }).ToArray();

        ParameterListResult result = Sheet.Of(WithDiscipline(Dicke, "Tragwerk")).WithDisciplineColumn().WithBlocks(blocks).Read();

        Assert.Single(result.Parameters);
        Assert.Empty(result.Problems);
    }

    // [double] in [m] is a Länge under Allgemein whatever the Disziplin says: likely a row half changed, so it's said, and the
    // parameter is made all the same.
    [Fact]
    public void Read_SaysSo_WhenADisziplinIsBesideTheListsOwnDataType()
    {
        ParameterListResult result = Sheet.Of(WithDiscipline(Dicke, "Tragwerk"), WithDiscipline(Status("1"), ""))
            .WithDisciplineColumn().Read();

        Assert.Equal(2, result.Parameters.Count);
        Assert.False(result.Parameters[0].NamesRevitType);
        string problem = Assert.Single(result.Problems);
        Assert.Contains("counts only beside one of Revit's data types in Datentyp", problem);
        Assert.Contains("changes nothing for BAU-GEO-Dicke (Tragwerk, [double]).", problem);
    }

    // The list's own data types come out under Allgemein, so a column filled with it asks for nothing else.
    [Theory]
    [InlineData("Allgemein")]
    [InlineData("common")]
    public void Read_SaysNothing_OfAllgemein_BesideTheListsOwnDataType(string discipline)
    {
        ParameterListResult result = Sheet.Of(WithDiscipline(Dicke, discipline), WithDiscipline(Status("1"), discipline))
            .WithDisciplineColumn().Read();

        Assert.Equal(2, result.Parameters.Count);
        Assert.Empty(result.Problems);
        Assert.Empty(result.Notes);
    }

    // A whole column filled beside the list's own data types is one line, not one for each row.
    [Fact]
    public void Read_SaysADisziplinWithoutEffect_Once_AndCountsTheRest()
    {
        string[][] rows = Enumerable.Range(1, 7)
            .Select(i => WithDiscipline(With(With(Dicke, ParameterName, "Dicke" + i), RevitName, "BAU-GEO-Dicke" + i), "Rohre")).ToArray();

        ParameterListResult result = Sheet.Of(rows).WithDisciplineColumn().Read();

        Assert.Equal(7, result.Parameters.Count);
        string problem = Assert.Single(result.Problems);
        Assert.Contains("BAU-GEO-Dicke5 (Rohre, [double]) and 2 more.", problem);
        Assert.DoesNotContain("Dicke6", problem);
    }

    // The list's own are known here; Revit's are looked up as the import runs, and one Revit hasn't is made as text then.
    [Theory]
    [InlineData("Zeichenkette")]
    [InlineData("Apparent Power")]
    public void Read_TakesAnyNameWithoutBrackets_AsOneOfRevitsDataTypes(string dataType)
    {
        ParameterListResult result = Sheet.Of(With(Dicke, RevitType, dataType)).Read();

        Assert.Empty(result.Problems);
        Assert.True(Assert.Single(result.Parameters).NamesRevitType);
    }

    [Theory]
    [InlineData("[105]")]
    [InlineData("[Länge]")]
    [InlineData("Länge]")]
    public void Read_LeavesOutADataTypeInBrackets_TheListHasnt(string dataType)
    {
        ParameterListResult result = Sheet.Of(With(Dicke, RevitType, dataType)).Read();

        Assert.Empty(result.Parameters);
        Assert.Contains("which the add-in doesn't know", Assert.Single(result.Problems));
    }

    [Theory]
    [InlineData("[double]", false)]
    [InlineData("[String]", false)]
    [InlineData(" [ url ] ", false)]
    [InlineData("[integer]", false)]
    [InlineData("double", false)]
    [InlineData("string", false)]
    [InlineData("boolean", false)]
    [InlineData("Integer", true)]
    [InlineData("url", true)]
    [InlineData("Länge", true)]
    [InlineData("Apparent Power", true)]
    [InlineData("Text", true)]
    [InlineData("[105]", false)]
    [InlineData("[Länge]", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsRevitDataType_IsAnyWithoutBrackets_ButTheListsOwnRevitHasnt(string dataType, bool isRevits)
    {
        Assert.Equal(isRevits, ParameterList.IsRevitDataType(dataType));
    }

    [Fact]
    public void Read_LeavesOutRowsOfOneName_WithAnotherDisziplin()
    {
        ParameterListResult result = Sheet.Of(Typed(Status("1"), "Geschwindigkeit", "HLK"), Typed(Status("76"), "Geschwindigkeit", "Rohre"))
            .WithDisciplineColumn().Read();

        Assert.Empty(result.Parameters);
        Assert.Contains("none is taken", Assert.Single(result.Problems));
    }

    // The list's own data types are the same type under any Disziplin, as in a workbook where only one of the two rows is filled.
    [Fact]
    public void Read_TakesAlikeRowsOnce_WhateverTheDisziplin_BesideTheListsOwnDataType()
    {
        ParameterListResult result = Sheet.Of(WithDiscipline(Status("1"), "Allgemein"), WithDiscipline(Status("76"), ""))
            .WithDisciplineColumn().Read();

        Assert.Single(result.Parameters);
        Assert.Empty(result.Problems);
    }

    [Fact]
    public void Read_TakesAlikeRowsOnce_WithTheirDisziplin()
    {
        ParameterListResult result = Sheet.Of(Typed(Status("1"), "Ganzzahl", "Allgemein"), Typed(Status("76"), "Ganzzahl", "allgemein"))
            .WithDisciplineColumn().Read();

        Assert.Equal("Allgemein", Assert.Single(result.Parameters).Discipline);
        Assert.Empty(result.Problems);
    }

    [Fact]
    public void Read_ListsEachProblem_AndReadsOn()
    {
        ParameterListResult result = Sheet.Of(
            With(Dicke, RevitType, "[float]"), Status("1"), BauteilId("IDE-KAT-Bauteil_ID"), Materialname).Read();

        Assert.Equal(new[] { "IDE-KAT-Status_ID", "MAT-BES-Materialname" }, result.Parameters.Select(p => p.RevitName));
        Assert.Equal(2, result.Problems.Count);
    }

    /// <summary>The sheet as the office has it: "Nr." in row 2, the blocks in row 3, the titles in row 4, a row of hints, and the
    /// parameters from row 7 on.</summary>
    private sealed class Sheet
    {
        private string[] _blocks = Blocks;
        private string[] _titles = Titles;
        private readonly string[][] _rows;
        private bool _columnInFront;

        private Sheet(string[][] rows) => _rows = rows;

        internal static Sheet Of(params string[][] rows) => new Sheet(rows);

        internal Sheet WithBlocks(string[] blocks)
        {
            _blocks = blocks;
            return this;
        }

        internal Sheet WithTitles(string[] titles)
        {
            _titles = titles;
            return this;
        }

        internal Sheet WithColumnInFront()
        {
            _columnInFront = true;
            return this;
        }

        // A column after Q; the row above it is empty, as under merged cells, so it's in Q's block.
        internal Sheet WithDisciplineColumn()
        {
            if (_blocks.Length == Blocks.Length) _blocks = _blocks.Concat(new[] { "" }).ToArray();
            _titles = _titles.Concat(new[] { "Disziplin" }).ToArray();
            return this;
        }

        internal ParameterListResult Read()
        {
            var rows = new List<string[]>
            {
                Array.Empty<string>(),
                new[] { "Nr." },
                _blocks,
                _titles,
                new[] { "", "", "", "", "", "", "", "", "", "", "", "", "", "[\"101\"&\"103\"]", "[105]", "[106]" },
                Array.Empty<string>(),
            };
            rows.AddRange(_rows);
            if (_columnInFront)
                rows = rows.Select((row, i) => new[] { i == 2 ? "Datenbank" : i == 3 ? "Neu" : "x" }.Concat(row).ToList().ToArray()).ToList();

            int lastColumn = rows.Max(row => row.Length);
            return ParameterList.Read((row, column) =>
            {
                string[] cells = rows[row - 1];
                return column <= cells.Length ? cells[column - 1].Trim() : "";
            }, rows.Count, lastColumn);
        }
    }
}
