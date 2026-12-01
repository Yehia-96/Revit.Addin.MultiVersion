namespace MH.RevitTools.Database.Connection
{
    /// <summary>The outcome of reading the connection file: the settings, or what's wrong in plain words.</summary>
    public sealed class ConnectionFileResult
    {
        private ConnectionFileResult(
            string source,
            ConnectionSettings settings,
            string masterParameterFile,
            string masterParameterFileProblem,
            string productFilesRoot,
            string productFilesRootProblem,
            string problem,
            bool isSavedPasswordRefused)
        {
            Source = source;
            Settings = settings;
            MasterParameterFile = masterParameterFile;
            MasterParameterFileProblem = masterParameterFileProblem;
            ProductFilesRoot = productFilesRoot;
            ProductFilesRootProblem = productFilesRootProblem;
            Problem = problem;
            IsSavedPasswordRefused = isSavedPasswordRefused;
        }

        /// <summary>Which file was read: its path, or <see cref="ConnectionFile.BuiltIn"/>.</summary>
        public string Source { get; }

        /// <summary>
        /// The settings; null when <see cref="Problem"/> says why not. They may still need the password
        /// (<see cref="ConnectionSettings.NeedsPassword"/>).
        /// </summary>
        public ConnectionSettings Settings { get; }

        /// <summary>The server refused the password kept on this PC, so <see cref="Settings"/> need a new one.</summary>
        public bool IsSavedPasswordRefused { get; }

        /// <summary>
        /// The master shared parameter file as the file names it, with environment variables such as %LOCALAPPDATA% filled
        /// in; it counts instead of Studio's setting (<see cref="Studio.StudioPaths"/>). Null when the file doesn't name one,
        /// as the office's doesn't.
        /// </summary>
        public string MasterParameterFile { get; }

        /// <summary>
        /// What's wrong with "masterParameterFile", saying which file; null when nothing is. It only stops Check parameters:
        /// the file still counts for the database.
        /// </summary>
        public string MasterParameterFileProblem { get; }

        /// <summary>
        /// The folder that holds Studio's product folders as the file names it, with environment variables filled in; it
        /// counts instead of Studio's setting. Null when the file doesn't name one, as the office's doesn't.
        /// </summary>
        public string ProductFilesRoot { get; }

        /// <summary>
        /// What's wrong with "productFilesRoot", saying which file; null when nothing is. It only stops the Families tab: the file
        /// still counts for the database.
        /// </summary>
        public string ProductFilesRootProblem { get; }

        /// <summary>What's wrong, in plain words and saying which file; null when it was read.</summary>
        public string Problem { get; }

        public bool IsLoaded => Settings != null;

        internal static ConnectionFileResult Loaded(
            string source,
            ConnectionSettings settings,
            string masterParameterFile,
            string productFilesRoot = null,
            string productFilesRootProblem = null,
            string masterParameterFileProblem = null) =>
            new ConnectionFileResult(
                source, settings, masterParameterFile, masterParameterFileProblem, productFilesRoot, productFilesRootProblem, null, false);

        internal static ConnectionFileResult Failed(string source, string problem) =>
            new ConnectionFileResult(source, null, null, null, null, null, problem, false);

        internal ConnectionFileResult WithPassword(string password) =>
            new ConnectionFileResult(Source, Settings.WithPassword(password), MasterParameterFile, MasterParameterFileProblem,
                ProductFilesRoot, ProductFilesRootProblem, null, false);

        internal ConnectionFileResult WithRefusedPassword() =>
            new ConnectionFileResult(Source, Settings, MasterParameterFile, MasterParameterFileProblem,
                ProductFilesRoot, ProductFilesRootProblem, null, true);
    }
}
