using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.Logging;
using TestClient.Configuration;
using TestClient.Models;

namespace TestClient.Services
{
    /// <summary>
    /// SignalR client for managing session connections with JWT authentication and long polling.
    /// </summary>
    public class SessionClient : IDisposable
    {
        private readonly ClientConfiguration configuration;
        private readonly string jwtToken;
        private readonly HttpClient httpClient;
        private readonly bool verboseMode;

        private HubConnection connection;
        private Timer heartbeatTimer;
        private Guid sessionId;
        private CancellationTokenSource reconnectCts;

        /// <summary>
        /// Event raised when the session is terminated by the server.
        /// </summary>
        public event EventHandler<SessionTerminatedMessage> SessionTerminated;

        /// <summary>
        /// Event raised when successfully connected to a session.
        /// </summary>
        public event EventHandler<SessionConnectedMessage> SessionConnected;

        /// <summary>
        /// Gets whether the client is currently connected.
        /// </summary>
        public bool IsConnected => connection?.State == HubConnectionState.Connected;

        /// <summary>
        /// Gets the current session ID.
        /// </summary>
        public Guid SessionId => sessionId;

        /// <summary>
        /// Initializes a new instance of the SessionClient class.
        /// </summary>
        public SessionClient(ClientConfiguration configuration, string jwtToken, bool verboseMode = false)
        {
            this.configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
            this.jwtToken = jwtToken ?? throw new ArgumentNullException(nameof(jwtToken));
            this.httpClient = new HttpClient();
            this.verboseMode = verboseMode;
        }

        /// <summary>
        /// Connects to the server and establishes a session.
        /// </summary>
        public async Task ConnectAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                LogVerbose("=== Starting Connection Process ===");
                LogVerbose("");

                var sessionResponse = await LoginAsync(cancellationToken);
                if (sessionResponse == null || sessionResponse.SessionId == Guid.Empty)
                {
                    throw new InvalidOperationException("Failed to obtain session ID from login endpoint.");
                }

                sessionId = sessionResponse.SessionId;
                Console.WriteLine($"Session ID: {sessionId}");
                Console.WriteLine($"User ID: {sessionResponse.UserId}");
                Console.WriteLine($"Session Status: {sessionResponse.Status}");
                Console.WriteLine();

                BuildConnection();

                await StartConnectionAsync(cancellationToken);

                await JoinSessionAsync(cancellationToken);

                StartHeartbeat();

                Console.WriteLine("=== Connection Established Successfully ===");
                Console.WriteLine("Listening for messages... (Press Ctrl+C to stop)");
                Console.WriteLine("-------------------------------------------");
                Console.WriteLine();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Connection failed: {ex.Message}");
                await DisconnectAsync();
                throw;
            }
        }

        /// <summary>
        /// Disconnects from the server and cleans up resources.
        /// </summary>
        public async Task DisconnectAsync()
        {
            Console.WriteLine("Disconnecting...");

            StopHeartbeat();

            // Terminate session on server via HTTP DELETE
            await LogoutAsync();

            if (connection != null && connection.State == HubConnectionState.Connected)
            {
                await LeaveSessionAsync();
            }

            if (connection != null)
            {
                try
                {
                    using (var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5)))
                    {
                        await connection.StopAsync(cts.Token);
                        await connection.DisposeAsync();
                    }
                    connection = null;
                    Console.WriteLine("Disconnected successfully.");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error during disconnect: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// Disposes of the client resources.
        /// </summary>
        public void Dispose()
        {
            DisconnectAsync().GetAwaiter().GetResult();
            reconnectCts?.Dispose();
            httpClient?.Dispose();
        }

        /// <summary>
        /// Logs a message only when verbose mode is enabled.
        /// </summary>
        private void LogVerbose(string message)
        {
            if (verboseMode)
            {
                Console.WriteLine(message);
            }
        }

        #region Private Methods - Login

        private async Task<SessionResponse> LoginAsync(CancellationToken cancellationToken)
        {
            LogVerbose("Logging in to obtain session ID...");

            try
            {
                string loginUrl = configuration.GetLoginUrl();
                LogVerbose($"Login URL: {loginUrl}");

                var loginRequest = new
                {
                    DeviceId = configuration.DeviceId
                };

                string jsonContent = JsonSerializer.Serialize(loginRequest);
                var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

                var request = new HttpRequestMessage(HttpMethod.Post, loginUrl)
                {
                    Content = content
                };
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jwtToken);

                LogVerbose("Sending login request...");
                HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    string errorContent = await response.Content.ReadAsStringAsync();
                    Console.WriteLine($"Login failed with status {response.StatusCode}");
                    Console.WriteLine($"Error: {errorContent}");
                    return null;
                }

                string responseContent = await response.Content.ReadAsStringAsync();
                LogVerbose($"Login response: {responseContent}");

                var sessionResponse = JsonSerializer.Deserialize<SessionResponse>(responseContent, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (sessionResponse == null || sessionResponse.SessionId == Guid.Empty)
                {
                    Console.WriteLine("Failed to parse session response or session ID is empty.");
                    return null;
                }

                LogVerbose("Login successful!");
                return sessionResponse;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Login error: {ex.Message}");
                return null;
            }
        }

        private async Task<bool> LogoutAsync(CancellationToken cancellationToken = default)
        {
            if (sessionId == Guid.Empty)
            {
                LogVerbose("Logout skipped: No active session ID.");
                return true;
            }

            LogVerbose("Logging out to terminate session on server...");

            try
            {
                string logoutUrl = configuration.GetLogoutUrl(sessionId);
                LogVerbose($"Logout URL: {logoutUrl}");

                var request = new HttpRequestMessage(HttpMethod.Delete, logoutUrl);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jwtToken);

                LogVerbose("Sending logout request...");
                HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    string errorContent = await response.Content.ReadAsStringAsync();
                    Console.WriteLine($"Logout failed with status {response.StatusCode}");
                    Console.WriteLine($"Error: {errorContent}");
                    return false;
                }

                LogVerbose("Logout successful! Session terminated on server.");
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Logout error: {ex.Message}");
                return false;
            }
        }

        #endregion

        #region Private Methods - Connection

        private void BuildConnection()
        {
            LogVerbose("Building SignalR connection...");

            string hubUrl = configuration.GetHubUrl();
            LogVerbose($"Hub URL: {hubUrl}");
            LogVerbose($"Negotiation will be attempted at: {hubUrl}/negotiate");

            connection = new HubConnectionBuilder()
                .WithUrl(hubUrl, options =>
                {
                    options.Transports = Microsoft.AspNetCore.Http.Connections.HttpTransportType.LongPolling;

                    options.AccessTokenProvider = () => Task.FromResult(jwtToken);

                    options.SkipNegotiation = false;

                    options.HttpMessageHandlerFactory = (handler) =>
                    {
                        if (handler is System.Net.Http.HttpClientHandler clientHandler)
                        {
                            clientHandler.UseCookies = true;
                            clientHandler.AllowAutoRedirect = true;
                        }
                        return handler;
                    };
                })
                .WithAutomaticReconnect()
                .ConfigureLogging(logging =>
                {
                    logging.SetMinimumLevel(verboseMode ? LogLevel.Trace : LogLevel.Error);
                    logging.AddConsole();
                })
                .Build();

            connection.Closed += OnConnectionClosed;
            connection.Reconnecting += OnReconnecting;
            connection.Reconnected += OnReconnected;

            RegisterHubMethodHandlers();

            LogVerbose("Connection configured with long polling transport.");
            LogVerbose($"Timeout: {30} seconds, Handshake timeout: {15} seconds");
        }

        private void RegisterHubMethodHandlers()
        {
            LogVerbose("Registering hub method handlers...");

            connection.On<SessionTerminatedMessage>("OnSessionTerminated", (message) =>
            {
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] SESSION TERMINATED!");
                Console.WriteLine($"  Session ID: {message.SessionId}");
                Console.WriteLine($"  Reason: {message.Reason}");

                if (message.SessionId == sessionId)
                {
                    Console.WriteLine("  This is our session - triggering logout event...");
                    SessionTerminated?.Invoke(this, message);
                }
            });

            connection.On<SessionConnectedMessage>("OnConnected", (message) =>
            {
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] SESSION CONNECTED!");
                Console.WriteLine($"  Connection ID: {message.ConnectionId}");
                Console.WriteLine($"  Session ID: {message.SessionId}");

                SessionConnected?.Invoke(this, message);
            });

            LogVerbose("Hub method handlers registered.");
        }

        private async Task StartConnectionAsync(CancellationToken cancellationToken)
        {
            LogVerbose("Starting connection...");
            LogVerbose($"Initial connection state: {connection.State}");

            try
            {
                LogVerbose("Attempting to establish SignalR connection...");
                LogVerbose("This will attempt negotiation and then establish transport...");

                await connection.StartAsync(cancellationToken);

                LogVerbose($"Connected! ConnectionId: {connection.ConnectionId}");
                LogVerbose($"Connection State: {connection.State}");
                LogVerbose("");
            }
            catch (HttpRequestException httpEx)
            {
                Console.WriteLine($"HTTP request failed during connection: {httpEx.Message}");
                Console.WriteLine($"Inner Exception: {httpEx.InnerException?.Message}");
                throw;
            }
            catch (TimeoutException timeoutEx)
            {
                Console.WriteLine($"Connection timeout: {timeoutEx.Message}");
                throw;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to connect: {ex.Message}");
                Console.WriteLine($"Exception Type: {ex.GetType().Name}");
                if (ex.InnerException != null)
                {
                    Console.WriteLine($"Inner Exception: {ex.InnerException.Message}");
                    Console.WriteLine($"Inner Exception Type: {ex.InnerException.GetType().Name}");
                }
                throw;
            }
        }

        #endregion

        #region Private Methods - Session Management

        private async Task JoinSessionAsync(CancellationToken cancellationToken)
        {
            LogVerbose("Joining session...");

            try
            {
                if (connection == null || connection.State != HubConnectionState.Connected)
                {
                    throw new InvalidOperationException("Cannot join session: Not connected");
                }

                var joinMessage = new JoinSessionMessage
                {
                    ProductType = configuration.GetProductTypeAsInt(),
                    SessionId = sessionId
                };

                var response = await connection.InvokeAsync<SessionHubResponse>("JoinSession", joinMessage, cancellationToken);

                if (response.Success)
                {
                    LogVerbose($"Successfully joined session!");
                    LogVerbose($"  Message: {response.Message}");
                }
                else
                {
                    throw new InvalidOperationException($"Failed to join session: {response.Message}");
                }

                LogVerbose("");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error joining session: {ex.Message}");
                throw;
            }
        }

        private async Task LeaveSessionAsync(CancellationToken cancellationToken = default)
        {
            LogVerbose("Leaving session...");

            try
            {
                if (connection == null || connection.State != HubConnectionState.Connected)
                {
                    return;
                }

                var leaveMessage = new LeaveSessionMessage
                {
                    SessionId = sessionId
                };

                await connection.InvokeAsync<SessionHubResponse>("LeaveSession", leaveMessage, cancellationToken);
                LogVerbose("Left session successfully.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error leaving session: {ex.Message}");
            }
        }

        #endregion

        #region Private Methods - Heartbeat

        private void StartHeartbeat()
        {
            LogVerbose($"Starting heartbeat timer (interval: {configuration.HeartbeatInterval.TotalMinutes} minutes)...");
            StopHeartbeat();
            heartbeatTimer = new Timer(
                async _ => await SendHeartbeatAsync(),
                null,
                configuration.HeartbeatInterval,
                configuration.HeartbeatInterval);
        }

        private void StopHeartbeat()
        {
            heartbeatTimer?.Dispose();
            heartbeatTimer = null;
        }

        private async Task SendHeartbeatAsync()
        {
            try
            {
                if (connection == null || connection.State != HubConnectionState.Connected)
                {
                    LogVerbose($"[{DateTime.Now:HH:mm:ss}] Heartbeat skipped: Not connected");
                    return;
                }

                var heartbeatMessage = new HeartbeatMessage
                {
                    SessionId = sessionId,
                    Timestamp = DateTime.UtcNow
                };

                var response = await connection.InvokeAsync<SessionHubResponse>("Heartbeat", heartbeatMessage);

                if (response.Success)
                {
                    LogVerbose($"[{DateTime.Now:HH:mm:ss}] Heartbeat sent successfully");
                }
                else
                {
                    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Heartbeat failed: {response.Message}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Heartbeat error: {ex.Message}");
            }
        }

        #endregion

        #region Event Handlers

        private Task OnConnectionClosed(Exception exception)
        {
            StopHeartbeat();

            if (exception != null)
            {
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Connection closed with error: {exception.Message}");
            }
            else
            {
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Connection closed.");
            }
            return Task.CompletedTask;
        }

        private Task OnReconnecting(Exception exception)
        {
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Reconnecting... Reason: {exception?.Message ?? "Unknown"}");
            return Task.CompletedTask;
        }

        private async Task OnReconnected(string connectionId)
        {
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Reconnected! New ConnectionId: {connectionId}");

            try
            {
                reconnectCts?.Cancel();
                reconnectCts?.Dispose();
                reconnectCts = new CancellationTokenSource();

                await JoinSessionAsync(reconnectCts.Token);
                StartHeartbeat();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Error rejoining session after reconnect: {ex.Message}");
            }
        }

        #endregion
    }
}
