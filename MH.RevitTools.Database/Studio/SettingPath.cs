using System;

namespace MH.RevitTools.Database.Studio
{
    /// <summary>A path as it counts on this PC (<see cref="StudioPaths"/>) and where it came from; or why it isn't known.</summary>
    public sealed class SettingPath
    {
        private SettingPath(string path, PathOrigin origin, string problem, bool needsPassword)
        {
            Path = path;
            Origin = origin;
            Problem = problem;
            NeedsPassword = needsPassword;
        }

        /// <summary>The path, trimmed; null when <see cref="Problem"/> says why it isn't known.</summary>
        public string Path { get; }

        public PathOrigin Origin { get; }

        /// <summary>Why the path isn't known, in plain words; null when it is.</summary>
        public string Problem { get; }

        /// <summary>It isn't known because the database password has to be entered on this PC first.</summary>
        public bool NeedsPassword { get; }

        public bool IsKnown => Problem == null;

        public static SettingPath Known(string path, PathOrigin origin)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("A path is required.", nameof(path));
            return new SettingPath(path.Trim(), origin, null, false);
        }

        public static SettingPath Unknown(string problem, bool needsPassword = false)
        {
            if (string.IsNullOrWhiteSpace(problem))
                throw new ArgumentException("Say why the path isn't known.", nameof(problem));
            return new SettingPath(null, PathOrigin.Studio, problem, needsPassword);
        }
    }
}
