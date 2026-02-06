using System;

namespace TestClient.Models
{
    /// <summary>
    /// Response containing session information from the login endpoint.
    /// </summary>
    public class SessionResponse
    {
        public Guid SessionId { get; set; }
        public int Status { get; set; }
        public string DeviceId { get; set; }
        public string UserId { get; set; }
        public int ProductType { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime LastModified { get; set; }
    }
}
