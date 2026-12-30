#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using NavisBridge.Contract;
using NavisBridge.Plugin.Threading;
using BridgeOperations = NavisBridge.Contract.Operations;
using Newtonsoft.Json;

namespace NavisBridge.Plugin.Operations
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
            _handlers[BridgeOperations.SessionPing] = _ => NavisOperations.Ping();
            _handlers[BridgeOperations.DocumentInfo] = _ => NavisOperations.DocumentInfo();
            _handlers[BridgeOperations.SelectionCurrent] = _ => NavisOperations.SelectionCurrent();
            _handlers[BridgeOperations.FindItemsByProperty] = NavisOperations.FindItemsByProperty;
            _handlers[BridgeOperations.PropertiesGet] = NavisOperations.PropertiesGet;
            _handlers[BridgeOperations.SelectionSetsCreate] = NavisOperations.SelectionSetsCreate;
            _handlers[BridgeOperations.SelectionSetsList] = _ => NavisOperations.SelectionSetsList();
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
            catch (BridgeOperationException ex)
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
