#nullable enable
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using NavisBridge.Contract;

namespace NavisBridge.Client.Core
{
    /// <summary>
    /// Synchronous client for the NavisBridge named pipe. One instance owns one pipe
    /// connection; calls are serialized and each call is a request/response round-trip.
    /// </summary>
    public sealed class BridgeClient : IDisposable
    {
        private static readonly ConcurrentDictionary<string, BridgeClient> Shared =
            new ConcurrentDictionary<string, BridgeClient>(StringComparer.Ordinal);

        private readonly NamedPipeClientStream _pipe;
        private readonly string _token;
        private readonly object _sync = new object();
        private int _nextId;
        private bool _disposed;

        private BridgeClient(NamedPipeClientStream pipe, SessionDescriptor descriptor, SessionInfoDto info)
        {
            _pipe = pipe;
            Descriptor = descriptor;
            _token = descriptor.Token;
            SessionInfo = info;
        }

        /// <summary>Descriptor (pipe name, token, pid, ...) of the connected session.</summary>
        public SessionDescriptor Descriptor { get; }

        /// <summary>Handshake information captured when the session was connected or refreshed.</summary>
        public SessionInfoDto SessionInfo { get; private set; }

        /// <summary>True while the pipe is connected.</summary>
        public bool IsConnected
        {
            get
            {
                lock (_sync)
                {
                    if (_disposed)
                    {
                        return false;
                    }

                    try
                    {
                        return _pipe.IsConnected;
                    }
                    catch (ObjectDisposedException)
                    {
                        return false;
                    }
                }
            }
        }

        /// <summary>Opens a new connection to the session described by <paramref name="descriptor"/>.</summary>
        public static BridgeClient Connect(SessionDescriptor descriptor, int timeoutMs = 5000)
        {
            if (descriptor == null) throw new ArgumentNullException(nameof(descriptor));
            if (string.IsNullOrEmpty(descriptor.PipeName) || string.IsNullOrEmpty(descriptor.Token))
            {
                throw new BridgeException(ErrorCodes.InvalidPayload, "The session descriptor is missing the pipe name or the token.");
            }

            var pipe = new NamedPipeClientStream(".", descriptor.PipeName, PipeDirection.InOut, PipeOptions.None);
            try
            {
                pipe.Connect(timeoutMs);
                var client = new BridgeClient(pipe, descriptor, new SessionInfoDto());
                client.RefreshSessionInfo();
                return client;
            }
            catch (Exception ex)
            {
                pipe.Dispose();
                if (ex is BridgeException)
                {
                    throw;
                }

                throw new BridgeException(
                    ErrorCodes.Disconnected,
                    "Could not connect to the Navisworks session '" + descriptor.PipeName + "'. Is Navisworks still running with the NavisBridge pane open? " + ex.Message,
                    ex);
            }
        }

        /// <summary>
        /// Returns a shared client for the session (reusing a live connection when possible) and
        /// refreshes its handshake information.
        /// </summary>
        public static BridgeClient ConnectOrGetShared(SessionDescriptor descriptor)
        {
            if (descriptor == null) throw new ArgumentNullException(nameof(descriptor));

            if (Shared.TryGetValue(descriptor.PipeName, out BridgeClient? existing))
            {
                if (existing.IsConnected)
                {
                    try
                    {
                        existing.RefreshSessionInfo();
                        return existing;
                    }
                    catch (BridgeException)
                    {
                        existing.Dispose();
                        Shared.TryRemove(descriptor.PipeName, out _);
                    }
                }
                else
                {
                    existing.Dispose();
                    Shared.TryRemove(descriptor.PipeName, out _);
                }
            }

            BridgeClient client = Connect(descriptor);
            Shared[descriptor.PipeName] = client;
            return client;
        }

        /// <summary>
        /// Connects to the single live Navisworks session. When several sessions are active, pass
        /// a <paramref name="titleFilter"/> that matches part of the document title or file name.
        /// </summary>
        public static BridgeClient ConnectDefault(string? titleFilter = null)
        {
            IReadOnlyList<SessionDescriptor> sessions = SessionDiscovery.Discover();
            if (sessions.Count == 0)
            {
                throw new BridgeException(
                    ErrorCodes.NoSession,
                    "No Navisworks session found. Open Navisworks 2026 with your model and click the NavisBridge button (or open the NavisBridge dock pane) to start the bridge.");
            }

            IReadOnlyList<SessionDescriptor> matches = sessions;
            if (!string.IsNullOrWhiteSpace(titleFilter))
            {
                string filter = titleFilter!.Trim();
                matches = sessions
                    .Where(s => Contains(s.DocumentTitle, filter) || Contains(s.DocumentFileName, filter))
                    .ToList();
                if (matches.Count == 0)
                {
                    throw new BridgeException(
                        ErrorCodes.NoSession,
                        "No Navisworks session matches '" + filter + "'. Active sessions: " + Describe(sessions) + ".");
                }
            }

            if (matches.Count > 1)
            {
                throw new BridgeException(
                    ErrorCodes.AmbiguousSession,
                    "More than one Navisworks session is active (" + Describe(matches) + "). Pass a title filter to Session.Connect to choose one.");
            }

            return ConnectOrGetShared(matches[0]);
        }

        /// <summary>Refreshes <see cref="SessionInfo"/> with a ping round-trip.</summary>
        public void RefreshSessionInfo()
        {
            SessionInfo = Call<SessionInfoDto>(Operations.SessionPing);
        }

        /// <summary>Calls an operation and deserializes its result.</summary>
        public T Call<T>(string op, object? payload = null) where T : class
        {
            string? resultJson = CallRaw(op, payload);
            if (resultJson == null)
            {
                throw new BridgeException(ErrorCodes.InvalidPayload, "The Navisworks plugin returned an empty result for '" + op + "'.");
            }

            T? value = BridgeJson.Deserialize<T>(resultJson);
            if (value == null)
            {
                throw new BridgeException(ErrorCodes.InvalidPayload, "Could not read the result of '" + op + "'.");
            }

            return value;
        }

        /// <summary>Calls an operation that does not return a result.</summary>
        public void Call(string op, object? payload = null)
        {
            CallRaw(op, payload);
        }

        public void Dispose()
        {
            lock (_sync)
            {
                if (_disposed)
                {
                    return;
                }

                _disposed = true;
                _pipe.Dispose();
            }

            if (Descriptor != null && Shared.TryGetValue(Descriptor.PipeName, out BridgeClient? current) && ReferenceEquals(current, this))
            {
                Shared.TryRemove(Descriptor.PipeName, out _);
            }
        }

        private string? CallRaw(string op, object? payload)
        {
            lock (_sync)
            {
                if (_disposed)
                {
                    throw new BridgeException(ErrorCodes.Disconnected, "The bridge connection is closed.");
                }

                int id = ++_nextId;
                var request = new RequestEnvelope
                {
                    Id = id,
                    Op = op,
                    Token = _token,
                    Payload = payload == null ? null : BridgeJson.Serialize(payload)
                };

                try
                {
                    FrameIO.WriteFrame(_pipe, BridgeJson.Serialize(request));
                    string? text = FrameIO.ReadFrame(_pipe);
                    if (text == null)
                    {
                        throw new BridgeException(
                            ErrorCodes.Disconnected,
                            "Navisworks closed the bridge connection. Re-run the graph after reopening Navisworks.");
                    }

                    ResponseEnvelope? response = BridgeJson.Deserialize<ResponseEnvelope>(text);
                    if (response == null)
                    {
                        throw new BridgeException(ErrorCodes.InvalidPayload, "Empty response from the Navisworks plugin.");
                    }

                    if (response.Id != id)
                    {
                        throw new BridgeException(
                            ErrorCodes.InvalidPayload,
                            "Response id mismatch: expected " + id + ", received " + response.Id + ".");
                    }

                    if (!response.Ok)
                    {
                        throw new BridgeException(
                            response.Error?.Code ?? ErrorCodes.Internal,
                            response.Error?.Message ?? "Unknown Navisworks error.");
                    }

                    return response.Result;
                }
                catch (IOException ex)
                {
                    throw new BridgeException(ErrorCodes.Disconnected, "Lost connection with Navisworks: " + ex.Message, ex);
                }
            }
        }

        private static bool Contains(string? text, string filter)
        {
            return text != null && text.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string Describe(IEnumerable<SessionDescriptor> sessions)
        {
            return string.Join("; ", sessions.Select(s =>
            {
                string title = string.IsNullOrEmpty(s.DocumentTitle) ? "(no document)" : s.DocumentTitle;
                return "pid " + s.Pid + ": " + title;
            }));
        }
    }
}
