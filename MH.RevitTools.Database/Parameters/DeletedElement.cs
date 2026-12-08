using System;

namespace MH.RevitTools.Database.Parameters
{
    /// <summary>
    /// An element Revit deletes together with a model's parameter, as the add-in found by trying it in a
    /// change it then undid: what it is, where it is, and what Show can do for it. Immutable.
    /// </summary>
    public sealed class DeletedElement
    {
        /// <summary>What the list calls a view filter.</summary>
        public const string ViewFilterKind = "View filter";

        /// <summary>What the list calls a view template.</summary>
        public const string ViewTemplateKind = "View template";

        /// <summary>What the list calls a global parameter.</summary>
        public const string GlobalParameterKind = "Global parameter";

        private const string ScheduleViewKind = "schedule";

        /// <param name="parameterElementId">The model's parameter it goes with.</param>
        /// <param name="id">Its Revit element id.</param>
        /// <param name="name">Its name, or its type's; empty when Revit gives none.</param>
        /// <param name="kind">E.g. <see cref="ViewFilterKind"/>, a category, or Revit's class name.</param>
        /// <param name="ownerViewKind">For an element that belongs to one view: "schedule", "sheet" or "view".</param>
        /// <param name="ownerViewName">That view's name.</param>
        /// <param name="canBeShown">True for a model element with geometry, which a 3D view can show.</param>
        /// <param name="ownerViewId">That view's element id, when Revit can open it; 0 otherwise.</param>
        /// <param name="isView">True when it's a view, a schedule or a sheet that Revit can open.</param>
        /// <param name="revitRecord">What Revit itself makes of it, e.g. "Element, no category, workset “Family: Tür”".</param>
        public DeletedElement(long parameterElementId, long id, string name, string kind,
            string ownerViewKind = null, string ownerViewName = null, bool canBeShown = false,
            long ownerViewId = 0, bool isView = false, string revitRecord = null)
        {
            ParameterElementId = parameterElementId;
            Id = id;
            Name = string.IsNullOrWhiteSpace(name) ? "(no name)" : name.Trim();
            Kind = string.IsNullOrWhiteSpace(kind) ? "Element" : kind.Trim();
            OwnerViewName = string.IsNullOrWhiteSpace(ownerViewName) ? "" : ownerViewName.Trim();
            OwnerViewKind = OwnerViewName.Length == 0 ? ""
                : string.IsNullOrWhiteSpace(ownerViewKind) ? "view" : ownerViewKind.Trim();
            OwnerViewId = OwnerViewName.Length == 0 ? 0 : ownerViewId;
            Show = ShowFor(canBeShown, OwnerViewKind, OwnerViewId, isView);
            RevitRecord = string.IsNullOrWhiteSpace(revitRecord) ? "" : revitRecord.Trim();
            Note = OwnerViewName.Length > 0 ? "In " + OwnerViewKind + " “" + OwnerViewName + "”"
                : canBeShown || isView ? ""
                : WhereToFind(Kind, RevitRecord);
        }

        /// <summary>The Revit element id of the model's parameter it goes with (<see cref="ModelBinding.ElementId"/>).</summary>
        public long ParameterElementId { get; }

        /// <summary>Its Revit element id, as Manage → Select by ID takes it.</summary>
        public long Id { get; }

        public string Name { get; }

        /// <summary>What it is, e.g. "View filter", "Schedule", or a category.</summary>
        public string Kind { get; }

        /// <summary>The view, sheet or schedule it belongs to; empty when it belongs to none.</summary>
        public string OwnerViewName { get; }

        /// <summary>"view", "sheet" or "schedule" when it belongs to one; empty otherwise.</summary>
        public string OwnerViewKind { get; }

        /// <summary>The element id of the view it belongs to, when Revit can open that; 0 otherwise.</summary>
        public long OwnerViewId { get; }

        /// <summary>What Show does for it; <see cref="DeletedElementShow.None"/> when the list can only say where it is.</summary>
        public DeletedElementShow Show { get; }

        /// <summary>
        /// The line under its name: the view it belongs to, where Revit lists it (a view filter, a view template, a global
        /// parameter), or that no view shows it, with what Revit makes of it; empty for a model element and for a view itself.
        /// </summary>
        public string Note { get; }

        /// <summary>
        /// What Revit itself makes of it: its class, its category, its workset in a workshared model, and the loaded family it
        /// goes with; empty when that's not known. Said for what no view shows (Yehia, 2026-12-08).
        /// </summary>
        public string RevitRecord { get; }

        private static DeletedElementShow ShowFor(bool canBeShown, string ownerViewKind, long ownerViewId, bool isView)
        {
            if (canBeShown)
                return DeletedElementShow.In3DView;
            if (ownerViewId != 0)
                return string.Equals(ownerViewKind, ScheduleViewKind, StringComparison.OrdinalIgnoreCase)
                    ? DeletedElementShow.ItsSchedule
                    : DeletedElementShow.InItsView;
            return isView ? DeletedElementShow.Itself : DeletedElementShow.None;
        }

        // Revit's English menus, as the rest of the link's words.
        private static string WhereToFind(string kind, string revitRecord)
        {
            if (string.Equals(kind, ViewFilterKind, StringComparison.Ordinal))
                return "Find it under View → Filters";
            if (string.Equals(kind, ViewTemplateKind, StringComparison.Ordinal))
                return "Find it under View → View Templates → Manage View Templates";
            if (string.Equals(kind, GlobalParameterKind, StringComparison.Ordinal))
                return "Find it under Manage → Global Parameters";
            return "Not shown in any view" + (revitRecord.Length == 0 ? "" : " (Revit: " + revitRecord + ")");
        }
    }
}
