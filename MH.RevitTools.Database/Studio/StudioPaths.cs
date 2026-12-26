using System;
using System.IO;
using MH.RevitTools.Database.Connection;
using MH.RevitTools.Database.Link;

namespace MH.RevitTools.Database.Studio
{
    /// <summary>
    /// The two paths Studio's Settings page sets (Administration → Settings; step 14): the folder for product files and the
    /// master shared parameter file. Studio makes the product folders and writes the master file where they say, so the add-in
    /// follows them. A line of this PC's own connection file counts instead, as for a developer's test folder; otherwise
    /// Studio's setting does, read from the database. A path that isn't stored there, or is blank, is Studio's default,
    /// exactly as Studio has it (AppSettingsSnapshot.From with AppSettingsService.DefaultsFor): under its development share
    /// on LocalDB, under the office's share on any other server.
    /// </summary>
    public static class StudioPaths
    {
        /// <summary>Studio's OfficeShare.</summary>
        public const string OfficeShare = @"\\CADSQL.mh-frlg.local\PLDB";

        /// <summary>Studio's ProductFilesBelowShare.</summary>
        public const string ProductFilesBelowShare = @"01.Datenbank\01.Daten\01.Produkt";

        /// <summary>Studio's RevitFileBelowShare.</summary>
        public const string MasterFileBelowShare = @"01.Datenbank\MH_Parameter.txt";

        private const string ProductFiles = "the folder for product files";
        private const string MasterFile = "the master shared parameter file";

        /// <summary>
        /// The folder for product files that counts. Studio's settings are read only when the connection file doesn't say,
        /// with its settings: they need the database password, but no Studio sign-in, as they're no project's data.
        /// </summary>
        /// <param name="file">The connection file; its "productFilesRoot" counts instead of Studio's setting.</param>
        /// <param name="readStudio">Reads Studio's settings from the file's database.</param>
        public static SettingPath ProductFilesRoot(ConnectionFileResult file, Func<StudioSettings> readStudio) =>
            ProductFilesRoot(file, readStudio, LocalAppData());

        /// <summary>
        /// The master shared parameter file that counts. Studio's settings are read only when the connection file doesn't
        /// say.
        /// </summary>
        /// <param name="file">The connection file; its "masterParameterFile" counts instead of Studio's setting.</param>
        /// <param name="settings">What <paramref name="readStudio"/> reads with: the file's, with a password entered since.</param>
        /// <param name="readStudio">Reads Studio's settings from that database.</param>
        public static SettingPath MasterParameterFile(ConnectionFileResult file, ConnectionSettings settings, Func<StudioSettings> readStudio) =>
            MasterParameterFile(file, settings, readStudio, LocalAppData());

        internal static SettingPath ProductFilesRoot(ConnectionFileResult file, Func<StudioSettings> readStudio, string localAppData)
        {
            if (file == null)
                throw new ArgumentNullException(nameof(file));
            return Find(file, file.ProductFilesRoot, file.ProductFilesRootProblem, file.Settings, readStudio,
                stored => stored.ProductFilesRoot, ProductFilesBelowShare, ProductFiles, localAppData);
        }

        internal static SettingPath MasterParameterFile(
            ConnectionFileResult file, ConnectionSettings settings, Func<StudioSettings> readStudio, string localAppData)
        {
            if (file == null)
                throw new ArgumentNullException(nameof(file));
            SettingPath found = Find(file, file.MasterParameterFile, file.MasterParameterFileProblem, settings ?? file.Settings, readStudio,
                stored => stored.RevitSharedParameterFile, MasterFileBelowShare, MasterFile, localAppData);
            // Anything else would be looked for wherever Revit happens to be. The Families tab checks its folder itself.
            return found.IsKnown && !IsFullPath(found.Path) ? SettingPath.Unknown(MasterFileNotAFullPath(found)) : found;
        }

        /// <summary>Says where to put it right: on Studio's Settings page, or in this PC's own connection file.</summary>
        internal static string MasterFileNotAFullPath(SettingPath path) =>
            "The master shared parameter file, " + path.Path + ", isn't a full path. "
            + (path.Origin == PathOrigin.ConnectionFile
                ? "\"masterParameterFile\" in this computer's connection file needs one"
                : "Studio's setting, on Administration → Settings, needs one")
            + ", like \\\\server\\share\\MH_Parameter.txt.";

        /// <summary>
        /// A path as Studio has it: the stored one, trimmed; one that isn't stored, or is blank, is Studio's default below
        /// <see cref="ShareFor"/>.
        /// </summary>
        public static string AsStudioHasIt(string stored, string belowShare, string server, string localAppData) =>
            string.IsNullOrWhiteSpace(stored) ? Path.Combine(ShareFor(server, localAppData), belowShare) : stored.Trim();

        /// <summary>The share Studio's defaults are under: its development share on LocalDB, the office's on any other server.</summary>
        public static string ShareFor(string server, string localAppData) =>
            IsLocalDb(server) ? DevelopmentShare(localAppData) : OfficeShare;

        /// <summary>Studio's IsLocalDb: LocalDB, which on this team is only ever the development database.</summary>
        public static bool IsLocalDb(string server)
        {
            string trimmed = (server ?? "").Trim();
            return trimmed.StartsWith("(localdb)", StringComparison.OrdinalIgnoreCase)
                || trimmed.IndexOf(@"\pipe\LOCALDB#", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>
        /// Studio's DevelopmentShare, its stand-in for the office's share on a developer's PC: "MH Database Studio\Development
        /// share\PLDB" in the user's local application data, or in the temp folder when that isn't a full path.
        /// </summary>
        public static string DevelopmentShare(string localAppData) =>
            Path.Combine(IsFullPath(localAppData) ? localAppData : Path.GetTempPath(), "MH Database Studio", "Development share", "PLDB");

        internal static string NoPassword(string what) =>
            "Studio's settings in the database say where " + what + " is, and the database password hasn't been entered on this "
            + "computer yet.";

        internal static string Unread(string what, string reason) =>
            "Studio's settings in the database say where " + what + " is, and they couldn't be read: " + reason;

        private static SettingPath Find(
            ConnectionFileResult file, string ownLine, string ownLineProblem, ConnectionSettings settings, Func<StudioSettings> readStudio,
            Func<StudioSettings, string> stored, string belowShare, string what, string localAppData)
        {
            if (readStudio == null)
                throw new ArgumentNullException(nameof(readStudio));
            if (!file.IsLoaded)
                return SettingPath.Unknown(file.Problem);
            // A wrong line stops what uses it, and says so; quietly taking Studio's setting would hide the mistake.
            if (ownLineProblem != null)
                return SettingPath.Unknown(ownLineProblem);
            if (!string.IsNullOrWhiteSpace(ownLine))
                return SettingPath.Known(ownLine, PathOrigin.ConnectionFile);
            if (settings.NeedsPassword)
                return SettingPath.Unknown(NoPassword(what), true);

            StudioSettings read;
            try
            {
                read = readStudio() ?? StudioSettings.None;
            }
            catch (LinkDatabaseException ex)
            {
                return SettingPath.Unknown(Unread(what, ex.Message), ex.IsLoginRefused);
            }
            return SettingPath.Known(AsStudioHasIt(stored(read), belowShare, settings.Server, localAppData), PathOrigin.Studio);
        }

        private static string LocalAppData() => Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        // Studio's Path.IsPathFullyQualified, for .NET Framework too: a drive's (C:\…) or a share's (\\server\…).
        private static bool IsFullPath(string path) =>
            !string.IsNullOrEmpty(path)
            && ((path.Length >= 2 && IsSeparator(path[0]) && IsSeparator(path[1]))
                || (path.Length >= 3 && char.IsLetter(path[0]) && path[1] == ':' && IsSeparator(path[2])));

        private static bool IsSeparator(char c) => c == '\\' || c == '/';
    }
}
