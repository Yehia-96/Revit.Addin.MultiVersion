using System;
using System.IO;

namespace MH.RevitTools.Database.Families
{
    /// <summary>A family file in a product's BIM folder.</summary>
    public sealed class ProductFamily
    {
        public ProductFamily(string fullPath)
        {
            if (string.IsNullOrWhiteSpace(fullPath))
                throw new ArgumentException("A path is required.", nameof(fullPath));
            FullPath = fullPath;
            Name = Path.GetFileNameWithoutExtension(fullPath);
        }

        /// <summary>The file's name without ".rfa", which is what Revit calls the family once it's loaded.</summary>
        public string Name { get; }

        public string FullPath { get; }
    }
}
