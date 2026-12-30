#nullable enable
namespace NavisworksConnection.Contract
{
    /// <summary>
    /// Session descriptor published by the plugin at
    /// <c>%AppData%\NavisworksConnection\sessions\{pid}.json</c>. Clients use it to discover the pipe
    /// name and the per-session token.
    /// </summary>
    public sealed class SessionDescriptor
    {
        public string PipeName { get; set; } = "";
        public string Token { get; set; } = "";
        public int Pid { get; set; }
        public string PluginVersion { get; set; } = "";
        public string ApiVersion { get; set; } = "";
        public string StartedUtc { get; set; } = "";
        public string DocumentTitle { get; set; } = "";
        public string DocumentFileName { get; set; } = "";
    }
}
