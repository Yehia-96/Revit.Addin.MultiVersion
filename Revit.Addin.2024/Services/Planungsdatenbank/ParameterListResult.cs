// Shared source: keep identical in Revit.Addin.2024 / .2026 / .2027 apart from the namespace year.
// C# 7.3 / net48 floor - see PlanungsdatenbankLayout.cs for the full restriction list.
// Without Revit, so it's under tests: MH.RevitTools.Database.Tests\ExcelImport.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Revit.Addin._2024.Services.Planungsdatenbank
{
    /// <summary>What the Parameterliste gives: its parameters, and what's left out and why.</summary>
    internal sealed class ParameterListResult
    {
        private readonly Dictionary<string, ParameterListRow> _byRevitName =
            new Dictionary<string, ParameterListRow>(StringComparer.OrdinalIgnoreCase);

        internal ParameterListResult(
            IEnumerable<ParameterListRow> parameters, IEnumerable<string> problems, IEnumerable<string> notes)
        {
            Parameters = parameters.ToList().AsReadOnly();
            Problems = problems.ToList().AsReadOnly();
            Notes = notes.ToList().AsReadOnly();
            foreach (ParameterListRow parameter in Parameters)
            {
                if (!_byRevitName.ContainsKey(parameter.RevitName)) _byRevitName.Add(parameter.RevitName, parameter);
            }
        }

        /// <summary>The parameter of that Revit name, in any case; null when the list hasn't one.</summary>
        internal ParameterListRow Named(string revitName)
        {
            if (string.IsNullOrWhiteSpace(revitName)) return null;

            ParameterListRow parameter;
            return _byRevitName.TryGetValue(revitName.Trim().Normalize(NormalizationForm.FormC), out parameter) ? parameter : null;
        }

        /// <summary>One per Revit name, in the sheet's order.</summary>
        internal IReadOnlyList<ParameterListRow> Parameters { get; }

        /// <summary>Each row left out, or the sheet when it can't be read, with why: a line each.</summary>
        internal IReadOnlyList<string> Problems { get; }

        /// <summary>Worth knowing, though nothing's left out for it, such as a parameter listed twice alike.</summary>
        internal IReadOnlyList<string> Notes { get; }
    }
}
