// Shared source: keep identical in Revit.Addin.2024 / .2026 / .2027 apart from the namespace year.
// C# 7.3 / net48 floor - see PlanungsdatenbankLayout.cs for the full restriction list.
// Without Revit, so it's under tests: MH.RevitTools.Database.Tests\ExcelImport.
using System;
using System.Globalization;

namespace Revit.Addin._2027.Services.Planungsdatenbank
{
    /// <summary>
    /// A date from the workbook as the import writes it: 2027-03-31, the form an IFC date has, on a PC of any language
    /// (PARAMETER_PREFIXES.md, step P2c: the IFC export session's A2).
    /// </summary>
    internal static class WorkbookDates
    {
        // Excel keeps a time alone as a day before this one.
        private static readonly DateTime FirstDay = new DateTime(1900, 1, 1);

        /// <summary>
        /// E.g. 2027-03-31; with its time after a space when it has one, e.g. 2027-03-31 10:30:00. Null for a time alone, which
        /// has no day: the cell's text stays as it was.
        /// </summary>
        internal static string Text(DateTime value)
        {
            if (value < FirstDay) return null;

            string date = value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (value.TimeOfDay == TimeSpan.Zero) return date;
            return date + " " + value.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
        }
    }
}
