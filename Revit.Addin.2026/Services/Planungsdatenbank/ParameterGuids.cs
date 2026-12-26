// Shared source: keep identical in Revit.Addin.2024 / .2026 / .2027 apart from the namespace year.
// C# 7.3 / net48 floor - see PlanungsdatenbankLayout.cs for the full restriction list.
// Without Revit, so it's under tests: MH.RevitTools.Database.Tests\ExcelImport.
using System;
using System.Security.Cryptography;
using System.Text;

namespace Revit.Addin._2026.Services.Planungsdatenbank
{
    /// <summary>
    /// A parameter's GUID, made from its Revit name: a name-based UUID, version 5 (SHA-1, RFC 9562), in MH's namespace.
    /// <para>
    /// Studio and the add-in each make it this way, so they give a parameter the same GUID without either reading the other's,
    /// and a model set up from the workbook fits the database. PARAMETER_PREFIXES.md, "GUIDs", has the rule and the GUIDs every
    /// tool's tests check.
    /// </para>
    /// </summary>
    internal static class ParameterGuids
    {
        /// <summary>MH's, made on 2026-12-02. Another would give every parameter another GUID.</summary>
        internal static readonly Guid Namespace = new Guid("a1954e5b-cfc2-407e-8091-8d7479c4e753");

        /// <summary>The GUID for a Revit name, taken without spaces at either end, in Unicode's composed form, with its case.</summary>
        /// <exception cref="ArgumentException">The name is blank.</exception>
        internal static Guid For(string revitName)
        {
            if (string.IsNullOrWhiteSpace(revitName))
                throw new ArgumentException("A parameter's GUID needs its name.", "revitName");
            return NameBased(Namespace, revitName.Trim().Normalize(NormalizationForm.FormC));
        }

        /// <summary>The standard's version 5, for any namespace and name.</summary>
        internal static Guid NameBased(Guid space, string name)
        {
            byte[] spaceBytes = InStandardOrder(space.ToByteArray());
            byte[] nameBytes = Encoding.UTF8.GetBytes(name);
            var hashed = new byte[spaceBytes.Length + nameBytes.Length];
            Buffer.BlockCopy(spaceBytes, 0, hashed, 0, spaceBytes.Length);
            Buffer.BlockCopy(nameBytes, 0, hashed, spaceBytes.Length, nameBytes.Length);

            byte[] hash;
            using (SHA1 sha1 = SHA1.Create())
                hash = sha1.ComputeHash(hashed);

            var bytes = new byte[16];
            Array.Copy(hash, bytes, bytes.Length);
            bytes[6] = (byte)((bytes[6] & 0x0F) | 0x50); // version 5
            bytes[8] = (byte)((bytes[8] & 0x3F) | 0x80); // the standard's variant
            return new Guid(InStandardOrder(bytes));
        }

        // .NET holds a GUID's first three parts with their bytes the other way round from the standard. Turning them round is its
        // own undoing, so this serves both ways.
        private static byte[] InStandardOrder(byte[] bytes)
        {
            var turned = (byte[])bytes.Clone();
            Array.Reverse(turned, 0, 4);
            Array.Reverse(turned, 4, 2);
            Array.Reverse(turned, 6, 2);
            return turned;
        }
    }
}
