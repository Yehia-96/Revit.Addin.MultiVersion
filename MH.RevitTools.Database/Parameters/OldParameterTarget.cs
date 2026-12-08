using System;
using System.Collections.Generic;
using System.Linq;
using MH.RevitTools.Database.Changes;
using MH.RevitTools.Database.Link;

namespace MH.RevitTools.Database.Parameters
{
    /// <summary>
    /// The database's parameter an old one becomes where its family uses it itself, in a formula, a dimension or a nested
    /// element (P4c, the guard; Yehia, 2026-12-06: "Pleas just make it rename it to the parameter name with prefix"): the one of
    /// its plain name, so “Länge” and “Länge (Abmessungen)” become “PRI-ABM-Länge”. Where the database has several of that name,
    /// the family's category decides. One on materials only is left out, as a family is never a material, and so is Bauteil_ID,
    /// whose name never changed.
    /// </summary>
    public sealed class OldParameterTarget
    {
        private OldParameterTarget(LinkParameter parameter, string whyNot)
        {
            Parameter = parameter;
            WhyNot = whyNot;
        }

        /// <summary>The database's parameter it becomes; null when there's none, or no single one.</summary>
        public LinkParameter Parameter { get; }

        /// <summary>Why there's none, in a few words to follow “and”; null when there is one.</summary>
        public string WhyNot { get; }

        /// <param name="parameters">The database's parameters that go to Revit.</param>
        /// <param name="oldName">The old parameter's name in the family, such as “Länge” or “Länge (Abmessungen)”.</param>
        /// <param name="category">The family's category as a BuiltInCategory name, such as OST_GenericModel; empty when unknown.</param>
        public static OldParameterTarget Find(IEnumerable<LinkParameter> parameters, string oldName, string category)
        {
            if (parameters == null)
                throw new ArgumentNullException(nameof(parameters));

            // Its whole name first, as a database name may have brackets of its own; then without 5.3.x's set after it.
            string whole = (oldName ?? "").Trim();
            List<LinkParameter> named = Named(parameters, whole);
            if (named.Count == 0)
                named = Named(parameters, ParameterCheck.PlainPart(whole));
            if (named.Count == 0)
                return None("the database has no parameter of that name");

            List<LinkParameter> onElements = named.Where(parameter => parameter.IsOnElements).ToList();
            if (onElements.Count == 0)
                return None("the database has it on materials only");
            if (onElements.Count == 1)
                return Found(onElements[0]);

            string familyCategory = (category ?? "").Trim();
            List<LinkParameter> onCategory = onElements
                .Where(parameter => parameter.Categories.Any(each => string.Equals(each, familyCategory, StringComparison.OrdinalIgnoreCase)))
                .ToList();
            if (onCategory.Count == 1)
                return Found(onCategory[0]);
            return onCategory.Count == 0
                ? None("the database has several of that name, none of them on the family's category: " + Names(onElements))
                : None("the database has several of that name on the family's category: " + Names(onCategory));
        }

        // The database's parameters of that name, each once; none for an empty name.
        private static List<LinkParameter> Named(IEnumerable<LinkParameter> parameters, string name) =>
            name.Length == 0
                ? new List<LinkParameter>()
                : parameters
                    .Where(parameter => parameter != null && !ChangeFinder.IsIdentity(parameter) && SameName(parameter.Name, name))
                    .GroupBy(parameter => parameter.ParameterId)
                    .Select(same => same.First())
                    .ToList();

        private static OldParameterTarget Found(LinkParameter parameter) =>
            parameter.Guid == Guid.Empty
                ? None("the database gives “" + parameter.RevitName + "” no GUID")
                : new OldParameterTarget(parameter, null);

        private static OldParameterTarget None(string whyNot) => new OldParameterTarget(null, whyNot);

        // “BAU-GEO-Länge”, “PRI-ABM-Länge”
        private static string Names(IEnumerable<LinkParameter> parameters) =>
            string.Join(", ", parameters
                .Select(parameter => parameter.RevitName.Trim())
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                .Select(name => "“" + name + "”"));

        private static bool SameName(string a, string b) =>
            string.Equals((a ?? "").Trim(), b, StringComparison.OrdinalIgnoreCase);
    }
}
