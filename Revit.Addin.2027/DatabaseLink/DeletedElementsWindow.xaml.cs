using MH.RevitTools.Database.Parameters;
using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Revit.Addin._2027.DatabaseLink
{
    /// <summary>
    /// The elements Replace, or deleting the old names (P4c), would delete, in a window that stays open beside Revit
    /// (step 16, Yehia, 2026-12-05): a Show
    /// button on each row selects the element and zooms to it, opening the view it belongs to. Revit can be used while
    /// it's open. It never deletes anything; Show asks Revit through an external event, and the line at the bottom says
    /// what happened.
    /// </summary>
    public partial class DeletedElementsWindow : Window
    {
        // From Revit's right edge, so the window covers the side of the view rather than its middle, where Show zooms to.
        private const double FromRevitsRight = 32;
        private const double BelowRevitsTop = 150;

        private readonly ReplaceDeletions _deletions;
        private readonly Action<DeletedElement, Action<string>> _show;

        /// <param name="deletions">What the trial found.</param>
        /// <param name="show">Asks Revit to show an element; Revit then calls back with what happened.</param>
        /// <param name="status">The first line at the bottom, e.g. which view opened; may be empty.</param>
        public DeletedElementsWindow(ReplaceDeletions deletions, Action<DeletedElement, Action<string>> show, string status)
        {
            if (deletions == null) throw new ArgumentNullException(nameof(deletions));
            if (show == null) throw new ArgumentNullException(nameof(show));

            InitializeComponent();
            _deletions = deletions;
            _show = show;
            Title = DeletedElementTexts.WindowTitle(deletions);
            AutomationProperties.SetName(Rows, Title);
            TitleText.Text = DeletedElementTexts.Title(deletions);
            IntroText.Text = DeletedElementTexts.Intro(deletions);
            Rows.ItemsSource = deletions.Elements
                .Select(element => new DeletedElementRow(element, deletions.ParametersOf(element)))
                .ToList();
            Say(status);
        }

        /// <summary>
        /// Puts the window against the right edge of Revit's main window, given in screen pixels. Call once the window
        /// has its handle (SourceInitialized), so the pixels can be turned into the window's own units.
        /// </summary>
        public void PlaceBeside(int revitRight, int revitTop)
        {
            PresentationSource source = PresentationSource.FromVisual(this);
            if (source == null || source.CompositionTarget == null)
                return;
            Point topRight = source.CompositionTarget.TransformFromDevice.Transform(new Point(revitRight, revitTop));
            // Kept on the screens, whichever side of the main one Revit is on: a screen on its left has negative positions.
            Left = Within(topRight.X - Width - FromRevitsRight, SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenWidth - Width);
            Top = Within(topRight.Y + BelowRevitsTop, SystemParameters.VirtualScreenTop, SystemParameters.VirtualScreenHeight - Height);
        }

        // The value, moved into [start, start + room].
        private static double Within(double value, double start, double room) =>
            Math.Max(start, Math.Min(value, start + Math.Max(0, room)));

        private void OnShow(object sender, RoutedEventArgs e)
        {
            var row = (sender as FrameworkElement)?.DataContext as DeletedElementRow;
            if (row == null)
                return;
            Say(DeletedElementTexts.Waiting(row.Element));
            _show(row.Element, Said);
        }

        // Revit answers on its own thread, which is this window's too; the check keeps it right if it ever isn't.
        private void Said(string text)
        {
            if (Dispatcher.CheckAccess())
                Say(text);
            else
                Dispatcher.BeginInvoke(new Action(() => Say(text)));
        }

        private void Say(string text) => StatusText.Text = text ?? "";

        private void OnCopy(object sender, RoutedEventArgs e)
        {
            try
            {
                Clipboard.SetText(DeletedElementTexts.ToTable(_deletions));
                Say(DeletedElementTexts.Copied(_deletions.Elements.Count));
            }
            catch (ExternalException ex)
            {
                // Another program holds the clipboard at the moment.
                Say("Windows didn't let it be copied: " + ex.Message);
            }
        }

        private void OnClose(object sender, RoutedEventArgs e) => Close();

        // Keeps the column headings over their columns while the list shows a scroll bar.
        private void OnRowsScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            var scroll = e.OriginalSource as ScrollViewer;
            if (scroll == null)
                return;
            double bar = scroll.ComputedVerticalScrollBarVisibility == Visibility.Visible
                ? SystemParameters.VerticalScrollBarWidth
                : 0;
            HeaderColumns.Margin = new Thickness(0, 0, bar, 0);
        }
    }
}
