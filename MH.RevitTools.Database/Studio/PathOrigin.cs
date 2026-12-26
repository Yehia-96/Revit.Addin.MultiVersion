namespace MH.RevitTools.Database.Studio
{
    /// <summary>Where a path that Studio's Settings page sets came from, on this PC.</summary>
    public enum PathOrigin
    {
        /// <summary>Studio's Settings page, or Studio's default when nothing is saved there.</summary>
        Studio,

        /// <summary>A line of this PC's own connection file, which counts instead, as for a developer's test folder.</summary>
        ConnectionFile,
    }
}
