using System.Collections.Concurrent;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using SkillSwap_Second_delieverable.Models;
using SkillSwap_Second_delieverable.Models.Interfaces;
using SkillSwap_Second_delieverable.Services;

namespace SkillSwap_Second_delieverable.Hubs
{
    // Signaling for one-to-one audio/video calls. The media itself travels directly between the two
    // browsers (WebRTC); this hub only passes the offer, answer and network candidates between them.
    // A call room is a learning session, and only the two students of that session may enter it.
    [Authorize]
    public class CallHub : Hub
    {
        private const int MaxPeople = 2;

        // connection id -> (session id, user id)
        private static readonly ConcurrentDictionary<string, (int Session, string User)> Members = new();
        // session id -> when the other student was last notified about a call (limits repeat alerts)
        private static readonly ConcurrentDictionary<int, DateTime> LastRing = new();

        private readonly IRepository<LearningSession> _sessions;
        private readonly IRepository<ExchangeRequest> _requests;
        private readonly INotificationService _notifications;

        public CallHub(IRepository<LearningSession> sessions, IRepository<ExchangeRequest> requests,
            INotificationService notifications)
        {
            _sessions = sessions;
            _requests = requests;
            _notifications = notifications;
        }

        private string UserId => Context.User!.FindFirstValue(ClaimTypes.NameIdentifier)!;
        private static string Room(int sessionId) => "call:" + sessionId;

        // Returns "ok", "full", "closed" or "denied".
        public async Task<string> Join(int sessionId)
        {
            var session = await _sessions.GetByIdAsync(sessionId);
            var request = session == null ? null : await _requests.GetByIdAsync(session.RequestId);
            if (session == null || request == null || !SessionRules.IsParticipant(request, UserId))
                return "denied";
            if (!SessionRules.CanJoinCall(session, UserId, request, DateTime.UtcNow))
                return "closed";

            // One connection per student, at most two students in a room.
            var inRoom = Members.Where(m => m.Value.Session == sessionId).ToList();
            if (inRoom.Any(m => m.Value.User == UserId) || inRoom.Count >= MaxPeople)
                return "full";

            Members[Context.ConnectionId] = (sessionId, UserId);
            await Groups.AddToGroupAsync(Context.ConnectionId, Room(sessionId));

            if (inRoom.Count == 0)
            {
                // First one in: alert the other student (at most once every two minutes).
                var now = DateTime.UtcNow;
                if (!LastRing.TryGetValue(sessionId, out var last) || now - last > TimeSpan.FromMinutes(2))
                {
                    LastRing[sessionId] = now;
                    var name = Context.User!.FindFirstValue("FullName") ?? "Your partner";
                    await _notifications.NotifyAsync(SessionRules.OtherParty(request, UserId),
                        $"{name} is calling you for \"{session.Topic}\". Tap to join.", $"/Sessions/Call/{sessionId}");
                }
            }
            else
            {
                // The student who was waiting starts the connection.
                await Clients.OthersInGroup(Room(sessionId)).SendAsync("PeerJoined");
            }

            return "ok";
        }

        // Relays an offer, answer or ICE candidate to the other student in the room.
        public async Task Signal(int sessionId, string type, string payload)
        {
            if (!Members.TryGetValue(Context.ConnectionId, out var me) || me.Session != sessionId) return;
            if (payload.Length > 20000) return; // an SDP is a few KB; refuse anything absurd
            await Clients.OthersInGroup(Room(sessionId)).SendAsync("Signal", type, payload);
        }

        public async Task Leave()
        {
            if (Members.TryRemove(Context.ConnectionId, out var me))
            {
                await Groups.RemoveFromGroupAsync(Context.ConnectionId, Room(me.Session));
                await Clients.Group(Room(me.Session)).SendAsync("PeerLeft");
            }
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            await Leave();
            await base.OnDisconnectedAsync(exception);
        }
    }
}
