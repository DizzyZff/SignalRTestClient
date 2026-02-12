using System;
using System.Threading;
using System.Threading.Tasks;
using TestClient.Configuration;
using TestClient.Services;

namespace TestClient
{
    /// <summary>
    /// Main entry point for the SignalR test client application.
    /// </summary>
    internal class Program
    {
        private static SessionClient client;
        private static ConcurrentSessionManager concurrentManager;
        private static CancellationTokenSource cts;
        private static bool verboseMode = false;
        private static bool isShuttingDown = false;

        static async Task Main(string[] args)
        {
            // Parse command-line arguments
            foreach (var arg in args)
            {
                if (arg.Equals("--verbose", StringComparison.OrdinalIgnoreCase) ||
                    arg.Equals("-v", StringComparison.OrdinalIgnoreCase))
                {
                    verboseMode = true;
                    Console.WriteLine("Verbose mode enabled.");
                }
            }

            Console.CancelKeyPress += OnCancelKeyPress;

            try
            {
                Console.Clear();
                Console.WriteLine("===========================================");
                Console.WriteLine("SignalR Test Client - JWT + Long Polling");
                Console.WriteLine("===========================================");
                Console.WriteLine();
                Console.WriteLine("Select test mode:");
                Console.WriteLine("  1. Single client mode");
                Console.WriteLine("  2. Concurrent clients mode (multiple JWT tokens)");
                Console.Write("Enter your choice (1 or 2): ");
                string modeChoice = Console.ReadLine()?.Trim();

                if (isShuttingDown) return;

                Console.Clear();

                if (modeChoice == "2")
                {
                    await RunConcurrentModeAsync();
                }
                else
                {
                    await RunSingleModeAsync();
                }

                Console.WriteLine();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Unexpected error: {ex.Message}");
                Console.WriteLine();
            }
        }

        /// <summary>
        /// Runs the application in concurrent mode with multiple JWT tokens.
        /// </summary>
        private static async Task RunConcurrentModeAsync()
        {
            Console.WriteLine();
            Console.WriteLine("=== Concurrent Clients Mode ===");
            Console.WriteLine();

            Console.WriteLine("Please enter the base URL (e.g., http://localhost:5000):");
            string baseUrl = Console.ReadLine();

            if (isShuttingDown) return;

            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                Console.WriteLine("Error: Base URL cannot be empty.");
                return;
            }

            Console.WriteLine("Please enter the organization ID:");
            string organizationId = Console.ReadLine();

            if (isShuttingDown) return;

            if (string.IsNullOrWhiteSpace(organizationId))
            {
                Console.WriteLine("Error: Organization ID cannot be empty.");
                return;
            }

            Console.WriteLine("Please enter the product type (studio or hub) [default: studio]:");
            string productType = Console.ReadLine();

            if (isShuttingDown) return;

            if (string.IsNullOrWhiteSpace(productType))
            {
                productType = "studio";
            }

            Console.WriteLine();

            ClientConfiguration configuration;
            try
            {
                configuration = ClientConfiguration
                    .Create(baseUrl, organizationId)
                    .WithProductType(productType)
                    .Build();
            }
            catch (ArgumentException ex)
            {
                Console.WriteLine($"Configuration error: {ex.Message}");
                Console.WriteLine();
                return;
            }

            PrintConfiguration(configuration);

            // Collect multiple JWT tokens
            var jwtTokens = new System.Collections.Generic.List<string>();
            Console.WriteLine("Enter JWT tokens (one per line).");
            Console.WriteLine("Enter an empty line when done:");
            Console.WriteLine();

            int tokenCount = 1;
            while (true)
            {
                Console.Write($"JWT Token {tokenCount}: ");
                string token = Console.ReadLine();

                if (isShuttingDown) return;

                if (string.IsNullOrWhiteSpace(token))
                {
                    if (jwtTokens.Count == 0)
                    {
                        Console.WriteLine("Error: At least one JWT token is required.");
                        return;
                    }
                    break;
                }

                jwtTokens.Add(token.Trim());
                tokenCount++;
            }

            Console.WriteLine();
            Console.WriteLine($"Total tokens entered: {jwtTokens.Count}");
            Console.WriteLine();

            cts = new CancellationTokenSource();

            try
            {
                concurrentManager = new ConcurrentSessionManager(configuration, jwtTokens, verboseMode);

                await concurrentManager.ConnectAllAsync(cts.Token);

                await WaitForCancellation(cts.Token);
            }
            catch (OperationCanceledException)
            {
                Console.WriteLine("Operation cancelled by user.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
            }
            finally
            {
                await CleanupConcurrent();
            }
        }

        /// <summary>
        /// Runs the application in single client mode.
        /// </summary>
        private static async Task RunSingleModeAsync()
        {
            Console.WriteLine();
            Console.WriteLine("=== Single Client Mode ===");
            Console.WriteLine();

            Console.WriteLine("Please enter the base URL (e.g., http://localhost:5000):");
            string baseUrl = Console.ReadLine();

            if (isShuttingDown) return;

            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                Console.WriteLine("Error: Base URL cannot be empty.");
                return;
            }

            Console.WriteLine("Please enter the organization ID:");
            string organizationId = Console.ReadLine();

            if (isShuttingDown) return;

            if (string.IsNullOrWhiteSpace(organizationId))
            {
                Console.WriteLine("Error: Organization ID cannot be empty.");
                return;
            }

            Console.WriteLine("Please enter the product type (studio or hub) [default: studio]:");
            string productType = Console.ReadLine();

            if (isShuttingDown) return;

            if (string.IsNullOrWhiteSpace(productType))
            {
                productType = "studio";
            }

            Console.WriteLine();

            ClientConfiguration configuration;
            try
            {
                configuration = ClientConfiguration
                    .Create(baseUrl, organizationId)
                    .WithProductType(productType)
                    .Build();
            }
            catch (ArgumentException ex)
            {
                Console.WriteLine($"Configuration error: {ex.Message}");
                Console.WriteLine();
                return;
            }

            PrintConfiguration(configuration);

            Console.WriteLine("Please enter your JWT token:");
            string jwtToken = Console.ReadLine();

            if (isShuttingDown) return;

            if (string.IsNullOrWhiteSpace(jwtToken))
            {
                Console.WriteLine("Error: JWT token cannot be empty.");
                return;
            }

            Console.WriteLine();

            cts = new CancellationTokenSource();

            try
            {
                client = new SessionClient(configuration, jwtToken, verboseMode);

                client.SessionTerminated += OnSessionTerminated;
                client.SessionConnected += OnSessionConnected;

                await client.ConnectAsync(cts.Token);

                await WaitForCancellation(cts.Token);
            }
            catch (OperationCanceledException)
            {
                Console.WriteLine("Operation cancelled by user.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
            }
            finally
            {
                await CleanupSingle();
            }
        }

        /// <summary>
        /// Prints the current configuration to the console.
        /// </summary>
        private static void PrintConfiguration(ClientConfiguration config)
        {
            Console.WriteLine("Configuration:");
            Console.WriteLine($"  Base URL: {config.BaseUrl}");
            Console.WriteLine($"  API Version: {config.ApiVersion}");
            Console.WriteLine($"  Organization ID: {config.OrganizationId}");
            Console.WriteLine($"  Product Type: {config.ProductType}");
            Console.WriteLine($"  Device ID: {config.DeviceId}");
            Console.WriteLine($"  Heartbeat Interval: {config.HeartbeatInterval.TotalMinutes} minutes");
            Console.WriteLine($"  Hub Path: {config.HubPath}");
            Console.WriteLine();
        }

        /// <summary>
        /// Waits until cancellation is requested.
        /// </summary>
        private static async Task WaitForCancellation(CancellationToken cancellationToken)
        {
            try
            {
                while (!cancellationToken.IsCancellationRequested)
                {
                    await Task.Delay(1000, cancellationToken);
                }
            }
            catch (TaskCanceledException)
            {
            }
        }

        /// <summary>
        /// Handles Ctrl+C gracefully.
        /// </summary>
        private static void OnCancelKeyPress(object sender, ConsoleCancelEventArgs e)
        {
            Console.WriteLine("\nShutdown signal received...");
            e.Cancel = true;
            isShuttingDown = true;
            cts?.Cancel();
        }

        /// <summary>
        /// Handles session terminated events.
        /// </summary>
        private static void OnSessionTerminated(object sender, Models.SessionTerminatedMessage e)
        {
            Console.WriteLine("Session terminated event received - initiating shutdown...");
            isShuttingDown = true;
            cts?.Cancel();
        }

        /// <summary>
        /// Handles session connected events.
        /// </summary>
        private static void OnSessionConnected(object sender, Models.SessionConnectedMessage e)
        {
        }

        /// <summary>
        /// Cleans up resources for single client mode.
        /// </summary>
        private static async Task CleanupSingle()
        {
            Console.WriteLine();
            Console.WriteLine("Cleaning up...");

            if (client != null)
            {
                await client.DisconnectAsync();
                client.Dispose();
                client = null;
            }

            cts?.Dispose();
            cts = null;

            Console.WriteLine("Cleanup complete.");
        }

        /// <summary>
        /// Cleans up resources for concurrent mode.
        /// </summary>
        private static async Task CleanupConcurrent()
        {
            Console.WriteLine();
            Console.WriteLine("Cleaning up...");

            if (concurrentManager != null)
            {
                await concurrentManager.DisconnectAllAsync();
                concurrentManager.Dispose();
                concurrentManager = null;
            }

            cts?.Dispose();
            cts = null;

            Console.WriteLine("Cleanup complete.");
        }
    }
}
