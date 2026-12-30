#nullable enable
using System;
using Autodesk.Navisworks.Api.Plugins;

namespace NavisworksConnection.Plugin.Plugins
{
    /// <summary>
    /// Bootstrap plugin. <see cref="EventWatcherPlugin"/> is the only Navisworks plugin type that
    /// is loaded eagerly at application start, so the bridge starts by itself as soon as
    /// Navisworks opens — no ribbon click or command line switch needed.
    /// </summary>
    [Plugin(PluginInfo.BootPluginName, PluginInfo.DeveloperId, DisplayName = "Navisworks Connection", ToolTip = "Starts the Navisworks Connection service at startup")]
    public class ConnectionBootPlugin : EventWatcherPlugin
    {
        public override void OnLoaded()
        {
            try
            {
                ConnectionRuntime.EnsureStarted();
            }
            catch (Exception ex)
            {
                ConnectionLog.Error("ConnectionBootPlugin.OnLoaded", ex);
            }
        }

        public override void OnUnloading()
        {
            try
            {
                ConnectionRuntime.Shutdown();
            }
            catch (Exception ex)
            {
                ConnectionLog.Error("ConnectionBootPlugin.OnUnloading", ex);
            }
        }
    }
}
