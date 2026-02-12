namespace TestClientNet8.Models
{
    /// <summary>
    /// Message sent to join a session via SignalR hub.
    /// </summary>
    public class JoinSessionMessage
    {
        public int ProductType { get; set; }
        public Guid SessionId { get; set; }
    }
}
