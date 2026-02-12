using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using TestClient.Configuration;
using TestClient.Models;

namespace TestClient.Services
{
    /// <summary>
    /// Manages multiple concurrent SignalR sessions for testing purposes.
    /// </summary>
    public class ConcurrentSessionManager : IDisposable
    {
        private readonly ClientConfiguration configuration;
        private readonly List<string> jwtTokens;
        private readonly List<SessionClient> clients;
        private readonly bool verboseMode;
        private readonly object lockObject = new object();
        private bool disposed = false;

        /// <summary>
        /// Gets the number of active clients.
        /// </summary>
        public int ActiveClientCount
        {
            get
            {
                lock (lockObject)
                {
                    return clients.Count(c => c.IsConnected);
                }
            }
        }

        /// <summary>
        /// Gets the total number of clients.
        /// </summary>
        public int TotalClientCount
        {
            get
            {
                lock (lockObject)
                {
                    return clients.Count;
                }
            }
        }

        /// <summary>
        /// Initializes a new instance of the ConcurrentSessionManager class.
        /// </summary>
        public ConcurrentSessionManager(ClientConfiguration configuration, List<string> jwtTokens, bool verboseMode = false)
        {
            this.configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
            this.jwtTokens = jwtTokens ?? throw new ArgumentNullException(nameof(jwtTokens));
            this.verboseMode = verboseMode;

            if (jwtTokens.Count == 0)
            {
                throw new ArgumentException("At least one JWT token is required.", nameof(jwtTokens));
            }

            this.clients = new List<SessionClient>();
        }

        /// <summary>
        /// Connects all clients concurrently.
        /// </summary>
        public async Task ConnectAllAsync(CancellationToken cancellationToken = default)
        {
            Console.WriteLine($"=== Starting Concurrent Connection Test ===");
            Console.WriteLine($"Number of clients: {jwtTokens.Count}");
            Console.WriteLine();

            var connectionTasks = new List<Task<ConnectionResult>>();

            for (int i = 0; i < jwtTokens.Count; i++)
            {
                int clientIndex = i;
                string token = jwtTokens[i];

                connectionTasks.Add(Task.Run(async () =>
                {
                    return await ConnectClientAsync(clientIndex, token, cancellationToken);
                }, cancellationToken));
            }

            var results = await Task.WhenAll(connectionTasks);

            Console.WriteLine();
            Console.WriteLine("=== Connection Results Summary ===");

            int successCount = results.Count(r => r.Success);
            int failureCount = results.Count(r => !r.Success);

            Console.WriteLine($"Total clients: {jwtTokens.Count}");
            Console.WriteLine($"Successfully connected: {successCount}");
            Console.WriteLine($"Failed to connect: {failureCount}");
            Console.WriteLine();

            if (failureCount > 0)
            {
                Console.WriteLine("Failed connections:");
                foreach (var result in results.Where(r => !r.Success))
                {
                    Console.WriteLine($"  Client {result.ClientIndex}: {result.ErrorMessage}");
                }
                Console.WriteLine();
            }

            if (successCount > 0)
            {
                Console.WriteLine("Successfully connected sessions:");
                foreach (var result in results.Where(r => r.Success))
                {
                    Console.WriteLine($"  Client {result.ClientIndex}: SessionId={result.SessionId}, UserId={result.UserId}");
                }
                Console.WriteLine();
            }

            Console.WriteLine("=== All Clients Running ===");
            Console.WriteLine("Listening for messages on all connections... (Press Ctrl+C to stop)");
            Console.WriteLine("-------------------------------------------");
            Console.WriteLine();
        }

        /// <summary>
        /// Disconnects all clients.
        /// </summary>
        public async Task DisconnectAllAsync()
        {
            Console.WriteLine($"Disconnecting all clients ({TotalClientCount})...");

            var disconnectTasks = new List<Task>();

            lock (lockObject)
            {
                foreach (var client in clients)
                {
                    disconnectTasks.Add(DisconnectClientSafelyAsync(client));
                }
            }

            await Task.WhenAll(disconnectTasks);

            Console.WriteLine("All clients disconnected.");
        }

        /// <summary>
        /// Disposes of all resources.
        /// </summary>
        public void Dispose()
        {
            if (disposed)
                return;

            DisconnectAllAsync().GetAwaiter().GetResult();

            lock (lockObject)
            {
                foreach (var client in clients)
                {
                    try
                    {
                        client.Dispose();
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error disposing client: {ex.Message}");
                    }
                }
                clients.Clear();
            }

            disposed = true;
        }

        #region Private Methods

        private async Task<ConnectionResult> ConnectClientAsync(int clientIndex, string jwtToken, CancellationToken cancellationToken)
        {
            var result = new ConnectionResult { ClientIndex = clientIndex };

            try
            {
                Console.WriteLine($"[Client {clientIndex}] Starting connection...");

                var client = new SessionClient(configuration, jwtToken, verboseMode);

                client.SessionTerminated += (sender, e) => OnClientSessionTerminated(clientIndex, e);
                client.SessionConnected += (sender, e) => OnClientSessionConnected(clientIndex, e);

                lock (lockObject)
                {
                    clients.Add(client);
                }

                await client.ConnectAsync(cancellationToken);

                result.Success = true;
                result.SessionId = client.SessionId;
                result.UserId = client.SessionId.ToString(); // Simplified; actual user ID would come from session response

                Console.WriteLine($"[Client {clientIndex}] Connected successfully! SessionId: {client.SessionId}");

                return result;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.ErrorMessage = ex.Message;

                Console.WriteLine($"[Client {clientIndex}] Connection failed: {ex.Message}");

                return result;
            }
        }

        private async Task DisconnectClientSafelyAsync(SessionClient client)
        {
            try
            {
                await client.DisconnectAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error disconnecting client: {ex.Message}");
            }
        }

        private void OnClientSessionTerminated(int clientIndex, SessionTerminatedMessage message)
        {
            Console.WriteLine($"[Client {clientIndex}] Session terminated - SessionId: {message.SessionId}, Reason: {message.Reason}");
        }

        private void OnClientSessionConnected(int clientIndex, SessionConnectedMessage message)
        {
            Console.WriteLine($"[Client {clientIndex}] Session connected - ConnectionId: {message.ConnectionId}");
        }

        #endregion

        #region Helper Classes

        private class ConnectionResult
        {
            public int ClientIndex { get; set; }
            public bool Success { get; set; }
            public Guid SessionId { get; set; }
            public string UserId { get; set; }
            public string ErrorMessage { get; set; }
        }

        #endregion
    }
}
