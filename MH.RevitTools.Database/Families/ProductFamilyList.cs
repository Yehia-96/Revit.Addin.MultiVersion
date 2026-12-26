using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MH.RevitTools.Database.Studio;

namespace MH.RevitTools.Database.Families
{
    /// <summary>
    /// The families in the product folders: company, product, and what each product's BIM folder holds. Or, when the folders
    /// couldn't be read at all, why not.
    /// </summary>
    public sealed class ProductFamilyList
    {
        // Up to this many families the list starts all open; with more, only the companies are.
        private const int OpenAllUpTo = 30;

        private static readonly CompareInfo Compare = CultureInfo.InvariantCulture.CompareInfo;

        private ProductFamilyList(
            string root, PathOrigin rootOrigin, IEnumerable<FamilyFolder> companies, int unreadableFolders, string problem, bool needsPassword,
            string searchText)
        {
            Root = root;
            RootOrigin = rootOrigin;
            Companies = (companies ?? Enumerable.Empty<FamilyFolder>()).ToList().AsReadOnly();
            UnreadableFolders = unreadableFolders;
            Problem = problem;
            NeedsPassword = needsPassword;
            SearchText = searchText;
        }

        /// <summary>The folder that holds the companies' folders; null when it isn't known.</summary>
        public string Root { get; }

        /// <summary>Where <see cref="Root"/> is set: on Studio's Settings page, or in this PC's own connection file.</summary>
        public PathOrigin RootOrigin { get; }

        /// <summary>Nothing could be listed because the database password has to be entered on this PC first.</summary>
        public bool NeedsPassword { get; }

        /// <summary>The companies with at least one family; each one's <see cref="FamilyFolder.Folders"/> are its products.</summary>
        public IReadOnlyList<FamilyFolder> Companies { get; }

        /// <summary>How many folders couldn't be read, and so are left out.</summary>
        public int UnreadableFolders { get; }

        /// <summary>Why nothing could be listed, in plain words; null when the folders were read.</summary>
        public string Problem { get; }

        public bool IsRead => Problem == null;

        /// <summary>What <see cref="Search"/> looked for; null for the whole list.</summary>
        public string SearchText { get; }

        public int FamilyCount => Companies.Sum(company => company.FamilyCount);

        public int ProductCount => Companies.Sum(company => company.Folders.Count);

        /// <summary>Whether the tab shows it all open: a search's, or a list of up to 30 families. Otherwise only the companies are.</summary>
        public bool StartsAllOpen => SearchText != null || FamilyCount <= OpenAllUpTo;

        internal static ProductFamilyList Read(
            string root, IEnumerable<FamilyFolder> companies, int unreadableFolders, PathOrigin rootOrigin = PathOrigin.Studio) =>
            new ProductFamilyList(root, rootOrigin, companies, unreadableFolders, null, false, null);

        internal static ProductFamilyList Failed(
            string root, string problem, PathOrigin rootOrigin = PathOrigin.Studio, bool needsPassword = false) =>
            new ProductFamilyList(root, rootOrigin, null, 0, problem, needsPassword, null);

        /// <summary>
        /// What has the text in its name, ignoring case and accents, so "korper" finds "Hohlkörperdecke": a company or product
        /// whose name has it keeps all it has; otherwise only what has it below. Blank text gives the list as it is.
        /// </summary>
        public ProductFamilyList Search(string text)
        {
            string wanted = (text ?? "").Trim();
            if (wanted.Length == 0 || !IsRead)
                return this;

            var companies = new List<FamilyFolder>();
            foreach (FamilyFolder company in Companies)
            {
                FamilyFolder kept = Holds(company.Name, wanted) ? company : Matching(company, wanted);
                if (kept != null)
                    companies.Add(kept);
            }
            return new ProductFamilyList(Root, RootOrigin, companies, UnreadableFolders, null, false, wanted);
        }

        // The folder with only what has the text below it; null when nothing does.
        private static FamilyFolder Matching(FamilyFolder folder, string wanted)
        {
            var folders = new List<FamilyFolder>();
            foreach (FamilyFolder inner in folder.Folders)
            {
                FamilyFolder kept = Holds(inner.Name, wanted) ? inner : Matching(inner, wanted);
                if (kept != null)
                    folders.Add(kept);
            }
            List<ProductFamily> families = folder.Families.Where(family => Holds(family.Name, wanted)).ToList();
            return folders.Count == 0 && families.Count == 0 ? null : folder.With(folders, families);
        }

        private static bool Holds(string name, string wanted) =>
            Compare.IndexOf(name ?? "", wanted, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
    }
}
