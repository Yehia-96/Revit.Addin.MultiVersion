using Revit.Addin._2027.DatabaseLink.Families;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Revit.Addin._2027.DatabaseLink.Pane
{
    /// <summary>The MH Database pane's look. Its DataContext is the <see cref="PaneViewModel"/>.</summary>
    public partial class PaneView : UserControl
    {
        private Point _pressedAt;
        private FamilyNodeView _pressed;

        public PaneView()
        {
            InitializeComponent();
        }

        // The Families tab: a family pressed in the list and dragged a little way goes to Revit, as from Explorer.
        private void OnFamilyPressed(object sender, MouseButtonEventArgs e)
        {
            _pressedAt = e.GetPosition(this);
            _pressed = (e.OriginalSource as FrameworkElement)?.DataContext as FamilyNodeView;
        }

        private void OnFamilyMoved(object sender, MouseEventArgs e)
        {
            if (e.LeftButton != MouseButtonState.Pressed || _pressed == null || !_pressed.IsFamily)
                return;
            Vector moved = e.GetPosition(this) - _pressedAt;
            if (Math.Abs(moved.X) < SystemParameters.MinimumHorizontalDragDistance
                && Math.Abs(moved.Y) < SystemParameters.MinimumVerticalDragDistance)
                return;

            FamilyNodeView family = _pressed;
            _pressed = null;
            (FamilyTree.DataContext as FamiliesViewModel)?.Drag(family);
        }

        // Let go, or left the list: a press from before mustn't start a drag later.
        private void OnFamilyReleased(object sender, MouseEventArgs e) => _pressed = null;
    }
}
