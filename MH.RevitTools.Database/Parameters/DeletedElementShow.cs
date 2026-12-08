namespace MH.RevitTools.Database.Parameters
{
    /// <summary>What Show does for an element Replace would delete (step 16).</summary>
    public enum DeletedElementShow
    {
        /// <summary>No Show: no view shows it, e.g. a view filter, a view template or one of Revit's own records.</summary>
        None,

        /// <summary>A model element: selected and zoomed to in the 3D view of the listed model elements.</summary>
        In3DView,

        /// <summary>It belongs to one view or sheet: that opens, and it's selected and zoomed to there.</summary>
        InItsView,

        /// <summary>It belongs to a schedule: the schedule opens. Revit can't zoom inside a schedule.</summary>
        ItsSchedule,

        /// <summary>It's a view, a schedule or a sheet itself: it opens.</summary>
        Itself,
    }
}
