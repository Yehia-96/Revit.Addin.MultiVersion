using System;

namespace MH.RevitTools.Database.Parameters
{
    /// <summary>A shared parameter as a family has it: its name and its GUID.</summary>
    public sealed class SharedParameterName
    {
        public SharedParameterName(string name, Guid guid)
        {
            Name = (name ?? "").Trim();
            Guid = guid;
        }

        public string Name { get; }

        public Guid Guid { get; }
    }
}
