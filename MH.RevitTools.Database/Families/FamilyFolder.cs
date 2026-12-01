using System.Collections.Generic;
using System.Linq;

namespace MH.RevitTools.Database.Families
{
    /// <summary>What a folder in the list is.</summary>
    public enum FamilyFolderKind
    {
        /// <summary>A company's folder, named by its Firmen-ID.</summary>
        Company,

        /// <summary>A product's folder, named by its Produkt-ID. It holds what its BIM folder has.</summary>
        Product,

        /// <summary>A folder inside a product's BIM folder.</summary>
        Folder,
    }

    /// <summary>A folder in the list: the families in it, and the folders below it that have any.</summary>
    public sealed class FamilyFolder
    {
        public FamilyFolder(
            FamilyFolderKind kind, string name, string fullPath, IEnumerable<FamilyFolder> folders, IEnumerable<ProductFamily> families)
        {
            Kind = kind;
            Name = name ?? "";
            FullPath = fullPath ?? "";
            Folders = (folders ?? Enumerable.Empty<FamilyFolder>()).ToList().AsReadOnly();
            Families = (families ?? Enumerable.Empty<ProductFamily>()).ToList().AsReadOnly();
            FamilyCount = Families.Count + Folders.Sum(folder => folder.FamilyCount);
        }

        public FamilyFolderKind Kind { get; }

        public string Name { get; }

        /// <summary>Where it is. A product's is its own folder, not its BIM folder.</summary>
        public string FullPath { get; }

        /// <summary>A company's are its products; a product's and a folder's, the folders inside.</summary>
        public IReadOnlyList<FamilyFolder> Folders { get; }

        public IReadOnlyList<ProductFamily> Families { get; }

        /// <summary>Its families and those of all the folders below it.</summary>
        public int FamilyCount { get; }

        internal FamilyFolder With(IEnumerable<FamilyFolder> folders, IEnumerable<ProductFamily> families) =>
            new FamilyFolder(Kind, Name, FullPath, folders, families);
    }
}
