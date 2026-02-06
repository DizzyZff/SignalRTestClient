using System;

namespace TestClient.Models
{
    /// <summary>
    /// Message sent periodically to maintain session alive status.
    /// </summary>
    public class HeartbeatMessage
    {
        public Guid SessionId { get; set; }
        public DateTime Timestamp { get; set; }
    }
}
