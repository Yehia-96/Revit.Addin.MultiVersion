using System;
using System.Globalization;
using System.Linq;
using MH.RevitTools.Database.Checking;

namespace MH.RevitTools.Database.Parameters
{
    /// <summary>
    /// The words of the list that stays open beside Revit with the elements Replace, or deleting the old names (P4c), would
    /// delete, and a Show button on each (step 16): what it says over the list, on each button, after each Show, and what it
    /// copies.
    /// </summary>
    public static class DeletedElementTexts
    {
        /// <summary>When the model the list is about isn't open any more.</summary>
        public const string ModelClosed = "The model this list is about was closed, so there's nothing to show.";

        /// <summary>The headline when the list couldn't open after Check parameters closed.</summary>
        public const string ListNotOpenedTitle = "The list didn't open";

        private static readonly string[] Headings = { "Element", "Where", "Kind", "ID", "Goes with" };

        /// <summary>The window's own title: "Elements Replace would delete", or "Elements that would go with the old parameters".</summary>
        public static string WindowTitle(ReplaceDeletions deletions)
        {
            if (deletions == null) throw new ArgumentNullException(nameof(deletions));
            return deletions.OnlyDeletes ? "Elements that would go with the old parameters" : "Elements Replace would delete";
        }

        /// <summary>The name of the 3D view of the model elements among them; " (2)" and on is added where it's taken.</summary>
        public static string ViewName(ReplaceDeletions deletions)
        {
            if (deletions == null) throw new ArgumentNullException(nameof(deletions));
            return deletions.OnlyDeletes ? "MH Delete old parameters - elements it would delete" : "MH Replace - elements it would delete";
        }

        /// <summary>
        /// The list's title, e.g. "Replacing “Dicke” would also delete 3 elements", or "Deleting “Typ” …": nothing went.
        /// </summary>
        public static string Title(ReplaceDeletions deletions)
        {
            if (deletions == null) throw new ArgumentNullException(nameof(deletions));
            return ParameterCheckTexts.Doing(deletions) + " would also delete " + ParameterCheckTexts.Elements(deletions.Elements.Count);
        }

        /// <summary>Under the list's title: that nothing went, what Show does, and how to replace, or delete the old names.</summary>
        public static string Intro(ReplaceDeletions deletions)
        {
            if (deletions == null) throw new ArgumentNullException(nameof(deletions));
            int total = deletions.Elements.Count;
            int shown = deletions.Elements.Count(element => element.Show != DeletedElementShow.None);
            string show = shown == 0
                ? (total == 1 ? " No view shows this element: the line under its name says where it is."
                    : " No view shows these elements: the line under each name says where it is.")
                : " Show selects an element and zooms to it, opening the view it belongs to."
                  + (shown < total ? " Where there's no Show, the line under the name says where it is." : "");
            return "Nothing was deleted." + show
                + " Revit can be used while this list is open. " + ParameterCheckTexts.ToGoOn(deletions) + ", open Check parameters again.";
        }

        /// <summary>The element in a sentence: "“Wand” (9001)", or "element 9001" when it has no name.</summary>
        public static string Label(DeletedElement element)
        {
            if (element == null) throw new ArgumentNullException(nameof(element));
            string id = element.Id.ToString(CultureInfo.InvariantCulture);
            return element.Name == "(no name)" ? "element " + id : "“" + element.Name + "” (" + id + ")";
        }

        /// <summary>Its Show button's tooltip; empty when it has none.</summary>
        public static string ShowTip(DeletedElement element)
        {
            if (element == null) throw new ArgumentNullException(nameof(element));
            switch (element.Show)
            {
                case DeletedElementShow.In3DView:
                    return "Selects it and zooms to it in the 3D view of the listed elements";
                case DeletedElementShow.InItsView:
                    return "Opens " + OwnerView(element) + ", selects it and zooms to it";
                case DeletedElementShow.ItsSchedule:
                    return "Opens " + OwnerView(element) + ". Revit can't zoom inside a schedule.";
                case DeletedElementShow.Itself:
                    return "Opens it";
                default:
                    return "";
            }
        }

        /// <summary>While Revit hasn't shown it yet: it waits while a command or an edit is going on there.</summary>
        public static string Waiting(DeletedElement element) =>
            "Showing " + Label(element) + "… If nothing happens, finish or cancel what Revit is doing (Esc).";

        /// <summary>After Show: selected and zoomed to, in the view now open.</summary>
        public static string Shown(DeletedElement element, string viewName) =>
            "Selected " + Label(element) + " and zoomed to it, in “" + Clean(viewName) + "”.";

        /// <summary>After Show for an element of a schedule: the schedule is open.</summary>
        public static string OpenedSchedule(DeletedElement element)
        {
            if (element == null) throw new ArgumentNullException(nameof(element));
            return "Opened " + OwnerView(element) + ", which " + Label(element) + " belongs to. Revit can't zoom inside a schedule.";
        }

        /// <summary>After Show for a view, a schedule or a sheet: it's open.</summary>
        public static string OpenedItself(DeletedElement element) => "Opened " + Label(element) + ".";

        /// <summary>When Show finds the element gone: Check parameters deleted it, or someone did.</summary>
        public static string Gone(DeletedElement element) =>
            Capital(Label(element)) + " isn't in the model any more: it was deleted since the list opened.";

        /// <summary>When Show finds the view the element belongs to gone.</summary>
        public static string ViewGone(DeletedElement element)
        {
            if (element == null) throw new ArgumentNullException(nameof(element));
            return "The " + OwnerView(element) + " isn't in the model any more.";
        }

        /// <summary>When another model is active in Revit.</summary>
        public static string OtherModel(string modelTitle) =>
            "Switch to “" + Clean(modelTitle) + "” first: this list is about that model.";

        /// <summary>When Revit didn't switch to the view, with Revit's reason.</summary>
        public static string NotOpened(string viewName, string reason) =>
            "Revit didn't open “" + Clean(viewName) + "”: " + Reason(reason);

        /// <summary>When the view opened but Revit didn't zoom to the element, with Revit's reason.</summary>
        public static string NotZoomed(DeletedElement element, string viewName, string reason) =>
            "Opened “" + Clean(viewName) + "”, but Revit didn't zoom to " + Label(element) + ": " + Reason(reason);

        /// <summary>When Show failed in a way Revit didn't foresee, with its reason.</summary>
        public static string Failed(DeletedElement element, string reason) =>
            "Revit couldn't show " + Label(element) + ": " + Reason(reason);

        /// <summary>When the list opens with the 3D view of its model elements open.</summary>
        public static string ModelViewOpened(string viewName, int modelElements) =>
            "Opened “" + Clean(viewName) + "”, which shows only the "
            + (modelElements == 1 ? "model element" : modelElements.ToString(CultureInfo.InvariantCulture) + " model elements")
            + " of the list.";

        /// <summary>When the 3D view of the model elements was made, but Revit didn't switch to it.</summary>
        public static string ModelViewNotOpened(string viewName, string reason) =>
            NotOpened(viewName, reason) + " It's in the Project Browser under 3D Views.";

        /// <summary>When no 3D view of the model elements could be made, with the reason.</summary>
        public static string NoModelView(string problem) =>
            "No 3D view of the model elements was made: " + Reason(problem) + " Show then asks Revit to find a view that shows them.";

        /// <summary>Under <see cref="ListNotOpenedTitle"/>, with Revit's reason.</summary>
        public static string ListNotOpened(string reason) =>
            "Nothing was deleted. Revit said: " + Reason(reason) + " Open Check parameters again to try once more.";

        /// <summary>After Copy the list.</summary>
        public static string Copied(int rows) =>
            rows == 1 ? "Copied 1 row. Paste it into Excel." : "Copied " + rows.ToString(CultureInfo.InvariantCulture) + " rows. Paste them into Excel.";

        /// <summary>
        /// Every element with its headings (Element, Where, Kind, ID, Goes with), tab-separated, so it pastes into Excel
        /// as columns.
        /// </summary>
        public static string ToTable(ReplaceDeletions deletions)
        {
            if (deletions == null) throw new ArgumentNullException(nameof(deletions));
            return TabText.Of(Headings, deletions.Elements.Select(element => new[]
            {
                element.Name, element.Note, element.Kind, element.Id.ToString(CultureInfo.InvariantCulture), deletions.ParametersOf(element),
            }));
        }

        // E.g. "view “Ebene 0”", "schedule “Wandliste”".
        private static string OwnerView(DeletedElement element) =>
            (element.OwnerViewKind.Length == 0 ? "view" : element.OwnerViewKind) + " “" + element.OwnerViewName + "”";

        // Revit's message as a sentence of its own.
        private static string Reason(string reason)
        {
            string trimmed = Clean(reason).TrimEnd('.', ' ');
            return trimmed.Length == 0 ? "Revit gave no reason." : trimmed + ".";
        }

        private static string Clean(string text) => (text ?? "").Trim();

        private static string Capital(string text) =>
            text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text.Substring(1);
    }
}
