#nullable enable
using System;
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Threading;
using Autodesk.Navisworks.Api;
using NavisworksConnection.Contract;
using NavisworksConnection.Plugin.Operations;
using NavisworksConnection.Plugin.Pipes;
using NavisworksConnection.Plugin.Threading;
using NwApplication = Autodesk.Navisworks.Api.Application;

namespace NavisworksConnection.Plugin
{
    /// <summary>
    /// Owns the lifetime of the connection inside Navisworks: the pipe server, the session
    /// descriptor and the operation counter. Idempotent: the first call starts the connection.
    /// </summary>
    internal static class ConnectionRuntime
    {
        private static readonly object Sync = new object();
        private static PipeServer? _server;
        private static SessionPublisher? _publisher;
        private static string _pipeName = "";
        private static int _operationsServed;

        public static bool IsRunning
        {
            get
            {
                lock (Sync)
                {
                    return _server != null;
                }
            }
        }

        public static string PipeName
        {
            get
            {
                lock (Sync)
                {
                    return _pipeName;
                }
            }
        }

        public static int OperationsServed => Volatile.Read(ref _operationsServed);

        /// <summary>Starts the connection. Must be called from the Navisworks UI thread.</summary>
        public static void EnsureStarted()
        {
            lock (Sync)
            {
                if (_server != null)
                {
                    return;
                }

                UiDispatcher.EnsureInitialized();

                int pid = Process.GetCurrentProcess().Id;
                string pipeName = "NavisworksConnection." + pid.ToString(CultureInfo.InvariantCulture) + "." + Guid.NewGuid().ToString("N").Substring(0, 8);
                string token = CreateToken();
                string apiVersion = typeof(NwApplication).Assembly.GetName().Version?.ToString() ?? "";

                // During startup Navisworks may not have an active document yet (or the document
                // API may not be ready): the descriptor is informational, never fail because of it.
                string documentTitle = "";
                string documentFileName = "";
                try
                {
                    Document? doc = NwApplication.ActiveDocument;
                    if (doc != null)
                    {
                        documentTitle = doc.Title ?? "";
                        documentFileName = doc.FileName ?? "";
                    }
                }
                catch (Exception ex)
                {
                    ConnectionLog.Error("EnsureStarted.ActiveDocument", ex);
                }

                _publisher = new SessionPublisher(new SessionDescriptor
                {
                    PipeName = pipeName,
                    Token = token,
                    Pid = pid,
                    PluginVersion = PluginInfo.Version,
                    ApiVersion = apiVersion,
                    StartedUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
                    DocumentTitle = documentTitle,
                    DocumentFileName = documentFileName
                });

                var router = new OperationRouter();
                _server = new PipeServer(pipeName, token, request =>
                {
                    Interlocked.Increment(ref _operationsServed);
                    return router.Execute(request);
                });
                _pipeName = pipeName;
                _server.Start();
            }
        }

        public static void Shutdown()
        {
            lock (Sync)
            {
                _server?.Dispose();
                _server = null;
                _publisher?.Dispose();
                _publisher = null;
                _pipeName = "";
            }
        }

        private static string CreateToken()
        {
            var bytes = new byte[32];
            using (RandomNumberGenerator rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(bytes);
            }

            return BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant();
        }
    }
}
