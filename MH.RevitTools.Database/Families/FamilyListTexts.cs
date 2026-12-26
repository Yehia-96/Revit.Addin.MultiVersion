using System;
using MH.RevitTools.Database.Studio;

namespace MH.RevitTools.Database.Families
{
    /// <summary>What the Families tab says about the list, in plain words.</summary>
    public static class FamilyListTexts
    {
        public const string NoRoot = "No folder for product files is set.";

        /// <summary>Says where to put it right: on Studio's Settings page, or in this PC's own connection file.</summary>
        public static string NotAFullPath(string root, PathOrigin origin) =>
            "The folder for product files, " + root + ", isn't a full path. "
            + (origin == PathOrigin.ConnectionFile
                ? "\"productFilesRoot\" in this computer's connection file needs one"
                : "Studio's setting, on Administration → Settings, needs one")
            + ", like \\\\server\\share\\folder.";

        /// <summary>The line under the summary: the folder, and where it's set.</summary>
        public static string From(ProductFamilyList list)
        {
            if (list == null)
                throw new ArgumentNullException(nameof(list));
            return (list.RootOrigin == PathOrigin.ConnectionFile ? "Folder set in this computer's connection file: " : "Folder set in Studio: ")
                + list.Root;
        }

        public static string NotAnswering(string root) =>
            "The folder for product files doesn't answer: " + root + ". Try Refresh in a moment.";

        public static string NotThere(string root) =>
            "Windows can't find the folder for product files, or doesn't let you see it: " + root + ".";

        public static string CantOpen(string root) =>
            "Windows doesn't let you open the folder for product files: " + root + ".";

        public static string ReadFailed(string reason) =>
            "The product folders couldn't be read: " + reason;

        public static string FileGone(string path) =>
            "The family's file isn't there any more: " + path + ". Refresh reads the folders again.";

        public static string NotTaken(string reason) =>
            "Revit didn't take the family: " + reason;

        /// <summary>
        /// "4 families in 3 products.", "Matching "heber": 1 family in 1 product.", or why there's nothing; then how many
        /// folders couldn't be read, if any. A list that couldn't be read gives its problem.
        /// </summary>
        public static string Summary(ProductFamilyList list)
        {
            if (list == null)
                throw new ArgumentNullException(nameof(list));
            if (!list.IsRead)
                return list.Problem;

            string found;
            if (list.FamilyCount == 0)
                found = list.SearchText == null
                    ? "No product folder has a family in its BIM folder yet."
                    : "Nothing matches \"" + list.SearchText + "\".";
            else
                found = (list.SearchText == null ? "" : "Matching \"" + list.SearchText + "\": ")
                    + Count(list.FamilyCount, "family", "families") + " in " + Count(list.ProductCount, "product", "products") + ".";

            return list.UnreadableFolders == 0
                ? found
                : found + " " + Count(list.UnreadableFolders, "folder", "folders") + " couldn't be read.";
        }

        private static string Count(int count, string one, string more) => count + " " + (count == 1 ? one : more);
    }
}
