using System;
using System.Globalization;
using Revit.Addin._2027.Services.Planungsdatenbank;

namespace MH.RevitTools.Database.Tests.ExcelImport;

/// <summary>
/// A date from the workbook as the import writes it: 2027-03-31, the form an IFC date has, on a PC of any language
/// (PARAMETER_PREFIXES.md, step P2c: the IFC export session's A2).
/// </summary>
public sealed class WorkbookDatesTests
{
    [Fact]
    public void Text_IsTheIfcsForm() => Assert.Equal("2027-03-31", WorkbookDates.Text(new DateTime(2027, 3, 31)));

    [Fact]
    public void Text_GivesATime_AfterASpace() =>
        Assert.Equal("2027-03-31 10:30:05", WorkbookDates.Text(new DateTime(2027, 3, 31, 10, 30, 5)));

    // Excel keeps a time alone as a day before 1900 (10:30 is 0.4375): there's no day to write, so the cell stays as it was.
    [Theory]
    [InlineData(0.4375)]
    [InlineData(0.0)]
    public void Text_IsNull_ForATimeAlone(double excelDay) => Assert.Null(WorkbookDates.Text(DateTime.FromOADate(excelDay)));

    [Fact]
    public void Text_GivesTheFirstDayOf1900() => Assert.Equal("1900-01-01", WorkbookDates.Text(new DateTime(1900, 1, 1)));

    // As on the office's PCs, where Excel's own text would be 31.03.2027 00:00:00; and on an English one.
    [Theory]
    [InlineData("de-DE")]
    [InlineData("en-US")]
    [InlineData("ar-SA")]
    public void Text_IsTheSame_InAnyLanguage(string language)
    {
        CultureInfo before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo(language);

            Assert.Equal("2027-03-31", WorkbookDates.Text(new DateTime(2027, 3, 31)));
            Assert.Equal("2027-03-31 14:05:00", WorkbookDates.Text(new DateTime(2027, 3, 31, 14, 5, 0)));
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }
}
