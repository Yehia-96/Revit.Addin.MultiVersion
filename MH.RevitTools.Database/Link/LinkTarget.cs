namespace MH.RevitTools.Database.Link
{
    /// <summary>
    /// Where a value goes in Revit: on an object's elements or on a material. A parameter goes where its categories say
    /// (<see cref="LinkParameter.GoesOn"/>), on both if they name both. Objects can still carry a material parameter's
    /// value, e.g. IDE-KAT-Material-ID, which says which material they use.
    /// </summary>
    public enum LinkTarget
    {
        Object,
        Material,
    }
}
