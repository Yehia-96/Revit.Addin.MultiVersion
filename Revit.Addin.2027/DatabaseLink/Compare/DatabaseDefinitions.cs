using Autodesk.Revit.ApplicationServices;
using MH.RevitTools.Database.Link;
using Revit.Addin._2027.Services;
using Revit.Addin._2027.Services.Planungsdatenbank;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Revit.Addin._2027.DatabaseLink.Compare
{
    /// <summary>
    /// The MH database's parameters as the Excel import defines the workbook's, with the Revit data type a parameter names
    /// (PARAMETER_PREFIXES.md, P8): so <see cref="LoadedValues"/> makes the same of a value from either. API context.
    /// </summary>
    internal sealed class DatabaseDefinitions
    {
        private readonly Dictionary<int, ParamMetaData> _byId;

        /// <param name="application">Asked for Revit's data types when a parameter names one, and tries those, as the import does.</param>
        public DatabaseDefinitions(IReadOnlyList<LinkParameter> parameters, Application application)
        {
            if (parameters == null)
                throw new ArgumentNullException(nameof(parameters));
            if (application == null)
                throw new ArgumentNullException(nameof(application));

            ListedTypes types = DatabaseTypes.Of(parameters, () => RevitTypesFromRevit.Catalog(application));
            _byId = parameters.ToDictionary(parameter => parameter.ParameterId, parameter => Define(parameter, types));
        }

        public ParamMetaData Of(LinkParameter parameter) => _byId[parameter.ParameterId];

        private static ParamMetaData Define(LinkParameter parameter, ListedTypes types)
        {
            var definition = new ParamMetaData(parameter.RevitName, parameter.GroupCode, parameter.DataType) { Unit = parameter.Unit };
            RevitTypesFromRevit.SetType(definition, types.For(DatabaseTypes.RowOf(parameter).RevitName));
            return definition;
        }
    }
}
