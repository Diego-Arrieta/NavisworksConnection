#nullable enable
using System;
using System.Collections.Generic;

namespace NavisworksConnection.Contract
{
    /// <summary>Handshake information returned by <see cref="Operations.SessionPing"/>.</summary>
    public sealed class SessionInfoDto
    {
        public string PluginVersion { get; set; } = "";
        public string ApiVersion { get; set; } = "";
        public int Pid { get; set; }
        public bool HasDocument { get; set; }
        public string DocumentTitle { get; set; } = "";
        public string DocumentFileName { get; set; } = "";
        public string DocumentStamp { get; set; } = "";
    }

    /// <summary>Information about one model appended to the document.</summary>
    public sealed class ModelInfoDto
    {
        public string FileName { get; set; } = "";
        public string SourceFileName { get; set; } = "";
        public string Creator { get; set; } = "";
        public string Units { get; set; } = "";
    }

    /// <summary>Information about the active document returned by <see cref="Operations.DocumentInfo"/>.</summary>
    public sealed class DocumentInfoDto
    {
        public string Title { get; set; } = "";
        public string FileName { get; set; } = "";
        public string Units { get; set; } = "";
        public string Stamp { get; set; } = "";
        public int ModelCount { get; set; }
        public List<ModelInfoDto> Models { get; set; } = new List<ModelInfoDto>();
    }

    /// <summary>
    /// Serializable reference to a <c>ModelItem</c>. Items never travel across the pipe; only
    /// their index path in the model tree, which the plugin resolves against the active document.
    /// </summary>
    public sealed class ModelItemRefDto
    {
        /// <summary>Index path in the model tree (<c>Document.Models.CreateIndexPath</c>).</summary>
        public int[] Path { get; set; } = Array.Empty<int>();

        public string DisplayName { get; set; } = "";
        public string ClassName { get; set; } = "";
        public string ClassDisplayName { get; set; } = "";
        public string InstanceGuid { get; set; } = "";
    }

    /// <summary>Payload of <see cref="Operations.FindItemsByProperty"/>.</summary>
    public sealed class FindItemsByPropertyRequest
    {
        /// <summary>Property category, as shown in the Properties panel (internal name also accepted).</summary>
        public string Category { get; set; } = "";

        /// <summary>Property name, as shown in the Properties panel (internal name also accepted).</summary>
        public string Property { get; set; } = "";

        /// <summary>Display value to match.</summary>
        public string Value { get; set; } = "";

        /// <summary>Ignore case when comparing string values.</summary>
        public bool IgnoreCase { get; set; } = true;
    }

    /// <summary>Payload of <see cref="Operations.PropertiesGet"/>.</summary>
    public sealed class PropertiesGetRequest
    {
        public int[] Path { get; set; } = Array.Empty<int>();
    }

    /// <summary>One property of an item, flattened from the category/property hierarchy.</summary>
    public sealed class PropertyDto
    {
        public string Category { get; set; } = "";
        public string CategoryInternal { get; set; } = "";
        public string Property { get; set; } = "";
        public string PropertyInternal { get; set; } = "";
        public string Value { get; set; } = "";
    }

    /// <summary>Payload of <see cref="Operations.SelectionSetsCreate"/>.</summary>
    public sealed class SelectionSetsCreateRequest
    {
        public string Name { get; set; } = "";
        public List<int[]> Paths { get; set; } = new List<int[]>();
    }

    /// <summary>Result of <see cref="Operations.SelectionSetsCreate"/>.</summary>
    public sealed class SelectionSetResultDto
    {
        public string Name { get; set; } = "";
        public int ItemCount { get; set; }

        /// <summary><c>Created</c> or <c>Updated</c>.</summary>
        public string Action { get; set; } = "";
    }

    /// <summary>One selection set (or folder) of the document.</summary>
    public sealed class SelectionSetInfoDto
    {
        public string Name { get; set; } = "";

        /// <summary><c>Selection Set</c>, <c>Search Set</c> or <c>Folder</c>.</summary>
        public string Kind { get; set; } = "";
    }
}
