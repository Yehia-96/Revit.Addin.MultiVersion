// Shared source: keep identical in Revit.Addin.2024 / .2026 / .2027 apart from the namespace year.
// C# 7.3 / net48 floor - see PlanungsdatenbankLayout.cs for the full restriction list.
// Without Revit, so it's under tests: MH.RevitTools.Database.Tests\ExcelImport.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Revit.Addin._2027.Services.Planungsdatenbank
{
    /// <summary>
    /// The parameters Add Parameters gives a matched element, into its family or onto its category; not their values
    /// (PARAMETER_PREFIXES.md, step P7).
    /// <para>
    /// A Planungsdatenbank's element gets every parameter of the Objektdatenbank, whether its row has a value for it or not
    /// (Yehia, 2026-12-08: "Yes make it add all the parameters"). The values stay the row's: a cell that's empty or holds
    /// [Modeller] isn't in the row, so it never overwrites what a modeller typed in Revit.
    /// </para>
    /// <para>
    /// The Material-Bauteilliste's element gets its row's columns, as it always has: that workbook stays as it is, and its rows
    /// have every column, blank or not, anyway.
    /// </para>
    /// </summary>
    internal static class ParametersToAdd
    {
        /// <summary>
        /// The names to add for one row: every one of <paramref name="defined"/> when <paramref name="everyParameter"/>, else
        /// the row's; either way only those the workbook makes a parameter of and doesn't leave to the modeller.
        /// </summary>
        /// <param name="row">The row's columns, by their parameters' names.</param>
        /// <param name="defined">The workbook's parameters by name, compared as the workbook compares them.</param>
        /// <param name="leftAlone">Those to leave alone: the Material-Bauteilliste's "Modeller" row.</param>
        /// <param name="everyParameter">True for a Planungsdatenbank.</param>
        internal static IReadOnlyList<string> For(
            IEnumerable<string> row, ICollection<string> defined, ICollection<string> leftAlone, bool everyParameter)
        {
            if (row == null) throw new ArgumentNullException("row");
            if (defined == null) throw new ArgumentNullException("defined");
            if (leftAlone == null) throw new ArgumentNullException("leftAlone");

            IEnumerable<string> names = everyParameter ? defined : row;
            return names.Where(name => defined.Contains(name) && !leftAlone.Contains(name)).ToList();
        }
    }
}
