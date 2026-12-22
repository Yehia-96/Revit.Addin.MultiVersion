// Shared source: keep identical in Revit.Addin.2024 / .2026 / .2027 apart from the namespace year.
// C# 7.3 / net48 floor - see PlanungsdatenbankLayout.cs for the full restriction list.
// Without Revit, so it's under tests: MH.RevitTools.Database.Tests\ExcelImport.
using System;
using System.Collections.Generic;

namespace Revit.Addin._2027.Services.Planungsdatenbank
{
    /// <summary>
    /// Which of Revit's data types come back from a shared parameter file, each tried once in a Revit session (PARAMETER_PREFIXES.md,
    /// P8). Revit writes a parameter of any type into one, but there are types it can't read back, and a file with one of those it
    /// doesn't open at all: "Error in readParamDatabase" (2026-12-22).
    /// </summary>
    internal sealed class TypeTrials
    {
        private readonly string _text;
        private readonly Dictionary<string, bool> _passed = new Dictionary<string, bool>(StringComparer.Ordinal);

        /// <param name="text">Revit's id for Text, which comes back wherever the trial itself works.</param>
        internal TypeTrials(string text)
        {
            _text = text;
        }

        /// <summary>
        /// Whether the type comes back. A parameter of one that fails is made as text and keeps that for good, so it fails only when
        /// it doesn't come back twice while a text does. When not even a text does, nothing is known of the type: it's taken, and
        /// tried again the next time.
        /// </summary>
        /// <param name="typeId">Revit's id for the type.</param>
        /// <param name="comesBack">Tries the type of an id.</param>
        internal bool Passes(string typeId, Func<string, bool> comesBack)
        {
            bool passed;
            if (_passed.TryGetValue(typeId, out passed)) return passed;

            passed = comesBack(typeId) || comesBack(typeId);
            if (!passed && !comesBack(_text)) return true;

            _passed.Add(typeId, passed);
            return passed;
        }
    }
}
