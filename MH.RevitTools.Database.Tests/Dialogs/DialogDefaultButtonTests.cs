using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace MH.RevitTools.Database.Tests.Dialogs;

/// <summary>
/// Revit's TaskDialog takes a default button only once it has that button. Set in the object initializer, a command link
/// (only added after it) or a common button that CommonButtons doesn't hold yet throws "Corresponding button not found.
/// Parameter name: defaultButton" (Yehia's walk of 2026-12-03, the add-in's shared parameter file missing). No dialog runs
/// without Revit, so every one of the three add-ins is read here.
/// </summary>
public sealed class DialogDefaultButtonTests
{
    private static string Folder(string year) => Path.Combine(AppContext.BaseDirectory, "Dialogs", year);

    private static IEnumerable<string> Sources(string year) =>
        Directory.GetFiles(Folder(year), "*.cs.txt", SearchOption.AllDirectories);

    [Theory]
    [InlineData("2024")]
    [InlineData("2026")]
    [InlineData("2027")]
    public void EveryDialogHasItsDefaultButtonWhenItIsSet(string year)
    {
        List<string> problems = Sources(year)
            .SelectMany(path => DefaultButtons.SetTooEarly(File.ReadAllText(path))
                .Select(problem => Path.GetRelativePath(Folder(year), path) + ", " + problem))
            .ToList();

        Assert.Empty(problems);
    }

    // So that the test above can't pass on nothing.
    [Theory]
    [InlineData("2024")]
    [InlineData("2026")]
    [InlineData("2027")]
    public void TheDialogsAreRead(string year)
    {
        Assert.Contains(Path.Combine("Helpers", "PlanungsdatenbankParameterFile.cs.txt"),
            Sources(year).Select(path => Path.GetRelativePath(Folder(year), path)));
        Assert.True(Sources(year).Sum(path => DefaultButtons.Count(File.ReadAllText(path))) >= 5);
    }

    [Fact]
    public void ACommandLinkInTheInitializerIsTooEarly()
    {
        const string source = """
            var dialog = new RevitDialog("Shared parameter file")
            {
                MainInstruction = "The add-in's shared parameter file isn't there.",
                CommonButtons = TaskDialogCommonButtons.Cancel,
                DefaultButton = TaskDialogResult.CommandLink1,
            };
            dialog.AddCommandLink(TaskDialogCommandLinkId.CommandLink1, "Make a new one");
            """;

        Assert.Equal(new[] { "line 5: CommandLink1 in the initializer, before the link is added" }, DefaultButtons.SetTooEarly(source));
    }

    [Fact]
    public void ACommandLinkSetOnceItIsAddedIsFine()
    {
        const string source = """
            var dialog = new RevitDialog("Shared parameter file")
            {
                MainInstruction = "The add-in's shared parameter file isn't there.",
                CommonButtons = TaskDialogCommonButtons.Cancel,
            };
            dialog.AddCommandLink(TaskDialogCommandLinkId.CommandLink1, "Make a new one");
            dialog.DefaultButton = TaskDialogResult.CommandLink1;
            """;

        Assert.Empty(DefaultButtons.SetTooEarly(source));
    }

    [Fact]
    public void ACommandLinkSetBeforeItIsAddedIsTooEarly()
    {
        const string source = """
            var dialog = new TaskDialog("Title");
            dialog.AddCommandLink(TaskDialogCommandLinkId.CommandLink1, "One");
            dialog.DefaultButton = TaskDialogResult.CommandLink2;
            dialog.AddCommandLink(TaskDialogCommandLinkId.CommandLink2, "Two");
            """;

        Assert.Equal(new[] { "line 3: dialog.DefaultButton = CommandLink2 before the dialog has it" }, DefaultButtons.SetTooEarly(source));
    }

    [Theory]
    [InlineData("TaskDialogCommonButtons.Cancel", "Cancel")]
    [InlineData("TaskDialogCommonButtons.Yes | TaskDialogCommonButtons.No", "No")]
    [InlineData("TaskDialogCommonButtons.Close", "Close")]
    public void ACommonButtonTheDialogHoldsIsFine(string common, string button)
    {
        string source = "var question = new TaskDialog(Title)\n{\n    MainInstruction = \"Go on?\",\n    CommonButtons = " + common
            + ",\n    DefaultButton = TaskDialogResult." + button + "\n};\n";

        Assert.Empty(DefaultButtons.SetTooEarly(source));
    }

    [Fact]
    public void ACommonButtonBeforeCommonButtonsIsTooEarly()
    {
        const string source = """
            var question = new TaskDialog(Title)
            {
                DefaultButton = TaskDialogResult.Cancel,
                CommonButtons = TaskDialogCommonButtons.Cancel,
            };
            """;

        Assert.Equal(new[] { "line 3: Cancel before CommonButtons holds it" }, DefaultButtons.SetTooEarly(source));
    }

    [Fact]
    public void ACommonButtonTheDialogHasntIsTooEarly()
    {
        const string source = """
            var question = new TaskDialog(Title)
            {
                CommonButtons = TaskDialogCommonButtons.Close,
                DefaultButton = TaskDialogResult.Ok,
            };
            """;

        Assert.Equal(new[] { "line 4: Ok before CommonButtons holds it" }, DefaultButtons.SetTooEarly(source));
    }

    [Fact]
    public void ACommonButtonSetLaterIsFineWhenTheDialogHasIt()
    {
        const string source = """
            var td = new TaskDialog(title)
            {
                MainInstruction = summary,
                CommonButtons = TaskDialogCommonButtons.Ok,
            };
            td.DefaultButton = TaskDialogResult.Ok;
            """;

        Assert.Empty(DefaultButtons.SetTooEarly(source));
    }

    [Fact]
    public void CommentsStringsAndCharsDontHideTheInitializer()
    {
        const string source = """"
            // The dialog isn't shown before it's ready: { (
            var dialog = new TaskDialog(string.Format("Isn't (it) {0}?", name))
            {
                MainContent = "a \"quoted\" } brace" + @"verbatim "" } " + '}' + $@"{name} ) ",
                /* a { comment ( */
                CommonButtons = TaskDialogCommonButtons.Cancel,
                DefaultButton = TaskDialogResult.CommandLink1,
            };
            """";

        Assert.Equal(new[] { "line 7: CommandLink1 in the initializer, before the link is added" }, DefaultButtons.SetTooEarly(source));
    }
}
