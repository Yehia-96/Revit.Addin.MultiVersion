// Shared source: keep identical in Revit.Addin.2024 / .2026 / .2027 apart from the namespace year.
// C# 7.3 / net48 floor - see PlanungsdatenbankLayout.cs for the full restriction list.
// Without Revit, so it's under tests: MH.RevitTools.Database.Tests\ExcelImport.
using System;
using System.IO;
using System.Text;

namespace Revit.Addin._2027.Services.Planungsdatenbank
{
    /// <summary>
    /// The add-in's own shared parameter file, which the Planungsdatenbank's parameters are made in (PARAMETER_PREFIXES.md,
    /// decision 12). Its definitions come from the workbook's Parameterliste, with the GUIDs from their names, so a new file gives
    /// the same parameters as the one before it.
    /// </summary>
    internal static class OwnParameterFile
    {
        internal const string FileName = "MH Parameterliste.txt";

        // An empty one, as Revit and Studio write it.
        private const string Empty =
            "# This is a Revit shared parameter file.\r\n" +
            "# Do not edit manually.\r\n" +
            "*META\tVERSION\tMINVERSION\r\n" +
            "META\t2\t1\r\n" +
            "*GROUP\tID\tNAME\r\n" +
            "*PARAM\tGUID\tNAME\tDATATYPE\tDATACATEGORY\tGROUP\tVISIBLE\tDESCRIPTION\tUSERMODIFIABLE\tHIDEWHENNOVALUE\r\n";

        /// <summary>In the local application data of the user running Revit: <c>%LOCALAPPDATA%\MH\RevitTools\</c>.</summary>
        internal static string DefaultPath
        {
            get { return In(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)); }
        }

        internal static string In(string localAppData)
        {
            return Path.Combine(localAppData, "MH", "RevitTools", FileName);
        }

        /// <summary>Makes it empty, with its folder, in UTF-16 as Revit writes it. One that's there stays as it is.</summary>
        internal static void Create(string path)
        {
            if (File.Exists(path)) return;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, Empty, Encoding.Unicode);
        }
    }
}
