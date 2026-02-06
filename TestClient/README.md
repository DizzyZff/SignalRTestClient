# SignalR Test Client

A minimal SignalR test client with JWT authentication and long polling support for testing session-based SignalR connections.

## Project Structure

```
TestClient/
├── Configuration/
│   └── ClientConfiguration.cs      # Configuration with builder pattern
├── Models/
│   ├── SessionResponse.cs          # Login endpoint response
│   ├── JoinSessionMessage.cs       # Join session hub method message
│   ├── LeaveSessionMessage.cs      # Leave session hub method message
│   ├── HeartbeatMessage.cs         # Heartbeat message
│   ├── SessionHubResponse.cs       # Standard hub method response
│   ├── SessionTerminatedMessage.cs # Session terminated event message
│   └── SessionConnectedMessage.cs  # Session connected event message
├── Services/
│   └── SessionClient.cs            # Main SignalR session client service
└── Program.cs                      # Application entry point
```

## Features

- **JWT Authentication**: Supports bearer token authentication
- **Long Polling**: Forces long polling transport for compatibility
- **Session Management**: Login, join, leave, and heartbeat functionality
- **Automatic Reconnection**: Automatically rejoins session after reconnection
- **Event Handling**: Handles session termination and connection events
- **Graceful Shutdown**: Proper cleanup on Ctrl+C or session termination
- **Interactive Prompts**: User-friendly prompts for configuration
- **Auto-generated Device ID**: Device ID is automatically generated as a GUID

## Usage

### Running the Client

1. **Build the project**
   ```bash
   dotnet build
   ```

2. **Run the client**
   ```bash
   cd bin\Debug
   TestClient.exe
   ```

3. **Enter the requested information when prompted**:
   - **Base URL**: The API server base URL (e.g., `http://localhost:5000`)
   - **Organization ID**: Your organization ID in GUID format
   - **JWT Token**: Your authentication token

4. **The client will**:
   - Display the generated configuration (including auto-generated Device ID)
   - Login to obtain a session ID
   - Connect to the SignalR hub
   - Join the session
   - Start sending heartbeats every minute
   - Listen for server messages

5. **Press Ctrl+C to gracefully disconnect**

### Example Session

```
===========================================
SignalR Test Client - JWT + Long Polling
===========================================

Please enter the base URL (e.g., http://localhost:5000):
http://localhost:5000

Please enter the organization ID:
00000000-0000-0000-0000-000000000001

Configuration:
  Base URL: http://localhost:5000
  API Version: 0
  Organization ID: 00000000-0000-0000-0000-000000000001
  Product Type: 0
  Device ID: a1b2c3d4-e5f6-7890-abcd-ef1234567890
  Heartbeat Interval: 1 minutes
  Hub Path: api/hubs/sessions

Please enter your JWT token:
eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...

=== Starting Connection Process ===
...
```

## Configuration

### Fixed Configuration Values

The following values are fixed and cannot be changed:
- **API Version**: `0`
- **Product Type**: `0` (Studio)
- **Hub Path**: `api/hubs/sessions`
- **Heartbeat Interval**: `1 minute` (can be customized programmatically)
- **Device ID**: Auto-generated GUID (cannot be customized)

### User-Provided Values

The following values are prompted at runtime:
- **Base URL**: API server endpoint
- **Organization ID**: Your organization identifier
- **JWT Token**: Authentication token

### Builder Pattern (Programmatic)

The client uses a builder pattern for configuration:

**Basic:**
```csharp
var config = ClientConfiguration
    .Create(baseUrl, organizationId)
    .Build();
```

**With custom heartbeat interval:**
```csharp
var config = ClientConfiguration
    .Create(baseUrl, organizationId)
    .WithHeartbeatInterval(TimeSpan.FromSeconds(30))
    .Build();
```

## Connection Flow

1. **Login** → POST to `/api/v0/products/Organizations/{orgId}/studio/sessions/login`
   - Sends: JWT token (header) + DeviceId (body)
   - Receives: SessionResponse with SessionId

2. **Connect** → SignalR connection to `api/hubs/sessions`
   - Uses: JWT token for authentication
   - Transport: Long polling

3. **Join Session** → Invokes `JoinSession` hub method
   - Sends: ProductType + SessionId

4. **Heartbeat** → Invokes `Heartbeat` hub method every minute
   - Sends: SessionId + Timestamp

5. **Disconnect** → Invokes `LeaveSession` hub method
   - Sends: SessionId

## Hub Methods

### Client Invokes (to server)
- `JoinSession(JoinSessionMessage)` → SessionHubResponse
- `LeaveSession(LeaveSessionMessage)` → SessionHubResponse
- `Heartbeat(HeartbeatMessage)` → SessionHubResponse

### Server Invokes (from server)
- `OnSessionTerminated(SessionTerminatedMessage)` - Session was terminated
- `OnConnected(SessionConnectedMessage)` - Successfully connected to session

## Events

The `SessionClient` exposes the following events:

```csharp
public event EventHandler<SessionTerminatedMessage> SessionTerminated;
public event EventHandler<SessionConnectedMessage> SessionConnected;
```

## Example: Custom Event Handling

```csharp
var config = ClientConfiguration
    .Create("https://api.example.com", "your-org-id")
    .Build();

var client = new SessionClient(config, jwtToken);

client.SessionTerminated += (sender, message) => {
    Console.WriteLine($"Session terminated: {message.Reason}");
};

client.SessionConnected += (sender, message) => {
    Console.WriteLine($"Connected with ID: {message.ConnectionId}");
};

await client.ConnectAsync();
```

## Dependencies

- `Microsoft.AspNetCore.SignalR.Client` (10.0.2) - SignalR client library
- `System.IdentityModel.Tokens.Jwt` (8.15.0) - JWT token handling
- `Microsoft.Extensions.Logging.Console` (10.0.2) - Console logging

## Target Framework

- .NET Framework 4.7.2

## Logging

The client uses console logging with trace level for detailed diagnostics. All connection events, heartbeats, and messages are logged with timestamps.

## Error Handling

- Empty input validation with helpful error messages
- Login failures return detailed error messages
- Connection failures are logged with stack traces
- Hub method failures are caught and logged
- Automatic reconnection with exponential backoff
- Graceful handling of session termination events

## Customization

### Add Custom Hub Methods

Edit `SessionClient.cs` in the `RegisterHubMethodHandlers()` method:

```csharp
connection.On<YourMessageType>("YourMethodName", (message) => {
    Console.WriteLine($"Received: {message}");
});
```

### Change Heartbeat Interval (Programmatically)

Modify the configuration builder in `Program.cs`:

```csharp
var configuration = ClientConfiguration
    .Create(baseUrl, organizationId)
    .WithHeartbeatInterval(TimeSpan.FromSeconds(30))
    .Build();
```
