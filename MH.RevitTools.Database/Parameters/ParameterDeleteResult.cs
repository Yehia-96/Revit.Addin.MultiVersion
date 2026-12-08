using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace MH.RevitTools.Database.Parameters
{
    /// <summary>
    /// What Delete old parameters did: the model's old names it deleted, how many it removed from how many families, the
    /// families' ones it renamed instead, as their families use them, and what it couldn't delete and why (P4c).
    /// </summary>
    public sealed class ParameterDeleteResult
    {
        /// <param name="deleted">The names of the model's parameters deleted.</param>
        /// <param name="problems">One plain sentence per parameter or family left, or failure.</param>
        /// <param name="fromFamilies">How many old parameters were removed from families.</param>
        /// <param name="families">From how many families, each of them at least one.</param>
        /// <param name="renamed">The families' old parameters kept under a new name, as their families use them.</param>
        public ParameterDeleteResult(IEnumerable<string> deleted, IEnumerable<string> problems, int fromFamilies = 0, int families = 0,
            IEnumerable<RenamedFamilyParameter> renamed = null)
        {
            if (fromFamilies < 0)
                throw new ArgumentOutOfRangeException(nameof(fromFamilies), "Can't be below 0.");
            if (families < 0 || families > fromFamilies)
                throw new ArgumentOutOfRangeException(nameof(families), "Each family counted gave at least one parameter.");

            Deleted = new ReadOnlyCollection<string>((deleted ?? Enumerable.Empty<string>()).ToList());
            Problems = new ReadOnlyCollection<string>((problems ?? Enumerable.Empty<string>()).ToList());
            FromFamilies = fromFamilies;
            Families = families;
            Renamed = new ReadOnlyCollection<RenamedFamilyParameter>(
                (renamed ?? Enumerable.Empty<RenamedFamilyParameter>()).Where(each => each != null).ToList());
        }

        /// <summary>The names of the model's parameters deleted.</summary>
        public IReadOnlyList<string> Deleted { get; }

        /// <summary>One plain sentence per parameter or family left, or failure; empty when all went.</summary>
        public IReadOnlyList<string> Problems { get; }

        /// <summary>How many old parameters were removed from families.</summary>
        public int FromFamilies { get; }

        /// <summary>From how many families.</summary>
        public int Families { get; }

        /// <summary>The families' old parameters kept under a new name with their values, as their families use them.</summary>
        public IReadOnlyList<RenamedFamilyParameter> Renamed { get; }

        /// <summary>How many old parameters went: the model's and the families'. The renamed ones stay, so they don't count.</summary>
        public int Count => Deleted.Count + FromFamilies;

        /// <summary>Nothing was deleted, for this reason.</summary>
        public static ParameterDeleteResult Failed(string problem) => new ParameterDeleteResult(null, new[] { problem });

        /// <summary>The same result with one more problem, e.g. a parameter the user chose to leave.</summary>
        public ParameterDeleteResult WithProblem(string problem) =>
            new ParameterDeleteResult(Deleted, Problems.Concat(new[] { problem }), FromFamilies, Families, Renamed);

        /// <summary>This, the model's, and then what the families gave: one result for the banner.</summary>
        public ParameterDeleteResult Then(ParameterDeleteResult next)
        {
            if (next == null)
                throw new ArgumentNullException(nameof(next));
            return new ParameterDeleteResult(Deleted.Concat(next.Deleted), Problems.Concat(next.Problems),
                FromFamilies + next.FromFamilies, Families + next.Families, Renamed.Concat(next.Renamed));
        }
    }
}
