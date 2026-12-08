using System;
using System.Collections.Generic;
using System.Linq;
using Revit.Addin._2027.DatabaseLink;

namespace MH.RevitTools.Database.Tests.ExcelImport;

/// <summary>
/// Which parameters' IFC property sets a new file from the MH database changed, as the Database pane lists them
/// (PARAMETER_PREFIXES.md, P6; Yehia, 2026-12-06: "a section that gives feedback of the Pset, if the Pset has changed for some
/// parameters, it states them").
/// </summary>
public sealed class IfcPsetChangesTests
{
    private const string Header = "# MH IFC property sets, written by MH RevitTools 5.4.0.0 on 2026-12-05 14:03\r\n"
        + "# from the MH database CADSQL · MH_Database (read 2026-12-05 14:02)\r\n";

    private static readonly DateTime Written = new(2026, 12, 6, 13, 32, 0, DateTimeKind.Utc);

    // A file as the pane writes it: its first lines, then the lines given, each ending in CR LF.
    private static string FileOf(params string[] lines) => Header + string.Concat(lines.Select(line => line + "\r\n"));

    private static string Block(string pset, string side = "IfcElement") => "PropertySet:\t" + pset + "\tI\t" + side;

    private static string Line(string name, string revitName, string type = "Length") => "\t" + name + "\t" + type + "\t" + revitName;

    private static IEnumerable<string> Said(IReadOnlyList<IfcPsetChange> changes) =>
        changes.Select(change => change.Parameter + ": " + change.Detail);

    [Fact]
    public void AParameterInAnotherSet_IsSaid_FromTo()
    {
        string before = FileOf(Block("Bauteilinformation"), Line("Dicke", "BAU-GEO-Dicke"), Line("Breite", "BAU-GEO-Breite"));
        string after = FileOf(Block("Bauteilinformation"), Line("Breite", "BAU-GEO-Breite"), Block("Geometrie"),
            Line("Dicke", "BAU-GEO-Dicke"));

        IfcPsetChange change = Assert.Single(IfcPsetChanges.Between(before, after));

        Assert.Equal("BAU-GEO-Dicke", change.Parameter);
        Assert.Equal("Bauteilinformation", change.From);
        Assert.Equal("Geometrie", change.To);
        Assert.Equal("Bauteilinformation → Geometrie", change.Detail);
    }

    [Fact]
    public void OneNewInASet_AndOneNoLongerInAny_AreSaid()
    {
        string before = FileOf(Block("Bauteilinformation"), Line("Dicke", "BAU-GEO-Dicke"), Line("Ordner", "PRI-DAT-Ordner", "Text"));
        string after = FileOf(Block("Bauteilinformation"), Line("Dicke", "BAU-GEO-Dicke"), Block("Produktinformation"),
            Line("Norm", "PRI-BES-Norm", "Text"));

        IReadOnlyList<IfcPsetChange> changes = IfcPsetChanges.Between(before, after);

        Assert.Equal(new[]
        {
            "PRI-BES-Norm: now in Produktinformation",
            "PRI-DAT-Ordner: no longer in a property set (was in Bauteilinformation)",
        }, Said(changes));
        Assert.Null(changes[0].From);
        Assert.Null(changes[1].To);
    }

    // The new file's order, by Parameter-ID, then those it no longer has in the old one's.
    [Fact]
    public void TheNewFilesOrder_ThenTheOldOnes()
    {
        string before = FileOf(Block("Bauteilinformation"), Line("Dicke", "BAU-GEO-Dicke"), Line("Fläche", "BAU-GEO-Fläche", "Area"),
            Line("Breite", "BAU-GEO-Breite"), Line("Höhe", "BAU-GEO-Höhe"), Block("Produktinformation"), Line("Norm", "PRI-BES-Norm", "Text"));
        string after = FileOf(Block("Geometrie"), Line("Länge", "BAU-GEO-Länge"), Line("Breite", "BAU-GEO-Breite"),
            Block("Bauteilinformation"), Line("Dicke", "BAU-GEO-Dicke"), Block("Produktinformation"), Line("Norm", "PRI-BES-Norm", "Text"));

        Assert.Equal(new[]
        {
            "BAU-GEO-Länge: now in Geometrie",
            "BAU-GEO-Breite: Bauteilinformation → Geometrie",
            "BAU-GEO-Fläche: no longer in a property set (was in Bauteilinformation)",
            "BAU-GEO-Höhe: no longer in a property set (was in Bauteilinformation)",
        }, Said(IfcPsetChanges.Between(before, after)));
    }

    // The file is rewritten for these too, but they aren't the property sets'.
    [Fact]
    public void ItsFirstLines_ATypeOrTheOrder_ChangeNothing()
    {
        string before = FileOf(Block("Bauteilinformation"), Line("Dicke", "BAU-GEO-Dicke"), Line("Breite", "BAU-GEO-Breite"));
        string after = "# MH IFC property sets, written by MH RevitTools 5.4.1.0 on 2026-12-06 09:00\n"
            + "# from the MH database CADSQL · MH_Database (read 2026-12-06 08:59)\n"
            + Block("Bauteilinformation") + "\n" + Line("Breite", "BAU-GEO-Breite", "Real") + "\n" + Line("Dicke", "BAU-GEO-Dicke") + "\n";

        Assert.Empty(IfcPsetChanges.Between(before, after));
        Assert.Empty(IfcPsetChanges.Between(before, before));
    }

    // Its set is one, for elements and materials alike: said once.
    [Fact]
    public void OneForElementsAndMaterials_IsSaidOnce()
    {
        string before = FileOf(Block("Produktinformation"), Line("Norm", "PRI-BES-Norm", "Text"),
            Block("Produktinformation", "IfcMaterial"), Line("Norm", "PRI-BES-Norm", "Text"));
        string after = FileOf(Block("Hersteller"), Line("Norm", "PRI-BES-Norm", "Text"),
            Block("Hersteller", "IfcMaterial"), Line("Norm", "PRI-BES-Norm", "Text"));
        string onMaterialsOnly = FileOf(Block("Produktinformation", "IfcMaterial"), Line("Norm", "PRI-BES-Norm", "Text"));

        Assert.Equal(new[] { "PRI-BES-Norm: Produktinformation → Hersteller" }, Said(IfcPsetChanges.Between(before, after)));
        Assert.Empty(IfcPsetChanges.Between(before, onMaterialsOnly));
    }

    // The IFC has the set by the name the file gives it.
    [Fact]
    public void ASetsNameSpelledOtherwise_IsAnotherSet()
    {
        string before = FileOf(Block("Bauteilinformation"), Line("Dicke", "BAU-GEO-Dicke"));
        string after = FileOf(Block("BauteilInformation"), Line("Dicke", "BAU-GEO-Dicke"));

        Assert.Equal(new[] { "BAU-GEO-Dicke: Bauteilinformation → BauteilInformation" }, Said(IfcPsetChanges.Between(before, after)));
    }

    // As the IFC export reads one: a line without the Revit name is the property's own; one outside a block, in a block without
    // a name, an empty one or a note isn't a parameter.
    [Fact]
    public void AFileWrittenOtherwise_IsReadAsTheExportReadsIt()
    {
        string before = "\tLoose\tText\tPRI-DAT-Loose\r\n# a note\r\n\r\n" + Block("Bauteilinformation") + "\r\n\tDicke\tLength\r\n"
            + "PropertySet:\r\n\tLeer\tText\tPRI-DAT-Leer\r\n" + Block("", "IfcMaterial") + "\r\n\tOhne\tText\tPRI-DAT-Ohne\r\n";
        string after = FileOf(Block("Geometrie"), Line("Dicke", "Dicke"));

        Assert.Equal(new[] { "Dicke: Bauteilinformation → Geometrie" }, Said(IfcPsetChanges.Between(before, after)));
    }

    [Fact]
    public void TheSectionsTitle_AndWhenTheFileWasWritten()
    {
        var one = new IfcPsetChanges(new[] { new IfcPsetChange("BAU-GEO-Dicke", "Bauteilinformation", "Geometrie") }, Written);
        var two = new IfcPsetChanges(new[]
        {
            new IfcPsetChange("BAU-GEO-Dicke", "Bauteilinformation", "Geometrie"),
            new IfcPsetChange("PRI-BES-Norm", null, "Produktinformation"),
        }, Written);

        Assert.Equal("IFC property sets changed · 1 parameter", one.Title);
        Assert.Equal("IFC property sets changed · 2 parameters", two.Title);
        Assert.Equal("Written to “MH IFC Psets (database).txt” today 13:32.",
            one.Text(new DateTime(2026, 12, 6, 15, 0, 0, DateTimeKind.Utc), TimeZoneInfo.Utc));
        Assert.Equal("Written to “MH IFC Psets (database).txt” yesterday 13:32.",
            one.Text(new DateTime(2026, 12, 7, 8, 0, 0, DateTimeKind.Utc), TimeZoneInfo.Utc));
    }

    // Yehia, 2026-12-08: the list stays until its check mark says the property sets are created in the IFC navigator, so a
    // newer file's changes join it, from where it had them.
    [Fact]
    public void ANewerFilesChanges_JoinThoseNotTickedOff()
    {
        var earlier = new IfcPsetChanges(new[]
        {
            new IfcPsetChange("BAU-GEO-Dicke", "Bauteilinformation", "Geometrie"),
            new IfcPsetChange("PRI-BES-Norm", null, "Produktinformation"),
        }, Written);
        DateTime later = Written.AddHours(2);

        IfcPsetChanges all = earlier.With(new[]
        {
            new IfcPsetChange("BAU-GEO-Breite", "Bauteilinformation", "Geometrie"),
            new IfcPsetChange("BAU-GEO-Dicke", "Geometrie", "Abmessungen"),
            new IfcPsetChange("PRI-BES-Norm", "Produktinformation", "Hersteller"),
        }, later);

        Assert.Equal(new[]
        {
            "BAU-GEO-Dicke: Bauteilinformation → Abmessungen",
            "PRI-BES-Norm: now in Hersteller",
            "BAU-GEO-Breite: Bauteilinformation → Geometrie",
        }, Said(all.Changes));
        Assert.Equal(later, all.WrittenUtc);
        Assert.Equal(new[] { "BAU-GEO-Dicke: Bauteilinformation → Geometrie", "PRI-BES-Norm: now in Produktinformation" },
            Said(earlier.Changes));
        Assert.Equal(Written, earlier.WrittenUtc);
    }

    // As if it hadn't changed: there's nothing to create in the IFC navigator for it.
    [Fact]
    public void OneBackWhereItWas_DropsOut()
    {
        var earlier = new IfcPsetChanges(new[]
        {
            new IfcPsetChange("BAU-GEO-Dicke", "Bauteilinformation", "Geometrie"),
            new IfcPsetChange("PRI-BES-Norm", null, "Produktinformation"),
            new IfcPsetChange("PRI-DAT-Ordner", "Dateien", null),
        }, Written);

        IfcPsetChanges all = earlier.With(new[]
        {
            new IfcPsetChange("BAU-GEO-Dicke", "Geometrie", "Bauteilinformation"),
            new IfcPsetChange("PRI-BES-Norm", "Produktinformation", null),
            new IfcPsetChange("PRI-DAT-Ordner", null, "Dateien"),
        }, Written.AddHours(1));

        Assert.Empty(all.Changes);
    }

    [Fact]
    public void OneGone_ThenBackInAnotherSet_HasMoved()
    {
        var earlier = new IfcPsetChanges(new[] { new IfcPsetChange("PRI-DAT-Ordner", "Dateien", null) }, Written);

        IfcPsetChanges all = earlier.With(new[] { new IfcPsetChange("PRI-DAT-Ordner", null, "Ablage") }, Written.AddHours(1));

        Assert.Equal(new[] { "PRI-DAT-Ordner: Dateien → Ablage" }, Said(all.Changes));
    }

    [Fact]
    public void NeedsBothFiles_AndTheChanges()
    {
        Assert.Throws<ArgumentNullException>(() => IfcPsetChanges.Between(null, ""));
        Assert.Throws<ArgumentNullException>(() => IfcPsetChanges.Between("", null));
        Assert.Throws<ArgumentNullException>(() => new IfcPsetChanges(null, Written));
        Assert.Throws<ArgumentNullException>(() => new IfcPsetChanges(new IfcPsetChange[0], Written).With(null, Written));
    }
}
