#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using NavisworksConnection.Contract;
using Newtonsoft.Json;

namespace NavisworksConnection.Client.Core
{
    /// <summary>Discovers the Navisworks sessions published by the NavisworksConnection plugin.</summary>
    public static class SessionDiscovery
    {
        /// <summary>Folder where the plugin publishes one <c>{pid}.json</c> descriptor per running session.</summary>
        public static string SessionsDirectory
        {
            get
            {
                string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                return Path.Combine(appData, "NavisworksConnection", "sessions");
            }
        }

        /// <summary>
        /// Returns the descriptors of live Navisworks sessions (newest first). Stale descriptors
        /// whose process no longer exists are ignored.
        /// </summary>
        public static IReadOnlyList<SessionDescriptor> Discover()
        {
            var result = new List<SessionDescriptor>();
            string directory = SessionsDirectory;
            if (!Directory.Exists(directory))
            {
                return result;
            }

            foreach (string file in Directory.GetFiles(directory, "*.json"))
            {
                SessionDescriptor? descriptor = TryRead(file);
                if (descriptor == null || string.IsNullOrEmpty(descriptor.PipeName) || string.IsNullOrEmpty(descriptor.Token))
                {
                    continue;
                }

                if (!IsProcessAlive(descriptor.Pid))
                {
                    continue;
                }

                result.Add(descriptor);
            }

            return result
                .OrderByDescending(d => d.StartedUtc, StringComparer.Ordinal)
                .ToList();
        }

        private static SessionDescriptor? TryRead(string file)
        {
            try
            {
                string text = File.ReadAllText(file);
                return JsonConvert.DeserializeObject<SessionDescriptor>(text);
            }
            catch (IOException)
            {
                return null;
            }
            catch (JsonException)
            {
                return null;
            }
        }

        private static bool IsProcessAlive(int pid)
        {
            if (pid <= 0)
            {
                return false;
            }

            try
            {
                using (Process process = Process.GetProcessById(pid))
                {
                    return !process.HasExited;
                }
            }
            catch (ArgumentException)
            {
                return false;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }
    }
}
