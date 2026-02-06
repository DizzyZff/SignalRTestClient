using System;

namespace TestClient.Models
{
    /// <summary>
    /// Message sent to leave a session via SignalR hub.
    /// </summary>
    public class LeaveSessionMessage
    {
        public Guid SessionId { get; set; }
    }
}
