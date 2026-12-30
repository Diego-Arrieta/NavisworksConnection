#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Threading.Tasks;
using NavisBridge.Contract;
using Newtonsoft.Json;

namespace NavisBridge.Tests
{
    /// <summary>In-process fake of the NavisBridge plugin pipe server (no Navisworks required).</summary>
    internal sealed class FakeBridgeServer : IDisposable
    {
        private readonly NamedPipeServerStream _server;
        private readonly Func<RequestEnvelope, ResponseEnvelope> _handler;
        private readonly Task _loop;

        public FakeBridgeServer(string token, Func<RequestEnvelope, ResponseEnvelope> handler)
        {
            Token = token;
            _handler = handler;
            PipeName = "NavisBridgeTest." + Guid.NewGuid().ToString("N").Substring(0, 12);
            _server = new NamedPipeServerStream(PipeName, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.None);
            _loop = Task.Run(Loop);
        }

        public string PipeName { get; }

        public string Token { get; }

        public List<RequestEnvelope> Requests { get; } = new List<RequestEnvelope>();

        public static ResponseEnvelope Ok(int id, object result)
        {
            return new ResponseEnvelope { Id = id, Ok = true, Result = JsonConvert.SerializeObject(result) };
        }

        public static ResponseEnvelope Fail(int id, string code, string message)
        {
            return new ResponseEnvelope { Id = id, Ok = false, Error = new ErrorInfo { Code = code, Message = message } };
        }

        public void Dispose()
        {
            try
            {
                _server.Dispose();
            }
            catch (Exception)
            {
            }
        }

        private void Loop()
        {
            try
            {
                _server.WaitForConnection();
                while (true)
                {
                    string? text = FrameIO.ReadFrame(_server);
                    if (text == null)
                    {
                        break;
                    }

                    var request = JsonConvert.DeserializeObject<RequestEnvelope>(text);
                    if (request == null)
                    {
                        break;
                    }

                    lock (Requests)
                    {
                        Requests.Add(request);
                    }

                    FrameIO.WriteFrame(_server, JsonConvert.SerializeObject(_handler(request)));
                }
            }
            catch (IOException)
            {
            }
            catch (ObjectDisposedException)
            {
            }
        }
    }
}
