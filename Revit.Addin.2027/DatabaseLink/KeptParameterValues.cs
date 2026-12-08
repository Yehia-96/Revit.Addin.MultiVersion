using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Revit.Addin._2027.DatabaseLink
{
    /// <summary>
    /// The model's values of the old parameters a family keeps as the database's (the guard), read before the family is loaded
    /// back and put back after it. The database's is another parameter to the model, which would otherwise give each instance and
    /// each type the family's own value, or the value the model has in it already (Yehia, 2026-12-06: "rename the family
    /// parameter and retain the value"; "Pleas just make it rename it to the parameter name with prefix").
    /// </summary>
    internal sealed class KeptParameterValues
    {
        private const double SameLength = 1e-9;

        private readonly IReadOnlyList<KeptValue> _values;

        private KeptParameterValues(IReadOnlyList<KeptValue> values)
        {
            _values = values;
        }

        public int Count => _values.Count;

        /// <summary>
        /// Reads them in the model, the family still as it was: an instance parameter's on each instance of the family, a type
        /// parameter's on each of its types. One without a value has none to keep.
        /// </summary>
        public static KeptParameterValues Read(Document document, Family family, IReadOnlyList<KeptParameter> kept)
        {
            if (document == null)
                throw new ArgumentNullException(nameof(document));
            if (family == null)
                throw new ArgumentNullException(nameof(family));

            var values = new List<KeptValue>();
            if (kept == null || kept.Count == 0)
                return new KeptParameterValues(values);

            List<FamilySymbol> types = family.GetFamilySymbolIds()
                .Select(id => document.GetElement(id))
                .OfType<FamilySymbol>()
                .ToList();
            List<Element> instances = kept.Any(parameter => parameter.IsInstance) ? InstancesOf(document, types) : new List<Element>();
            foreach (KeptParameter parameter in kept)
            {
                IEnumerable<Element> elements = parameter.IsInstance ? instances : types.Cast<Element>();
                foreach (Element element in elements)
                {
                    Parameter old = element.get_Parameter(parameter.OldGuid);
                    if (old != null && old.HasValue)
                        values.Add(new KeptValue(element.Id, parameter, old));
                }
            }
            return new KeptParameterValues(values);
        }

        /// <summary>
        /// Puts each one back on the database's parameter, by its GUID, in the transaction that's open, after the family was loaded
        /// back. A read-only one is skipped: the family works it out itself, by its formula or its dimension. Null when all are
        /// back; otherwise why one isn't, in a few words, and the caller undoes it all.
        /// </summary>
        public string PutBack(Document document)
        {
            if (document == null)
                throw new ArgumentNullException(nameof(document));

            foreach (KeptValue value in _values)
            {
                string whyNot = value.PutBack(document);
                if (whyNot != null)
                    return whyNot;
            }
            return null;
        }

        // Nested shared families' instances too: the model has them as its own.
        private static List<Element> InstancesOf(Document document, IEnumerable<FamilySymbol> types)
        {
            var instances = new List<Element>();
            foreach (FamilySymbol type in types)
                instances.AddRange(new FilteredElementCollector(document).WherePasses(new FamilyInstanceFilter(document, type.Id)));
            return instances;
        }

        // One element's value of one kept parameter, as Revit stores it.
        private sealed class KeptValue
        {
            private readonly ElementId _element;
            private readonly KeptParameter _parameter;
            private readonly StorageType _storage;
            private readonly double _number;
            private readonly int _integer;
            private readonly string _text;
            private readonly ElementId _id;

            public KeptValue(ElementId element, KeptParameter parameter, Parameter old)
            {
                _element = element;
                _parameter = parameter;
                _storage = old.StorageType;
                switch (_storage)
                {
                    case StorageType.Double: _number = old.AsDouble(); break;
                    case StorageType.Integer: _integer = old.AsInteger(); break;
                    case StorageType.String: _text = old.AsString() ?? ""; break;
                    case StorageType.ElementId: _id = old.AsElementId(); break;
                }
            }

            // Null when it's back, or needn't be; otherwise why not.
            public string PutBack(Document document)
            {
                Element element = document.GetElement(_element);
                if (element == null)
                    return "the element with id " + _element.Value + " that had a value of “" + _parameter.OldName + "” is gone";

                Parameter renamed = element.get_Parameter(_parameter.NewGuid);
                if (renamed == null)
                    return "“" + _parameter.NewName + "” wasn't found on the element with id " + _element.Value;
                if (renamed.IsReadOnly || IsOn(renamed))
                    return null;
                if (renamed.StorageType != _storage)
                    return "“" + _parameter.NewName + "” holds another kind of value than “" + _parameter.OldName + "”";

                try
                {
                    if (SetOn(renamed))
                        return null;
                }
                catch (Exception ex) when (RevitErrors.IsRefusal(ex))
                {
                    return "Revit refused the value of “" + _parameter.OldName + "” on the element with id " + _element.Value
                        + " (" + ex.Message.Trim().TrimEnd('.') + ")";
                }
                return "Revit refused the value of “" + _parameter.OldName + "” on the element with id " + _element.Value;
            }

            private bool IsOn(Parameter renamed)
            {
                if (renamed.StorageType != _storage)
                    return false;
                switch (_storage)
                {
                    case StorageType.Double: return Math.Abs(renamed.AsDouble() - _number) < SameLength;
                    case StorageType.Integer: return renamed.AsInteger() == _integer;
                    case StorageType.String: return string.Equals(renamed.AsString() ?? "", _text, StringComparison.Ordinal);
                    case StorageType.ElementId: return Equals(renamed.AsElementId(), _id);
                    default: return true;
                }
            }

            private bool SetOn(Parameter renamed)
            {
                switch (_storage)
                {
                    case StorageType.Double: return renamed.Set(_number);
                    case StorageType.Integer: return renamed.Set(_integer);
                    case StorageType.String: return renamed.Set(_text);
                    case StorageType.ElementId: return renamed.Set(_id);
                    default: return true;
                }
            }
        }
    }
}
