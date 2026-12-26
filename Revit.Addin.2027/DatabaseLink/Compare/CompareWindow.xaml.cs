using MH.RevitTools.Database.Comparing;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;

namespace Revit.Addin._2027.DatabaseLink.Compare
{
    /// <summary>
    /// Shows what <see cref="LoadComparison"/> found: a tab for each part down the left, under Differences, Not compared
    /// and By design, and the chosen part's table on the right, with every row (step 15). Find keeps the rows that contain
    /// what's typed, in every tab; a click on a heading sorts by it. Temporary (step 7).
    /// </summary>
    public partial class CompareWindow : Window
    {
        private readonly LoadComparison _comparison;
        private readonly string _sources;
        private ComparisonSection _part;
        private ListCollectionView _rows;

        /// <param name="sources">What was compared, e.g. "Planungsdatenbank.xlsx and 1761-01 Ulm".</param>
        public CompareWindow(LoadComparison comparison, string sources)
        {
            if (comparison == null)
                throw new ArgumentNullException(nameof(comparison));

            InitializeComponent();
            _comparison = comparison;
            _sources = sources ?? "";
            DataContext = new View(comparison, _sources);

            var parts = new ListCollectionView(comparison.Sections.Select(section => new PartView(section)).ToList());
            parts.GroupDescriptions.Add(new PropertyGroupDescription(nameof(PartView.Heading)));
            Parts.ItemsSource = parts;
            if (comparison.Sections.Count == 0)
            {
                PartsPane.Visibility = Visibility.Collapsed;
                PartPanel.Visibility = Visibility.Collapsed;
                NothingText.Visibility = Visibility.Visible;
                CopyTableButton.IsEnabled = false;
                return;
            }
            Parts.SelectedIndex = 0;
        }

        private void OnPartChosen(object sender, SelectionChangedEventArgs e)
        {
            var chosen = Parts.SelectedItem as PartView;
            if (chosen == null)
                return;
            _part = chosen.Section;
            PartTitle.Text = _part.Title;

            Table.Columns.Clear();
            for (int i = 0; i < _part.Columns.Count; i++)
            {
                string path = "Cells[" + i.ToString(CultureInfo.InvariantCulture) + "]";
                Table.Columns.Add(new DataGridTextColumn
                {
                    Header = _part.Columns[i],
                    HeaderTemplate = (DataTemplate)FindResource("HeadingText"),
                    Binding = new Binding(path) { Mode = BindingMode.OneWay },
                    SortMemberPath = path,
                    // The first column names the row, the others hold what's longer.
                    Width = new DataGridLength(i == 0 ? 1 : 1.6, DataGridLengthUnitType.Star),
                    MinWidth = 90,
                    ElementStyle = (Style)FindResource("CellText"),
                });
            }
            _rows = new ListCollectionView(_part.Rows.ToList()) { Filter = row => ((ComparisonRow)row).Matches(FindBox.Text) };
            Table.ItemsSource = _rows;
            AutomationProperties.SetName(Table, _part.Title);
            ShowRowCount();
        }

        private void OnFind(object sender, TextChangedEventArgs e)
        {
            FindHint.Visibility = FindBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            if (_rows == null)
                return;
            _rows.Refresh();
            ShowRowCount();
        }

        // In natural order, so BT-201-01 comes before BT-1101-01 and 9 before 10; a second click turns it round.
        private void OnSorting(object sender, DataGridSortingEventArgs e)
        {
            e.Handled = true;
            if (_rows == null)
                return;
            DataGridColumn column = e.Column;
            ListSortDirection direction = column.SortDirection == ListSortDirection.Ascending
                ? ListSortDirection.Descending
                : ListSortDirection.Ascending;
            foreach (DataGridColumn other in Table.Columns)
                other.SortDirection = null;
            column.SortDirection = direction;
            _rows.CustomSort = new ComparisonRowOrder(Table.Columns.IndexOf(column), direction == ListSortDirection.Descending);
        }

        private void OnCopyTable(object sender, RoutedEventArgs e)
        {
            if (_part == null || _rows == null)
                return;
            List<ComparisonRow> shown = _rows.Cast<ComparisonRow>().ToList();
            Copy(_part.ToTable(shown),
                "Copied " + (shown.Count == 1 ? "1 row" : shown.Count.ToString(CultureInfo.InvariantCulture) + " rows")
                + " of “" + _part.Name + "”. Paste them into Excel.");
        }

        private void OnCopyEverything(object sender, RoutedEventArgs e) =>
            Copy(_sources + "\r\n" + _comparison.ToText(), "Copied everything. Paste it into Excel or anywhere.");

        private void Copy(string text, string done)
        {
            try
            {
                Clipboard.SetText(text);
                FooterText.Text = done;
            }
            catch (ExternalException ex)
            {
                // Another program holds the clipboard at the moment.
                FooterText.Text = "Windows didn't let it be copied: " + ex.Message;
            }
        }

        private void ShowRowCount() => RowCountText.Text = _part.RowCount(_rows.Count);

        /// <summary>What the window's top binds to.</summary>
        public sealed class View
        {
            public View(LoadComparison comparison, string sources)
            {
                Headline = comparison.Title;
                Sources = sources ?? "";
                Summary = comparison.Summary;
                bool identical = comparison.IsIdentical;
                Icon = identical ? "M20,6 L9,17 L4,12" : "M12,4 V14 M12,19 V19.01";
                IconColor = identical ? "#1F8A4C" : "#B7791F";
                IconBack = identical ? "#E7F5EC" : "#FDF3E1";
            }

            public string Headline { get; }
            public string Sources { get; }
            public string Summary { get; }
            public string Icon { get; }
            public string IconColor { get; }
            public string IconBack { get; }
        }

        /// <summary>One part's tab: its name and count, grey for what differs by design.</summary>
        public sealed class PartView
        {
            public PartView(ComparisonSection section)
            {
                bool known = section.Kind == ComparisonSectionKind.ByDesign;
                Section = section;
                Name = section.Name;
                Heading = section.Heading;
                Count = section.Count.ToString(CultureInfo.InvariantCulture);
                CountColor = known ? "#5B6578" : "#8F5B0A";
                CountBack = known ? "#E4E7EC" : "#FDF3E1";
            }

            public ComparisonSection Section { get; }
            public string Name { get; }
            public string Heading { get; }
            public string Count { get; }
            public string CountColor { get; }
            public string CountBack { get; }
        }
    }
}
