using MH.RevitTools.Database.Connection;
using MH.RevitTools.Database.Families;
using MH.RevitTools.Database.Studio;

namespace Revit.Addin._2027.DatabaseLink.Families
{
    /// <summary>What the Families tab lists (step 14): the families in the folder for product files that counts on this PC.</summary>
    internal static class ProductFolders
    {
        /// <summary>
        /// This PC's own connection file's folder, or Studio's setting from the database, which needs the database password
        /// but no Studio sign-in; then what the folder holds. Off Revit's main thread.
        /// </summary>
        public static ProductFamilyList Read()
        {
            ConnectionFileResult file = ConnectionFiles.Read();
            return ProductFamilyFolders.Read(
                StudioPaths.ProductFilesRoot(file, () => ConnectionFiles.Open(file.Settings).GetStudioSettings()));
        }
    }
}
