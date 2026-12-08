using System;
using System.Linq;
using MH.RevitTools.Database.Link;
using MH.RevitTools.Database.Linking;
using static MH.RevitTools.Database.Tests.Linking.TestProjects;

namespace MH.RevitTools.Database.Tests.Linking;

/// <summary>
/// Linking a model by the project number in its own name (Yehia, 2026-12-08): which numbers a name holds, and when one
/// project is sure enough to link the model to it without asking.
/// </summary>
public sealed class NameLinkTests
{
    private static string Numbers(string modelName) => string.Join(" ", NameNumber.In(modelName).Select(n => n.Number + "/" + n.SubNumber));

    // ---- The numbers in a name ----

    [Theory]
    [InlineData("1800-01.Tunnel Hegne.rvt")]
    [InlineData("1800-01.Tunnel Hegne")]
    [InlineData("1800-01.Tunnel Hegne_y.abdelazziz.rvt")]
    [InlineData("1800-01.Tunnel Hegne.0001.rvt")]
    [InlineData("1800-01.0001.rvt")]
    [InlineData("1800-01")]
    [InlineData("MH_1800-01_Tunnel.rvt")]
    [InlineData("Tunnel Hegne 1800-01.rvt")]
    [InlineData("1800-01-Tunnel.rvt")]
    [InlineData("(1800-01) Tunnel.rvt")]
    public void ANameWithANumberAndSubNumber_HasIt(string modelName) => Assert.Equal("1800/1", Numbers(modelName));

    [Fact]
    public void ASubNumberOfOneDigit_OrADashWithSpaces_OrAnotherDash_Counts()
    {
        Assert.Equal("1761/1", Numbers("1761-1 Ulm.rvt"));
        Assert.Equal("1761/2", Numbers("1761 – 02 Ulm.rvt"));
        Assert.Equal("1761/2", Numbers("1761‑02 Ulm.rvt"));
    }

    [Fact]
    public void ANumber_IsWrittenAsTheNameWritesIt()
    {
        NameNumber number = NameNumber.In("Ulm 1761 – 2.rvt").Single();

        Assert.Equal("1761 – 2", number.Text);
        Assert.Equal("1761-02", number.Code);
    }

    [Theory]
    [InlineData("1761_Ulm_Tunnel.rvt")]
    [InlineData("1761 Ulm.rvt")]
    [InlineData("Ulm.rvt")]
    [InlineData("1761.01 Ulm.rvt")]
    [InlineData("1761_01 Ulm.rvt")]
    [InlineData("1761 01 Ulm.rvt")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void ANameWithoutANumberAndSubNumber_HasNone(string modelName) => Assert.Equal("", Numbers(modelName));

    // A date, a Bauteil_ID or a longer number only looks like one.
    [Theory]
    [InlineData("2026-04-23.MH_Bereich Deckel_gelöst.rvt")]
    [InlineData("2026-04-23.MH_Bereich Deckel_gelöst.0001.rvt")]
    [InlineData("1800-01-02.rvt")]
    [InlineData("1800-01.5 Tunnel.rvt")]
    [InlineData("1800-01/02.rvt")]
    [InlineData("BT-1101-01.rvt")]
    [InlineData("Ulm-1761-01.rvt")]
    [InlineData("P1761-01.rvt")]
    [InlineData("Brücke1761-01.rvt")]
    [InlineData("21761-01.rvt")]
    [InlineData("1761-012.rvt")]
    [InlineData("23.04.2026-01 Ulm.rvt")]
    [InlineData("Plan 04/2026-01.rvt")]
    public void WhatOnlyLooksLikeANumber_IsNone(string modelName) => Assert.Equal("", Numbers(modelName));

    [Fact]
    public void ADotOrSlash_AfterAWord_DoesntHideTheNumber() => Assert.Equal("1800/1", Numbers("Tunnel.1800-01 Hegne.rvt"));

    [Fact]
    public void EachNumber_CountsOnce_InTheOrderOfTheName()
    {
        Assert.Equal("1761/1", Numbers("1761-01 Ulm 1761-01.rvt"));
        Assert.Equal("1761/2 1761/1", Numbers("1761-02 vs 1761-01.rvt"));
        Assert.Equal("1761/1", Numbers("1761-01 Ulm 1761-1.rvt"));
    }

    // ---- Which project ----

    [Fact]
    public void TheOneProjectWithTheNumberAndSubNumberOfTheName_IsLinked()
    {
        NameLink link = NameLink.For("1761-02 Ulm.rvt", "", All);

        Assert.Equal(NameLinkKind.Link, link.Kind);
        Assert.Same(UlmSecond, link.Project);
        Assert.Equal("", link.Note);
    }

    [Theory]
    [InlineData("1761-02")]
    [InlineData("1761")]
    [InlineData("1761-02 Ulm")]
    [InlineData("Ulm")]
    [InlineData("1761.02")]
    [InlineData(null)]
    public void AProjectNumberThatAgrees_OrSaysNothingOfAProject_LeavesItToTheName(string projectNumber)
    {
        NameLink link = NameLink.For("1761-02 Ulm.rvt", projectNumber, All);

        Assert.Equal(NameLinkKind.Link, link.Kind);
        Assert.Same(UlmSecond, link.Project);
    }

    // Revit's templates write "0001"; a number no project has says nothing of a project.
    [Theory]
    [InlineData("0001")]
    [InlineData("9999-01")]
    [InlineData("1799")]
    public void AProjectNumberNoProjectHas_LeavesItToTheName(string projectNumber)
    {
        NameLink link = NameLink.For("1761-02 Ulm.rvt", projectNumber, All);

        Assert.Equal(NameLinkKind.Link, link.Kind);
        Assert.Same(UlmSecond, link.Project);
    }

    // Another project of the database, or another sub-number of the name's project, even one the database doesn't have.
    [Theory]
    [InlineData("1760-01")]
    [InlineData("1761-01")]
    [InlineData("1760")]
    [InlineData("1761-05")]
    public void AProjectNumberOfAnotherProject_LeavesItToTheUser(string projectNumber)
    {
        NameLink link = NameLink.For("1761-02 Ulm.rvt", projectNumber, All);

        Assert.Equal(NameLinkKind.ProjectInformationDiffers, link.Kind);
        Assert.Null(link.Project);
        Assert.Equal("Its name says 1761-02 Ulm, 2. Bauabschnitt, but its Project Number is " + projectNumber
            + ", so it wasn't linked by itself. Pick the project with Link the model…", link.Note);
    }

    [Fact]
    public void ANameWithoutANumberAndSubNumber_LinksNothing_AndSaysNothing()
    {
        // 1760 alone could only be München, but the name has to say the sub-number too.
        foreach (string name in new[] { "Ulm.rvt", "1760_München.rvt", "" })
        {
            NameLink link = NameLink.For(name, "1760-01", All);

            Assert.Equal(NameLinkKind.NoNumber, link.Kind);
            Assert.Null(link.Project);
            Assert.Equal("", link.Note);
        }
    }

    [Fact]
    public void ANumberNoProjectHas_LinksNothing()
    {
        NameLink link = NameLink.For("1761-03 Ulm.rvt", "", All);

        Assert.Equal(NameLinkKind.NoMatch, link.Kind);
        Assert.Null(link.Project);
        Assert.Equal("No project in the database is 1761-03, the number in its name.", link.Note);
        Assert.Equal("No project in the database is 1761-03 or 1999-01, the numbers in its name.",
            NameLink.For("1761-03 1999-01.rvt", "", All).Note);
    }

    [Fact]
    public void ANumberNoProjectHas_BesideOneAProjectHas_LeavesThatOne()
    {
        NameLink link = NameLink.For("1999-01 Plan 1761-01 Ulm.rvt", "", All);

        Assert.Equal(NameLinkKind.Link, link.Kind);
        Assert.Same(Ulm, link.Project);
    }

    [Fact]
    public void ANameThatFitsTwoProjects_LinksNothing()
    {
        NameLink twoNumbers = NameLink.For("1761-01 und 1761-02.rvt", "", All);
        NameLink twins = NameLink.For("1761-01 Ulm.rvt", "", new[] { Ulm, new LinkProject(30, 1761, 1, "Ulm (copy)") });

        Assert.Equal(NameLinkKind.SeveralMatch, twoNumbers.Kind);
        Assert.Null(twoNumbers.Project);
        Assert.Equal(new[] { Ulm, UlmSecond }, twoNumbers.Matches);
        Assert.Equal("Its name fits 2 projects, so it wasn't linked by itself. Pick the project with Link the model…", twoNumbers.Note);
        Assert.Equal(NameLinkKind.SeveralMatch, twins.Kind);
        Assert.Null(twins.Project);
    }

    [Fact]
    public void NeedsTheProjects() => Assert.Throws<ArgumentNullException>(() => NameLink.For("1761-01.rvt", "", null));

    // ---- What it says ----

    [Fact]
    public void BeforeSigningIn_ItSaysWhatItWillLookFor()
    {
        Assert.Equal("Sign in to link it by the number in its name, 1761-02.", NameLink.SignInNote("1761 – 2 Ulm.rvt"));
        Assert.Equal("Sign in to link it by the numbers in its name, 1761-01 or 1761-02.", NameLink.SignInNote("1761-01 und 1761-02.rvt"));
        Assert.Equal("", NameLink.SignInNote("Ulm.rvt"));
    }

    [Fact]
    public void WhenTheLinkCantBeSaved_ItSaysWhy()
    {
        NameLink link = NameLink.For("1761-02 Ulm.rvt", "", All);

        Assert.Equal("Its name says 1761-02 Ulm, 2. Bauabschnitt, but the link couldn't be saved: The model is open read-only.",
            link.NotSavedNote("The model is open read-only."));
        Assert.Equal("Its name says 1761-02 Ulm, 2. Bauabschnitt, but the link couldn't be saved: Revit gave no reason.",
            link.NotSavedNote("  "));
    }

    [Fact]
    public void WhenTheDatabaseCantBeRead_ItSaysWhatItLookedFor_AndWhy()
    {
        Assert.Equal("Couldn't look for 1761-02, the number in its name, in the database: The server didn't answer.",
            NameLink.UnreachableNote("1761-02 Ulm.rvt", "The server didn't answer"));
        Assert.Equal("Couldn't look for 1761-01 or 1761-02, the numbers in its name, in the database: The database gave no reason.",
            NameLink.UnreachableNote("1761-01 und 1761-02.rvt", null));
    }

    [Fact]
    public void OnceLinked_ItSaysHowItFoundTheProject_AndHowToKeepIt()
    {
        Assert.Equal("Found by the number in the model's name, “1761-02 Ulm.rvt”. Save the model to keep the link. Undo takes it back.",
            NameLink.FoundByName("1761-02 Ulm.rvt", false));
        Assert.Equal("Found by the number in the model's name, “1761-02 Ulm.rvt”. Synchronize with central to share the link with "
            + "everyone who opens the model. Undo takes it back.", NameLink.FoundByName(" 1761-02 Ulm.rvt ", true));
    }
}
