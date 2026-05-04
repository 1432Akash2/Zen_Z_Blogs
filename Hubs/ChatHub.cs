using Microsoft.AspNetCore.SignalR;
using System.Collections.Concurrent;
using Zen_Z_Blogs.IRepositories;
using Zen_Z_Blogs.Models;

namespace Zen_Z_Blogs.Hubs
{
    public class ChatHub : Hub
    {
        private static ConcurrentDictionary<string, HashSet<string>> users = new();
        private readonly IMessageRepository _repo;

        public ChatHub(IMessageRepository repo)
        {
            _repo = repo;
        }

        public override async Task OnConnectedAsync()
        {
            var userId = Context.GetHttpContext()?.Request.Query["userId"].ToString();

            if (string.IsNullOrEmpty(userId))
                return;

            var connections = users.GetOrAdd(userId, _ => new HashSet<string>());

            lock (connections)
            {
                connections.Add(Context.ConnectionId);
            }

            await Clients.All.SendAsync("OnlineUsers", users.Keys);

            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            var user = users.FirstOrDefault(x => x.Value.Contains(Context.ConnectionId));

            if (!string.IsNullOrEmpty(user.Key))
            {
                lock (user.Value)
                {
                    user.Value.Remove(Context.ConnectionId);

                    if (user.Value.Count == 0)
                        users.TryRemove(user.Key, out _);
                }
            }

            await Clients.All.SendAsync("OnlineUsers", users.Keys);

            await base.OnDisconnectedAsync(exception);
        }

        public async Task SendPrivateMessage(string senderId, string receiverId, string message)
        {
            int sId = int.Parse(senderId);
            int rId = int.Parse(receiverId);

            var msg = new ChatMessage
            {
                Sender_Id = sId,
                Receiver_Id = rId,
                MessageText = message,
                Is_Read = false,
                Sent_At = DateTime.UtcNow
            };

     

            // ✅ Save to DB
            await _repo.SaveMessage(msg);

            // ✅ Map for frontend
            var msgObj = new
            {
                senderId = msg.Sender_Id,
                receiverId = msg.Receiver_Id,
                message = msg.MessageText,
                timestamp = msg.Sent_At
            };

            // send to receiver
            if (users.TryGetValue(receiverId, out var connections))
            {
                foreach (var conn in connections)
                {
                    await Clients.Client(conn).SendAsync("ReceiveMessage", msgObj);
                }
            }

            // send back to sender
            await Clients.Caller.SendAsync("ReceiveMessage", msgObj);
        }
        public async Task Typing(string senderId, string receiverId)
        {
            if (users.TryGetValue(receiverId, out var connections))
            {
                foreach (var conn in connections)
                {
                    await Clients.Client(conn).SendAsync("UserTyping", senderId);
                }
            }
        }
    }
}