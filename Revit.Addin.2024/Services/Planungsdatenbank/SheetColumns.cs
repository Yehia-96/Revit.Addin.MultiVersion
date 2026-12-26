// Shared source: keep identical in Revit.Addin.2024 / .2026 / .2027 apart from the namespace year.
// C# 7.3 / net48 floor - see PlanungsdatenbankLayout.cs for the full restriction list.
// Without Revit, so it's under tests: MH.RevitTools.Database.Tests\ExcelImport.
using System;

namespace Revit.Addin._2024.Services.Planungsdatenbank
{
    /// <summary>
    /// Which of the Parameterliste's parameters a column of the Objektdatenbank or the Materialdatenbank holds values for: the one
    /// its own Pset-ID, Parametergruppen-ID and Parametername rows name (PARAMETER_PREFIXES.md).
    /// </summary>
    internal static class SheetColumns
    {
        /// <summary>The listed parameter; null when there's none, and then <paramref name="problem"/> says why.</summary>
        internal static ParameterListRow Listed(string sheetName, string header, string psetId, string groupId,
            ParameterListResult list, out string problem)
        {
            if (list == null) throw new ArgumentNullException("list");

            problem = null;
            string name = (header ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(psetId) || string.IsNullOrWhiteSpace(groupId))
            {
                problem = sheetName + ": the column \"" + name + "\" has no Pset-ID or Parametergruppen-ID, so it's left out.";
                return null;
            }

            string revitName = ParameterList.RevitName(psetId, groupId, name);
            ParameterListRow listed = list.Named(revitName);
            if (listed == null)
                problem = sheetName + ": \"" + revitName + "\" (the column \"" + name + "\") isn't in the Parameterliste, so it's left out.";
            return listed;
        }
    }
}
