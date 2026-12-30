#nullable enable
namespace NavisworksConnection.Contract
{
    /// <summary>
    /// Operation identifiers exchanged over the connection pipe. The identifier is part of the
    /// wire contract: never rename a value, only add new ones.
    /// </summary>
    public static class Operations
    {
        /// <summary>Returns the plugin handshake information (<see cref="SessionInfoDto"/>).</summary>
        public const string SessionPing = "session.ping";

        /// <summary>Returns information about the active document (<see cref="DocumentInfoDto"/>).</summary>
        public const string DocumentInfo = "document.info";

        /// <summary>Returns the current selection as a list of <see cref="ModelItemRefDto"/>.</summary>
        public const string SelectionCurrent = "selection.current";

        /// <summary>Finds items by property value. Payload: <see cref="FindItemsByPropertyRequest"/>.</summary>
        public const string FindItemsByProperty = "finditems.byproperty";

        /// <summary>Returns all properties of an item. Payload: <see cref="PropertiesGetRequest"/>.</summary>
        public const string PropertiesGet = "properties.get";

        /// <summary>Creates or updates a selection set. Payload: <see cref="SelectionSetsCreateRequest"/>.</summary>
        public const string SelectionSetsCreate = "selectionsets.create";

        /// <summary>Lists the selection sets of the document.</summary>
        public const string SelectionSetsList = "selectionsets.list";
    }
}
