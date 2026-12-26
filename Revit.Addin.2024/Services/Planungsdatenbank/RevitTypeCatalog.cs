// Shared source: keep identical in Revit.Addin.2024 / .2026 / .2027 apart from the namespace year.
// C# 7.3 / net48 floor - see PlanungsdatenbankLayout.cs for the full restriction list.
// Without Revit, so it's under tests: MH.RevitTools.Database.Tests\ExcelImport.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Revit.Addin._2024.Services.Planungsdatenbank
{
    /// <summary>What a Revit data type holds, which says how the workbook's values are written into it.</summary>
    internal enum RevitTypeKind
    {
        /// <summary>Text, multi-line text too.</summary>
        Text,
        Url,
        Integer,
        YesNo,

        /// <summary>A number without a unit.</summary>
        Number,

        /// <summary>A value in a unit, such as a length: it's converted from the row's Einheit.</summary>
        Measure,

        /// <summary>An element of the model, such as a material or an image: nothing the workbook can give.</summary>
        Other,
    }

    /// <summary>One of the units Revit has for a type, by the symbol it shows, e.g. "mm".</summary>
    internal sealed class RevitUnit
    {
        internal RevitUnit(string symbol, string unitId)
        {
            Symbol = (symbol ?? string.Empty).Trim().Normalize(NormalizationForm.FormC);
            UnitId = unitId ?? string.Empty;
        }

        internal string Symbol { get; }

        /// <summary>Revit's id for the unit, for its ForgeTypeId.</summary>
        internal string UnitId { get; }
    }

    /// <summary>
    /// One of Revit's data types, under the discipline its parameter dialog shows it in: e.g. Länge, under Allgemein. Each by the
    /// name the running Revit gives it, and by Revit's English and German names besides.
    /// </summary>
    internal sealed class RevitType
    {
        /// <param name="discipline">The discipline's name as the running Revit shows it.</param>
        /// <param name="name">The type's name as the running Revit shows it.</param>
        /// <param name="disciplineNames">The discipline's other names, e.g. its English and German ones.</param>
        /// <param name="names">The type's other names.</param>
        internal RevitType(string discipline, string name, string typeId, RevitTypeKind kind, IEnumerable<RevitUnit> units,
            IEnumerable<string> disciplineNames = null, IEnumerable<string> names = null)
        {
            Discipline = Clean(discipline);
            Name = Clean(name);
            TypeId = typeId ?? string.Empty;
            Kind = kind;
            Units = (units ?? Enumerable.Empty<RevitUnit>()).Where(unit => unit != null).ToList().AsReadOnly();
            DisciplineNames = AllOf(Discipline, disciplineNames);
            Names = AllOf(Name, names);
        }

        /// <summary>The discipline as the running Revit shows it, e.g. Allgemein in a German Revit.</summary>
        internal string Discipline { get; }

        /// <summary>The type as the running Revit shows it, e.g. Länge in a German Revit.</summary>
        internal string Name { get; }

        /// <summary>Revit's id for the type, for its ForgeTypeId.</summary>
        internal string TypeId { get; }

        internal RevitTypeKind Kind { get; }

        /// <summary>A measure's units; empty for any other kind.</summary>
        internal IReadOnlyList<RevitUnit> Units { get; }

        /// <summary>Every name of the discipline, <see cref="Discipline"/> first, each once.</summary>
        internal IReadOnlyList<string> DisciplineNames { get; }

        /// <summary>Every name of the type, <see cref="Name"/> first, each once.</summary>
        internal IReadOnlyList<string> Names { get; }

        internal bool IsIn(string discipline)
        {
            return DisciplineNames.Contains(Clean(discipline), RevitTypeCatalog.SameName);
        }

        internal bool IsCalled(string name)
        {
            return Names.Contains(Clean(name), RevitTypeCatalog.SameName);
        }

        internal static string Clean(string text)
        {
            return (text ?? string.Empty).Trim().Normalize(NormalizationForm.FormC);
        }

        private static IReadOnlyList<string> AllOf(string shown, IEnumerable<string> others)
        {
            return new[] { shown }.Concat(others ?? Enumerable.Empty<string>()).Select(Clean).Where(name => name.Length > 0)
                .Distinct(RevitTypeCatalog.SameName).ToList().AsReadOnly();
        }
    }

    /// <summary>
    /// The type a row of the Parameterliste names, and the unit its values are in; or <see cref="Text"/>, for a row whose type
    /// Revit hasn't under its Disziplin, or can't read back from a shared parameter file.
    /// </summary>
    internal sealed class RevitTypeChoice
    {
        /// <summary>
        /// Allgemein / Text, for a row whose data type can't be found or used: such a parameter is made, as text, rather than left out
        /// (Yehia, 2026-12-19).
        /// </summary>
        internal static readonly RevitTypeChoice Text = new RevitTypeChoice();

        internal RevitTypeChoice(RevitType type, RevitUnit unit)
        {
            if (type == null) throw new ArgumentNullException("type");
            Type = type;
            Unit = unit;
        }

        private RevitTypeChoice()
        {
        }

        /// <summary>The type; null for <see cref="Text"/>.</summary>
        internal RevitType Type { get; }

        /// <summary>
        /// A measure's unit, the row's Einheit; null for a type without units, and for a measure whose row has none Revit takes,
        /// so its values can't be written.
        /// </summary>
        internal RevitUnit Unit { get; }

        /// <summary>True for <see cref="Text"/>, made in place of the type the row names.</summary>
        internal bool IsFallback
        {
            get { return Type == null; }
        }

        /// <summary>What the type holds; Text for <see cref="Text"/>.</summary>
        internal RevitTypeKind Kind
        {
            get { return Type == null ? RevitTypeKind.Text : Type.Kind; }
        }
    }

    /// <summary>
    /// Revit's data types by discipline, by any of their names, so that a row of the Parameterliste can name one by its Datentyp
    /// and Disziplin, as Revit's parameter dialog has them, in English or German (PARAMETER_PREFIXES.md, P8).
    /// </summary>
    internal sealed class RevitTypeCatalog
    {
        internal static readonly StringComparer SameName = StringComparer.OrdinalIgnoreCase;

        // Alphabetical as a person reads it: Ö beside O, not after Z.
        private static readonly StringComparer Alphabetical = StringComparer.InvariantCultureIgnoreCase;

        private readonly List<RevitType> _types;
        private readonly string _common;
        private readonly Func<RevitType, bool> _readsBack;

        /// <param name="common">
        /// Any name of the discipline an empty Disziplin means, Revit's Common, as its dialog starts with it: Allgemein in German.
        /// </param>
        /// <param name="readsBack">
        /// Whether Revit can read a type back from a shared parameter file (<see cref="TypeTrials"/>): asked only of a type that a row
        /// names. Null when it can read them all.
        /// </param>
        internal RevitTypeCatalog(IEnumerable<RevitType> types, string common, Func<RevitType, bool> readsBack = null)
        {
            _types = (types ?? Enumerable.Empty<RevitType>()).Where(type => type != null).ToList();
            _common = RevitType.Clean(common);
            _readsBack = readsBack ?? (type => true);
            Disciplines = _types.GroupBy(type => type.Discipline, SameName).Where(discipline => discipline.Key.Length > 0)
                .Select(discipline => Shown(discipline.First().DisciplineNames))
                .OrderBy(discipline => discipline, Alphabetical).ToList().AsReadOnly();
        }

        /// <summary>Revit's disciplines, each once with its other names in brackets, in alphabetical order.</summary>
        internal IReadOnlyList<string> Disciplines { get; }

        internal int Count
        {
            get { return _types.Count; }
        }

        /// <summary>
        /// The type the row's Datentyp names under its Disziplin, Allgemein when that's empty, and for a measure the unit of its
        /// Einheit; <see cref="RevitTypeChoice.Text"/> when Revit hasn't one there, or can't read it back from a shared parameter
        /// file, where every parameter comes from. A type it can use is always the one: made as text for want of an Einheit, the
        /// parameter would keep that, as its type can't change, when all that's missing is the unit of its values.
        /// </summary>
        /// <param name="problem">
        /// Why it's Text, naming what Revit has instead, or why the values of the type found can't be written; null when all's well.
        /// </param>
        /// <param name="listed">
        /// The disciplines whose types a problem has named, to which this adds: Revit has up to 46 in one, so a load names them once
        /// rather than with every row. Null names them.
        /// </param>
        internal RevitTypeChoice Choose(ParameterListRow row, out string problem, ISet<string> listed = null)
        {
            if (row == null) throw new ArgumentNullException("row");
            string named = "Parameterliste, " + row.Where + ": \"" + row.RevitName + "\" ";
            string dataType = PlanungsdatenbankLayout.Labels.DataType;

            string asked = row.Discipline.Length > 0 ? row.Discipline : _common;
            List<RevitType> discipline = _types.Where(type => type.IsIn(asked)).ToList();
            if (discipline.Count == 0)
            {
                problem = named + "has the " + PlanungsdatenbankLayout.ListTitles.Discipline + " \"" + asked +
                    "\", which Revit hasn't" + AsText() + " Revit's disciplines are: " + string.Join(", ", Disciplines) + ".";
                return RevitTypeChoice.Text;
            }

            string disciplineName = discipline[0].Discipline;
            List<RevitType> types = discipline.Where(type => type.IsCalled(row.DataType)).ToList();
            if (types.Count == 0)
            {
                string elsewhere = Elsewhere(row.DataType);
                bool listThem = elsewhere.Length == 0 && (listed == null || listed.Add(disciplineName));
                problem = named + "has the " + dataType + " \"" + row.DataType + "\", which Revit hasn't under " + disciplineName +
                    AsText() + elsewhere +
                    (listThem ? " Revit's data types under " + disciplineName + " are: " + NamesOf(discipline) + "." : string.Empty);
                return RevitTypeChoice.Text;
            }
            if (types.Count > 1)
            {
                problem = named + "has the " + dataType + " \"" + row.DataType + "\", which Revit has twice under " + disciplineName +
                    ", so the add-in can't tell which" + AsText();
                return RevitTypeChoice.Text;
            }

            RevitType chosen = types[0];
            string typeNamed = named + "has the " + dataType + " \"" + row.DataType + "\", ";
            if (!_readsBack(chosen))
            {
                problem = typeNamed + "which Revit can't read back from a shared parameter file" + AsText();
                return RevitTypeChoice.Text;
            }

            problem = null;
            if (chosen.Kind == RevitTypeKind.Other)
                problem = typeNamed + "which holds an element of the model rather than a value: the parameter is made, but the add-in " +
                    "can't fill it.";
            if (chosen.Kind != RevitTypeKind.Measure) return new RevitTypeChoice(chosen, null);

            // A measure's values are converted from their unit, so they need one Revit has for it.
            RevitUnit unit = UnitSymbols.Find(row.Unit, chosen.Units);
            if (unit == null)
            {
                string without = UnitSymbols.HasUnit(row.Unit)
                    ? named + "has the " + PlanungsdatenbankLayout.Labels.Unit + " \"" + row.Unit + "\", which Revit hasn't for " + chosen.Name
                    : typeNamed + "whose values need an " + PlanungsdatenbankLayout.Labels.Unit + ", and the row has " +
                        (row.Unit.Length == 0 ? "none" : "\"" + row.Unit + "\"");
                IReadOnlyList<string> units = UnitSymbols.Writable(chosen.Units);
                // "As Masse": one the model has from before, with another type, still gets its values.
                problem = without + ": the parameter is made, but as " + chosen.Name + " it gets no values. " + (units.Count > 0
                    ? "Revit's units for " + chosen.Name + " are: " + string.Join(", ", units) + "."
                    : "Revit shows no symbol for its units, so a workbook can't name one.");
            }
            return new RevitTypeChoice(chosen, unit);
        }

        // ", so it's made as Allgemein / Text."
        private string AsText()
        {
            RevitType common = _types.FirstOrDefault(type => type.IsIn(_common));
            return ", so it's made as " + (common == null ? _common : common.Discipline) + " / Text.";
        }

        // "Länge, Text": each type the add-in can fill, once, as the running Revit shows it.
        private static string NamesOf(IEnumerable<RevitType> types)
        {
            return string.Join(", ", types.Where(type => type.Kind != RevitTypeKind.Other).Select(type => type.Name).Distinct(SameName)
                .OrderBy(name => name, Alphabetical));
        }

        private static string Shown(IReadOnlyList<string> names)
        {
            return names.Count < 2 ? names.FirstOrDefault() ?? string.Empty : names[0] + " (" + string.Join(", ", names.Skip(1)) + ")";
        }

        // " Revit has it under Elektro." when another discipline has the name.
        private string Elsewhere(string name)
        {
            List<string> disciplines = _types.Where(type => type.IsCalled(name)).Select(type => type.Discipline)
                .Distinct(SameName).OrderBy(discipline => discipline, Alphabetical).ToList();
            if (disciplines.Count == 0) return string.Empty;
            return " Revit has it under " + string.Join(", ", disciplines) + ".";
        }
    }
}
