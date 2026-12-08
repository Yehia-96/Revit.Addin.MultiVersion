using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace MH.RevitTools.Database.Parameters
{
    /// <summary>
    /// A loadable family's shared parameters, as a placed instance with a Bauteil_ID shows them, its type's too: 5.3.x only put
    /// parameters into the families of such elements (PARAMETER_PREFIXES.md, P4c, families too; found as the Excel import finds
    /// them, P3). An instance shows the model's project parameters as well: <see cref="ParameterCheck"/> leaves out every GUID
    /// the model has bound, as those go with the model's.
    /// </summary>
    public sealed class FamilySharedParameters
    {
        public FamilySharedParameters(long familyId, string familyName, IEnumerable<SharedParameterName> parameters)
        {
            FamilyId = familyId;
            FamilyName = (familyName ?? "").Trim();
            Parameters = new ReadOnlyCollection<SharedParameterName>(
                (parameters ?? Enumerable.Empty<SharedParameterName>()).Where(parameter => parameter != null).ToList());
        }

        /// <summary>The Revit element id of the family, to open it.</summary>
        public long FamilyId { get; }

        public string FamilyName { get; }

        public IReadOnlyList<SharedParameterName> Parameters { get; }
    }
}
