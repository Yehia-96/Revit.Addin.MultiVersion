// Shared source: keep identical in Revit.Addin.2024 / .2026 / .2027 apart from the namespace year.
// C# 7.3 / net48 floor - see PlanungsdatenbankLayout.cs for the full restriction list.
// Without Revit, so it's under tests: MH.RevitTools.Database.Tests\ExcelImport.
using System;

namespace Revit.Addin._2027.Services.Planungsdatenbank
{
    /// <summary>
    /// A parameter's row of the Parameterliste as the sheet has it, every text without spaces at either end, with its Revit name
    /// by the rule and its GUID.
    /// </summary>
    internal sealed class ParameterListRow
    {
        internal ParameterListRow(int sheetRow, string number, string psetId, string parameterSet, string groupId, string group,
            string name, string category, string sheetRevitName, string dataType, string unit, string pset,
            string discipline = "")
        {
            SheetRow = sheetRow;
            Number = Clean(number);
            PsetId = Clean(psetId);
            ParameterSet = Clean(parameterSet);
            GroupId = Clean(groupId);
            Group = Clean(group);
            Name = Clean(name);
            Category = Clean(category);
            SheetRevitName = Clean(sheetRevitName);
            DataType = Clean(dataType);
            Unit = Clean(unit);
            Pset = Clean(pset);
            Discipline = Clean(discipline);
            RevitName = ParameterList.RevitName(PsetId, GroupId, Name);
            Guid = ParameterGuids.For(RevitName);
        }

        /// <summary>The sheet's row number, as Excel shows it.</summary>
        internal int SheetRow { get; }

        /// <summary>Its Parameter-ID, the Nr; empty when the sheet has no such column.</summary>
        internal string Number { get; }

        internal string PsetId { get; }

        internal string ParameterSet { get; }

        internal string GroupId { get; }

        internal string Group { get; }

        /// <summary>The plain Parametername, as the IFC shows it.</summary>
        internal string Name { get; }

        /// <summary>The Revit category, by Revit's German name, e.g. Allgemeines Modell; several with ";" between.</summary>
        internal string Category { get; }

        /// <summary>What the sheet's Revit column says the Revit name is. The rule's is <see cref="RevitName"/>.</summary>
        internal string SheetRevitName { get; }

        /// <summary>
        /// The Revit block's Datentyp: one of the list's own, e.g. [double], or one of Revit's data types, as the Data type field of
        /// its parameter dialog shows it, in English or German, e.g. Länge or Apparent Power (P8).
        /// </summary>
        internal string DataType { get; }

        /// <summary>The Revit block's Einheit, e.g. [m].</summary>
        internal string Unit { get; }

        /// <summary>The IFC Pset it goes into; empty for none.</summary>
        internal string Pset { get; }

        /// <summary>
        /// Revit's discipline, in English or German, e.g. Elektro or Electrical; empty when the list hasn't the column or the row
        /// leaves it empty, which is Allgemein.
        /// </summary>
        internal string Discipline { get; }

        /// <summary>
        /// True when the <see cref="DataType"/> is one of Revit's data types (P8), which the row's <see cref="Discipline"/> has;
        /// false for one of the list's own, e.g. [double], whose type its <see cref="Unit"/> decides, as before.
        /// </summary>
        internal bool NamesRevitType
        {
            get { return ParameterList.IsRevitDataType(DataType); }
        }

        /// <summary>Its name in Revit, by the rule (<see cref="ParameterList.RevitName"/>).</summary>
        internal string RevitName { get; }

        internal Guid Guid { get; }

        /// <summary>
        /// For messages, e.g. "row 82 (Nr 76)"; "Nr 00076" for a row from elsewhere than a sheet, such as the MH database's, which
        /// has no sheet row (0).
        /// </summary>
        internal string Where
        {
            get
            {
                if (SheetRow <= 0) return Number.Length > 0 ? "Nr " + Number : "without a Nr";
                return "row " + SheetRow + (Number.Length > 0 ? " (Nr " + Number + ")" : string.Empty);
            }
        }

        private static string Clean(string text)
        {
            return text == null ? string.Empty : text.Trim();
        }
    }
}
