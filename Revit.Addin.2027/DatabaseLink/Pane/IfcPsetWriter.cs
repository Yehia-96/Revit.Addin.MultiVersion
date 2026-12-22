// Without Revit, so it's under tests: MH.RevitTools.Database.Tests\ExcelImport.
using MH.RevitTools.Database.Checking;
using MH.RevitTools.Database.Link;
using Revit.Addin._2027.Services.Planungsdatenbank;
using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace Revit.Addin._2027.DatabaseLink.Pane
{
    /// <summary>Runs the work inside Revit once it's idle, with Revit's data types there to ask for.</summary>
    internal delegate void RunInRevit(Action<Func<RevitTypeCatalog>> work);

    /// <summary>
    /// When the pane writes the IFC export's property sets from the MH database (<see cref="DatabaseIfcPsets"/>,
    /// PARAMETER_PREFIXES.md, P6): once for each read of the database itself, a file of the add-in's own, never the model. A pull
    /// kept from an earlier session isn't one. Inside Revit, once it's idle, as only Revit knows the data types the parameters
    /// name (P8). Of the reads that wait for that only the newest is written, and never one older than what's written: the
    /// parameters are the whole database's, whichever project was read. A file that couldn't be written, as when the export has
    /// it open, is tried again at the next check. What was done is for the trace, as the kept pull's problems are, and the pane
    /// goes on. On Revit's main thread only.
    /// </summary>
    internal sealed class IfcPsetWriter
    {
        private readonly RunInRevit _inRevit;
        private readonly string _path;
        private readonly string _writer;
        private readonly Action<IReadOnlyList<IfcPsetChange>, DateTime> _changed;

        // The read that waits for Revit; null when none does.
        private CheckOutcome _waiting;

        // The data version last written.
        private long _writtenVersion = -1;

        // Revit's types stay the same while it runs, and reading them all takes a moment.
        private RevitTypeCatalog _revits;

        /// <param name="writer">For the file's first line, e.g. "MH RevitTools 5.4.0.0".</param>
        /// <param name="changed">
        /// Gets the parameters whose property set a new file changed, and when it was written, in UTC: for the pane's list.
        /// </param>
        public IfcPsetWriter(RunInRevit inRevit, string path, string writer, Action<IReadOnlyList<IfcPsetChange>, DateTime> changed)
        {
            _inRevit = inRevit ?? throw new ArgumentNullException(nameof(inRevit));
            _path = path ?? throw new ArgumentNullException(nameof(path));
            _writer = writer ?? throw new ArgumentNullException(nameof(writer));
            _changed = changed ?? throw new ArgumentNullException(nameof(changed));
        }

        /// <summary>Takes a check's outcome, and has its parameters written if they're from a new read.</summary>
        public void Write(CheckOutcome outcome)
        {
            if (outcome == null)
                throw new ArgumentNullException(nameof(outcome));
            // The versions only go up, whichever project or database was read.
            if (outcome.Data == null || outcome.DataFromCache || outcome.DataVersion <= _writtenVersion)
                return;

            bool isQueued = _waiting != null;
            if (!isQueued || outcome.DataVersion > _waiting.DataVersion)
                _waiting = outcome;
            if (!isQueued)
                _inRevit(WriteWaiting);
        }

        private void WriteWaiting(Func<RevitTypeCatalog> revits)
        {
            CheckOutcome outcome = _waiting;
            _waiting = null;

            bool tryAgain = false;
            IReadOnlyList<IfcPsetChange> changes = new IfcPsetChange[0];
            try
            {
                IReadOnlyList<LinkParameter> parameters = outcome.Data.Parameters;
                ListedTypes types = DatabaseTypes.Of(parameters, () => _revits ?? (_revits = revits()));
                DateTime read = (outcome.DataReadAtUtc ?? outcome.CheckedAtUtc).ToLocalTime();
                foreach (string line in DatabaseIfcPsets.WriteFor(
                    parameters, _path, _writer, DateTime.Now, outcome.Where, read, types, out tryAgain, out changes))
                    Trace.WriteLine("[Parameter Tools] " + line);
            }
            catch (Exception ex)
            {
                Trace.WriteLine("[Parameter Tools] The IFC property sets from the MH database weren't written: " + ex);
            }
            if (!tryAgain)
                _writtenVersion = outcome.DataVersion;
            if (changes.Count > 0)
                _changed(changes, DateTime.UtcNow);
        }
    }
}
