#nullable enable
using Autodesk.DesignScript.Runtime;
using NavisworksConnection.Contract;

namespace NavisworksConnection.Client
{
    /// <summary>One selection set (or folder) stored in the Navisworks document.</summary>
    [IsVisibleInDynamoLibrary(false)]
    public sealed class SelectionSetInfo
    {
        internal SelectionSetInfo(string name, string kind)
        {
            Name = name;
            Kind = kind;
        }

        /// <summary>Name of the set as shown in the Sets panel.</summary>
        public string Name { get; }

        /// <summary><c>Selection Set</c>, <c>Search Set</c> or <c>Folder</c>.</summary>
        public string Kind { get; }

        internal static SelectionSetInfo FromDto(SelectionSetInfoDto dto)
        {
            return new SelectionSetInfo(dto.Name ?? "", dto.Kind ?? "");
        }

        /// <summary>Readable name shown by Dynamo Watch nodes: <c>Name [Kind]</c>.</summary>
        public override string ToString()
        {
            return string.IsNullOrEmpty(Kind) ? Name : Name + " [" + Kind + "]";
        }
    }

    /// <summary>Result of creating or updating a selection set.</summary>
    [IsVisibleInDynamoLibrary(false)]
    public sealed class SelectionSetResult
    {
        internal SelectionSetResult(string name, int itemCount, string action)
        {
            Name = name;
            ItemCount = itemCount;
            Action = action;
        }

        /// <summary>Name of the created or updated set.</summary>
        public string Name { get; }

        /// <summary>Number of items stored in the set.</summary>
        public int ItemCount { get; }

        /// <summary><c>Created</c> or <c>Updated</c>.</summary>
        public string Action { get; }

        /// <summary>Readable summary: <c>Created 'Name' (12 items)</c>.</summary>
        public override string ToString()
        {
            return Action + " '" + Name + "' (" + ItemCount + " items)";
        }
    }
}
