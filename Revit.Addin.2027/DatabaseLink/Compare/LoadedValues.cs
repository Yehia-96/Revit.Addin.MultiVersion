using Autodesk.Revit.DB;
using MH.RevitTools.Database.Changes;
using MH.RevitTools.Database.Comparing;
using Revit.Addin._2027.Services;
using Revit.Addin._2027.Services.Planungsdatenbank;
using System;
using System.Collections.Generic;

namespace Revit.Addin._2027.DatabaseLink.Compare
{
    /// <summary>
    /// What Revit makes of a value: the conversion the Excel import uses, data type and unit included
    /// (<see cref="ParamMetaData"/>), applied to the Excel's values and the database's alike. API context.
    /// </summary>
    internal sealed class LoadedValues
    {
        private readonly Document _document;

        /// <param name="document">Its units stand in for a measurement without one, as in the Excel import.</param>
        public LoadedValues(Document document)
        {
            _document = document ?? throw new ArgumentNullException(nameof(document));
        }

        /// <summary>A value of a data type and unit as the database gives them.</summary>
        public LoadedValue Convert(string dataType, string unit, string raw)
        {
            string text = (raw ?? "").Trim();
            ForgeTypeId spec = ParamMetaData.SpecMap(dataType, unit);
            return Loaded(spec, ParamMetaData.ConvertValue(_document, spec, text, unit), text, unit);
        }

        /// <summary>
        /// A value of a parameter as the Excel import makes it: of the Revit data type its Datentyp names, when it names one
        /// (PARAMETER_PREFIXES.md, P8).
        /// </summary>
        public LoadedValue Convert(ParamMetaData definition, string raw)
        {
            string text = (raw ?? "").Trim();
            return Loaded(definition.DataTypeRevit, ParamMetaData.ConvertValue(_document, definition, text), text, definition.Unit);
        }

        /// <summary>E.g. "Length" for a double in metres, "Text" for a string.</summary>
        public static string KindOf(string dataType, string unit) => KindOf(ParamMetaData.SpecMap(dataType, unit));

        /// <summary>As the Excel import makes the parameter: e.g. "Pipe Size" for a Datentyp of Rohrdimension (P8).</summary>
        public static string KindOf(ParamMetaData definition) => KindOf(definition.DataTypeRevit);

        private static string KindOf(ForgeTypeId spec)
        {
            if (spec == SpecTypeId.Length)
                return "Length";
            if (spec == SpecTypeId.Area)
                return "Area";
            if (spec == SpecTypeId.Volume)
                return "Volume";
            if (spec == SpecTypeId.Angle)
                return "Angle";
            if (spec == SpecTypeId.Force)
                return "Force";
            if (spec == SpecTypeId.Mass)
                return "Mass";
            if (spec == SpecTypeId.Number)
                return "Number";
            if (spec == SpecTypeId.Int.Integer)
                return "Integer";
            if (spec == SpecTypeId.Boolean.YesNo)
                return "Yes/No";
            if (spec == SpecTypeId.String.Url)
                return "URL";
            if (spec == SpecTypeId.String.Text)
                return "Text";

            // Another of Revit's data types, one the Parameterliste names (P8): by its English name, so a German Revit says the same.
            IReadOnlyList<string> names = RevitTypeNames.Of(spec.TypeId);
            return names.Count > 0 ? names[0] : spec.TypeId;
        }

        private static LoadedValue Loaded(ForgeTypeId spec, ParameterValue value, string text, string unit)
        {
            double? number = null;
            // The conversion takes "Ja" for no, as "Nein": they'd be the same. Neither yes nor no is compared as text.
            if (spec == SpecTypeId.Boolean.YesNo && text.Length > 0)
            {
                bool? yes = ChangeFinder.YesNo(text);
                if (yes.HasValue)
                    number = yes.Value ? 1 : 0;
            }
            else if (value is DoubleParameterValue measure)
                number = measure.Value;
            else if (value is IntegerParameterValue whole)
                number = whole.Value;
            return new LoadedValue(Shown(text, unit), text, number);
        }

        // The workbook writes units in brackets, and [-] for none.
        private static string Shown(string text, string unit)
        {
            string plain = (unit ?? "").Trim().Trim('[', ']').Trim();
            return plain.Length == 0 || plain == "-" ? text : text + " " + plain;
        }
    }
}
