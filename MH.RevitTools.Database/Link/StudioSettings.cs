namespace MH.RevitTools.Database.Link
{
    /// <summary>
    /// The two paths of Studio's Settings page (Administration → Settings) as the database stores them, from
    /// <c>revit.StudioSettings</c> (step 14): as stored, untrimmed, and null where nothing is. Studio then uses its default,
    /// and so does the add-in (<see cref="Studio.StudioPaths"/>).
    /// </summary>
    public sealed class StudioSettings
    {
        /// <summary>Nothing stored: Studio's defaults count for both.</summary>
        public static readonly StudioSettings None = new StudioSettings(null, null);

        public StudioSettings(string productFilesRoot, string revitSharedParameterFile)
        {
            ProductFilesRoot = productFilesRoot;
            RevitSharedParameterFile = revitSharedParameterFile;
        }

        /// <summary>The folder that holds Studio's product folders, <c>&lt;root&gt;\&lt;Firmen-ID&gt;\&lt;Produkt-ID&gt;</c>.</summary>
        public string ProductFilesRoot { get; }

        /// <summary>Where Studio writes the master shared parameter file.</summary>
        public string RevitSharedParameterFile { get; }
    }
}
