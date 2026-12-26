using Autodesk.Revit.DB;
using MH.RevitTools.Database.Parameters;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace Revit.Addin._2027.DatabaseLink
{
    /// <summary>
    /// Finds what else Revit deletes together with each model parameter Replace would delete: it deletes
    /// the parameter in a change it always undoes, then reads the elements Revit named, which are back by
    /// then. The model never changes. Replace lists them and deletes them only once the user agrees.
    /// </summary>
    internal static class DeletionPreview
    {
        // How long the list may look for the families of the elements no view shows, while Revit waits.
        private static readonly TimeSpan FamilyLookUpTime = TimeSpan.FromSeconds(5);

        public static ReplaceDeletions Find(Document document, IReadOnlyList<ParameterToReplace> toReplace)
        {
            // Each parameter's id with the id of an element Revit deletes with it.
            var found = new List<KeyValuePair<long, long>>();
            var tried = new HashSet<long>();
            using (var trial = new Transaction(document, "See what Replace deletes"))
            {
                // Without a change to try it in, nothing is known; Replace itself still refuses an unlisted deletion.
                if (trial.Start() != TransactionStatus.Started)
                    return ReplaceDeletions.Found(toReplace, new DeletedElement[0]);

                // Whatever Revit posts about the trial goes with it, never to the user.
                FailureHandlingOptions options = trial.GetFailureHandlingOptions();
                options.SetClearAfterRollback(true);
                trial.SetFailureHandlingOptions(options);
                try
                {
                    foreach (ParameterToReplace swap in toReplace)
                    {
                        long parameterId = swap.Old.ElementId;
                        if (parameterId == 0 || !tried.Add(parameterId))
                            continue;
                        foreach (long id in DeletedWith(document, parameterId))
                            found.Add(new KeyValuePair<long, long>(parameterId, id));
                    }
                }
                finally
                {
                    if (trial.GetStatus() == TransactionStatus.Started)
                        RollBack(() => trial.RollBack());
                }
            }

            // Read once the trial is undone: every element is back as it was.
            Dictionary<long, string> families = FamiliesOf(document, found.Select(pair => pair.Value).Where(id => HasNoPlace(document, id)));
            List<DeletedElement> elements = found.Select(pair => Describe(document, pair.Key, pair.Value, families)).ToList();
            return ReplaceDeletions.Found(toReplace, elements);
        }

        // The ids Revit deletes besides the parameter, found in a sub-transaction rolled back before they're
        // read, so the elements exist again. A parameter Revit won't delete at all yields none: Replace says
        // so itself.
        private static IReadOnlyList<long> DeletedWith(Document document, long parameterId)
        {
            using (var attempt = new SubTransaction(document))
            {
                if (attempt.Start() != TransactionStatus.Started)
                    return Array.Empty<long>();
                try
                {
                    return document.Delete(new ElementId(parameterId))
                        .Select(id => id.Value)
                        .Where(id => id != parameterId)
                        .Distinct()
                        .ToList();
                }
                catch (Exception ex) when (RevitErrors.IsRefusal(ex))
                {
                    return Array.Empty<long>();
                }
                finally
                {
                    if (attempt.GetStatus() == TransactionStatus.Started)
                        RollBack(() => attempt.RollBack());
                }
            }
        }

        // A rollback that fails mustn't hide what went wrong before it; disposing the transaction still undoes
        // the trial.
        private static void RollBack(Action rollBack)
        {
            try
            {
                rollBack();
            }
            catch (Exception ex) when (RevitErrors.IsRefusal(ex))
            {
                Trace.WriteLine("[Parameter Tools] Rolling back the Replace trial failed: " + ex.Message);
            }
        }

        private static DeletedElement Describe(Document document, long parameterId, long id, IReadOnlyDictionary<long, string> families)
        {
            try
            {
                Element element = document.GetElement(new ElementId(id));
                if (element == null)
                    return new DeletedElement(parameterId, id, null, null);

                var owner = element.ViewSpecific ? document.GetElement(element.OwnerViewId) as View : null;
                var view = element as View;
                string family;
                families.TryGetValue(id, out family);
                return new DeletedElement(parameterId, id, NameOf(document, element), KindOf(element),
                    owner == null ? null : ViewKindOf(owner), owner == null ? null : owner.Name, CanBeShown(element),
                    owner != null && CanBeOpened(owner) ? owner.Id.Value : 0,
                    view != null && CanBeOpened(view), RecordOf(document, element, family));
            }
            catch (Exception ex) when (RevitErrors.IsRefusal(ex))
            {
                // A name Revit won't give mustn't hide the element: it's listed by its id.
                Trace.WriteLine("[Parameter Tools] Couldn't read element " + id + ": " + ex.Message);
                return new DeletedElement(parameterId, id, null, null);
            }
        }

        // What Revit itself makes of an element, for those no view shows (Yehia, 2026-12-08: some can't be found anywhere in
        // Revit): its class, its category, its workset in a workshared model, and the loaded family it goes with.
        private static string RecordOf(Document document, Element element, string family)
        {
            var parts = new List<string> { element.GetType().Name };
            Category category = element.Category;
            parts.Add(category == null ? "no category"
                : string.IsNullOrWhiteSpace(category.Name) ? "category " + category.BuiltInCategory
                : "category " + category.Name + " (" + category.BuiltInCategory + ")");
            if (document.IsWorkshared && element.WorksetId != WorksetId.InvalidWorksetId)
            {
                Workset workset = document.GetWorksetTable().GetWorkset(element.WorksetId);
                if (workset != null && !string.IsNullOrWhiteSpace(workset.Name))
                    parts.Add("workset “" + workset.Name + "”");
            }
            if (!string.IsNullOrWhiteSpace(family))
                parts.Add("goes with family “" + family + "”");
            return string.Join(", ", parts);
        }

        // Not in a view, not a view, and nothing a 3D view shows: what the list can only say exists.
        private static bool HasNoPlace(Document document, long id)
        {
            try
            {
                Element element = document.GetElement(new ElementId(id));
                return element != null && !element.ViewSpecific && !(element is View) && !CanBeShown(element);
            }
            catch (Exception ex) when (RevitErrors.IsRefusal(ex))
            {
                return false;
            }
        }

        // The loaded family each element goes with, as Revit counts what it would delete with the family; none for most.
        // What a family's parameter takes with it can be the family's own record of it, which no view shows. Only a hint for
        // the list, so it stops after a while in a big model: the elements it didn't get to are listed without it.
        private static Dictionary<long, string> FamiliesOf(Document document, IEnumerable<long> ids)
        {
            var wanted = new HashSet<long>(ids);
            var families = new Dictionary<long, string>();
            if (wanted.Count == 0)
                return families;

            // A family's types and instances say which they are already; the rest of what goes with it is little.
            ElementFilter neitherTypesNorInstances = new LogicalAndFilter(
                new ElementClassFilter(typeof(FamilySymbol), true), new ElementClassFilter(typeof(FamilyInstance), true));
            Stopwatch watch = Stopwatch.StartNew();
            foreach (Family family in new FilteredElementCollector(document).OfClass(typeof(Family)).Cast<Family>())
            {
                if (families.Count == wanted.Count)
                    break;
                if (watch.Elapsed > FamilyLookUpTime)
                {
                    Trace.WriteLine("[Parameter Tools] Stopped looking for the families of the elements that would be deleted after "
                        + FamilyLookUpTime.TotalSeconds + " s; " + families.Count + " of " + wanted.Count + " found.");
                    break;
                }
                try
                {
                    foreach (ElementId dependent in family.GetDependentElements(neitherTypesNorInstances))
                        if (wanted.Contains(dependent.Value) && !families.ContainsKey(dependent.Value))
                            families.Add(dependent.Value, family.Name);
                }
                catch (Exception ex) when (RevitErrors.IsRefusal(ex))
                {
                    // The family's elements are listed without it.
                    Trace.WriteLine("[Parameter Tools] Couldn't read what goes with family " + family.Id.Value + ": " + ex.Message);
                }
            }
            return families;
        }

        // Its own name, else its type's ("Family: Type"); empty when Revit gives neither.
        private static string NameOf(Document document, Element element)
        {
            if (!string.IsNullOrWhiteSpace(element.Name))
                return element.Name;
            ElementId typeId = element.GetTypeId();
            var type = typeId == ElementId.InvalidElementId ? null : document.GetElement(typeId) as ElementType;
            if (type == null || string.IsNullOrWhiteSpace(type.Name))
                return null;
            return string.IsNullOrWhiteSpace(type.FamilyName) ? type.Name : type.FamilyName + ": " + type.Name;
        }

        // A model element with geometry: what a 3D view of its own can show.
        private static bool CanBeShown(Element element) =>
            !element.ViewSpecific
            && element.Category != null
            && element.Category.CategoryType == CategoryType.Model
            && element.get_BoundingBox(null) != null;

        // What setting UIDocument.ActiveView takes: Revit refuses a template and its internal views, such as the
        // schedule a title block shows its revisions with.
        private static bool CanBeOpened(View view)
        {
            if (view.IsTemplate
                || view.ViewType == ViewType.Undefined
                || view.ViewType == ViewType.Internal
                || view.ViewType == ViewType.ProjectBrowser
                || view.ViewType == ViewType.SystemBrowser)
                return false;
            var schedule = view as ViewSchedule;
            return schedule == null || !(schedule.IsTitleblockRevisionSchedule || schedule.IsInternalKeynoteSchedule);
        }

        private static string ViewKindOf(View view) =>
            view is ViewSchedule ? "schedule" : view is ViewSheet ? "sheet" : "view";

        // What the list calls it: the kinds a parameter is likely to take with it, else its category, else
        // Revit's own name for its class.
        private static string KindOf(Element element)
        {
            if (element is ParameterFilterElement)
                return DeletedElement.ViewFilterKind;
            if (element is ViewSchedule)
                return "Schedule";
            if (element is ViewSheet)
                return "Sheet";
            var view = element as View;
            if (view != null)
                return view.IsTemplate ? DeletedElement.ViewTemplateKind : "View";
            if (element is ParameterElement)
                return "Parameter";
            if (element is GlobalParameter)
                return DeletedElement.GlobalParameterKind;
            Category category = element.Category;
            return category != null && !string.IsNullOrEmpty(category.Name) ? category.Name : element.GetType().Name;
        }
    }
}
