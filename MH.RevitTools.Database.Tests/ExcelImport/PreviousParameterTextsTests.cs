using System.Collections.Generic;
using System.Linq;
using Revit.Addin._2027.Services.Planungsdatenbank;

namespace MH.RevitTools.Database.Tests.ExcelImport;

/// <summary>What converting a model says: the question, the elements Revit would delete as well, and what it did.</summary>
public sealed class PreviousParameterTextsTests
{
    private static readonly string[] InModel = { "Dicke", "Beschreibung (Bauteilinformation)" };

    private static readonly KeyValuePair<string, IList<string>>[] InFamilies =
    {
        new KeyValuePair<string, IList<string>>("Einbauteil Schiene", new[] { "Typ", "Norm" }),
    };

    private static readonly KeyValuePair<string, IList<string>>[] NoFamilies = new KeyValuePair<string, IList<string>>[0];

    [Fact]
    public void Question_CountsAndNamesThem()
    {
        string instruction = PreviousParameterTexts.QuestionTitle(InModel, InFamilies);
        string content = PreviousParameterTexts.Question(InModel, InFamilies, isWorkshared: false);

        Assert.Equal("This model has 4 parameters with the old names.", instruction);
        Assert.Contains("In the model: Dicke, Beschreibung (Bauteilinformation)", content);
        Assert.Contains("In families: Einbauteil Schiene (Typ, Norm)", content);
        Assert.Contains("Bauteil_ID stays as it is", content);
        Assert.Contains("for every row of the workbook, and the materials", content);
        Assert.Contains("Check the list first", content);
        Assert.DoesNotContain("workshared", content);
    }

    [Fact]
    public void Question_SaysWhatWorksharingMeans() =>
        Assert.Contains("workshared", PreviousParameterTexts.Question(InModel, InFamilies, isWorkshared: true));

    [Fact]
    public void Question_LeavesOutWhatIsntThere()
    {
        Assert.DoesNotContain("In families", PreviousParameterTexts.Question(InModel, NoFamilies, isWorkshared: false));
        Assert.Equal("This model has 1 parameter with the old names.", PreviousParameterTexts.QuestionTitle(new[] { "Dicke" }, NoFamilies));
    }

    // The question shows the first ones; all of them are in its details, so the list can really be checked.
    [Fact]
    public void Question_PointsToTheDetails_WhenItCantShowThemAll()
    {
        string[] many = Enumerable.Range(1, 20).Select(i => "Parameter " + i).ToArray();

        string content = PreviousParameterTexts.Question(many, NoFamilies, isWorkshared: false);

        Assert.Contains("Parameter 15", content);
        Assert.DoesNotContain("Parameter 16", content);
        Assert.Contains("and 5 more (all under the details)", content);
    }

    [Fact]
    public void AllNames_ListsEveryOne()
    {
        string[] many = Enumerable.Range(1, 20).Select(i => "Parameter " + i).ToArray();

        string all = PreviousParameterTexts.AllNames(many, InFamilies);

        Assert.Contains("- Parameter 20", all);
        Assert.Contains("- Einbauteil Schiene: Typ, Norm", all);
    }

    [Fact]
    public void AlsoDeleted_ListsThemAll_UpToFifteen()
    {
        string[] elements = Enumerable.Range(1, 17).Select(i => "Element " + i).ToArray();

        string content = PreviousParameterTexts.AlsoDeleted(elements);

        Assert.Contains("Element 15", content);
        Assert.DoesNotContain("Element 16", content);
        Assert.Contains("and 2 more", content);
        Assert.Equal("Revit would delete 17 other elements with them.", PreviousParameterTexts.AlsoDeletedTitle(elements.Length));
        Assert.Equal("Revit would delete 1 other element with them.", PreviousParameterTexts.AlsoDeletedTitle(1));
    }

    [Fact]
    public void Report_SaysWhatWent_AndWhatDidnt()
    {
        string report = PreviousParameterTexts.Report(2, 3, 1, new[] { "Einbauteil Schiene: it couldn't be loaded back." });

        Assert.Contains("2 parameters from the model", report);
        Assert.Contains("3 from 1 family", report);
        Assert.Contains("Einbauteil Schiene: it couldn't be loaded back.", report);
        Assert.Contains("every row's values, and the materials'", report);
    }

    [Fact]
    public void Report_WithoutProblems_SaysNone() =>
        Assert.DoesNotContain("Not deleted", PreviousParameterTexts.Report(1, 0, 0, new string[0]));

    [Fact]
    public void MaterialsWritten_SaysHowMany_AndWhatWasntAdded()
    {
        Assert.Equal("The materials got their 12 values from the workbook again.",
            PreviousParameterTexts.MaterialsWritten(12, inModel: true, new string[0]));
        Assert.Equal("The materials got their 1 value from the workbook again.\n\n" +
            "Not added to the materials:\n- MAT-BES-Bezeichnung (refused by Revit)",
            PreviousParameterTexts.MaterialsWritten(1, inModel: true, new[] { "MAT-BES-Bezeichnung (refused by Revit)" }));
    }

    // Nothing's wrong then: the materials are made after the parameters (Yehia, 2027-01-02, on "their 0 values": "what is this?").
    [Fact]
    public void MaterialsWritten_WithNoneInTheModel_SaysHowToGetThem() =>
        Assert.Equal("The model has none of the workbook's materials yet, so there were no values to write. Use Create Missing Materials, " +
            "then Populate Material Parameters.", PreviousParameterTexts.MaterialsWritten(0, inModel: false, new string[0]));

    [Fact]
    public void MaterialsWritten_WithNoneWritten_SaysSo_AndWhatWasntAdded() =>
        Assert.Equal("The materials got no values from the workbook.\n\n" +
            "Not added to the materials:\n- MAT-BES-Bezeichnung (refused by Revit)",
            PreviousParameterTexts.MaterialsWritten(0, inModel: true, new[] { "MAT-BES-Bezeichnung (refused by Revit)" }));
}
