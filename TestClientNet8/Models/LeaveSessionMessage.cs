namespace TestClientNet8.Models
{
    /// <summary>
    /// Message sent to leave a session via SignalR hub.
    /// </summary>
    public class LeaveSessionMessage
    {
        public Guid SessionId { get; set; }
    }
}
