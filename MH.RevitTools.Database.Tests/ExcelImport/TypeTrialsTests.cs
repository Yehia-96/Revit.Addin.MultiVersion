using System.Collections.Generic;
using Revit.Addin._2027.Services.Planungsdatenbank;

namespace MH.RevitTools.Database.Tests.ExcelImport;

/// <summary>
/// Which of Revit's data types come back from a shared parameter file (PARAMETER_PREFIXES.md, P8). On 2026-12-22 Revit 2027 wrote
/// all of its types into one and then couldn't open it: a single type it can't read back is enough. A type that fails is made as
/// text, which a parameter keeps for good, so a failure has to be the type's own.
/// </summary>
public sealed class TypeTrialsTests
{
    private const string Text = "text";
    private const string Length = "length";
    private const string SheetLength = "sheet length";

    private readonly TypeTrials _trials = new(Text);
    private readonly List<string> _tried = new();

    // With what each trial says, in order: every one is asked for, and no other.
    private bool Passes(string type, params bool[] comesBack)
    {
        _tried.Clear();
        var answers = new Queue<bool>(comesBack);
        bool passes = _trials.Passes(type, tried =>
        {
            _tried.Add(tried);
            return answers.Dequeue();
        });
        Assert.Empty(answers);
        return passes;
    }

    [Fact]
    public void ATypeThatComesBack_Passes_AndIsTriedOnce()
    {
        Assert.True(Passes(Length, true));
        Assert.True(Passes(Length));
    }

    [Fact]
    public void ATypeThatDoesnt_Fails_WhileATextComesBack_AndIsntTriedAgain()
    {
        Assert.False(Passes(SheetLength, false, false, true));
        Assert.Equal(new[] { SheetLength, SheetLength, Text }, _tried);
        Assert.False(Passes(SheetLength));
    }

    [Fact]
    public void EachType_IsTriedByItself()
    {
        Assert.False(Passes(SheetLength, false, false, true));
        Assert.True(Passes(Length, true));
        Assert.Equal(new[] { Length }, _tried);
    }

    // A virus scanner can hold a new file for a moment.
    [Fact]
    public void ATypeThatComesBackTheSecondTime_Passes()
    {
        Assert.True(Passes(SheetLength, false, true));
        Assert.True(Passes(SheetLength));
    }

    // Not even a text comes back, so it isn't the type: a full disk, say. The type is taken, as nothing speaks against it, and
    // tried again with the next workbook.
    [Fact]
    public void ATrialThatDoesntWork_SaysNothingOfTheType()
    {
        Assert.True(Passes(SheetLength, false, false, false));
        Assert.False(Passes(SheetLength, false, false, true));
    }
}
