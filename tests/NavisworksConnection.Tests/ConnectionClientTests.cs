#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NavisworksConnection.Client;
using NavisworksConnection.Client.Core;
using NavisworksConnection.Client.Document;
using NavisworksConnection.Client.FindItems;
using NavisworksConnection.Client.Properties;
using NavisworksConnection.Client.Selection;
using NavisworksConnection.Client.SelectionSets;
using NavisworksConnection.Client.Session;
using NavisworksConnection.Contract;
using Newtonsoft.Json;
using Xunit;

namespace NavisworksConnection.Tests
{
    public sealed class ConnectionClientTests
    {
        private const string Token = "test-token-123";

        private static SessionDescriptor DescriptorFor(FakeConnectionServer server, string title)
        {
            return new SessionDescriptor
            {
                PipeName = server.PipeName,
                Token = server.Token,
                Pid = Environment.ProcessId,
                PluginVersion = "0.1.1",
                ApiVersion = "23.3.0.0",
                StartedUtc = "2026-12-30T00:00:00.0000000Z",
                DocumentTitle = title,
                DocumentFileName = "Sample.nwf"
            };
        }

        private static Func<RequestEnvelope, ResponseEnvelope> StandardHandler(string token)
        {
            return request =>
            {
                if (!string.Equals(request.Token, token, StringComparison.Ordinal))
                {
                    return FakeConnectionServer.Fail(request.Id, ErrorCodes.Unauthorized, "Invalid or missing session token.");
                }

                switch (request.Op)
                {
                    case Operations.SessionPing:
                        return FakeConnectionServer.Ok(request.Id, new SessionInfoDto
                        {
                            PluginVersion = "0.1.1",
                            ApiVersion = "23.3.0.0",
                            Pid = 4242,
                            HasDocument = true,
                            DocumentTitle = "Sample.nwf",
                            DocumentFileName = @"C:\models\Sample.nwf",
                            DocumentStamp = @"C:\models\Sample.nwf|1"
                        });

                    case Operations.DocumentInfo:
                        return FakeConnectionServer.Ok(request.Id, new DocumentInfoDto
                        {
                            Title = "Sample.nwf",
                            FileName = @"C:\models\Sample.nwf",
                            Units = "Meters",
                            Stamp = @"C:\models\Sample.nwf|1",
                            ModelCount = 1,
                            Models = new List<ModelInfoDto> { new ModelInfoDto { FileName = "Arch.nwc", Creator = "Revit" } }
                        });

                    case Operations.SelectionCurrent:
                        return FakeConnectionServer.Ok(request.Id, new List<ModelItemRefDto>
                        {
                            new ModelItemRefDto { Path = new[] { 0, 1 }, DisplayName = "Wall-01", ClassName = "LcRevitInstance", ClassDisplayName = "Revit Instance", InstanceGuid = "guid-1" }
                        });

                    case Operations.SelectionSetsCreate:
                        var create = JsonConvert.DeserializeObject<SelectionSetsCreateRequest>(request.Payload!)!;
                        return FakeConnectionServer.Ok(request.Id, new SelectionSetResultDto { Name = create.Name, ItemCount = create.Paths.Count, Action = "Created" });

                    case Operations.SelectionSetsList:
                        return FakeConnectionServer.Ok(request.Id, new List<SelectionSetInfoDto>
                        {
                            new SelectionSetInfoDto { Name = "Walls", Kind = "Selection Set" },
                            new SelectionSetInfoDto { Name = "Level 1", Kind = "Search Set" }
                        });

                    default:
                        return FakeConnectionServer.Fail(request.Id, ErrorCodes.UnknownOperation, "Unknown operation '" + request.Op + "'.");
                }
            };
        }

        [Fact]
        public void Connect_Ping_ReturnsSessionInfo()
        {
            using var server = new FakeConnectionServer(Token, StandardHandler(Token));
            using ConnectionClient client = ConnectionClient.Connect(DescriptorFor(server, "Sample.nwf"));

            Assert.Equal("Sample.nwf", client.SessionInfo.DocumentTitle);
            Assert.Equal("23.3.0.0", client.SessionInfo.ApiVersion);
            Assert.True(client.IsConnected);
        }

        [Fact]
        public void Call_DocumentInfo_SendsSerializedPayloadAndReturnsResult()
        {
            using var server = new FakeConnectionServer(Token, StandardHandler(Token));
            using ConnectionClient client = ConnectionClient.Connect(DescriptorFor(server, "Sample.nwf"));

            DocumentInfoDto info = client.Call<DocumentInfoDto>(Operations.DocumentInfo, new { RequestedBy = "test" });

            Assert.Equal("Sample.nwf", info.Title);
            Assert.Equal("Meters", info.Units);
            Assert.Single(info.Models);
            RequestEnvelope last = server.Requests.Last();
            Assert.Equal(Operations.DocumentInfo, last.Op);
            Assert.Contains("RequestedBy", last.Payload);
            Assert.Equal(Token, last.Token);
        }

        [Fact]
        public void Call_UnknownOperation_ThrowsConnectionExceptionWithCode()
        {
            using var server = new FakeConnectionServer(Token, StandardHandler(Token));
            using ConnectionClient client = ConnectionClient.Connect(DescriptorFor(server, "Sample.nwf"));

            ConnectionException ex = Assert.Throws<ConnectionException>(() => client.Call("does.not.exist"));
            Assert.Equal(ErrorCodes.UnknownOperation, ex.Code);
            Assert.Contains("does.not.exist", ex.Message);
        }

        [Fact]
        public void Connect_WrongToken_ThrowsUnauthorized()
        {
            using var server = new FakeConnectionServer(Token, StandardHandler(Token));
            SessionDescriptor descriptor = DescriptorFor(server, "Sample.nwf");
            descriptor.Token = "wrong-token";

            ConnectionException ex = Assert.Throws<ConnectionException>(() => ConnectionClient.Connect(descriptor));
            Assert.Equal(ErrorCodes.Unauthorized, ex.Code);
        }

        [Fact]
        public void SessionDiscovery_DiscoversLiveSession_AndIgnoresDeadProcess()
        {
            string directory = SessionDiscovery.SessionsDirectory;
            Directory.CreateDirectory(directory);
            string liveFile = Path.Combine(directory, Environment.ProcessId + ".json");
            string deadFile = Path.Combine(directory, "999999.json");
            string marker = "NavisworksConnection Test " + Guid.NewGuid().ToString("N");
            try
            {
                File.WriteAllText(liveFile, JsonConvert.SerializeObject(new SessionDescriptor
                {
                    PipeName = "NavisworksConnection.test.pipe",
                    Token = "token",
                    Pid = Environment.ProcessId,
                    StartedUtc = "2026-12-30T00:00:00.0000000Z",
                    DocumentTitle = marker
                }));
                File.WriteAllText(deadFile, JsonConvert.SerializeObject(new SessionDescriptor
                {
                    PipeName = "NavisworksConnection.dead.pipe",
                    Token = "token",
                    Pid = 999999,
                    StartedUtc = "2026-12-30T00:00:00.0000000Z",
                    DocumentTitle = marker
                }));

                IReadOnlyList<SessionDescriptor> sessions = SessionDiscovery.Discover();

                Assert.Contains(sessions, s => s.PipeName == "NavisworksConnection.test.pipe" && s.DocumentTitle == marker);
                Assert.DoesNotContain(sessions, s => s.PipeName == "NavisworksConnection.dead.pipe");
            }
            finally
            {
                if (File.Exists(liveFile)) File.Delete(liveFile);
                if (File.Exists(deadFile)) File.Delete(deadFile);
            }
        }

        [Fact]
        public void ClientNodes_AgainstFakeServer_WorkEndToEnd()
        {
            string marker = "NavisworksConnection Test " + Guid.NewGuid().ToString("N");
            using var server = new FakeConnectionServer(Token, StandardHandler(Token));
            string directory = SessionDiscovery.SessionsDirectory;
            Directory.CreateDirectory(directory);
            string sessionFile = Path.Combine(directory, Environment.ProcessId + ".json");
            try
            {
                File.WriteAllText(sessionFile, JsonConvert.SerializeObject(DescriptorFor(server, marker)));

                NavisSession session = Session.Connect(marker);
                Assert.Equal("Navisworks: Sample.nwf", session.ToString());
                Assert.True(session.HasDocument);

                Dictionary<string, object> info = Document.Info(session);
                Assert.Equal("Sample.nwf", info["Title"]);
                Assert.Equal("Meters", info["Units"]);

                IList<ModelItemRef> selected = Selection.Current(session);
                Assert.Single(selected);
                Assert.Equal("Wall-01 [Revit Instance]", selected[0].ToString());

                SelectionSetResult created = SelectionSets.Create(session, "Walls", selected);
                Assert.Equal("Created", created.Action);
                Assert.Equal(1, created.ItemCount);
                Assert.Equal("Created 'Walls' (1 items)", created.ToString());

                IList<SelectionSetInfo> sets = SelectionSets.List(session);
                Assert.Equal(2, sets.Count);
                Assert.Equal("Level 1 [Search Set]", sets[1].ToString());
            }
            finally
            {
                if (File.Exists(sessionFile)) File.Delete(sessionFile);
            }
        }
    }
}
