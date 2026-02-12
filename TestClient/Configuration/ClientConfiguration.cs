using System;

namespace TestClient.Configuration
{
    /// <summary>
    /// Configuration settings for the SignalR test client.
    /// </summary>
    public class ClientConfiguration
    {
        private const string API_VERSION = "0";
        private const string HUB_PATH = "hubs/sessions";

        /// <summary>
        /// Gets the base URL of the API server.
        /// </summary>
        public string BaseUrl { get; }

        /// <summary>
        /// Gets the API version.
        /// </summary>
        public string ApiVersion => API_VERSION;

        /// <summary>
        /// Gets the organization ID.
        /// </summary>
        public string OrganizationId { get; }

        /// <summary>
        /// Gets the product type (studio or hub).
        /// </summary>
        public string ProductType { get; }

        /// <summary>
        /// Gets the device identifier (auto-generated GUID).
        /// </summary>
        public string DeviceId { get; }

        /// <summary>
        /// Gets the heartbeat interval.
        /// </summary>
        public TimeSpan HeartbeatInterval { get; }

        /// <summary>
        /// Gets the hub path.
        /// </summary>
        public string HubPath => HUB_PATH;

        /// <summary>
        /// Determines if the base URL is localhost.
        /// </summary>
        private bool IsLocalhost
        {
            get
            {
                try
                {
                    var uri = new Uri(BaseUrl);
                    return uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
                           uri.Host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase) ||
                           uri.Host.Equals("::1", StringComparison.OrdinalIgnoreCase);
                }
                catch
                {
                    return false;
                }
            }
        }

        /// <summary>
        /// Initializes a new instance of the ClientConfiguration class.
        /// </summary>
        private ClientConfiguration(string baseUrl, string organizationId, string deviceId, TimeSpan heartbeatInterval, string productType)
        {
            BaseUrl = baseUrl ?? throw new ArgumentNullException(nameof(baseUrl));
            OrganizationId = organizationId ?? throw new ArgumentNullException(nameof(organizationId));
            DeviceId = deviceId ?? throw new ArgumentNullException(nameof(deviceId));
            HeartbeatInterval = heartbeatInterval;
            ProductType = productType ?? throw new ArgumentNullException(nameof(productType));
        }

        /// <summary>
        /// Creates a new configuration builder.
        /// </summary>
        public static Builder Create(string baseUrl, string organizationId)
        {
            return new Builder(baseUrl, organizationId);
        }

        /// <summary>
        /// Gets the login endpoint URL.
        /// </summary>
        public string GetLoginUrl()
        {
            string apiPrefix = IsLocalhost ? "" : "/api";
            return $"{BaseUrl}{apiPrefix}/v{ApiVersion}/products/Organizations/{OrganizationId}/{ProductType}/sessions/login";
        }

        /// <summary>
        /// Gets the logout endpoint URL for terminating a session.
        /// </summary>
        /// <param name="sessionId">The session ID to terminate.</param>
        public string GetLogoutUrl(Guid sessionId)
        {
            string apiPrefix = IsLocalhost ? "" : "/api";
            return $"{BaseUrl}{apiPrefix}/v{ApiVersion}/products/Organizations/{OrganizationId}/{ProductType}/sessions/{sessionId}";
        }

        /// <summary>
        /// Gets the hub URL.
        /// </summary>
        public string GetHubUrl()
        {
            var uriBuilder = new UriBuilder(BaseUrl);

            if (!string.IsNullOrEmpty(HubPath))
            {
                string apiPrefix = IsLocalhost ? "" : "api/";
                uriBuilder.Path = apiPrefix + HubPath.TrimStart('/');
            }

            return uriBuilder.Uri.ToString();
        }

        /// <summary>
        /// Gets the product type as an integer (0 for studio, 1 for hub).
        /// </summary>
        public int GetProductTypeAsInt()
        {
            return ProductType.ToLowerInvariant() == "studio" ? 0 : 1;
        }

        /// <summary>
        /// Builder for creating ClientConfiguration instances.
        /// </summary>
        public class Builder
        {
            private readonly string baseUrl;
            private readonly string organizationId;
            private readonly string deviceId;
            private TimeSpan heartbeatInterval;
            private string productType;

            internal Builder(string baseUrl, string organizationId)
            {
                this.baseUrl = baseUrl;
                this.organizationId = organizationId;
                this.deviceId = Guid.NewGuid().ToString();
                this.heartbeatInterval = TimeSpan.FromMinutes(1);
                this.productType = "studio";
            }

            /// <summary>
            /// Sets the heartbeat interval. Default is 1 minute.
            /// </summary>
            public Builder WithHeartbeatInterval(TimeSpan interval)
            {
                this.heartbeatInterval = interval;
                return this;
            }

            /// <summary>
            /// Sets the product type. Default is "studio".
            /// </summary>
            /// <param name="type">The product type (studio or hub)</param>
            public Builder WithProductType(string type)
            {
                if (string.IsNullOrWhiteSpace(type))
                    throw new ArgumentException("Product type cannot be null or empty.", nameof(type));

                string lowerType = type.ToLowerInvariant();
                if (lowerType != "studio" && lowerType != "hub")
                    throw new ArgumentException("Product type must be either 'studio' or 'hub'.", nameof(type));

                this.productType = lowerType;
                return this;
            }

            /// <summary>
            /// Builds the ClientConfiguration instance.
            /// </summary>
            public ClientConfiguration Build()
            {
                return new ClientConfiguration(baseUrl, organizationId, deviceId, heartbeatInterval, productType);
            }
        }
    }
}
