using System.Collections.Generic;
using Autodesk.Revit.DB;
using Revit.Addin._2026.Services.Planungsdatenbank;
using Revit.Addin._2026.Tables.Models;
using Revit.Addin._2026.Tables.Services;

namespace Revit.Addin._2026.Tables.Templates
{
    /// <summary>
    /// Fixed-format "Einbauteile" table. Mirrors the printed legend: rows grouped by
    /// "Bauteilgruppe" (Fugen, Entwässerung, Elektroausrüstung, Sonstiges, …), a row per
    /// Bauteil_ID, sorted within each group by it (PARAMETER_PREFIXES.md, step P2d). An element
    /// without a Bauteil_ID, as in a model from the Material-Bauteilliste, goes by its Bauteilnummer.
    ///
    /// The names here are the plain ones; each is read by its prefixed name first, e.g.
    /// BAU-KAT-Bauteilgruppe, and Typ, Beschreibung and Norm by the product's (PRI-BES-Typ,
    /// PRI-BES-Beschreibung, PRI-BES-Produktnorm). See PrefixedNames.
    /// </summary>
    public class EinbauteileTableTemplate : ITableTemplate
    {
        public string TemplateKey => "einbauteile";

        public string Title => "Einbauteile";

        public string GroupParameterName => "Bauteilgruppe";

        public string SortParameterName => PrefixedNames.BauteilId;

        // The Bauteil-ID column is wider than the Baut.-Nr. it replaced, for BT-1101-01; Beschreibung gave the width.
        public IReadOnlyList<TableColumn> Columns { get; } = new List<TableColumn>
        {
            new TableColumn("Bauteil-ID",           PrefixedNames.BauteilId, 25.0),
            new TableColumn("Bauteil, Teilelement", new[] { "Bauteil", "Teilelement" }, 49.6),
            new TableColumn("Typ",                  "Typ",           29.8),
            new TableColumn("Beschreibung",         "Beschreibung",  120.6),
            new TableColumn("Material",             "Material",      29.8),
            new TableColumn("Norm",                 "Norm",          25.0),
        };

        // The order section headers are rendered in. Sections that are present but not
        // listed here will be appended afterwards in alphabetical order.
        public IEnumerable<string> SectionOrder => new[]
        {
            "Fugen",
            "Entwässerung",
            "Elektroausrüstung",
            "Sonstiges",
        };

        // Its Bauteil_ID, else its Bauteilnummer (BAU-KAT-Bauteilnummer, or an older model's plain one).
        public string KeyOf(Element element) => ParameterValueReader.GetKey(element);

        public bool MatchesElement(Element element)
        {
            if (element == null) return false;

            // An element belongs to this table if it has a key: a Bauteil_ID, or a Bauteilnummer.
            return !string.IsNullOrWhiteSpace(KeyOf(element));
        }
    }
}
