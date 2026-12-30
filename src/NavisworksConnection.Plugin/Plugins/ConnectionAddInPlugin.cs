#nullable enable
using System;
using Autodesk.Navisworks.Api.Plugins;
using NwApplication = Autodesk.Navisworks.Api.Application;

namespace NavisworksConnection.Plugin.Plugins
{
    /// <summary>
    /// Ribbon command (Add-ins): starts the connection and shows the status dock pane.
    /// </summary>
    [Plugin(PluginInfo.AddInName, PluginInfo.DeveloperId, DisplayName = "Navisworks Connection", ToolTip = "Start the Navisworks Connection service for Dynamo")]
    public class ConnectionAddInPlugin : AddInPlugin
    {
        public override int Execute(params string[] parameters)
        {
            try
            {
                ConnectionRuntime.EnsureStarted();
                ShowDockPane();
            }
            catch (Exception ex)
            {
                ConnectionLog.Error("ConnectionAddInPlugin.Execute", ex);
            }

            return 0;
        }

        private static void ShowDockPane()
        {
            PluginRecord? record = FindDockPaneRecord();
            if (record == null)
            {
                return;
            }

            if (!record.IsLoaded)
            {
                record.LoadPlugin();
            }

            if (record.LoadedPlugin is DockPanePlugin pane)
            {
                pane.Visible = true;
                pane.ActivatePane();
            }
        }

        private static PluginRecord? FindDockPaneRecord()
        {
            foreach (PluginRecord record in NwApplication.Plugins.PluginRecords)
            {
                if (record is DockPanePluginRecord && string.Equals(record.Name, PluginInfo.DockPaneName, StringComparison.Ordinal))
                {
                    return record;
                }
            }

            return null;
        }
    }
}
