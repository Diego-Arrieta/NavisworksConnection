#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using NavisBridge.Client.Core;

namespace NavisBridge.Client
{
    /// <summary>
    /// Connects Dynamo to a running Autodesk Navisworks 2026 session through the NavisBridge plugin.
    /// Start the bridge once in Navisworks: click <c>NavisBridge</c> in the Add-ins ribbon (or open
    /// the NavisBridge dock pane).
    /// </summary>
    public static class Session
    {
        /// <summary>
        /// Connects to the running Navisworks session. With one Navisworks instance open no filter
        /// is needed; when several instances are active, pass part of the document title or file
        /// name to choose one.
        /// </summary>
        /// <param name="titleFilter">Optional part of the document title or file name used to pick one of several open sessions.</param>
        /// <returns name="session">Session handle to pass to the other NavisBridge nodes.</returns>
        public static NavisSession Connect(string titleFilter = "")
        {
            BridgeClient client = BridgeClient.ConnectDefault(titleFilter);
            return new NavisSession(client);
        }

        /// <summary>
        /// Lists the Navisworks sessions that have the bridge active, as readable
        /// <c>pid: document</c> strings. Use it to diagnose which instance Session.Connect will pick.
        /// </summary>
        /// <returns name="sessions">Active bridge sessions.</returns>
        public static IList<string> List()
        {
            return SessionDiscovery.Discover()
                .Select(d => d.Pid + ": " + (string.IsNullOrEmpty(d.DocumentTitle) ? "(no document)" : d.DocumentTitle))
                .ToList();
        }
    }
}
