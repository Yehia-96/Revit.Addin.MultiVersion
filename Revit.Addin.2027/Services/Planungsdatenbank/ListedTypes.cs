// Shared source: keep identical in Revit.Addin.2024 / .2026 / .2027 apart from the namespace year.
// C# 7.3 / net48 floor - see PlanungsdatenbankLayout.cs for the full restriction list.
// Without Revit, so it's under tests: MH.RevitTools.Database.Tests\ExcelImport.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Revit.Addin._2027.Services.Planungsdatenbank
{
    /// <summary>
    /// Revit's types for the parameters whose Datentyp is one of Revit's data types (PARAMETER_PREFIXES.md, P8), chosen once for
    /// both sheets. One Revit hasn't under the row's Disziplin is made as Allgemein / Text, rather than left out (Yehia,
    /// 2026-12-19), with why; so is one Revit can't read back from a shared parameter file (<see cref="TypeTrials"/>). A parameter
    /// whose Datentyp is one of the list's own, as [double], gets its type from it and its Einheit as before; so does every
    /// parameter of a workbook from before, and Revit's types aren't even read then.
    /// </summary>
    internal sealed class ListedTypes
    {
        /// <summary>None: for a list whose rows name no Revit data type, or one from elsewhere than the workbook.</summary>
        internal static readonly ListedTypes None =
            new ListedTypes(new Dictionary<string, RevitTypeChoice>(StringComparer.OrdinalIgnoreCase), new List<string>());

        private readonly Dictionary<string, RevitTypeChoice> _chosen;

        private ListedTypes(Dictionary<string, RevitTypeChoice> chosen, List<string> problems)
        {
            _chosen = chosen;
            Problems = problems.AsReadOnly();
        }

        /// <param name="list">The Parameterliste as it was read.</param>
        /// <param name="catalog">Revit's types: asked once, and only when a row names one.</param>
        internal static ListedTypes Of(ParameterListResult list, Func<RevitTypeCatalog> catalog)
        {
            if (catalog == null) throw new ArgumentNullException("catalog");
            List<ParameterListRow> named = list == null
                ? new List<ParameterListRow>()
                : list.Parameters.Where(parameter => parameter.NamesRevitType).ToList();
            if (named.Count == 0) return None;

            var chosen = new Dictionary<string, RevitTypeChoice>(StringComparer.OrdinalIgnoreCase);
            var problems = new List<string>();
            string why;
            RevitTypeCatalog revits = Read(catalog, out why);
            if (revits == null)
            {
                foreach (ParameterListRow row in named) chosen[row.RevitName] = RevitTypeChoice.Text;
                problems.Add("Revit's data types couldn't be read (" + why + "), so the " +
                    (named.Count == 1 ? "parameter" : named.Count + " parameters") + " whose " + PlanungsdatenbankLayout.Labels.DataType +
                    " names one " + (named.Count == 1 ? "is" : "are") + " made as Allgemein / Text.");
                return new ListedTypes(chosen, problems);
            }

            var listed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (ParameterListRow row in named)
            {
                string problem;
                chosen[row.RevitName] = revits.Choose(row, out problem, listed);
                if (problem != null) problems.Add(problem);
            }
            return new ListedTypes(chosen, problems);
        }

        /// <summary>How many parameters have the type their Datentyp names.</summary>
        internal int Found
        {
            get { return _chosen.Values.Count(choice => !choice.IsFallback); }
        }

        /// <summary>How many parameters are made as Allgemein / Text, as theirs can't be found or used.</summary>
        internal int AsText
        {
            get { return _chosen.Values.Count(choice => choice.IsFallback); }
        }

        /// <summary>Why each parameter made as text is, and why the values of one that has its type can't be written.</summary>
        internal IReadOnlyList<string> Problems { get; }

        /// <summary>
        /// The type of the parameter whose Datentyp names one, <see cref="RevitTypeChoice.Text"/> when it can't be found or used; null
        /// when it names none, and the Datentyp and Einheit decide as before.
        /// </summary>
        internal RevitTypeChoice For(string revitName)
        {
            RevitTypeChoice choice;
            return revitName != null && _chosen.TryGetValue(revitName, out choice) ? choice : null;
        }

        // Null when Revit can't give its types, and why says so.
        private static RevitTypeCatalog Read(Func<RevitTypeCatalog> catalog, out string why)
        {
            try
            {
                RevitTypeCatalog revits = catalog();
                if (revits != null && revits.Count > 0)
                {
                    why = null;
                    return revits;
                }
                why = "Revit gave none";
                return null;
            }
            catch (Exception ex)
            {
                why = ex.Message;
                return null;
            }
        }
    }
}
