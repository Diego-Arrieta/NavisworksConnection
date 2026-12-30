#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using NavisworksConnection.Contract;
using NavisworksConnection.Plugin.Threading;
using ConnectionOps = NavisworksConnection.Contract.Operations;
using Newtonsoft.Json;

namespace NavisworksConnection.Plugin.Operations
{
    /// <summary>Maps operation identifiers to handlers and runs them on the UI thread.</summary>
    internal sealed class OperationRouter
    {
        private static readonly JsonSerializerSettings JsonSettings = new JsonSerializerSettings
        {
            Culture = CultureInfo.InvariantCulture,
            DateParseHandling = DateParseHandling.None,
            NullValueHandling = NullValueHandling.Ignore,
            Formatting = Formatting.None
        };

        private readonly Dictionary<string, Func<string?, object?>> _handlers =
            new Dictionary<string, Func<string?, object?>>(StringComparer.Ordinal);

        public OperationRouter()
        {
            _handlers[ConnectionOps.SessionPing] = _ => ConnectionOperations.Ping();
            _handlers[ConnectionOps.DocumentInfo] = _ => ConnectionOperations.DocumentInfo();
            _handlers[ConnectionOps.SelectionCurrent] = _ => ConnectionOperations.SelectionCurrent();
            _handlers[ConnectionOps.FindItemsByProperty] = ConnectionOperations.FindItemsByProperty;
            _handlers[ConnectionOps.PropertiesGet] = ConnectionOperations.PropertiesGet;
            _handlers[ConnectionOps.SelectionSetsCreate] = ConnectionOperations.SelectionSetsCreate;
            _handlers[ConnectionOps.SelectionSetsList] = _ => ConnectionOperations.SelectionSetsList();
        }

        /// <summary>Executes a request on the Navisworks UI thread and builds the response envelope.</summary>
        public ResponseEnvelope Execute(RequestEnvelope request)
        {
            if (!_handlers.TryGetValue(request.Op, out Func<string?, object?>? handler))
            {
                return Fail(request.Id, ErrorCodes.UnknownOperation, "Unknown operation '" + request.Op + "'.");
            }

            try
            {
                object? result = UiDispatcher.Invoke(() => handler(request.Payload));
                return new ResponseEnvelope
                {
                    Id = request.Id,
                    Ok = true,
                    Result = result == null ? null : JsonConvert.SerializeObject(result, JsonSettings)
                };
            }
            catch (ConnectionOperationException ex)
            {
                return Fail(request.Id, ex.Code, ex.Message);
            }
            catch (Exception ex)
            {
                return Fail(request.Id, ErrorCodes.Internal, ex.Message);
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
