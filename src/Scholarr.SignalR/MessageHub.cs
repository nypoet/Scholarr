using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.SignalR;
using Scholarr.Common.ApiNames;
using Scholarr.Common.EnvironmentInfo;
using Scholarr.Common.Serializer;

namespace Scholarr.SignalR
{
    public class SignalRMessageBroadcaster : IBroadcastSignalRMessage
    {
        private readonly IHubContext<MessageHub> _hubContext;

        public SignalRMessageBroadcaster(IHubContext<MessageHub> hubContext)
        {
            _hubContext = hubContext;
        }

        // Other programs get the names of /api/v1; the web pages ask for those of /api/v2
        public async Task BroadcastMessage(SignalRMessage message)
        {
            if (MessageHub.HasListeners(MessageHub.V1))
            {
                await _hubContext.Clients.Group(MessageHub.V1).SendAsync("receiveMessage", message);
            }

            if (MessageHub.HasListeners(MessageHub.V2))
            {
                await _hubContext.Clients.Group(MessageHub.V2).SendAsync("receiveMessage", ToV2(message));
            }
        }

        public static SignalRMessage ToV2(SignalRMessage message)
        {
            var commands = message.Name is "command" or "system/task";
            var body = NameTranslator.ToV2.Json(Encoding.UTF8.GetBytes(STJson.ToJson(message.Body)), commands);

            return new SignalRMessage
            {
                Name = NameTranslator.ToV2.Route(message.Name),
                Body = JsonSerializer.Deserialize<JsonElement>(body),
                Action = message.Action
            };
        }

        public bool IsConnected => MessageHub.IsConnected;
    }

    public class MessageHub : Hub
    {
        public const string V1 = "v1";
        public const string V2 = "v2";

        // Each connection and the names it wants
        private static readonly Dictionary<string, string> _connections = new ();

        public static bool IsConnected
        {
            get
            {
                lock (_connections)
                {
                    return _connections.Count != 0;
                }
            }
        }

        public static bool HasListeners(string names)
        {
            lock (_connections)
            {
                return _connections.ContainsValue(names);
            }
        }

        public override async Task OnConnectedAsync()
        {
            var names = Context.GetHttpContext()?.Request.Query["names"].ToString() == V2 ? V2 : V1;

            await Groups.AddToGroupAsync(Context.ConnectionId, names);

            lock (_connections)
            {
                _connections[Context.ConnectionId] = names;
            }

            var message = new SignalRMessage
            {
                Name = "version",
                Body = new
                {
                    Version = BuildInfo.Version.ToString()
                }
            };

            await Clients.All.SendAsync("receiveMessage", message);
            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception exception)
        {
            lock (_connections)
            {
                _connections.Remove(Context.ConnectionId);
            }

            await base.OnDisconnectedAsync(exception);
        }
    }
}
