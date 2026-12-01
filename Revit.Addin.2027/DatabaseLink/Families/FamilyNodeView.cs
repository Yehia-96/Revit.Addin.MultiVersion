using MH.RevitTools.Database.Families;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace Revit.Addin._2027.DatabaseLink.Families
{
    /// <summary>A line of the Families tab's list: a company, a product, a folder inside a product's BIM folder, or a family.</summary>
    public sealed class FamilyNodeView : INotifyPropertyChanged
    {
        private bool _isExpanded;

        private FamilyNodeView(
            string name, string fullPath, bool isFamily, bool isCompany, int familyCount, IReadOnlyList<FamilyNodeView> children, bool isExpanded)
        {
            Name = name;
            FullPath = fullPath;
            IsFamily = isFamily;
            IsCompany = isCompany;
            CountText = isFamily ? "" : familyCount.ToString();
            Children = children;
            _isExpanded = isExpanded;
        }

        public event PropertyChangedEventHandler PropertyChanged;

        public string Name { get; }

        /// <summary>The family's file, or the folder.</summary>
        public string FullPath { get; }

        public bool IsFamily { get; }

        public bool IsFolder => !IsFamily;

        public bool IsCompany { get; }

        /// <summary>How many families a folder has, also below it; empty for a family.</summary>
        public string CountText { get; }

        /// <summary>A folder's folders first, then its families.</summary>
        public IReadOnlyList<FamilyNodeView> Children { get; }

        public bool IsExpanded
        {
            get => _isExpanded;
            set
            {
                if (_isExpanded == value)
                    return;
                _isExpanded = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsExpanded)));
            }
        }

        /// <summary>A company's line with all below it. Companies start open; the rest only with <paramref name="openAll"/>.</summary>
        public static FamilyNodeView Company(FamilyFolder company, bool openAll) => From(company, true, openAll);

        private static FamilyNodeView From(FamilyFolder folder, bool isCompany, bool openAll)
        {
            List<FamilyNodeView> children = folder.Folders.Select(inner => From(inner, false, openAll))
                .Concat(folder.Families.Select(Family))
                .ToList();
            return new FamilyNodeView(folder.Name, folder.FullPath, false, isCompany, folder.FamilyCount, children, isCompany || openAll);
        }

        private static FamilyNodeView Family(ProductFamily family) =>
            new FamilyNodeView(family.Name, family.FullPath, true, false, 0, new FamilyNodeView[0], false);
    }
}
