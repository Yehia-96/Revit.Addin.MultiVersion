// Without Revit, so it's under tests: MH.RevitTools.Database.Tests\ExcelImport, with DatabaseIfcPsets, which makes them.
using MH.RevitTools.Database.Checking;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Revit.Addin._2027.DatabaseLink
{
    /// <summary>
    /// One parameter whose IFC property set changed when the Database pane wrote the IFC export's file from the MH database
    /// again (<see cref="DatabaseIfcPsets"/>). Immutable.
    /// </summary>
    public sealed class IfcPsetChange
    {
        internal IfcPsetChange(string parameter, string from, string to)
        {
            Parameter = parameter;
            From = from;
            To = to;
        }

        /// <summary>Its name in Revit, as the file has it, e.g. "BAU-GEO-Dicke".</summary>
        public string Parameter { get; }

        /// <summary>The property set the file had it in; null when it had it in none.</summary>
        public string From { get; }

        /// <summary>The property set the file has it in now; null when it has it in none.</summary>
        public string To { get; }

        /// <summary>
        /// What changed, as the pane says it: "Bauteilinformation → Geometrie", "now in Geometrie", or "no longer in a property
        /// set (was in Bauteilinformation)".
        /// </summary>
        public string Detail
        {
            get
            {
                if (From == null) return "now in " + To;
                if (To == null) return "no longer in a property set (was in " + From + ")";
                return From + " → " + To;
            }
        }
    }

    /// <summary>
    /// The parameters whose IFC property set changed since they were last ticked off, as the Database pane wrote the IFC
    /// export's file from the MH database, and when it last did (PARAMETER_PREFIXES.md, P6; Yehia, 2026-12-06: "a section that
    /// gives feedback of the Pset, if the Pset has changed for some parameters, it states them"). The pane lists them until
    /// they're ticked off (Yehia, 2026-12-08: "a check mark, that when pressed confirms that the user has acknlowdged the
    /// changes, created the Psets in the IFC navigator window"). Immutable.
    /// </summary>
    public sealed class IfcPsetChanges
    {
        // The line that starts a block, as the IFC export reads the file.
        private const string BlockStart = "PropertySet:";

        public IfcPsetChanges(IReadOnlyList<IfcPsetChange> changes, DateTime writtenUtc)
        {
            Changes = changes ?? throw new ArgumentNullException(nameof(changes));
            WrittenUtc = writtenUtc;
        }

        public IReadOnlyList<IfcPsetChange> Changes { get; }

        public DateTime WrittenUtc { get; }

        /// <summary>The pane section's title, e.g. "IFC property sets changed · 3 parameters".</summary>
        public string Title
        {
            get { return "IFC property sets changed · " + PaneTexts.Count(Changes.Count, "parameter", "parameters"); }
        }

        /// <summary>The line under it, e.g. "Written to “MH IFC Psets (database).txt” today 14:32."</summary>
        public string Text(DateTime nowUtc, TimeZoneInfo timeZone)
        {
            return "Written to “" + DatabaseIfcPsets.FileName + "” " + PaneTexts.WhenInSentence(WrittenUtc, nowUtc, timeZone) + ".";
        }

        /// <summary>
        /// These with a newer file's <paramref name="later"/> changes, as the pane keeps them until they're ticked off: one in
        /// both goes from where these had it to where the newer file has it, and drops out when that's where it was; one only
        /// in the newer file's comes last. <paramref name="writtenUtc"/> is the newer file's.
        /// </summary>
        internal IfcPsetChanges With(IReadOnlyList<IfcPsetChange> later, DateTime writtenUtc)
        {
            if (later == null) throw new ArgumentNullException(nameof(later));

            var all = new List<IfcPsetChange>(Changes);
            foreach (IfcPsetChange change in later)
            {
                int at = all.FindIndex(earlier => string.Equals(earlier.Parameter, change.Parameter, StringComparison.Ordinal));
                if (at < 0)
                    all.Add(change);
                else if (string.Equals(all[at].From, change.To, StringComparison.Ordinal))
                    all.RemoveAt(at);
                else
                    all[at] = new IfcPsetChange(change.Parameter, all[at].From, change.To);
            }
            return new IfcPsetChanges(all, writtenUtc);
        }

        /// <summary>
        /// The parameters <paramref name="after"/> gives another property set than <paramref name="before"/> did, both a file's
        /// text: first those in the new file, in its order, then those it no longer has, in the old one's. A parameter in a set
        /// for elements and in one for materials counts once, with the elements'. Nothing else counts: a property's IFC type,
        /// the order, or the first lines.
        /// </summary>
        internal static IReadOnlyList<IfcPsetChange> Between(string before, string after)
        {
            if (before == null) throw new ArgumentNullException(nameof(before));
            if (after == null) throw new ArgumentNullException(nameof(after));

            List<KeyValuePair<string, string>> was = PsetsIn(before);
            List<KeyValuePair<string, string>> now = PsetsIn(after);
            Dictionary<string, string> wasByName = was.ToDictionary(parameter => parameter.Key, parameter => parameter.Value, StringComparer.Ordinal);
            var nowNames = new HashSet<string>(now.Select(parameter => parameter.Key), StringComparer.Ordinal);

            var changes = new List<IfcPsetChange>();
            foreach (KeyValuePair<string, string> parameter in now)
            {
                string from;
                if (!wasByName.TryGetValue(parameter.Key, out from))
                    changes.Add(new IfcPsetChange(parameter.Key, null, parameter.Value));
                else if (!string.Equals(from, parameter.Value, StringComparison.Ordinal))
                    changes.Add(new IfcPsetChange(parameter.Key, from, parameter.Value));
            }
            changes.AddRange(was
                .Where(parameter => !nowNames.Contains(parameter.Key))
                .Select(parameter => new IfcPsetChange(parameter.Key, parameter.Value, null)));
            return changes;
        }

        // Each parameter's Revit name and its property set, in the file's order, once each: the elements' blocks come first.
        // As the IFC export reads it, a line without the Revit name is the property's own name.
        private static List<KeyValuePair<string, string>> PsetsIn(string text)
        {
            var psets = new List<KeyValuePair<string, string>>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            string pset = null;
            foreach (string line in text.Split('\n'))
            {
                // "PropertySet:\tBauteilinformation\tI\tIfcElement", then "\tDicke\tLength\tBAU-GEO-Dicke" for each.
                string[] fields = line.TrimEnd('\r').Split('\t');
                if (fields[0] == BlockStart)
                {
                    pset = fields.Length > 1 && fields[1].Length > 0 ? fields[1] : null;
                    continue;
                }
                if (pset == null || fields[0].Length > 0 || fields.Length < 3)
                    continue;
                string name = fields.Length > 3 && fields[3].Length > 0 ? fields[3] : fields[1];
                if (name.Length > 0 && seen.Add(name))
                    psets.Add(new KeyValuePair<string, string>(name, pset));
            }
            return psets;
        }
    }
}
