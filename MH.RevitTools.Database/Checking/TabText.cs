using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace MH.RevitTools.Database.Checking
{
    /// <summary>
    /// Rows as tab-separated text, the way Excel takes them from the clipboard: the headings, then a line per row. A cell
    /// with a tab, a line break or a quote is quoted as Excel quotes it, so it stays one cell.
    /// </summary>
    internal static class TabText
    {
        /// <summary>Between lines, as Windows and Excel take it.</summary>
        internal const string NewLine = "\r\n";

        private static readonly char[] Special = { '\t', '\r', '\n', '"' };

        internal static string Of(IEnumerable<string> headings, IEnumerable<IEnumerable<string>> rows)
        {
            var text = new StringBuilder();
            Line(text, headings);
            foreach (IEnumerable<string> row in rows)
                Line(text, row);
            return text.ToString();
        }

        private static void Line(StringBuilder text, IEnumerable<string> cells) =>
            text.Append(string.Join("\t", cells.Select(Cell))).Append(NewLine);

        private static string Cell(string cell)
        {
            if (string.IsNullOrEmpty(cell))
                return "";
            if (cell.IndexOfAny(Special) < 0)
                return cell;
            return "\"" + cell.Replace("\r\n", "\n").Replace('\r', '\n').Replace("\"", "\"\"") + "\"";
        }
    }
}
