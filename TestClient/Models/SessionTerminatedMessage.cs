using System;

namespace TestClient.Models
{
    /// <summary>
    /// Message received when a session has been terminated by the server.
    /// </summary>
    public class SessionTerminatedMessage
    {
        public Guid SessionId { get; set; }
        public string Reason { get; set; }
    }
}
