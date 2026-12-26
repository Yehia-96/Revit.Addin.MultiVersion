using System.Collections.Generic;
using Autodesk.Revit.DB;
using Revit.Addin._2024.Tables.Models;

namespace Revit.Addin._2024.Tables.Templates
{
    /// <summary>
    /// Contract for a fixed-format table. A template defines (a) which elements belong to the
    /// table, (b) the parameter that groups them, (c) the key that tells its rows apart and
    /// orders them within a group, and (d) the columns to project. To add a new fixed table,
    /// implement this interface and register the implementation with <see cref="TableTemplateRegistry"/>.
    /// </summary>
    public interface ITableTemplate
    {
        string TemplateKey { get; }

        string Title { get; }

        string GroupParameterName { get; }

        /// <summary>
        /// The parameter the rows go by. A column asking for it shows the row's key
        /// (<see cref="KeyOf"/>), which may come from another parameter.
        /// </summary>
        string SortParameterName { get; }

        /// <summary>
        /// The element's key: one row per key in a group, ordered by it. Empty if it has none.
        /// </summary>
        string KeyOf(Element element);

        IReadOnlyList<TableColumn> Columns { get; }

        bool MatchesElement(Element element);

        IEnumerable<string> SectionOrder { get; }
    }
}
