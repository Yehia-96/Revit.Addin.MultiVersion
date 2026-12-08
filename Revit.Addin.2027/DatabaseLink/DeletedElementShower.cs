using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using MH.RevitTools.Database.Parameters;
using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace Revit.Addin._2027.DatabaseLink
{
    /// <summary>
    /// What Show does for an element Replace would delete (step 16): selects it and zooms to it, in the 3D view of the
    /// listed model elements or in the view it belongs to; opens a schedule, or a view itself. Runs in API context,
    /// through the list's external event, and returns what happened for the list's bottom line. It never changes the
    /// model: switching views and selecting aren't changes.
    /// </summary>
    internal sealed class DeletedElementShower
    {
        private readonly Document _document;
        private readonly string _title;
        private readonly ElementId _modelView;

        /// <param name="document">The model the list is about.</param>
        /// <param name="modelView">The 3D view of the listed model elements; null when none was made.</param>
        public DeletedElementShower(Document document, View3D modelView)
        {
            _document = document ?? throw new ArgumentNullException(nameof(document));
            _title = document.Title;
            _modelView = modelView?.Id;
        }

        public string Show(UIApplication application, DeletedElement element)
        {
            try
            {
                return Try(application, element);
            }
            catch (Exception ex)
            {
                // Never into Revit: the list's bottom line says it.
                Trace.WriteLine("[Parameter Tools] Showing element " + element.Id + " failed: " + ex);
                return DeletedElementTexts.Failed(element, ex.Message);
            }
        }

        private string Try(UIApplication application, DeletedElement element)
        {
            if (!_document.IsValidObject)
                return DeletedElementTexts.ModelClosed;
            UIDocument active = application.ActiveUIDocument;
            if (active == null || !active.Document.Equals(_document))
                return DeletedElementTexts.OtherModel(_title);
            var id = new ElementId(element.Id);
            Element found = _document.GetElement(id);
            if (found == null)
                return DeletedElementTexts.Gone(element);

            switch (element.Show)
            {
                case DeletedElementShow.In3DView:
                    // Without the view (none was made, or someone deleted it), Revit looks for one itself.
                    return Zoom(active, element, id, _modelView == null ? null : _document.GetElement(_modelView) as View);
                case DeletedElementShow.InItsView:
                    View owner = OwnerView(element);
                    return owner == null ? DeletedElementTexts.ViewGone(element) : Zoom(active, element, id, owner);
                case DeletedElementShow.ItsSchedule:
                    View schedule = OwnerView(element);
                    if (schedule == null)
                        return DeletedElementTexts.ViewGone(element);
                    return Open(active, schedule) ?? DeletedElementTexts.OpenedSchedule(element);
                case DeletedElementShow.Itself:
                    var view = found as View;
                    if (view == null)
                        return DeletedElementTexts.Gone(element);
                    return Open(active, view) ?? DeletedElementTexts.OpenedItself(element);
                default:
                    // The list has no Show for it; its line says where it is.
                    return element.Note;
            }
        }

        private View OwnerView(DeletedElement element) =>
            element.OwnerViewId == 0 ? null : _document.GetElement(new ElementId(element.OwnerViewId)) as View;

        // Opens the view, if one is given, then selects the element and zooms to it.
        private static string Zoom(UIDocument active, DeletedElement element, ElementId id, View view)
        {
            if (view != null)
            {
                string notOpened = Open(active, view);
                if (notOpened != null)
                    return notOpened;
            }
            try
            {
                active.Selection.SetElementIds(new List<ElementId> { id });
                active.ShowElements(id);
            }
            catch (Exception ex) when (RevitErrors.IsRefusal(ex))
            {
                return DeletedElementTexts.NotZoomed(element, active.ActiveView?.Name, ex.Message);
            }
            return DeletedElementTexts.Shown(element, active.ActiveView?.Name);
        }

        // Switches to the view at once (unlike RequestViewChange) unless it's open already. Null when it is open, else
        // why it isn't.
        private static string Open(UIDocument active, View view)
        {
            View current = active.ActiveView;
            if (current != null && current.Id == view.Id)
                return null;
            try
            {
                active.ActiveView = view;
                return null;
            }
            catch (Exception ex) when (RevitErrors.IsRefusal(ex))
            {
                return DeletedElementTexts.NotOpened(view.Name, ex.Message);
            }
        }
    }
}
