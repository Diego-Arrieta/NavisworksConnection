#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using NavisworksConnection.Client.Core;

namespace NavisworksConnection.Client.Session
{
    /// <summary>
    /// Connects Dynamo to a running Autodesk Navisworks 2026 session through the Navisworks Connection
    /// plugin. The connection starts automatically when Navisworks starts; if Navisworks is already
    /// open without it, click <c>Navisworks Connection</c> in the Add-ins ribbon or open its dock pane.
    /// </summary>
    public static class Session
    {
        /// <summary>
        /// Connects to the running Navisworks session. With one Navisworks instance open no filter
        /// is needed; when several instances are active, pass part of the document title or file
        /// name to choose one.
        /// </summary>
        /// <param name="titleFilter">Optional part of the document title or file name used to pick one of several open sessions.</param>
        /// <returns name="session">Session handle to pass to the other NavisworksConnection nodes.</returns>
        public static NavisSession Connect(string titleFilter = "")
        {
            ConnectionClient client = ConnectionClient.ConnectDefault(titleFilter);
            return new NavisSession(client);
        }

        /// <summary>
        /// Lists the Navisworks sessions that have the connection active, as readable
        /// <c>pid: document</c> strings. Use it to diagnose which instance Session.Connect will pick.
        /// </summary>
        /// <returns name="sessions">Active connection sessions.</returns>
        public static IList<string> List()
        {
            return SessionDiscovery.Discover()
                .Select(d => d.Pid + ": " + (string.IsNullOrEmpty(d.DocumentTitle) ? "(no document)" : d.DocumentTitle))
                .ToList();
        }
    }
}
