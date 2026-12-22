using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;

namespace MH.RevitTools.Database.Link
{
    /// <summary>
    /// One dictionary parameter that goes to Revit. In Revit the add-in finds it by <see cref="Guid"/>, never by name;
    /// only Bauteil_ID goes by its name (PARAMETER_PREFIXES.md, decision 15).
    /// </summary>
    public sealed class LinkParameter
    {
        /// <summary>Revit's category of materials, as <c>revit.ParameterCategories</c> names it.</summary>
        public const string MaterialsCategory = "OST_Materials";

        public LinkParameter(
            int parameterId,
            Guid guid,
            string revitName,
            string setCode,
            string groupCode,
            string name,
            string dataType,
            string unit,
            IEnumerable<string> categories,
            string code = null,
            string pset = null,
            string discipline = null,
            string revitDataType = null)
        {
            ParameterId = parameterId;
            Guid = guid;
            RevitName = revitName ?? "";
            SetCode = setCode ?? "";
            GroupCode = groupCode ?? "";
            Name = name ?? "";
            DataType = dataType ?? "";
            Unit = TrimmedOrNull(unit)?.Normalize(NormalizationForm.FormC);
            Categories = new ReadOnlyCollection<string>((categories ?? Enumerable.Empty<string>()).ToList());
            Code = TrimmedOrNull(code);
            Pset = TrimmedOrNull(pset);
            Discipline = TrimmedOrNull(discipline);
            RevitDataType = TrimmedOrNull(revitDataType);
            IsOnMaterials = Categories.Contains(MaterialsCategory, StringComparer.Ordinal);
            IsOnElements = Categories.Count == 0
                || Categories.Any(category => !string.Equals(category, MaterialsCategory, StringComparison.Ordinal));
        }

        public int ParameterId { get; }

        /// <summary>
        /// The GUID in the master shared parameter file. Studio gives every parameter one, and each
        /// database its own; empty only if a view returns none.
        /// </summary>
        public Guid Guid { get; }

        /// <summary>
        /// The name Revit shows: its set, group and name, e.g. BAU-GEO-Dicke, and Bauteil_ID as it is (PARAMETER_PREFIXES.md).
        /// </summary>
        public string RevitName { get; }

        public string SetCode { get; }

        public string GroupCode { get; }

        /// <summary>The dictionary name. With the set and group codes it is the lookup key, e.g. BAU-GEO-Dicke.</summary>
        public string Name { get; }

        /// <summary>
        /// What its values are, whatever its <see cref="RevitDataType"/>: String, Integer, Double, Boolean, Date, Url or Coordinates.
        /// </summary>
        public string DataType { get; }

        /// <summary>
        /// Spelled like the Excel's Einheit (m, cm, mm, m2, m3, grad, kVA), in Unicode's composed form, as Revit's symbols are
        /// compared; null when there is none.
        /// </summary>
        public string Unit { get; }

        /// <summary>Revit's discipline that has the <see cref="RevitDataType"/>, by its German name, e.g. Elektro; null without one.</summary>
        public string Discipline { get; }

        /// <summary>
        /// The one of Revit's data types that the Parameterliste's Datentyp names, by its German name, e.g. Scheinleistung
        /// (PARAMETER_PREFIXES.md, P8). Null when the Datentyp is one of the list's own, as [double]: then <see cref="DataType"/>
        /// and <see cref="Unit"/> say the type.
        /// </summary>
        public string RevitDataType { get; }

        /// <summary>The Revit categories it goes on, as BuiltInCategory names such as OST_GenericModel.</summary>
        public IReadOnlyList<string> Categories { get; }

        /// <summary>On materials: <see cref="MaterialsCategory"/> is among its categories.</summary>
        public bool IsOnMaterials { get; }

        /// <summary>
        /// On elements: it has a category other than materials, or none the views know, as everything but a material's
        /// parameter went on elements before (Check parameters says why it can't be added then).
        /// </summary>
        public bool IsOnElements { get; }

        /// <summary>
        /// The Parameterliste's Parameter-ID, its Nr, five digits such as 00025: the sheet's order, which the IFC export's file
        /// keeps (PARAMETER_PREFIXES.md, P6). Null when Studio has none.
        /// </summary>
        public string Code { get; }

        /// <summary>
        /// The IFC property set it goes into, the Parameterliste's column Q as Studio keeps it; null for none, as then it isn't in
        /// the IFC (P6).
        /// </summary>
        public string Pset { get; }

        /// <summary>Whether it goes on elements or on materials, as <paramref name="target"/> asks; a parameter may go on both.</summary>
        public bool GoesOn(LinkTarget target) => target == LinkTarget.Material ? IsOnMaterials : IsOnElements;

        private static string TrimmedOrNull(string text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    }
}
