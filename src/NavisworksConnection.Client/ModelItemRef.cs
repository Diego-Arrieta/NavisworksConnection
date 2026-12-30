#nullable enable
using System;
using System.Collections.Generic;
using Autodesk.DesignScript.Runtime;
using NavisworksConnection.Contract;

namespace NavisworksConnection.Client
{
    /// <summary>
    /// Reference to an item of the Navisworks model tree. It carries the item's index path and
    /// human-readable metadata; the Navisworks plugin resolves it against the active document.
    /// </summary>
    [IsVisibleInDynamoLibrary(false)]
    public sealed class ModelItemRef
    {
        internal ModelItemRef(int[] path, string displayName, string className, string classDisplayName, string instanceGuid)
        {
            Path = path;
            DisplayName = displayName;
            ClassName = className;
            ClassDisplayName = classDisplayName;
            InstanceGuid = instanceGuid;
        }

        /// <summary>Name shown in the Selection Tree.</summary>
        public string DisplayName { get; }

        /// <summary>Internal class name (for example <c>LcRevitInstance</c>).</summary>
        public string ClassName { get; }

        /// <summary>Class name shown in the Properties panel (for example <c>Revit Instance</c>).</summary>
        public string ClassDisplayName { get; }

        /// <summary>Navisworks instance GUID, or an empty string when the item has none.</summary>
        public string InstanceGuid { get; }

        internal int[] Path { get; }

        internal static ModelItemRef FromDto(ModelItemRefDto dto)
        {
            return new ModelItemRef(
                dto.Path ?? Array.Empty<int>(),
                dto.DisplayName ?? "",
                dto.ClassName ?? "",
                dto.ClassDisplayName ?? "",
                dto.InstanceGuid ?? "");
        }

        internal int[] PathCopy()
        {
            var copy = new int[Path.Length];
            Array.Copy(Path, copy, Path.Length);
            return copy;
        }

        /// <summary>Readable name shown by Dynamo Watch nodes: <c>DisplayName [Class]</c>.</summary>
        public override string ToString()
        {
            string name = string.IsNullOrEmpty(DisplayName) ? "(unnamed)" : DisplayName;
            string cls = string.IsNullOrEmpty(ClassDisplayName) ? ClassName : ClassDisplayName;
            return string.IsNullOrEmpty(cls) ? name : name + " [" + cls + "]";
        }
    }
}
