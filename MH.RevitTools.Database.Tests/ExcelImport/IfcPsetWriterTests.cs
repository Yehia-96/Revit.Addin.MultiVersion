using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using MH.RevitTools.Database.Checking;
using MH.RevitTools.Database.Link;
using Revit.Addin._2027.DatabaseLink;
using Revit.Addin._2027.DatabaseLink.Pane;
using Revit.Addin._2027.Services.Planungsdatenbank;

namespace MH.RevitTools.Database.Tests.ExcelImport;

/// <summary>
/// When the Database pane writes the IFC export's file from the MH database (PARAMETER_PREFIXES.md, P6 and P8): once for each read
/// of the database, when Revit is idle, as only Revit knows the data types the parameters name, and never from an older read.
/// </summary>
public sealed class IfcPsetWriterTests : IDisposable
{
    private const string Where = "CADSQL · MH_Database";

    private static readonly DateTime ReadUtc = new(2026, 12, 22, 15, 0, 0, DateTimeKind.Utc);

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "MH.RevitTools.Tests." + Guid.NewGuid().ToString("N"));
    private readonly Queue<Action<Func<RevitTypeCatalog>>> _waitingForRevit = new();
    private readonly List<string> _shown = new();
    private Func<RevitTypeCatalog> _revits = () => RevitTypesAsShown.German;
    private int _asked;

    private string FilePath => DatabaseIfcPsets.In(_folder);

    private string Text => File.ReadAllText(FilePath, Encoding.UTF8);

    public void Dispose()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, true);
    }

    private IfcPsetWriter Writer() => new(_waitingForRevit.Enqueue, FilePath, "MH RevitTools 5.4.0.0",
        (changes, _) => _shown.AddRange(changes.Select(change => change.Parameter + ": " + change.Detail)));

    // Revit is idle: it does what waits.
    private void RevitIsIdle()
    {
        while (_waitingForRevit.Count > 0)
            _waitingForRevit.Dequeue()(() =>
            {
                _asked++;
                return _revits();
            });
    }

    private static LinkParameter Dicke(string pset, string discipline = "Allgemein", string revitDataType = "Länge") =>
        new(61, new Guid("6f0c4b8e-0000-4000-8000-000000000061"), "BAU-GEO-Dicke", "BAU", "GEO", "Dicke", "Double", "m",
            new[] { "OST_GenericModel" }, "00025", pset, discipline, revitDataType);

    private static CheckOutcome Read(long version, string pset, bool fromCache = false) => Read(version, Dicke(pset), fromCache);

    private static CheckOutcome Read(long version, LinkParameter parameter, bool fromCache = false)
    {
        var project = new ProjectCheckState();
        project.Take(new LinkProjectData(13, version, new[] { parameter }, null, null, null, null), ReadUtc, fromCache, version);
        return CheckOutcome.Answered(13, Where, ReadUtc, project, null);
    }

    [Fact]
    public void AReadOfTheDatabase_IsWrittenOnceRevitIsIdle_WithRevitsTypes()
    {
        IfcPsetWriter writer = Writer();

        writer.Write(Read(1, "Bauteilinformation"));
        Assert.False(File.Exists(FilePath));
        RevitIsIdle();

        Assert.Contains("\tDicke\tLength\tBAU-GEO-Dicke\r\n", Text);
        Assert.Contains("# from the MH database " + Where + " (read " + ReadUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm") + ")", Text);
        Assert.Equal(1, _asked);
        // The first file changes nothing the export had.
        Assert.Empty(_shown);
    }

    // Every check hands on what was read last: only a new read has something to write.
    [Fact]
    public void AReadIsWrittenOnce()
    {
        IfcPsetWriter writer = Writer();
        writer.Write(Read(1, "Bauteilinformation"));
        RevitIsIdle();

        writer.Write(Read(1, "Bauteilinformation"));

        Assert.Empty(_waitingForRevit);
    }

    // The database wasn't read then, and the kept pull may be days old.
    [Fact]
    public void APullKeptFromAnEarlierSession_AndACheckWithoutData_WriteNothing()
    {
        IfcPsetWriter writer = Writer();

        writer.Write(Read(1, "Bauteilinformation", fromCache: true));
        writer.Write(CheckOutcome.NotSetUp(13, "There's no connection file.", ReadUtc));

        Assert.Empty(_waitingForRevit);
    }

    // While Revit runs a command, checks go on.
    [Fact]
    public void OfTheReadsThatWaitForRevit_OnlyTheNewestIsWritten_WhicheverCameLast()
    {
        IfcPsetWriter writer = Writer();

        writer.Write(Read(1, "Bauteilinformation"));
        writer.Write(Read(3, "Geometrie"));
        writer.Write(Read(2, "Produktinformation"));
        Assert.Single(_waitingForRevit);
        RevitIsIdle();

        Assert.Contains("PropertySet:\tGeometrie\tI\tIfcElement\r\n", Text);
        Assert.Equal(1, _asked);
    }

    // Back at another model whose project was read earlier, with the database out of reach since. The parameters are the whole
    // database's, so an older read has nothing a newer one hasn't.
    [Fact]
    public void AnOlderRead_NeverReplacesANewerOnesFile()
    {
        IfcPsetWriter writer = Writer();
        writer.Write(Read(2, "Geometrie"));
        RevitIsIdle();

        writer.Write(Read(1, "Bauteilinformation"));

        Assert.Empty(_waitingForRevit);
        Assert.Contains("PropertySet:\tGeometrie\tI\tIfcElement\r\n", Text);
    }

    // As when the IFC export has it open.
    [Fact]
    public void AFileThatCouldntBeWritten_IsTriedAgainAtTheNextCheck()
    {
        IfcPsetWriter writer = Writer();
        writer.Write(Read(1, "Bauteilinformation"));
        RevitIsIdle();
        using (File.Open(FilePath, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            writer.Write(Read(2, "Geometrie"));
            RevitIsIdle();
        }
        Assert.Contains("PropertySet:\tBauteilinformation\tI\tIfcElement\r\n", Text);
        Assert.Empty(_shown);

        writer.Write(Read(2, "Geometrie"));
        RevitIsIdle();

        Assert.Contains("PropertySet:\tGeometrie\tI\tIfcElement\r\n", Text);
        Assert.Equal(new[] { "BAU-GEO-Dicke: Bauteilinformation → Geometrie" }, _shown);
    }

    [Fact]
    public void RevitIsAskedForItsTypesOnce_AndNotAtAllWhileNoParameterNamesOne()
    {
        IfcPsetWriter writer = Writer();
        writer.Write(Read(1, Dicke("Bauteilinformation", null, null)));
        RevitIsIdle();
        Assert.Equal(0, _asked);
        Assert.Contains("\tDicke\tLength\tBAU-GEO-Dicke\r\n", Text);

        writer.Write(Read(2, "Bauteilinformation"));
        RevitIsIdle();
        writer.Write(Read(3, "Geometrie"));
        RevitIsIdle();

        Assert.Equal(1, _asked);
        Assert.Contains("PropertySet:\tGeometrie\tI\tIfcElement\r\n", Text);
    }

    // Without them each such parameter would drop out of the IFC. The next read asks Revit again.
    [Fact]
    public void WhenRevitCantGiveItsTypes_TheFileStays_UntilTheNextRead()
    {
        IfcPsetWriter writer = Writer();
        writer.Write(Read(1, "Bauteilinformation", fromCache: false));
        RevitIsIdle();
        IfcPsetWriter nextSession = Writer();
        _revits = () => throw new InvalidOperationException("Not in API context.");

        nextSession.Write(Read(1, "Geometrie"));
        RevitIsIdle();
        nextSession.Write(Read(1, "Geometrie"));
        Assert.Empty(_waitingForRevit);
        Assert.Contains("PropertySet:\tBauteilinformation\tI\tIfcElement\r\n", Text);

        _revits = () => RevitTypesAsShown.English;
        nextSession.Write(Read(2, "Geometrie"));
        RevitIsIdle();

        Assert.Contains("PropertySet:\tGeometrie\tI\tIfcElement\r\n\tDicke\tLength\tBAU-GEO-Dicke\r\n", Text);
        Assert.Equal(new[] { "BAU-GEO-Dicke: Bauteilinformation → Geometrie" }, _shown);
    }
}
