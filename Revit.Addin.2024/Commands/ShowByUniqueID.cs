using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitSelection = Autodesk.Revit.UI.Selection.Selection;
using Revit.Addin._2024.UI;
using Revit.Addin._2024.Services.Planungsdatenbank;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using static OfficeOpenXml.ExcelErrorValue;
using RevitApp = Autodesk.Revit.ApplicationServices.Application;
using RevitView = Autodesk.Revit.DB.View;
using System.Runtime.InteropServices;

namespace Revit.Addin._2024.Commands
{
    // Revit works with transactions to modify the document, so we need to wrap
    // our changes in a transaction. This command allows users to filter elements
    // by their Bauteil_ID (or by their Ort, whichever the first window picks)
    // The user can select one or more IDs, and the command will
    // hide all elements that do not match the selected IDs
    [Transaction(TransactionMode.Manual)]
    public class ShowByUniqueID : IExternalCommand
    {
        // The class which implements the IExternalCommand interface, must implement
        // the execute method, which is the entry point for the command
        private static bool _hideSelectedPressed = false;
        private static bool _unhideAllPressed = false;
        private static bool _PermaHideSelection = false;
        private static IList<Reference> selectedElementsToHide = new List<Reference>();
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            // Get the current UIapplication, document, UIDocuemnt, and Application
            // (RevitApp) is an alias for Autodesk.Revit.ApplicationServices.Application
            UIApplication uiApp = commandData.Application;
            UIDocument uiDoc = uiApp.ActiveUIDocument;
            RevitApp app = uiApp.Application;
            Document doc = uiDoc.Document;

            // Grabs all elements in the document that are not element types
            FilteredElementCollector collector = new FilteredElementCollector(doc).WhereElementIsNotElementType();


            DecidingParameter parametersList = new DecidingParameter();
            parametersList.ShowDialog();

            if (_unhideAllPressed)
            {
                IList<Element> elementsToUnhide = selectedElementsToHide.Select(r => doc.GetElement(r)).ToList();
                UnHideSelectedElements(doc, doc.ActiveView, elementsToUnhide);
                UnHideAllElements(doc, doc.ActiveView, collector.ToElements());

                _unhideAllPressed = false;
                selectedElementsToHide.Clear();

                return Result.Succeeded;
            }

            
            else if (parametersList.DialogResult != System.Windows.Forms.DialogResult.OK)
                return Result.Cancelled;

            if (_hideSelectedPressed)
            {
                RevitSelection selection = uiDoc.Selection;
                var TempSelectedElementsToHide = selection.PickObjects(Autodesk.Revit.UI.Selection.ObjectType.Element, "Select elements to hide");
                foreach (var reference in TempSelectedElementsToHide)
                {
                    selectedElementsToHide.Add(reference);
                }
                var elementsToHide = selectedElementsToHide.Select(r => doc.GetElement(r)).ToList();
                HideSelectedElements(doc, doc.ActiveView, elementsToHide);
                _hideSelectedPressed = false;
                return Result.Succeeded;
            }
            

            DecidingParameter.ParametersForHidingDecider parameterToHide = parametersList.SelectedParameter;

            // Case doesn't matter, as in the import: a Bauteil_ID typed in lower case is the same one
            var values = new HashSet<string>(ElementKey.KeyComparer);

            // Iterate through all elements in the collector and add each one's value to a HashSet:
            // its Bauteil_ID or its Ort, else its Bauteil name (see ValueOf)
            foreach (Element element in collector)
            {
                string value = ValueOf(element, parameterToHide);
                if (value != null)
                    values.Add(value);
            }

            // Create a dialog to select the values from the UI classes
            BauteilnummerSelection dialog = new BauteilnummerSelection(values, parameterToHide.ToString());
            if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK)
                return Result.Cancelled;

            // If UnHide is pressed, we will unhide all elements in the active view
            if (dialog.SelectedValues.Count == 0)
            {
                UnHideAllElements(doc, doc.ActiveView, collector.ToElements());
            }
            else
            {
                if(_PermaHideSelection)
                {
                    var toPermaHide = GetElementsMatchingSelection(collector, dialog.SelectedValues, parameterToHide);
                    HideSelectedElements(doc, doc.ActiveView, toPermaHide);
                    _PermaHideSelection = false;

                    return Result.Succeeded;
                }
                var toHide = GetElementsNotMatchingSelection(collector, dialog.SelectedValues, parameterToHide);
                HideInsideList(toHide, doc, doc.ActiveView);
            }

            return Result.Succeeded;
        }
        // What the list shows for an element, and what it's matched by: by Bauteil_ID its Bauteil_ID alone, never its
        // Bauteilnummer, whatever workbook was read (PARAMETER_PREFIXES.md, step P2d); by Ort its Ort. An element without that is
        // listed by its Bauteil name. Each is read by its prefixed name first, then by the plain one an older model has
        // (PrefixedNames; the Bauteil_ID as Bauteil_ID, then Bauteil-ID), and a text of spaces only is none, so an empty new
        // parameter doesn't hide the old one's value. Null if it has none of them.
        private static string ValueOf(Element element, DecidingParameter.ParametersForHidingDecider parameterDecider)
        {
            string name = parameterDecider == DecidingParameter.ParametersForHidingDecider.Ort ? "Ort" : PrefixedNames.BauteilId;
            string value = PrefixedNames.FirstValue(name, candidate => TextOf(element, candidate))
                ?? PrefixedNames.FirstValue("Bauteil", candidate => TextOf(element, candidate));
            return value == null ? null : value.Trim();
        }

        // The element's parameter of that name as text; null if it hasn't one or it has no value.
        private static string TextOf(Element element, string name)
        {
            Parameter parameter = element.LookupParameter(name);
            if (parameter == null || !parameter.HasValue) return null;
            switch (parameter.StorageType)
            {
                case StorageType.String: return parameter.AsString();
                case StorageType.Integer: return parameter.AsInteger().ToString(CultureInfo.InvariantCulture);
                default: return parameter.AsValueString();
            }
        }

        // This method retrieves all elements in the active view that do not match the selected values
        private static IList<Element> GetElementsNotMatchingSelection(FilteredElementCollector collector, List<string> selectedValues, DecidingParameter.ParametersForHidingDecider parameterDecider)
        {
            var elementsToHide = new List<Element>();
            var selected = new HashSet<string>(selectedValues, ElementKey.KeyComparer);

            foreach (var element in collector)
            {
                string value = ValueOf(element, parameterDecider);
                if (value == null || !selected.Contains(value))
                    elementsToHide.Add(element);
            }

            return elementsToHide;
        }

        private static IList<Element> GetElementsMatchingSelection(FilteredElementCollector collector, List<string> selectedValues, DecidingParameter.ParametersForHidingDecider parameterDecider)
        {
            var elementsToPermahide = new List<Element>();
            var selected = new HashSet<string>(selectedValues, ElementKey.KeyComparer);

            foreach (var element in collector)
            {
                string value = ValueOf(element, parameterDecider);
                if (value != null && selected.Contains(value))
                    elementsToPermahide.Add(element);
            }
            foreach (var element in elementsToPermahide)
            {
                selectedElementsToHide.Add(new Reference(element));
            }

            return elementsToPermahide;
        }
        // This method hides the elements in the active view that do not match the selected values
        // The elements are hidden temporarily, inside revit that a temp view mode
        private static void HideInsideList(IList<Element> elementsToHide, Document doc, RevitView view)
        {
            if (view == null || elementsToHide.Count == 0) return;

            var ids = elementsToHide.Select(e => e.Id).ToList();

            using (var tx = new Transaction(doc, "Hide Elements")) // Requires a transaction to modify 
            {
                tx.Start();
                view.HideElementsTemporary(ids);
                tx.Commit();
            }
        }
        // This method unhides all elements in the active view, removing any temporary hide/isolate mode
        private static void UnHideAllElements(Document doc, RevitView view, IList<Element> elementsToUnhide)
        {
            if (view == null) return;
            
            using (var tx = new Transaction(doc, "Unhide all elements"))
            {
                tx.Start();
                if (view.IsInTemporaryViewMode(TemporaryViewMode.TemporaryHideIsolate))
                {
                    view.DisableTemporaryViewMode(TemporaryViewMode.TemporaryHideIsolate);
                }
                tx.Commit();
            }
        }

        public static void PickElementsToHide()
        {
            _hideSelectedPressed = true;
        }
        public static void PickElementsToUnhide()
        {
            _unhideAllPressed = true;
        }
        private static void HideSelectedElements(Document doc, RevitView view, IList<Element> elements)
        {
            if (view == null || elements.Count == 0) return;
            var ids = elements.Select(e => e.Id).ToList();
            using (var tx = new Transaction(doc, "Hide Elements"))
            {
                tx.Start();
                view.HideElements(ids);
                tx.Commit();
            }
        }
        private static void UnHideSelectedElements(Document doc, RevitView view, IList<Element> elements)
        {
            if (view == null || elements.Count == 0) return;
            var ids = elements.Select(e => e.Id).ToList();
            using (var tx = new Transaction(doc, "Unhide Elements"))
            {
                tx.Start();
                view.UnhideElements(ids);
                tx.Commit();
            }

        }

        public static void PermanentHideElements() 
        {
            _PermaHideSelection = true;
        }
    }
}
