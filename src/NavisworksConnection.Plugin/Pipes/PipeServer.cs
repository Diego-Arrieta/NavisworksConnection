#nullable enable
using System;
using System.Globalization;
using System.IO;
using System.IO.Pipes;
using System.Threading;
using NavisworksConnection.Contract;
using Newtonsoft.Json;

namespace NavisworksConnection.Plugin.Pipes
{
    /// <summary>
    /// Named-pipe server. Accepts client connections on a background thread, reads framed JSON
    /// requests, hands them to the router (which marshals to the UI thread) and writes the
    /// response frames back.
    /// </summary>
    internal sealed class PipeServer : IDisposable
    {
        private static readonly JsonSerializerSettings JsonSettings = new JsonSerializerSettings
        {
            Culture = CultureInfo.InvariantCulture,
            DateParseHandling = DateParseHandling.None,
            NullValueHandling = NullValueHandling.Ignore,
            Formatting = Formatting.None
        };

        private readonly string _pipeName;
        private readonly string _token;
        private readonly Func<RequestEnvelope, ResponseEnvelope> _process;
        private volatile bool _stopping;
        private Thread? _acceptThread;

        public PipeServer(string pipeName, string token, Func<RequestEnvelope, ResponseEnvelope> process)
        {
            _pipeName = pipeName;
            _token = token;
            _process = process;
        }

        public void Start()
        {
            _acceptThread = new Thread(AcceptLoop)
            {
                IsBackground = true,
                Name = "NavisworksConnection.Accept"
            };
            _acceptThread.Start();
        }

        public void Dispose()
        {
            _stopping = true;
        }

        private void AcceptLoop()
        {
            while (!_stopping)
            {
                NamedPipeServerStream? pipe = null;
                try
                {
                    pipe = new NamedPipeServerStream(
                        _pipeName,
                        PipeDirection.InOut,
                        NamedPipeServerStream.MaxAllowedServerInstances,
                        PipeTransmissionMode.Byte,
                        PipeOptions.None);
                    pipe.WaitForConnection();

                    NamedPipeServerStream connection = pipe;
                    pipe = null; // ownership moves to the worker thread
                    var worker = new Thread(() => HandleConnection(connection))
                    {
                        IsBackground = true,
                        Name = "NavisworksConnection.Connection"
                    };
                    worker.Start();
                }
                catch (Exception) when (_stopping)
                {
                    pipe?.Dispose();
                    break;
                }
                catch (Exception)
                {
                    pipe?.Dispose();
                    Thread.Sleep(200);
                }
            }
        }

        private void HandleConnection(NamedPipeServerStream pipe)
        {
            try
            {
                using (pipe)
                {
                    while (!_stopping && pipe.IsConnected)
                    {
                        string? text = FrameIO.ReadFrame(pipe);
                        if (text == null)
                        {
                            break;
                        }

                        ResponseEnvelope response = ProcessRequest(text);
                        FrameIO.WriteFrame(pipe, JsonConvert.SerializeObject(response, JsonSettings));
                    }
                }
            }
            catch (IOException)
            {
                // Client disconnected or pipe closed: the next call reconnects.
            }
            catch (ObjectDisposedException)
            {
            }
            catch (Exception)
            {
                // Never let a connection failure take down the plugin.
            }
        }

        private ResponseEnvelope ProcessRequest(string text)
        {
            RequestEnvelope? request = null;
            try
            {
                request = JsonConvert.DeserializeObject<RequestEnvelope>(text, JsonSettings);
                if (request == null)
                {
                    return Fail(0, ErrorCodes.InvalidPayload, "Empty request.");
                }

                if (!string.Equals(request.Token, _token, StringComparison.Ordinal))
                {
                    return Fail(request.Id, ErrorCodes.Unauthorized, "Invalid or missing session token. Run Session.Connect again.");
                }

                return _process(request);
            }
            catch (JsonException ex)
            {
                return Fail(request?.Id ?? 0, ErrorCodes.InvalidPayload, "Invalid request envelope: " + ex.Message);
            }
            catch (Exception ex)
            {
                return Fail(request?.Id ?? 0, ErrorCodes.Internal, ex.Message);
            }
        }

        private static ResponseEnvelope Fail(int id, string code, string message)
        {
            return new ResponseEnvelope
            {
                Id = id,
                Ok = false,
                Error = new ErrorInfo { Code = code, Message = message }
            };
        }
    }
}
