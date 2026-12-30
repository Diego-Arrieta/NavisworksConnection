#nullable enable
using System;
using System.Windows.Forms;
using System.Windows.Forms.Integration;
using Autodesk.Navisworks.Api.Plugins;
using NavisworksConnection.Plugin.Ui;

namespace NavisworksConnection.Plugin.Plugins
{
    /// <summary>
    /// Dock pane that shows the connection status. Navisworks may create it during startup, so it
    /// must never throw: failures are logged and shown as plain text.
    /// </summary>
    [Plugin(PluginInfo.DockPaneName, PluginInfo.DeveloperId, DisplayName = "Navisworks Connection", ToolTip = "Navisworks Connection status panel")]
    [DockPanePlugin(360, 480, FixedSize = false, AutoScroll = false, MinimumHeight = 220, MinimumWidth = 280)]
    public class ConnectionDockPane : DockPanePlugin
    {
        private ElementHost? _host;
        private StatusPanel? _panel;

        public override Control CreateControlPane()
        {
            try
            {
                ConnectionRuntime.EnsureStarted();
                _panel = new StatusPanel();
                _host = new ElementHost { Dock = DockStyle.Fill, AutoSize = true, Child = _panel };
                _host.CreateControl();
                return _host;
            }
            catch (Exception ex)
            {
                ConnectionLog.Error("ConnectionDockPane.CreateControlPane", ex);
                return new Label
                {
                    Dock = DockStyle.Fill,
                    Text = "NavisworksConnection could not start: " + ex.Message + Environment.NewLine + "See " + ConnectionLog.LogFilePath
                };
            }
        }

        public override void DestroyControlPane(Control pane)
        {
            try
            {
                _host?.Dispose();
                _host = null;
                _panel = null;
                pane?.Dispose();
            }
            catch (Exception)
            {
                // Navisworks is closing: nothing to recover.
            }
        }
    }
}
