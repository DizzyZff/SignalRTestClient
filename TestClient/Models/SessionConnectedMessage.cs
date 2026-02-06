using System;

namespace TestClient.Models
{
    /// <summary>
    /// Message received when successfully connected to a session.
    /// </summary>
    public class SessionConnectedMessage
    {
        public string ConnectionId { get; set; }
        public Guid SessionId { get; set; }
    }
}
