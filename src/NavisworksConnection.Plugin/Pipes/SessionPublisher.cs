#nullable enable
using System;
using System.Globalization;
using System.IO;
using NavisworksConnection.Contract;
using Newtonsoft.Json;

namespace NavisworksConnection.Plugin.Pipes
{
    /// <summary>
    /// Publishes the session descriptor at <c>%AppData%\NavisworksConnection\sessions\{pid}.json</c> so
    /// Dynamo clients can discover the pipe name and token. Removed on shutdown.
    /// </summary>
    internal sealed class SessionPublisher : IDisposable
    {
        private readonly string _filePath;

        public SessionPublisher(SessionDescriptor descriptor)
        {
            string directory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "NavisworksConnection",
                "sessions");
            Directory.CreateDirectory(directory);
            _filePath = Path.Combine(directory, descriptor.Pid.ToString(CultureInfo.InvariantCulture) + ".json");
            File.WriteAllText(_filePath, JsonConvert.SerializeObject(descriptor, Formatting.Indented));
        }

        public void Dispose()
        {
            try
            {
                if (File.Exists(_filePath))
                {
                    File.Delete(_filePath);
                }
            }
            catch (IOException)
            {
                // Best effort: a stale descriptor is ignored by clients when the process is gone.
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }
}
