// Without Revit, so it's under tests: MH.RevitTools.Database.Tests\ExcelImport, with the import's code it uses.
using MH.RevitTools.Database.Link;
using Revit.Addin._2027.Services.Planungsdatenbank;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Revit.Addin._2027.DatabaseLink
{
    /// <summary>
    /// The MH database's parameters as the Parameterliste's rows, and the Revit data types they name, chosen by the Excel import's
    /// own rules (PARAMETER_PREFIXES.md, P8): so a parameter is the same in the IFC, and compares the same, whichever of the two
    /// it was read from.
    /// </summary>
    internal static class DatabaseTypes
    {
        private const string MaterialCategory = "Material";

        /// <summary>
        /// Revit's types for the parameters that name one (<see cref="LinkParameter.RevitDataType"/>); <see cref="ListedTypes.None"/>
        /// when none does, and Revit isn't asked then. One Revit hasn't, as a data type added in Studio, is Allgemein / Text.
        /// </summary>
        /// <param name="catalog">Revit's types: asked at most once.</param>
        /// <exception cref="InvalidOperationException">
        /// Revit gave no types. The import makes such parameters as text; here they'd only be read as text, while the model has
        /// them as what they are. What <paramref name="catalog"/> throws comes through for the same reason.
        /// </exception>
        internal static ListedTypes Of(IEnumerable<LinkParameter> parameters, Func<RevitTypeCatalog> catalog)
        {
            if (parameters == null) throw new ArgumentNullException(nameof(parameters));
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));

            // Only these: the database gives its own Integer and Url without the sheet's brackets, as Revit's are written.
            List<ParameterListRow> named = parameters.Where(parameter => parameter != null && parameter.RevitDataType != null)
                .Select(RowOf).ToList();
            if (named.Count == 0) return ListedTypes.None;

            RevitTypeCatalog revits = catalog();
            if (revits == null || revits.Count == 0) throw new InvalidOperationException("Revit gave none of its data types.");
            return ListedTypes.Of(new ParameterListResult(named, new string[0], new string[0]), () => revits);
        }

        /// <summary>
        /// A parameter as the import reads the sheet's row: no sheet row, its Nr the Code; the Kategorie Material for materials,
        /// the Revit category itself for elements, as only Material tells the sides apart; the Datentyp as the sheet spells it, or
        /// the Revit data type with its Disziplin. Names in Unicode's composed form.
        /// </summary>
        internal static ParameterListRow RowOf(LinkParameter parameter)
        {
            if (parameter == null) throw new ArgumentNullException(nameof(parameter));

            string categories = string.Join(";", parameter.Categories
                .Select(category => category == LinkParameter.MaterialsCategory ? MaterialCategory : category));
            return new ParameterListRow(0, parameter.Code, Composed(parameter.SetCode), string.Empty, Composed(parameter.GroupCode),
                string.Empty, Composed(parameter.Name), categories, Composed(parameter.RevitName),
                parameter.RevitDataType ?? DataTypeOf(parameter.DataType), parameter.Unit, Composed(parameter.Pset), parameter.Discipline);
        }

        // Studio's Datentyp: String, Integer, Double, Boolean, Date and Url as the sheet's, without its brackets; Coordinates is
        // the sheet's gpx, which the IFC export takes as text.
        private static string DataTypeOf(string dataType)
        {
            return string.Equals((dataType ?? string.Empty).Trim(), "Coordinates", StringComparison.OrdinalIgnoreCase) ? "gpx" : dataType;
        }

        internal static string Composed(string text)
        {
            return (text ?? string.Empty).Normalize(NormalizationForm.FormC);
        }
    }
}
