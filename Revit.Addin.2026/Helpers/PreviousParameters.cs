// Shared source: keep identical in Revit.Addin.2024 / .2026 / .2027 apart from the namespace year.
// C# 7.3 / net48 floor - see PlanungsdatenbankLayout.cs for the full restriction list.
using Autodesk.Revit.DB;
using Revit.Addin._2026.Services.Planungsdatenbank;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace Revit.Addin._2026.Helpers
{
    /// <summary>
    /// A model's parameters under the names 5.3.x gave (PARAMETER_PREFIXES.md, "Converting a model"): found, and deleted with
    /// their values. Only shared parameters of those names: Revit's own, plain project parameters and Bauteil_ID (decision 15) are
    /// never touched.
    /// </summary>
    internal sealed class PreviousParameters
    {
        private readonly HashSet<string> _names;
        private readonly List<KeyValuePair<string, ElementId>> _inModel;
        private readonly List<KeyValuePair<Family, IList<string>>> _inFamilies;

        private PreviousParameters(
            HashSet<string> names, List<KeyValuePair<string, ElementId>> inModel, List<KeyValuePair<Family, IList<string>>> inFamilies)
        {
            _names = names;
            _inModel = inModel;
            _inFamilies = inFamilies;
        }

        /// <summary>The model's own, bound to categories: each one's name and its parameter element.</summary>
        internal IList<KeyValuePair<string, ElementId>> InModel
        {
            get { return _inModel.AsReadOnly(); }
        }

        /// <summary>The families whose placed instances show them as the family's own, each with their names.</summary>
        internal IList<KeyValuePair<Family, IList<string>>> InFamilies
        {
            get { return _inFamilies.AsReadOnly(); }
        }

        internal bool Any
        {
            get { return _inModel.Count > 0 || _inFamilies.Count > 0; }
        }

        /// <param name="previousNames">The names 5.3.x gave the loaded workbook's columns.</param>
        internal static PreviousParameters Find(Document document, IEnumerable<string> previousNames)
        {
            var names = new HashSet<string>(previousNames.Where(name => !string.IsNullOrWhiteSpace(name)), StringComparer.OrdinalIgnoreCase);
            names.Remove(PlanungsdatenbankLayout.Headers.BauteilId);

            // The model's own: shared parameters bound to categories. An in-place family's are among them.
            var inModel = new List<KeyValuePair<string, ElementId>>();
            var modelGuids = new HashSet<Guid>();
            DefinitionBindingMapIterator bindings = document.ParameterBindings.ForwardIterator();
            while (bindings.MoveNext())
            {
                var definition = bindings.Key as InternalDefinition;
                if (definition == null || !names.Contains(definition.Name)) continue;

                var shared = document.GetElement(definition.Id) as SharedParameterElement;
                if (shared == null) continue;
                inModel.Add(new KeyValuePair<string, ElementId>(definition.Name, definition.Id));
                modelGuids.Add(shared.GuidValue);
            }

            // A family's own show on its placed instances; one tells for its family. Only the families 5.3.x put parameters in,
            // those of elements with a Bauteil_ID: a manufacturer's family may have a "Typ" of its own.
            var inFamilies = new List<KeyValuePair<Family, IList<string>>>();
            var seen = new HashSet<ElementId>();
            foreach (FamilyInstance instance in new FilteredElementCollector(document).OfClass(typeof(FamilyInstance)).Cast<FamilyInstance>())
            {
                Family family = instance.Symbol == null ? null : instance.Symbol.Family;
                if (family == null || seen.Contains(family.Id) || !family.IsEditable || family.IsInPlace) continue;
                if (ElementKey.Read(instance, ExcelFormat.Planungsdatenbank) == null) continue;
                seen.Add(family.Id);

                List<string> own = instance.Parameters.Cast<Parameter>()
                    .Where(parameter => parameter.IsShared && parameter.Definition != null
                        && names.Contains(parameter.Definition.Name) && !modelGuids.Contains(parameter.GUID))
                    .Select(parameter => parameter.Definition.Name)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();
                if (own.Count > 0) inFamilies.Add(new KeyValuePair<Family, IList<string>>(family, own));
            }

            return new PreviousParameters(names, inModel, inFamilies);
        }

        /// <summary>
        /// What else Revit deletes with the model's own, each with its name and kind. They're deleted in a change that's always
        /// undone, and read once they're back: the model doesn't change. Empty too when Revit won't let it try; then
        /// <see cref="Delete"/> deletes nothing that isn't listed.
        /// </summary>
        internal List<KeyValuePair<ElementId, string>> AlsoDeleted(Document document)
        {
            var also = new List<KeyValuePair<ElementId, string>>();
            if (_inModel.Count == 0) return also;

            var ids = new HashSet<ElementId>(_inModel.Select(parameter => parameter.Value));
            using (var trial = new Transaction(document, "See what deleting the old parameters takes along"))
            {
                if (trial.Start() != TransactionStatus.Started) return also;

                // Whatever Revit says about the trial goes with it, never to the user.
                FailureHandlingOptions options = trial.GetFailureHandlingOptions();
                options.SetClearAfterRollback(true);
                trial.SetFailureHandlingOptions(options);
                try
                {
                    foreach (ElementId id in DeletedWith(document, ids))
                        also.Add(new KeyValuePair<ElementId, string>(id, Describe(document, id)));
                }
                finally
                {
                    if (trial.GetStatus() == TransactionStatus.Started) trial.RollBack();
                }
            }
            return also;
        }

        /// <summary>
        /// Deletes them: the model's own in one change, Revit taking along what <see cref="AlsoDeleted"/> listed and never
        /// anything else; then each family's, in the family, which is loaded back. What fails is said, and the rest goes on.
        /// </summary>
        /// <param name="listed">What the user was shown Revit would take along.</param>
        /// <returns>What it did, for the user.</returns>
        internal string Delete(Document document, ICollection<ElementId> listed)
        {
            var problems = new List<string>();
            int fromModel = DeleteFromModel(document, listed, problems);
            int fromFamilies = 0, families = 0;
            foreach (KeyValuePair<Family, IList<string>> family in _inFamilies)
            {
                int removed = DeleteFromFamily(document, family.Key, problems);
                if (removed == 0) continue;
                fromFamilies += removed;
                families++;
            }
            return PreviousParameterTexts.Report(fromModel, fromFamilies, families, problems);
        }

        // The ids Revit deletes besides the parameters, in a change rolled back before they're read, so they exist again.
        private static List<ElementId> DeletedWith(Document document, HashSet<ElementId> parameters)
        {
            using (var attempt = new SubTransaction(document))
            {
                if (attempt.Start() != TransactionStatus.Started) return new List<ElementId>();
                try
                {
                    return document.Delete(parameters.ToList()).Where(id => !parameters.Contains(id)).Distinct().ToList();
                }
                catch (Exception ex) when (IsRevitRefusal(ex))
                {
                    // The deletion itself then says what Revit refuses.
                    Trace.WriteLine("[Parameter Tools] Trying the old parameters' deletion failed: " + ex.Message);
                    return new List<ElementId>();
                }
                finally
                {
                    if (attempt.GetStatus() == TransactionStatus.Started) attempt.RollBack();
                }
            }
        }

        private int DeleteFromModel(Document document, ICollection<ElementId> listed, List<string> problems)
        {
            if (_inModel.Count == 0) return 0;

            List<ElementId> parameters = _inModel.Select(parameter => parameter.Value).ToList();
            var allowed = new HashSet<ElementId>(parameters.Concat(listed));
            using (var change = new Transaction(document, "Delete the parameters with the old names"))
            {
                change.Start();
                try
                {
                    // Never more than the user was shown: Revit may take along what the trial couldn't tell.
                    if (document.Delete(parameters).Any(id => !allowed.Contains(id)))
                    {
                        change.RollBack();
                        problems.Add("The model's own: Revit would have deleted other elements too, ones that weren't listed, so none " +
                            "of them was deleted.");
                        return 0;
                    }
                }
                catch (Exception ex) when (IsRevitRefusal(ex))
                {
                    change.RollBack();
                    problems.Add("The model's own: " + ex.Message);
                    return 0;
                }
                if (change.Commit() != TransactionStatus.Committed)
                {
                    problems.Add("The model's own: Revit didn't delete them.");
                    return 0;
                }
            }
            return _inModel.Count;
        }

        // Removes the family's own of those names, and loads it back: its instances lose their values. 0 when there was none.
        private int DeleteFromFamily(Document document, Family family, List<string> problems)
        {
            string familyName = family.Name;
            Document familyDocument = null;
            try
            {
                familyDocument = document.EditFamily(family);
                FamilyManager manager = familyDocument.FamilyManager;
                List<FamilyParameter> old = manager.GetParameters()
                    .Where(parameter => parameter.IsShared && parameter.Definition != null && _names.Contains(parameter.Definition.Name))
                    .ToList();
                if (old.Count == 0) return 0;

                using (var change = new Transaction(familyDocument, "Remove the parameters with the old names"))
                {
                    change.Start();
                    foreach (FamilyParameter parameter in old)
                        manager.RemoveParameter(parameter);
                    if (change.Commit() != TransactionStatus.Committed)
                    {
                        problems.Add(familyName + ": Revit didn't remove them.");
                        return 0;
                    }
                }

                if (familyDocument.LoadFamily(document, new KeepTypeValues()) == null)
                {
                    problems.Add(familyName + ": it couldn't be loaded back.");
                    return 0;
                }
                return old.Count;
            }
            catch (Exception ex)
            {
                // One family that fails mustn't stop the others, nor hide what went before.
                problems.Add(familyName + ": " + ex.Message);
                return 0;
            }
            finally
            {
                if (familyDocument != null) familyDocument.Close(false);
            }
        }

        // Loads an edited family back over the model's own, the type values the project has stay as they are.
        private sealed class KeepTypeValues : IFamilyLoadOptions
        {
            public bool OnFamilyFound(bool familyInUse, out bool overwriteParameterValues)
            {
                overwriteParameterValues = false;
                return true;
            }

            public bool OnSharedFamilyFound(
                Family sharedFamily, bool familyInUse, out FamilySource source, out bool overwriteParameterValues)
            {
                source = FamilySource.Project;
                overwriteParameterValues = false;
                return true;
            }
        }

        // "Name (kind, id 123)": the kinds a parameter may take along, else its category, else Revit's name for its class.
        private static string Describe(Document document, ElementId id)
        {
            try
            {
                Element element = document.GetElement(id);
                if (element == null) return "Element " + id;

                string name = string.IsNullOrWhiteSpace(element.Name) ? "(no name)" : element.Name;
                return name + " (" + KindOf(element) + ", id " + id + ")";
            }
            catch (Exception ex) when (IsRevitRefusal(ex))
            {
                return "Element " + id;
            }
        }

        private static string KindOf(Element element)
        {
            if (element is ParameterFilterElement) return "view filter";
            if (element is ViewSchedule) return "schedule";
            var view = element as View;
            if (view != null) return view.IsTemplate ? "view template" : "view";
            if (element is ParameterElement) return "parameter";
            Category category = element.Category;
            return category != null && !string.IsNullOrEmpty(category.Name) ? category.Name : element.GetType().Name;
        }

        private static bool IsRevitRefusal(Exception ex)
        {
            return ex is Autodesk.Revit.Exceptions.ApplicationException || ex is InvalidOperationException || ex is ArgumentException;
        }
    }
}
