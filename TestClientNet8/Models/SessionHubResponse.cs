namespace TestClientNet8.Models
{
    /// <summary>
    /// Standard response from SignalR hub method invocations.
    /// </summary>
    public class SessionHubResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; }
    }
}
