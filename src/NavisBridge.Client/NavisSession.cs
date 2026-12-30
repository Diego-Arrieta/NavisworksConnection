#nullable enable
using System;
using NavisBridge.Client.Core;

namespace NavisBridge.Client
{
    /// <summary>
    /// Handle to a running Navisworks session. Created by <see cref="Session.Connect(string)"/> and
    /// passed to every other NavisBridge node.
    /// </summary>
    public sealed class NavisSession
    {
        internal NavisSession(BridgeClient client)
        {
            Client = client;
        }

        internal BridgeClient Client { get; }

        /// <summary>Title of the active document.</summary>
        public string DocumentTitle => Client.SessionInfo.DocumentTitle;

        /// <summary>File name of the active document.</summary>
        public string DocumentFileName => Client.SessionInfo.DocumentFileName;

        /// <summary>
        /// Identity stamp of the active document. When it changes, references captured in a
        /// previous run are no longer valid.
        /// </summary>
        public string DocumentStamp => Client.SessionInfo.DocumentStamp;

        /// <summary>True when Navisworks has an active document.</summary>
        public bool HasDocument => Client.SessionInfo.HasDocument;

        /// <summary>True while the bridge connection is open.</summary>
        public bool IsConnected => Client.IsConnected;

        /// <summary>Readable name shown by Dynamo Watch nodes.</summary>
        public override string ToString()
        {
            string title = string.IsNullOrEmpty(DocumentTitle) ? "(no document)" : DocumentTitle;
            return "Navisworks: " + title;
        }
    }
}
