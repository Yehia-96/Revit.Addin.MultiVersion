using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using MH.RevitTools.Database.Studio;

namespace MH.RevitTools.Database.Families
{
    /// <summary>
    /// Reads the families in Studio's product folders: <c>&lt;root&gt;\&lt;Firmen-ID&gt;\&lt;Produkt-ID&gt;\BIM</c>, and the
    /// folders inside BIM. Studio makes a product's folder with ZUL, DAT, CAD, BIM, FOT and _Archiv (its ProductFolderService);
    /// only BIM is read. The root is the folder for product files that counts (<see cref="StudioPaths.ProductFilesRoot"/>). It
    /// may be a share, so it's asked first whether it answers, and every folder costs one look. Run it off Revit's main thread.
    /// </summary>
    public static class ProductFamilyFolders
    {
        /// <summary>The folder in a product's folder that holds its BIM files.</summary>
        public const string BimFolder = "BIM";

        public const string FamilyExtension = ".rfa";

        /// <summary>How long the root may take to answer before it counts as not reachable, as in Studio.</summary>
        public static readonly TimeSpan ReachTimeout = TimeSpan.FromSeconds(3);

        // Folders inside a BIM folder deeper than this aren't read: they'd hardly be a product's families any more, and a link
        // between folders that leads round in a circle ends here.
        private const int MaxDepth = 8;

        // What Revit calls a backup copy, "Name.0001.rfa", without its ".rfa".
        private static readonly Regex BackupCopy = new Regex(@"^(?<family>.+)\.\d{4}$", RegexOptions.CultureInvariant);

        private static readonly StringComparer NameOrder = StringComparer.Create(CultureInfo.InvariantCulture, true);

        /// <summary>The families under the folder that counts; one that isn't known says why, and whether the password is missing.</summary>
        public static ProductFamilyList Read(SettingPath root)
        {
            if (root == null)
                throw new ArgumentNullException(nameof(root));
            return root.IsKnown
                ? Read(root.Path, root.Origin, ReachTimeout, Directory.Exists)
                : ProductFamilyList.Failed(null, root.Problem, root.Origin, root.NeedsPassword);
        }

        internal static ProductFamilyList Read(string root, PathOrigin origin = PathOrigin.Studio) =>
            Read(root, origin, ReachTimeout, Directory.Exists);

        internal static ProductFamilyList Read(string root, PathOrigin origin, TimeSpan reachTimeout, Func<string, bool> folderExists)
        {
            string trimmed = (root ?? "").Trim();
            if (trimmed.Length == 0)
                return ProductFamilyList.Failed(null, FamilyListTexts.NoRoot, origin);
            if (!IsFullPath(trimmed))
                return ProductFamilyList.Failed(trimmed, FamilyListTexts.NotAFullPath(trimmed, origin), origin);

            bool? exists = Answers(trimmed, reachTimeout, folderExists);
            if (exists == null)
                return ProductFamilyList.Failed(trimmed, FamilyListTexts.NotAnswering(trimmed), origin);
            if (exists == false)
                return ProductFamilyList.Failed(trimmed, FamilyListTexts.NotThere(trimmed), origin);

            int unreadable = 0;
            DirectoryInfo[] companyFolders = Folders(Entries(trimmed, false, ref unreadable));
            if (companyFolders == null)
                return ProductFamilyList.Failed(trimmed, FamilyListTexts.CantOpen(trimmed), origin);

            var companies = new List<FamilyFolder>();
            foreach (DirectoryInfo company in companyFolders)
            {
                var products = new List<FamilyFolder>();
                foreach (DirectoryInfo product in Folders(Entries(company.FullName, false, ref unreadable)) ?? new DirectoryInfo[0])
                {
                    FamilyFolder bim = ReadFolder(Path.Combine(product.FullName, BimFolder), 0, ref unreadable);
                    if (bim != null)
                        products.Add(new FamilyFolder(FamilyFolderKind.Product, product.Name, product.FullName, bim.Folders, bim.Families));
                }
                if (products.Count > 0)
                    companies.Add(new FamilyFolder(FamilyFolderKind.Company, company.Name, company.FullName, products, null));
            }
            return ProductFamilyList.Read(trimmed, companies, unreadable, origin);
        }

        // The folder with its families and the folders inside that have any; null when it has none, or isn't there.
        private static FamilyFolder ReadFolder(string path, int depth, ref int unreadable)
        {
            FileSystemInfo[] entries = Entries(path, true, ref unreadable);
            if (entries == null)
                return null;

            var fileNames = new HashSet<string>(entries.OfType<FileInfo>().Select(file => file.Name), StringComparer.OrdinalIgnoreCase);
            List<ProductFamily> families = entries.OfType<FileInfo>()
                .Where(file => IsFamily(file.Name, fileNames))
                .Select(file => new ProductFamily(file.FullName))
                .OrderBy(family => family.Name, NameOrder)
                .ToList();

            var folders = new List<FamilyFolder>();
            if (depth < MaxDepth)
            {
                foreach (DirectoryInfo inner in Folders(entries))
                {
                    FamilyFolder read = ReadFolder(inner.FullName, depth + 1, ref unreadable);
                    if (read != null)
                        folders.Add(read);
                }
            }

            return families.Count == 0 && folders.Count == 0
                ? null
                : new FamilyFolder(FamilyFolderKind.Folder, Path.GetFileName(path), path, folders, families);
        }

        // A family file, unless it's Revit's backup copy of a family beside it: "Name.0001.rfa" next to "Name.rfa".
        private static bool IsFamily(string fileName, ISet<string> fileNamesBeside)
        {
            if (!string.Equals(Path.GetExtension(fileName), FamilyExtension, StringComparison.OrdinalIgnoreCase))
                return false;
            Match backup = BackupCopy.Match(Path.GetFileNameWithoutExtension(fileName));
            return !(backup.Success && fileNamesBeside.Contains(backup.Groups["family"].Value + FamilyExtension));
        }

        // The folders among the entries, by name. Links to folders elsewhere count as folders: a share may have them.
        private static DirectoryInfo[] Folders(FileSystemInfo[] entries) =>
            entries?.OfType<DirectoryInfo>().OrderBy(folder => folder.Name, NameOrder).ToArray();

        // What the folder holds; null when it can't be read, which is counted. One that isn't there is only counted when it should be.
        private static FileSystemInfo[] Entries(string path, bool mayBeMissing, ref int unreadable)
        {
            try
            {
                return new DirectoryInfo(path).GetFileSystemInfos();
            }
            catch (DirectoryNotFoundException) when (mayBeMissing)
            {
                return null;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is SecurityException)
            {
                unreadable++;
                return null;
            }
        }

        // Whether the folder is there; null when it doesn't say so in time. A share that's down mustn't keep the list waiting.
        private static bool? Answers(string root, TimeSpan timeout, Func<string, bool> folderExists)
        {
            Task<bool> probe = Task.Run(() => folderExists(root));
            try
            {
                return probe.Wait(timeout) ? probe.Result : (bool?)null;
            }
            catch (AggregateException)
            {
                return false;
            }
        }

        // A drive's (C:\…) or a share's (\\server\share\…). Anything else would depend on where Revit happens to be.
        private static bool IsFullPath(string path) =>
            path.StartsWith(@"\\", StringComparison.Ordinal)
            || (path.Length >= 3 && char.IsLetter(path[0]) && path[1] == ':' && (path[2] == '\\' || path[2] == '/'));
    }
}
