using System;
using System.Linq;
using MH.RevitTools.Database.Link;
using MH.RevitTools.Database.Linking;
using MH.RevitTools.Database.Parameters;

namespace MH.RevitTools.Database.Tests.Parameters;

public sealed class ParameterCheckTextsTests
{
    private static readonly LinkParameter Dicke = new(61, Guid.NewGuid(), "Dicke", "BAU", "GEO", "Dicke", "Double", "m", new[] { "OST_GenericModel" });
    private static readonly LinkParameter Breite = new(62, Guid.NewGuid(), "Breite", "BAU", "GEO", "Breite", "Double", "m", new[] { "OST_GenericModel" });

    [Fact]
    public void Subtitle_NamesTheMasterFile_AndWhenStudioWroteIt()
    {
        MasterParameterFile file = MasterFileText.Read(MasterFileText.With((Dicke.Guid, "Dicke", "LENGTH")));
        TimeZoneInfo plusOne = TimeZoneInfo.CreateCustomTimeZone("Test+1", TimeSpan.FromHours(1), "Test+1", "Test+1");

        var parts = ParameterCheckTexts.Subtitle(file, plusOne);

        Assert.Equal(
            "The link finds each parameter by its GUID from the master shared parameter file, MH_Parameter.txt (2026-11-19), "
            + "and Bauteil_ID by its name.",
            string.Concat(parts.Select(p => p.Text)));
        Assert.Equal(TextStyle.Code, parts[1].Style);
    }

    [Fact]
    public void OldNamesHint_NamesAFew_AndPointsToDeletingThemHere_OrToTheExcelImport()
    {
        var dicke = new LinkParameter(61, Guid.NewGuid(), "BAU-GEO-Dicke", "BAU", "GEO", "Dicke", "Double", "m", new[] { "OST_GenericModel" });
        ModelBinding[] Model(params string[] names) =>
            names.Select(name => new ModelBinding(name, Guid.NewGuid(), true, new[] { "OST_GenericModel" })).ToArray();
        string Hint(params string[] names) =>
            string.Concat(ParameterCheckTexts.OldNamesHint(ParameterCheck.Run(new[] { dicke }, null, Model(names))).Select(p => p.Text));

        Assert.Equal(
            "This model still has 5.3.x's names. “Dicke”, “dicke (Bauteil)”, “Dicke (Geometrie)” and 1 more are old names of "
            + "database parameters. Delete them first: here, then Add the new ones and apply their values in the Database pane; "
            + "or with Add Parameters to Families and the Planungsdatenbank, which also makes and fills the new ones. Add alone "
            + "would put the new ones beside them.",
            Hint("Dicke (Material)", "Dicke (Geometrie)", "dicke (Bauteil)", "Dicke"));
        Assert.Equal(
            "This model still has 5.3.x's names. “Dicke” is the old name of a database parameter. Delete it first: here, then Add "
            + "the new one and apply its values in the Database pane; or with Add Parameters to Families and the Planungsdatenbank, "
            + "which also makes and fills the new one. Add alone would put the new one beside it.",
            Hint("Dicke"));
        Assert.Equal(TextStyle.Strong, ParameterCheckTexts.OldNamesHint(ParameterCheck.Run(new[] { dicke }, null, Model("Dicke")))[0].Style);
        Assert.Empty(ParameterCheckTexts.OldNamesHint(ParameterCheck.Run(new[] { dicke }, null, Model("BAU-GEO-Dicke"))));
    }

    // Delete old parameters (P4c): the button beside the hint, and the question it asks first.
    [Fact]
    public void DeleteOld_AsksFirst_NamingEachOldName_AndWhatComesAfter()
    {
        ParameterCheck two = ParameterCheck.Run(Prefixed, null, new[] { Other("Dicke", 1), Other("Breite (Geometrie)", 2) });
        ParameterCheck one = ParameterCheck.Run(Prefixed, null, new[] { Other("Dicke", 1) });
        ParameterCheck none = ParameterCheck.Run(Prefixed, null, Array.Empty<ModelBinding>());

        Assert.Equal("Delete 2 old parameters…", ParameterCheckTexts.DeleteOldButton(two));
        Assert.Equal("Delete 1 old parameter…", ParameterCheckTexts.DeleteOldButton(one));
        Assert.Equal("", ParameterCheckTexts.DeleteOldButton(none));
        Assert.Equal("Delete 2 old parameters?", ParameterCheckTexts.DeleteOldTitle(two));
        Assert.Equal("Delete “Dicke”?", ParameterCheckTexts.DeleteOldTitle(one));
        Assert.Equal(
            "These are 5.3.x's names of database parameters. Deleting them deletes their values in every element and on every "
            + "category:\n\n• Breite (Geometrie)\n• Dicke\n\nCheck that none of them is someone else's. Then Add puts the new "
            + "parameters in, where they're missing, and Apply in the Database pane fills them for the elements the database has. "
            + "A family that has one of them too loses it as well: it's opened, cleaned and loaded back, keeping the project's "
            + "type values. Where a family uses one itself, in a formula, a dimension or a nested element, it's renamed instead, "
            + "to the database's name with its prefix, and keeps its values. Undo puts the model's back in one step, and each "
            + "family's in one of its own.",
            ParameterCheckTexts.DeleteOldQuestion(two));
        Assert.Equal(
            "This is 5.3.x's name of a database parameter. Deleting it deletes its values in every element and on every "
            + "category:\n\n• Dicke\n\nCheck that it isn't someone else's. Then Add puts the new parameter in, where it's missing, "
            + "and Apply in the Database pane fills it for the elements the database has. A family that has it too loses it as "
            + "well: it's opened, cleaned and loaded back, keeping the project's type values. Where a family uses it itself, in a "
            + "formula, a dimension or a nested element, it's renamed instead, to the database's name with its prefix, and keeps "
            + "its values. Undo puts the model's back in one step, and each family's in one of its own.",
            ParameterCheckTexts.DeleteOldQuestion(one));
        Assert.Equal("", ParameterCheckTexts.DeleteOldDetails(two));
    }

    // P4c, families too (Yehia, 2026-12-05: "Please make it so it deletes also family parameters").
    [Fact]
    public void OldNamesHint_SaysInHowManyFamilies()
    {
        string Hint(ModelBinding[] model, params FamilySharedParameters[] families) =>
            string.Concat(ParameterCheckTexts.OldNamesHint(ParameterCheck.Run(Prefixed, null, model, null, families)).Select(p => p.Text));
        FamilySharedParameters konsole = Family("Konsole", "Breite", "Dicke"), anker = Family("Anker", "Dicke (Geometrie)");

        Assert.StartsWith(
            "This model still has 5.3.x's names. “Dicke”, “Breite” and “Dicke (Geometrie)” are old names of database parameters, "
            + "in the model and in 2 families. Delete them first: here,",
            Hint(new[] { Other("Dicke", 1) }, konsole, anker));
        Assert.StartsWith(
            "This model still has 5.3.x's names. “Dicke (Geometrie)” is the old name of a database parameter, in a family. Delete "
            + "it first: here,",
            Hint(Array.Empty<ModelBinding>(), anker));
    }

    [Fact]
    public void DeleteOld_WithFamilies_CountsThemAll_AndListsEachFamilyWithItsNames()
    {
        ParameterCheck check = ParameterCheck.Run(Prefixed, null, new[] { Other("Dicke", 1), Other("Breite", 2) }, null,
            new[] { Family("Konsole", "Dicke", "Dicke (Geometrie)", "Breite", "Breite (Geometrie)"), Family("Anker", "Breite") });

        Assert.Equal("Delete 7 old parameters…", ParameterCheckTexts.DeleteOldButton(check));
        Assert.Equal("Delete 7 old parameters?", ParameterCheckTexts.DeleteOldTitle(check));
        Assert.Equal(
            "These are 5.3.x's names of database parameters. Deleting them deletes their values in every element and on every "
            + "category:\n\nIn the model:\n• Breite\n• Dicke\n\nIn 2 families (all of them under the details):\n• Anker: “Breite”\n"
            + "• Konsole: “Breite”, “Breite (Geometrie)”, “Dicke” and 1 more\n\nCheck that none of them is someone else's. Then Add "
            + "puts the new parameters in, where they're missing, and Apply in the Database pane fills them for the elements the "
            + "database has. Each family is opened, cleaned and loaded back, keeping the project's type values; one that has one of "
            + "the model's old parameters too loses it as well. Where a family uses one itself, in a formula, a dimension or a "
            + "nested element, it's renamed instead, to the database's name with its prefix, and keeps its values. Undo puts the "
            + "model's back in one step, and each family's in one of its own. Schedules and view filters are asked about for the "
            + "model's, not the families': check those afterwards.",
            ParameterCheckTexts.DeleteOldQuestion(check));
        Assert.Equal(
            "In the model:\nBreite\nDicke\n\nIn 2 families:\nAnker: Breite\nKonsole: Breite, Breite (Geometrie), Dicke, "
            + "Dicke (Geometrie)",
            ParameterCheckTexts.DeleteOldDetails(check));
    }

    [Fact]
    public void DeleteOld_InFamiliesOnly_SaysNothingAboutCategories_OrTheModelsUndo()
    {
        ParameterCheck one = ParameterCheck.Run(Prefixed, null, Array.Empty<ModelBinding>(), null, new[] { Family("Konsole", "Dicke") });
        ParameterCheck two = ParameterCheck.Run(Prefixed, null, Array.Empty<ModelBinding>(), null,
            new[] { Family("Konsole", "Dicke"), Family("Anker", "Breite") });

        Assert.Equal("Delete “Dicke” from the family “Konsole”?", ParameterCheckTexts.DeleteOldTitle(one));
        Assert.Equal("Delete 1 old parameter…", ParameterCheckTexts.DeleteOldButton(one));
        Assert.Equal(
            "This is 5.3.x's name of a database parameter. Deleting it deletes its values in every element:\n\nIn a family:\n"
            + "• Konsole: “Dicke”\n\nCheck that it isn't someone else's. Then Add puts the new parameter in, where it's missing, and "
            + "Apply in the Database pane fills it for the elements the database has. The family is opened, cleaned and loaded "
            + "back, keeping the project's type values. Where the family uses it itself, in a formula, a dimension or a nested "
            + "element, it's renamed instead, to the database's name with its prefix, and keeps its values. Undo puts the family "
            + "back. Schedules and view filters that use it aren't asked about: check those afterwards.",
            ParameterCheckTexts.DeleteOldQuestion(one));
        Assert.EndsWith(
            "Each family is opened, cleaned and loaded back, keeping the project's type values. Where a family uses one itself, in "
            + "a formula, a dimension or a nested element, it's renamed instead, to the database's name with its prefix, and keeps "
            + "its values. Undo puts each family back in a step of its own. Schedules and view filters that use them aren't asked "
            + "about: check those afterwards.",
            ParameterCheckTexts.DeleteOldQuestion(two));
        Assert.Equal("", ParameterCheckTexts.DeleteOldDetails(two));
        Assert.Equal(new[] { "Delete it", "Keep it" }, ParameterCheckTexts.DeleteOldAnswers(one).Select(a => a.Label));
    }

    [Fact]
    public void DeleteOldQuestion_ListsTenFamilies_AndTheDetailsAllOfThem()
    {
        FamilySharedParameters[] families = Enumerable.Range(1, 12).Select(i => Family("F" + i.ToString("00"), "Dicke")).ToArray();
        ParameterCheck check = ParameterCheck.Run(Prefixed, null, Array.Empty<ModelBinding>(), null, families);

        string question = ParameterCheckTexts.DeleteOldQuestion(check);

        Assert.Contains("In 12 families (all of them under the details):\n• F01: “Dicke”\n", question);
        Assert.Contains("• F10: “Dicke”\nand 2 more families\n\n", question);
        Assert.DoesNotContain("F11", question);
        Assert.EndsWith("F11: Dicke\nF12: Dicke", ParameterCheckTexts.DeleteOldDetails(check));
    }

    [Fact]
    public void DeleteOldTip_CountsTheFamiliesToo()
    {
        ParameterCheck check = ParameterCheck.Run(Prefixed, null, Array.Empty<ModelBinding>(), null, new[] { Family("Konsole", "Dicke") });

        Assert.Equal(
            "Add can't put the new parameters in while the master file can't be read, so nothing is deleted until it can.",
            ParameterCheckTexts.DeleteOldTip(check));
    }

    [Fact]
    public void DeletedOld_SaysWhatWentFromTheModel_AndFromHowManyFamilies()
    {
        static string Text(ParameterDeleteResult result) => string.Concat(ParameterCheckTexts.DeletedOld(result).Select(p => p.Text));

        Assert.Equal(
            "Deleted 15 old parameters from the model and 40 from 6 families. Add puts the new ones in, where they're missing; then "
            + "apply their values in the Database pane.",
            Text(new ParameterDeleteResult(Enumerable.Range(1, 15).Select(i => "P" + i), null, 40, 6)));
        Assert.Equal(
            "Deleted 1 old parameter from a family. Add puts the new one in, where it's missing; then apply its values in the "
            + "Database pane.",
            Text(new ParameterDeleteResult(null, null, 1, 1)));
        Assert.Equal(
            "Deleted 1 old parameter from the model and 3 from 2 families, not all. Konsole: it couldn't be loaded back, so it "
            + "keeps its old parameters.",
            Text(new ParameterDeleteResult(new[] { "Typ" },
                new[] { "Konsole: it couldn't be loaded back, so it keeps its old parameters." }, 3, 2)));
    }

    // The guard (Yehia, 2026-12-06: "the guard should instead simply rename the family parameter and retain the value", then
    // "Pleas just make it rename it to the parameter name with prefix").
    [Fact]
    public void DeletedOld_NamesTheRenamed_WhichKeptTheirValues()
    {
        static string Text(ParameterDeleteResult result) => string.Concat(ParameterCheckTexts.DeletedOld(result).Select(p => p.Text));
        var laenge = new RenamedFamilyParameter("Anker", "Länge", "PRI-ABM-Länge");
        var material = new RenamedFamilyParameter("Konsole", "Material", "PRI-BES-Material");
        var breite = new RenamedFamilyParameter("Konsole", "Breite (Abmessungen)", "PRI-ABM-Breite");
        var hoehe = new RenamedFamilyParameter("", "Höhe", "PRI-ABM-Höhe");
        const string Loaded = "Konsole: it couldn't be loaded back, so it keeps its old parameters.";

        Assert.Equal(
            "Deleted 3 old parameters from 2 families. Renamed 1 that its family uses, keeping its values: “Länge” to "
            + "“PRI-ABM-Länge” in Anker. Add puts the new ones in, where they're missing; then apply their values in the "
            + "Database pane.",
            Text(new ParameterDeleteResult(null, null, 3, 2, new[] { laenge })));
        Assert.Equal(
            "Renamed 1 that its family uses, keeping its values: “Höhe” to “PRI-ABM-Höhe”. Add puts the new one in, where it's "
            + "missing; then apply its values in the Database pane.",
            Text(new ParameterDeleteResult(null, null, 0, 0, new[] { hoehe })));
        Assert.Equal(TextStyle.Strong, ParameterCheckTexts.DeletedOld(new ParameterDeleteResult(null, null, 0, 0, new[] { hoehe }))[0].Style);
        Assert.Equal(
            "Renamed 4 that their families use, keeping their values: “Länge” to “PRI-ABM-Länge” in Anker, “Material” to "
            + "“PRI-BES-Material” in Konsole, “Breite (Abmessungen)” to “PRI-ABM-Breite” in Konsole and 1 more. Add puts the new "
            + "ones in, where they're missing; then apply their values in the Database pane.",
            Text(new ParameterDeleteResult(null, null, 0, 0, new[] { laenge, material, breite, hoehe })));
        Assert.Equal(
            "Deleted 2 old parameters from a family, not all. Renamed 1 that its family uses, keeping its values: “Länge” to "
            + "“PRI-ABM-Länge” in Anker. " + Loaded,
            Text(new ParameterDeleteResult(null, new[] { Loaded }, 2, 1, new[] { laenge })));
        Assert.Equal(
            "Nothing was deleted. Renamed 1 that its family uses, keeping its values: “Länge” to “PRI-ABM-Länge” in Anker. " + Loaded,
            Text(new ParameterDeleteResult(null, new[] { Loaded }, 0, 0, new[] { laenge })));
    }

    [Fact]
    public void FamiliesNotCleaned_SaysWhatWasDeletedStands()
    {
        Assert.Equal("The families couldn't be cleaned (The document is closed), so they keep their old parameters.",
            ParameterCheckTexts.FamiliesNotCleaned("The document is closed."));
        Assert.Equal("The families couldn't be cleaned, so they keep their old parameters.", ParameterCheckTexts.FamiliesNotCleaned(null));
    }

    private static FamilySharedParameters Family(string name, params string[] parameters) =>
        new(name.Length, name, parameters.Select(parameter => new SharedParameterName(parameter, Guid.NewGuid())));

    [Fact]
    public void DeleteOldQuestion_ListsFifteen_AndTheDetailsAllOfThem()
    {
        var parameters = Enumerable.Range(1, 17)
            .Select(i => new LinkParameter(i, Guid.NewGuid(), "BAU-GEO-P" + i.ToString("00"), "BAU", "GEO", "P" + i.ToString("00"),
                "String", null, new[] { "OST_GenericModel" }))
            .ToList();
        ParameterCheck check = ParameterCheck.Run(parameters, null, parameters.Select((p, i) => Other(p.Name, i + 1)).ToArray());

        string question = ParameterCheckTexts.DeleteOldQuestion(check);

        Assert.Contains("• P15\nand 2 more (all under the details)\n\n", question);
        Assert.DoesNotContain("P16", question);
        Assert.Equal(string.Join("\n", parameters.Select(p => p.Name)), ParameterCheckTexts.DeleteOldDetails(check));
    }

    [Fact]
    public void DeleteOldAnswers_DeleteOrKeep()
    {
        var two = ParameterCheckTexts.DeleteOldAnswers(ParameterCheck.Run(Prefixed, null, new[] { Other("Dicke", 1), Other("Breite", 2) }));
        var one = ParameterCheckTexts.DeleteOldAnswers(ParameterCheck.Run(Prefixed, null, new[] { Other("Dicke", 1) }));

        Assert.Equal(new[] { ReplaceChoice.ReplaceAll, ReplaceChoice.Cancel }, two.Select(a => a.Choice));
        Assert.Equal(new[] { "Delete them", "Keep them" }, two.Select(a => a.Label));
        Assert.Equal("Delete the old parameters and their values. Add puts the new ones in afterwards.", two[0].Note);
        Assert.Equal("Leave the model as it is.", two[1].Note);
        Assert.Equal(new[] { "Delete it", "Keep it" }, one.Select(a => a.Label));
        Assert.Equal("Delete the old parameter and its values. Add puts the new one in afterwards.", one[0].Note);
    }

    [Fact]
    public void DeletedOld_SaysHowManyWent_AndWhatComesNext_OrWhySomeStayed()
    {
        static string Text(ParameterDeleteResult result) => string.Concat(ParameterCheckTexts.DeletedOld(result).Select(p => p.Text));

        Assert.Equal(
            "Deleted 15 old parameters. Add puts the new ones in, where they're missing; then apply their values in the Database pane.",
            Text(new ParameterDeleteResult(Enumerable.Range(1, 15).Select(i => "P" + i), null)));
        Assert.Equal(
            "Deleted 1 old parameter. Add puts the new one in, where it's missing; then apply its values in the Database pane.",
            Text(new ParameterDeleteResult(new[] { "Typ" }, null)));
        Assert.Equal("Deleted 1 old parameter, not all. A. B. C. And 1 more.",
            Text(new ParameterDeleteResult(new[] { "Typ" }, new[] { "A.", "B.", "C.", "D." })));
        Assert.Equal("Nothing was deleted. The model is open read-only, so nothing was changed.",
            Text(ParameterDeleteResult.Failed("The model is open read-only, so nothing was changed.")));
        Assert.Equal("Nothing was deleted.", Text(new ParameterDeleteResult(null, null)));
        Assert.Equal(TextStyle.Strong, ParameterCheckTexts.DeletedOld(new ParameterDeleteResult(new[] { "Typ" }, null))[0].Style);
    }

    [Fact]
    public void ReplaceUsed_ForTheOldNames_SaysDelete_AndNothingAboutTheLink()
    {
        var old = new[] { ParameterToReplace.DeleteOnly(Other("Dicke", 1)), ParameterToReplace.DeleteOnly(Other("Breite", 2)) };
        ReplaceUses some = ReplaceUses.Found(old, new[] { new ParameterUse(1, ParameterUseKind.Schedule, "Wandliste") });
        ReplaceUses all = ReplaceUses.Found(old, new[]
        {
            new ParameterUse(1, ParameterUseKind.Schedule, "Wandliste"), new ParameterUse(2, ParameterUseKind.ViewFilter, "Breit"),
        });

        Assert.Equal("Delete “Dicke” although a schedule uses it?", ParameterCheckTexts.ReplaceUsedTitle(some));
        Assert.Equal("Delete 2 parameters that a schedule and a view filter use?", ParameterCheckTexts.ReplaceUsedTitle(all));
        Assert.Contains("\n\nDeleting a parameter takes it out of the schedules and view filters that use it",
            ParameterCheckTexts.ReplaceUsedQuestion(some));
        var answers = ParameterCheckTexts.ReplaceUsedAnswers(some);
        Assert.Equal(new[] { "Delete all 2", "Delete only the other one" }, answers.Select(a => a.Label));
        Assert.Equal("Leave the one in use as it is.", answers[1].Note);
        var both = ParameterCheckTexts.ReplaceUsedAnswers(all);
        Assert.Equal(new[] { "Delete them anyway", "Keep them" }, both.Select(a => a.Label));
        Assert.Equal("Leave the old parameters as they are.", both[1].Note);
        Assert.Equal(new[] { "Dicke: left as it is, as schedules or view filters use it." }, ParameterCheckTexts.LeftInUse(some));
    }

    [Fact]
    public void DeleteOldTip_SaysWhyItCantBeUsed_WhileTheMasterFileCantBeRead()
    {
        MasterParameterFile file = MasterFileText.Read(MasterFileText.With(
            (Prefixed[0].Guid, "BAU-GEO-Dicke", "LENGTH"), (Prefixed[1].Guid, "BAU-GEO-Breite", "LENGTH")));
        ModelBinding[] old = { Other("Dicke", 1) };

        Assert.Equal(
            "Add can't put the new parameters in while the master file can't be read, so nothing is deleted until it can.",
            ParameterCheckTexts.DeleteOldTip(ParameterCheck.Run(Prefixed, null, old)));
        Assert.Equal("", ParameterCheckTexts.DeleteOldTip(ParameterCheck.Run(Prefixed, file, old)));
        Assert.Equal("", ParameterCheckTexts.DeleteOldTip(ParameterCheck.Run(Prefixed, null, Array.Empty<ModelBinding>())));
    }

    [Fact]
    public void NotCheckedAgain_SaysTheListIsFromBefore_NotThatTheChangeFailed()
    {
        static string Text(string error) => string.Concat(ParameterCheckTexts.NotCheckedAgain(error).Select(p => p.Text));

        Assert.Equal(
            "The list couldn't follow the change. Reading the model's parameters again failed (The document is closed). "
            + "Close this window and open Check parameters again to see the model as it is now.",
            Text("The document is closed."));
        Assert.Equal(
            "The list couldn't follow the change. Reading the model's parameters again failed. "
            + "Close this window and open Check parameters again to see the model as it is now.",
            Text(" "));
        Assert.Equal(TextStyle.Strong, ParameterCheckTexts.NotCheckedAgain(null)[0].Style);
    }

    // The database's parameters with prefixed names; the model's plain ones are their old names.
    private static readonly LinkParameter[] Prefixed =
    {
        new(61, Guid.NewGuid(), "BAU-GEO-Dicke", "BAU", "GEO", "Dicke", "Double", "m", new[] { "OST_GenericModel" }),
        new(62, Guid.NewGuid(), "BAU-GEO-Breite", "BAU", "GEO", "Breite", "Double", "m", new[] { "OST_GenericModel" }),
    };

    [Fact]
    public void Subtitle_WithoutAFile_LeavesTheDateOut()
    {
        string text = string.Concat(ParameterCheckTexts.Subtitle(null, TimeZoneInfo.Utc).Select(p => p.Text));

        Assert.Contains("file, MH_Parameter.txt, and Bauteil_ID", text);
    }

    [Fact]
    public void TabsSummaryAndButton_CountWhatTheCheckFound()
    {
        MasterParameterFile file = MasterFileText.Read(MasterFileText.With((Dicke.Guid, "Dicke", "LENGTH"), (Breite.Guid, "Breite", "LENGTH")));
        ParameterCheck check = ParameterCheck.Run(new[] { Dicke, Breite }, file, new[] { new ModelBinding("Dicke", Dicke.Guid, true, new[] { "OST_GenericModel" }) });

        Assert.Equal("Other GUID · 0", ParameterCheckTexts.TabLabel(ParameterFilter.OtherGuid, check.Count(ParameterFilter.OtherGuid)));
        Assert.Equal("All · 2", ParameterCheckTexts.TabLabel(ParameterFilter.All, check.Count(ParameterFilter.All)));
        Assert.Equal("1 of 2 ready", ParameterCheckTexts.Summary(check));
        Assert.Equal("Add 1 missing parameter", ParameterCheckTexts.AddButton(check));
        Assert.Equal("Add 2 missing parameters", ParameterCheckTexts.AddButton(ParameterCheck.Run(new[] { Dicke, Breite }, file, Array.Empty<ModelBinding>())));
        Assert.Equal("Nothing to add", ParameterCheckTexts.AddButton(ParameterCheck.Run(
            new[] { Dicke }, file, new[] { new ModelBinding("Dicke", Dicke.Guid, true, new[] { "OST_GenericModel" }) })));
    }

    [Fact]
    public void Replace_AsksFirst_NamingWhatGoes()
    {
        MasterParameterFile file = MasterFileText.Read(MasterFileText.With((Dicke.Guid, "Dicke", "LENGTH"), (Breite.Guid, "Breite", "LENGTH")));
        ParameterCheck one = ParameterCheck.Run(new[] { Dicke, Breite }, file, new[] { Other("Dicke") });
        ParameterCheck two = ParameterCheck.Run(new[] { Dicke, Breite }, file, new[] { Other("Dicke"), Other("Breite") });

        Assert.Equal("Replace 1…", ParameterCheckTexts.ReplaceButton(one));
        Assert.Equal("Replace “Dicke”?", ParameterCheckTexts.ReplaceTitle(one));
        Assert.Equal("Replace 2 parameters?", ParameterCheckTexts.ReplaceTitle(two));
        string question = ParameterCheckTexts.ReplaceQuestion(two);
        Assert.Contains("with its values in every element", question);
        Assert.Contains("• Dicke\n• Breite", question);
        Assert.Contains("Undo puts everything back.", question);
        Assert.Contains("Tags show the new parameters once their tag families use the master file's.", question);
        Assert.DoesNotContain("schedule", question);
        Assert.Equal("", ParameterCheckTexts.ReplaceButton(ParameterCheck.Run(new[] { Dicke }, file, Array.Empty<ModelBinding>())));
    }

    [Fact]
    public void ReplaceUsed_NamesWhereEachIsUsed_AndWhatReplacingDoesThere()
    {
        ReplaceUses uses = Uses(
            new ParameterUse(1, ParameterUseKind.Schedule, "Wandliste"),
            new ParameterUse(1, ParameterUseKind.Schedule, "Mengen"),
            new ParameterUse(1, ParameterUseKind.ViewFilter, "Dicke > 30"),
            new ParameterUse(2, ParameterUseKind.Schedule, "Wandliste"));

        Assert.Equal("Replace 2 parameters that 2 schedules and a view filter use?", ParameterCheckTexts.ReplaceUsedTitle(uses));
        string question = ParameterCheckTexts.ReplaceUsedQuestion(uses);
        Assert.StartsWith("• Dicke: schedules “Wandliste” and “Mengen”; view filter “Dicke > 30”\n• Breite: schedule “Wandliste”\n\n", question);
        Assert.Contains("the schedules lose its column, and the view filters can no longer filter by it", question);
        Assert.Contains("Add the new parameter to them by hand afterwards, and check the views that use those filters.", question);
        Assert.EndsWith("Undo puts everything back.", question);
    }

    [Fact]
    public void ReplaceUsedTitle_NamesASingleParameter_AndAgreesWithOnePlace()
    {
        ReplaceUses uses = Uses(new ParameterUse(1, ParameterUseKind.Schedule, "Wandliste"));

        Assert.Equal("Replace “Dicke” although a schedule uses it?", ParameterCheckTexts.ReplaceUsedTitle(uses));
        Assert.Equal("Replace “Dicke” although 2 view filters use it?", ParameterCheckTexts.ReplaceUsedTitle(Uses(
            new ParameterUse(1, ParameterUseKind.ViewFilter, "A"), new ParameterUse(1, ParameterUseKind.ViewFilter, "B"))));
        Assert.Equal("Replace “Dicke” although a schedule and a view filter use it?", ParameterCheckTexts.ReplaceUsedTitle(Uses(
            new ParameterUse(1, ParameterUseKind.Schedule, "A"), new ParameterUse(1, ParameterUseKind.ViewFilter, "B"))));
    }

    [Fact]
    public void ReplaceUsedQuestion_NamesThreePlaces_ThenCountsTheRest()
    {
        ReplaceUses uses = Uses(Enumerable.Range(1, 5).Select(i => new ParameterUse(1, ParameterUseKind.Schedule, "S" + i)).ToArray());

        Assert.StartsWith("• Dicke: schedules “S1”, “S2”, “S3” and 2 more\n\n", ParameterCheckTexts.ReplaceUsedQuestion(uses));
    }

    [Fact]
    public void ReplaceUsedAnswers_OfferToReplaceOnlyTheOthers_WhenSomeAreNotInUse()
    {
        var answers = ParameterCheckTexts.ReplaceUsedAnswers(Uses(new ParameterUse(1, ParameterUseKind.Schedule, "Wandliste")));

        Assert.Equal(new[] { ReplaceChoice.ReplaceAll, ReplaceChoice.ReplaceOthers }, answers.Select(a => a.Choice));
        Assert.Equal(new[] { "Replace all 2", "Replace only the other one" }, answers.Select(a => a.Label));
        Assert.Equal("Also the one in use: its schedules and view filters lose it until you add the new one.", answers[0].Note);
        Assert.Equal("Leave the one in use as it is; the link leaves it empty.", answers[1].Note);
    }

    [Fact]
    public void ReplaceUsedAnswers_OfferToKeepThem_WhenAllAreInUse()
    {
        var both = ParameterCheckTexts.ReplaceUsedAnswers(Uses(
            new ParameterUse(1, ParameterUseKind.Schedule, "Wandliste"), new ParameterUse(2, ParameterUseKind.ViewFilter, "Breit")));
        var one = ParameterCheckTexts.ReplaceUsedAnswers(ReplaceUses.Found(
            ParameterCheck.Run(new[] { Dicke }, DickeAndBreite, new[] { Other("Dicke", 1) }).ToReplace,
            new[] { new ParameterUse(1, ParameterUseKind.Schedule, "Wandliste") }));

        Assert.Equal(new[] { ReplaceChoice.ReplaceAll, ReplaceChoice.Cancel }, both.Select(a => a.Choice));
        Assert.Equal(new[] { "Replace them anyway", "Keep them" }, both.Select(a => a.Label));
        Assert.Equal(new[] { "Replace it anyway", "Keep it" }, one.Select(a => a.Label));
    }

    [Fact]
    public void ReplaceUsed_WhenRevitCantTell_SaysSo_AndAsksAboutThemAll()
    {
        ReplaceUses uses = ReplaceUses.Unknown(TwoToReplace.ToReplace, "the schedule is busy");

        Assert.Equal("Revit couldn't check the schedules and view filters", ParameterCheckTexts.ReplaceUsedTitle(uses));
        Assert.StartsWith("Revit couldn't tell which schedules and view filters use these parameters (the schedule is busy).\n\n",
            ParameterCheckTexts.ReplaceUsedQuestion(uses));
        var answers = ParameterCheckTexts.ReplaceUsedAnswers(uses);
        Assert.Equal(new[] { "Replace them anyway", "Keep them" }, answers.Select(a => a.Label));
        Assert.Equal("Any schedules and view filters that use them lose them until you add the new ones.", answers[0].Note);
    }

    [Fact]
    public void LeftInUse_SaysWhyEachWasLeft()
    {
        ReplaceUses uses = Uses(new ParameterUse(2, ParameterUseKind.ViewFilter, "Breit"));

        Assert.Equal(new[] { "Breite: left as it is, as schedules or view filters use it." }, ParameterCheckTexts.LeftInUse(uses));
    }

    private static readonly MasterParameterFile DickeAndBreite =
        MasterFileText.Read(MasterFileText.With((Dicke.Guid, "Dicke", "LENGTH"), (Breite.Guid, "Breite", "LENGTH")));

    // Both with other GUIDs in the model: Dicke as its element 1, Breite as 2.
    private static readonly ParameterCheck TwoToReplace =
        ParameterCheck.Run(new[] { Dicke, Breite }, DickeAndBreite, new[] { Other("Dicke", 1), Other("Breite", 2) });

    private static ReplaceUses Uses(params ParameterUse[] uses) => ReplaceUses.Found(TwoToReplace.ToReplace, uses);

    private static ModelBinding Other(string name, long id) => new(name, Guid.NewGuid(), true, new[] { "OST_GenericModel" }, id);

    [Fact]
    public void ReplaceQuestion_ListsEightNames_ThenCountsTheRest()
    {
        var parameters = Enumerable.Range(1, 10).Select(i => new LinkParameter(i, Guid.NewGuid(), "P" + i, "BAU", "GEO", "P" + i, "String", null, new[] { "OST_GenericModel" })).ToList();
        MasterParameterFile file = MasterFileText.Read(MasterFileText.With(parameters.Select(p => (p.Guid, p.RevitName, "TEXT")).ToArray()));

        string question = ParameterCheckTexts.ReplaceQuestion(ParameterCheck.Run(parameters, file, parameters.Select(p => Other(p.RevitName)).ToArray()));

        Assert.Contains("• P8\nand 2 more", question);
        Assert.DoesNotContain("P9", question);
    }

    private static ModelBinding Other(string name) => new(name, Guid.NewGuid(), true, new[] { "OST_GenericModel" });

    [Theory]
    [InlineData(ParameterState.Ready, "Ready")]
    [InlineData(ParameterState.Missing, "Missing")]
    [InlineData(ParameterState.CantAdd, "Can't add")]
    [InlineData(ParameterState.OtherGuid, "Other GUID")]
    [InlineData(ParameterState.Added, "Added")]
    public void State_IsWhatThePillSays(ParameterState state, string text)
    {
        Assert.Equal(text, ParameterCheckTexts.State(state));
    }
}
