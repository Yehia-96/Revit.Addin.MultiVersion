using Autodesk.Revit.DB;
using Revit.Addin._2027.Services.Planungsdatenbank;
using System.Globalization;
namespace Revit.Addin._2027.Tables.Services
{
    public static class ParameterValueReader
    {
        /// <summary>
        /// The element's value for a parameter, as text; empty if it has none. A name the add-in has a prefixed one for, such as
        /// Bauteilnummer, is read by that first (BAU-KAT-Bauteilnummer), then by itself, as an older model has it
        /// (<see cref="PrefixedNames"/>).
        /// </summary>
        public static string GetParameterValue(Element element, string parameterName)
        {
            if (element == null || string.IsNullOrWhiteSpace(parameterName))
                return string.Empty;

            return PrefixedNames.FirstValue(parameterName, name => ValueOf(element, name)) ?? string.Empty;
        }

        /// <summary>
        /// The element's key in a table: its Bauteil_ID, else its Bauteilnummer, as a model from the Material-Bauteilliste has
        /// no Bauteil_ID (<see cref="PrefixedNames.KeyOf"/>). Trimmed; empty if it has neither.
        /// </summary>
        public static string GetKey(Element element)
        {
            if (element == null)
                return string.Empty;

            return PrefixedNames.KeyOf(name => ValueOf(element, name)) ?? string.Empty;
        }

        private static string ValueOf(Element element, string parameterName)
        {
            Parameter parameter = element.LookupParameter(parameterName);

            if (parameter == null || !parameter.HasValue)
                return string.Empty;

            switch (parameter.StorageType)
            {
                case StorageType.String:
                    return parameter.AsString() ?? string.Empty;

                case StorageType.Integer:
                    return parameter.AsInteger().ToString(CultureInfo.InvariantCulture);

                case StorageType.Double:
                    string formattedDouble = parameter.AsValueString();

                    if (!string.IsNullOrWhiteSpace(formattedDouble))
                        return formattedDouble;

                    return parameter.AsDouble().ToString(CultureInfo.InvariantCulture);

                case StorageType.ElementId:
                    return GetElementIdValue(element.Document, parameter);

                case StorageType.None:
                default:
                    return string.Empty;
            }
        }

        private static string GetElementIdValue(Document doc, Parameter parameter)
        {
            if (doc == null || parameter == null)
                return string.Empty;

            ElementId id = parameter.AsElementId();

            if (id == ElementId.InvalidElementId)
                return string.Empty;

            Element referencedElement = doc.GetElement(id);

            if (referencedElement != null)
                return referencedElement.Name;

            // ElementId got a 64-bit Value in Revit 2024; earlier versions only expose
            // the 32-bit IntegerValue (which became obsolete in 2024). The DefineConstants
            // in the .csproj pick the right branch per build configuration.
#if REVIT2024 || REVIT2025 || REVIT2026 || REVIT2027
            return id.Value.ToString(CultureInfo.InvariantCulture);
#else
            return id.IntegerValue.ToString(CultureInfo.InvariantCulture);
#endif
        }
    }
}