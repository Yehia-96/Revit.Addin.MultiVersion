using Autodesk.Revit.DB;
using MH.RevitTools.Database.Parameters;
using Revit.Addin._2027.Services.Planungsdatenbank;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Revit.Addin._2027.DatabaseLink
{
    /// <summary>
    /// The loadable families' shared parameters as plain data for <see cref="ParameterCheck"/> (P4c, families too): found as the
    /// Excel import finds them (<c>Helpers\PreviousParameters</c>, P3), on a placed instance with a Bauteil_ID, as 5.3.x only put
    /// parameters into the families of such elements; a manufacturer's family without one keeps its own. The instance's and its
    /// type's: the model's project parameters are among them, and the check leaves those out. In-place and system families have
    /// no family to clean. Reads only.
    /// </summary>
    internal static class FamilyParameterScan
    {
        public static List<FamilySharedParameters> Read(Document document)
        {
            if (document == null)
                throw new ArgumentNullException(nameof(document));

            var families = new List<FamilySharedParameters>();
            var seen = new HashSet<long>();
            foreach (FamilyInstance instance in new FilteredElementCollector(document).OfClass(typeof(FamilyInstance)).Cast<FamilyInstance>())
            {
                FamilySymbol type = instance.Symbol;
                Family family = type == null ? null : type.Family;
                if (family == null || seen.Contains(family.Id.Value) || !family.IsEditable || family.IsInPlace)
                    continue;
                // The Bauteil_ID read exactly as the Excel route and the pane read it. One instance tells for its family.
                if (ElementKey.Read(instance, ExcelFormat.Planungsdatenbank) == null)
                    continue;
                seen.Add(family.Id.Value);

                List<SharedParameterName> shared = SharedOf(instance.Parameters).Concat(SharedOf(type.Parameters))
                    .GroupBy(parameter => parameter.Guid)
                    .Select(same => same.First())
                    .ToList();
                if (shared.Count > 0)
                    families.Add(new FamilySharedParameters(family.Id.Value, family.Name, shared));
            }
            return families;
        }

        private static IEnumerable<SharedParameterName> SharedOf(ParameterSet parameters) =>
            parameters.Cast<Parameter>()
                .Where(parameter => parameter.IsShared && parameter.Definition != null)
                .Select(parameter => new SharedParameterName(parameter.Definition.Name, parameter.GUID));
    }
}
