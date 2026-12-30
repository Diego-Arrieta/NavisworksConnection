#nullable enable
using System;
using Autodesk.Navisworks.Api.Plugins;
using NwApplication = Autodesk.Navisworks.Api.Application;

namespace NavisBridge.Plugin.Plugins
{
    /// <summary>
    /// Ribbon command (Add-ins): starts the bridge and shows the status dock pane.
    /// </summary>
    [Plugin(PluginInfo.AddInName, PluginInfo.DeveloperId, DisplayName = "NavisBridge", ToolTip = "Start the NavisBridge bridge for Dynamo")]
    public class BridgeAddInPlugin : AddInPlugin
    {
        public override int Execute(params string[] parameters)
        {
            try
            {
                BridgeRuntime.EnsureStarted();
                ShowDockPane();
            }
            catch (Exception ex)
            {
                BridgeLog.Error("BridgeAddInPlugin.Execute", ex);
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
