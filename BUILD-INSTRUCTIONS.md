# SignalR Test Client - Build & Install Instructions

## Prerequisites

### Option 1: Using WiX Toolset (Recommended for MSI)
1. Install **WiX Toolset v3.11 or newer** from: https://wixtoolset.org/releases/
2. Install **Visual Studio** or **.NET Framework 4.7.2 SDK**

### Option 2: Simple Executable Build (No MSI)
1. Install **Visual Studio** or **.NET Framework 4.7.2 SDK**

---

## Building the MSI Installer

### Using the Batch Script (Easiest)
1. Open Command Prompt **as Administrator**
2. Navigate to the solution directory:
   ```
   cd E:\repos\batman\SignalRTest\SignalRTest
   ```
3. Run the build script:
   ```
   Build-MSI.bat
   ```
4. The MSI will be created at: `TestClient.Installer\bin\Release\SignalRTestClient.msi`

### Using Visual Studio
1. Open `SignalRTest.sln` in Visual Studio
2. Set Configuration to **Release**
3. Right-click the `TestClient.Installer` project
4. Select **Build**
5. The MSI will be in: `TestClient.Installer\bin\Release\SignalRTestClient.msi`

### Using Command Line (MSBuild)
```batch
REM Build the application
msbuild TestClient\TestClient.csproj /p:Configuration=Release /p:Platform=AnyCPU

REM Build the installer
msbuild TestClient.Installer\TestClient.Installer.wixproj /p:Configuration=Release /p:Platform=x86
```

---

## Installing the Application

### Using the Install Script
1. Open Command Prompt **as Administrator**
2. Navigate to the solution directory:
   ```
   cd E:\repos\batman\SignalRTest\SignalRTest
   ```
3. Run the install script:
   ```
   Install.bat
   ```

### Manual Installation
1. Navigate to: `TestClient.Installer\bin\Release\`
2. Double-click `SignalRTestClient.msi`
3. Follow the installation wizard

### Silent Installation
```batch
msiexec /i TestClient.Installer\bin\Release\SignalRTestClient.msi /quiet
```

---

## Running the Application

After installation, you can run the application:
- From **Start Menu**: Search for "SignalR Test Client"
- From **Program Files**: `C:\Program Files\SignalR Test Client\TestClient.exe`

---

## Building Without MSI (Just the Executable)

If you don't need an MSI installer and just want to build the executable:

```batch
REM Build in Release mode
msbuild TestClient\TestClient.csproj /p:Configuration=Release /p:Platform=AnyCPU

REM The executable will be at:
REM TestClient\bin\Release\TestClient.exe
```

You can then copy the entire `TestClient\bin\Release\` folder to any location and run `TestClient.exe` directly.

---

## Uninstalling

### Using Control Panel
1. Open **Control Panel** > **Programs and Features**
2. Find **SignalR Test Client**
3. Click **Uninstall**

### Using Command Line
```batch
msiexec /x TestClient.Installer\bin\Release\SignalRTestClient.msi /quiet
```

---

## Troubleshooting

### "WiX Toolset is not installed"
- Download and install WiX from: https://wixtoolset.org/releases/
- After installation, restart your command prompt

### "The system cannot find the file specified"
- Make sure you're in the correct directory
- Verify the MSI was built successfully

### "Access is denied"
- Run Command Prompt as Administrator
- Installation requires administrative privileges

### Build Errors
- Ensure .NET Framework 4.7.2 is installed
- Restore NuGet packages: `nuget restore SignalRTest.sln`
- Clean and rebuild: `msbuild /t:Clean,Build`
