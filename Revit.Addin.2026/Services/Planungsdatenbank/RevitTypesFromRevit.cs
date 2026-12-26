// Shared source: keep identical in Revit.Addin.2024 / .2026 / .2027 apart from the namespace year.
// C# 7.3 / net48 floor - see PlanungsdatenbankLayout.cs for the full restriction list.
using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.DB;

namespace Revit.Addin._2026.Services.Planungsdatenbank
{
    /// <summary>
    /// Revit's data types as its parameter dialog offers them, by discipline, under the names the running Revit gives them and
    /// Revit's English and German ones (<see cref="RevitTypeNames"/>), so the Parameterliste can use either language whatever
    /// language Revit runs in (PARAMETER_PREFIXES.md, P8). API context: it asks LabelUtils and UnitUtils.
    /// </summary>
    internal static class RevitTypesFromRevit
    {
        // The units the workbook's m, cm, mm, m², m³, °, N, kN, kg and t are (ParamMetaData.SourceUnit). They come first among
        // a type's units, so a symbol that two of them show, as m for metres and for metres and centimetres, is theirs.
        private static readonly ForgeTypeId[] Usual =
        {
            UnitTypeId.Meters, UnitTypeId.Centimeters, UnitTypeId.Millimeters,
            UnitTypeId.SquareMeters, UnitTypeId.CubicMeters, UnitTypeId.Degrees,
            UnitTypeId.Newtons, UnitTypeId.Kilonewtons, UnitTypeId.Kilograms, UnitTypeId.Tonnes,
        };

        // For the whole session: what Revit can read back doesn't change in it.
        private static readonly TypeTrials Trials = new TypeTrials(SpecTypeId.String.Text.TypeId);

        /// <param name="app">Tries each type a row names in a shared parameter file, before a parameter is made of it.</param>
        internal static RevitTypeCatalog Catalog(Application app)
        {
            var types = new List<RevitType>();
            foreach (ForgeTypeId spec in SpecUtils.GetAllSpecs())
            {
                // Custom is what Revit calls a type it doesn't know: no parameter is of it.
                if (spec == SpecTypeId.Custom || !SpecUtils.IsValidDataType(spec)) continue;
                RevitType type = TypeOf(spec);
                if (type != null) types.Add(type);
            }
            return new RevitTypeCatalog(types, LabelUtils.GetLabelForDiscipline(DisciplineTypeId.Common),
                type => Trials.Passes(type.TypeId, typeId => TypeTrialFile.ComesBack(app, typeId)));
        }

        /// <summary>
        /// Gives the parameter the Revit type its Datentyp names, and a measure the unit its values are converted from; Text when
        /// the type can't be found or used (<see cref="RevitTypeChoice.Text"/>). Null, for a Datentyp of the list's own, as
        /// [double], leaves the type to that and the Einheit, as before.
        /// </summary>
        internal static void SetType(ParamMetaData parameter, RevitTypeChoice chosen)
        {
            if (chosen == null) return;
            parameter.Spec = chosen.IsFallback ? SpecTypeId.String.Text : new ForgeTypeId(chosen.Type.TypeId);
            parameter.SpecUnit = chosen.Unit == null ? null : new ForgeTypeId(chosen.Unit.UnitId);
        }

        // Null for a type Revit can't describe: no row can name it either. One such type mustn't cost the others, which a
        // row naming one would then lose too (ListedTypes makes them all text when there are none).
        private static RevitType TypeOf(ForgeTypeId spec)
        {
            try
            {
                RevitTypeKind kind = KindOf(spec);
                ForgeTypeId discipline = DisciplineOf(spec);
                return new RevitType(LabelUtils.GetLabelForDiscipline(discipline), LabelUtils.GetLabelForSpec(spec),
                    spec.TypeId, kind, kind == RevitTypeKind.Measure ? UnitsOf(spec) : null,
                    NamesOf(discipline), RevitTypeNames.Of(spec.TypeId));
            }
            catch (Exception)
            {
                return null;
            }
        }

        // Revit's English and German names for the discipline. Common's name files give it the id every discipline takes after,
        // so it's looked up by that too, should Revit's own id for it be another.
        private static IReadOnlyList<string> NamesOf(ForgeTypeId discipline)
        {
            IReadOnlyList<string> names = RevitTypeNames.Of(discipline.TypeId);
            return names.Count == 0 && discipline == DisciplineTypeId.Common ? RevitTypeNames.Of(RevitTypeNames.CommonDiscipline) : names;
        }

        // Revit has a discipline for a measure only; its dialog shows the others under Common, but for two of Electrical's.
        private static ForgeTypeId DisciplineOf(ForgeTypeId spec)
        {
            // Its documentation names none for the six Mass Equivalent types of 2027: a measure without one is Common's too, or
            // no row could name it.
            if (UnitUtils.IsMeasurableSpec(spec)) return OwnDiscipline(spec) ?? DisciplineTypeId.Common;
            if (spec == SpecTypeId.Int.NumberOfPoles || spec == SpecTypeId.Reference.LoadClassification)
                return DisciplineTypeId.Electrical;
            return DisciplineTypeId.Common;
        }

        // Null when Revit has none for the measure, or none it can name.
        private static ForgeTypeId OwnDiscipline(ForgeTypeId measure)
        {
            try
            {
                ForgeTypeId discipline = UnitUtils.GetDiscipline(measure);
                return string.IsNullOrWhiteSpace(LabelUtils.GetLabelForDiscipline(discipline)) ? null : discipline;
            }
            catch (Autodesk.Revit.Exceptions.ArgumentException)
            {
                return null;
            }
        }

        private static RevitTypeKind KindOf(ForgeTypeId spec)
        {
            if (spec == SpecTypeId.String.Text || spec == SpecTypeId.String.MultilineText) return RevitTypeKind.Text;
            if (spec == SpecTypeId.String.Url) return RevitTypeKind.Url;
            if (spec == SpecTypeId.Int.Integer || spec == SpecTypeId.Int.NumberOfPoles) return RevitTypeKind.Integer;
            if (spec == SpecTypeId.Boolean.YesNo) return RevitTypeKind.YesNo;
            if (spec == SpecTypeId.Number) return RevitTypeKind.Number;
            return UnitUtils.IsMeasurableSpec(spec) ? RevitTypeKind.Measure : RevitTypeKind.Other;
        }

        /// <summary>The units Revit has for a measure, by symbol, each symbol once: the first unit that shows it has it.</summary>
        internal static List<RevitUnit> UnitsOf(ForgeTypeId spec)
        {
            // ForgeTypeId's == leaves the version out.
            IList<ForgeTypeId> valid = UnitUtils.GetValidUnits(spec);
            IEnumerable<ForgeTypeId> ordered = Usual.Where(usual => valid.Any(unit => unit == usual))
                .Concat(valid.Where(unit => !Usual.Any(usual => usual == unit)));

            var units = new List<RevitUnit>();
            var symbols = new HashSet<string>(StringComparer.Ordinal);
            foreach (ForgeTypeId unit in ordered)
            {
                // Stationen has metres of its own, which Revit shows without a symbol: a workbook writes them [m] all the same.
                if (unit == UnitTypeId.StationingMeters && symbols.Add("m")) units.Add(new RevitUnit("m", unit.TypeId));

                foreach (ForgeTypeId symbol in FormatOptions.GetValidSymbols(unit))
                {
                    // An empty symbol is the "none" Revit offers too.
                    if (symbol == null || symbol.Empty()) continue;
                    string text = SymbolOf(symbol);
                    if (text.Length > 0 && symbols.Add(text)) units.Add(new RevitUnit(text, unit.TypeId));
                }
            }
            return units;
        }

        // Empty for a symbol Revit can't name: no workbook can write it either, and the type's other units stay.
        private static string SymbolOf(ForgeTypeId symbol)
        {
            try
            {
                return (LabelUtils.GetLabelForSymbol(symbol) ?? string.Empty).Trim();
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }
    }
}
