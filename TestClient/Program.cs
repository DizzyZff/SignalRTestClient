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
        private static CancellationTokenSource cts;

        static async Task Main(string[] args)
        {
            Console.WriteLine("===========================================");
            Console.WriteLine("SignalR Test Client - JWT + Long Polling");
            Console.WriteLine("===========================================");
            Console.WriteLine();

            Console.WriteLine("Please enter the base URL (e.g., http://localhost:5000):");
            string baseUrl = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                Console.WriteLine("Error: Base URL cannot be empty.");
                Console.WriteLine("Press any key to exit...");
                Console.ReadKey();
                return;
            }

            Console.WriteLine("Please enter the organization ID:");
            string organizationId = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(organizationId))
            {
                Console.WriteLine("Error: Organization ID cannot be empty.");
                Console.WriteLine("Press any key to exit...");
                Console.ReadKey();
                return;
            }

            Console.WriteLine();

            var configuration = ClientConfiguration
                .Create(baseUrl, organizationId)
                .Build();

            PrintConfiguration(configuration);

            Console.WriteLine("Please enter your JWT token:");
            string jwtToken = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(jwtToken))
            {
                Console.WriteLine("Error: JWT token cannot be empty.");
                Console.WriteLine("Press any key to exit...");
                Console.ReadKey();
                return;
            }

            Console.WriteLine();

            cts = new CancellationTokenSource();
            Console.CancelKeyPress += OnCancelKeyPress;

            try
            {
                client = new SessionClient(configuration, jwtToken);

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
                Console.WriteLine($"Fatal error: {ex.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
            }
            finally
            {
                await Cleanup();
            }

            Console.WriteLine("Press any key to exit...");
            Console.ReadKey();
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
            cts?.Cancel();
        }

        /// <summary>
        /// Handles session terminated events.
        /// </summary>
        private static void OnSessionTerminated(object sender, Models.SessionTerminatedMessage e)
        {
            Console.WriteLine("Session terminated event received - initiating shutdown...");
            cts?.Cancel();
        }

        /// <summary>
        /// Handles session connected events.
        /// </summary>
        private static void OnSessionConnected(object sender, Models.SessionConnectedMessage e)
        {
        }

        /// <summary>
        /// Cleans up resources before exit.
        /// </summary>
        private static async Task Cleanup()
        {
            Console.WriteLine();
            Console.WriteLine("Cleaning up...");

            if (client != null)
            {
                await client.DisconnectAsync();
                client.Dispose();
            }

            cts?.Dispose();

            Console.WriteLine("Cleanup complete.");
        }
    }
}
