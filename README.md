# AgoraVideoCall

C# WPF .NET 9.0 Windows desktop application for video conferencing using the [Agora.io](https://www.agora.io) RTC SDK.

## Features

- 🎥 Real-time video call with multiple participants
- 🎤 Microphone mute / unmute
- 📷 Camera on / off toggle
- 🌐 Hungarian language user interface
- ⚙️ App ID configuration via `appsettings.json`
- 📋 MVVM architecture (ViewModel + Service + Helpers)
- 🪟 WPF HwndHost-based native video rendering

## Project Structure

```
AgoraVideoCall/
├── AgoraVideoCall.csproj
├── App.xaml / App.xaml.cs          # Application entry point & global styles
├── MainWindow.xaml / .xaml.cs      # Main window UI and code-behind
├── ViewModels/
│   └── MainViewModel.cs            # MVVM ViewModel
├── Models/
│   ├── AgoraConfig.cs              # Configuration model
│   └── RemoteUserModel.cs          # Remote participant model
├── Services/
│   └── AgoraService.cs             # Agora SDK wrapper
├── Helpers/
│   ├── RelayCommand.cs             # ICommand implementation
│   ├── VideoHwndHost.cs            # WPF HwndHost for native video rendering
│   └── Converters.cs               # WPF value converters
└── appsettings.json                # Application configuration
```

## Prerequisites

- Windows 10 / 11 (64-bit)
- [.NET 9.0 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- [Agora.io developer account](https://console.agora.io) (free tier available)
- A webcam and microphone

## Getting Started

### 1. Obtain an Agora App ID

1. Sign up or log in at [console.agora.io](https://console.agora.io)
2. Create a new project (select **Testing** mode for development)
3. Copy the **App ID** from the project dashboard

### 2. Configure the Application

Open `appsettings.json` and fill in your App ID:

```json
{
  "Agora": {
    "AppId": "YOUR_AGORA_APP_ID_HERE",
    "Token": "",
    "LastChannelName": "test-channel",
    "LastUserName": "User1"
  }
}
```

> **Note:** For production use, generate a token via the Agora Token Server and put it in the `Token` field.

### 3. Build and Run

```powershell
# Restore packages and build
dotnet restore
dotnet build -c Release

# Run
dotnet run
```

Or open `AgoraVideoCall.csproj` in Visual Studio 2022+ and press **F5**.

### 4. Test with Multiple Instances

1. Launch the application on two or more machines (or in separate windows on the same machine)
2. Enter the **same App ID** and the **same channel name** on each instance
3. Click **Csatlakozás** (Join) on each instance
4. Video and audio streams should appear between participants

## Usage

| Control | Description |
|---------|-------------|
| **Agora App ID** | Paste your App ID from the Agora Console |
| **Csatorna neve** | Channel name – all participants must use the same name |
| **Felhasználó neve** | Your display name (optional) |
| **Csatlakozás** | Join the channel and start streaming |
| **Kilépés** | Leave the channel |
| **🎤 Mikrofon** | Toggle microphone mute (turns orange when muted) |
| **📷 Kamera** | Toggle camera on/off (turns orange when off) |

## Dependencies

| Package | Version | Purpose |
|---------|---------|---------|
| `agora_rtc_sdk` | 4.2.1 | Agora RTC SDK for .NET |
| `CommunityToolkit.Mvvm` | 8.3.2 | MVVM helpers |
| `Microsoft.Extensions.Configuration` | 9.0.0 | Configuration abstraction |
| `Microsoft.Extensions.Configuration.Json` | 9.0.0 | JSON config provider |

## Architecture

The application follows the **MVVM** pattern:

```
MainWindow (View)
    │
    ├── binds to ──► MainViewModel
    │                   │
    │                   └── uses ──► AgoraService
    │                                   │
    │                                   └── wraps ──► Agora RTC SDK
    │
    └── hosts ──► VideoHwndHost (native Win32 windows for video rendering)
```

Video is rendered by passing native window handles (HWND) to Agora's
`SetupLocalVideo` / `SetupRemoteVideo` methods via the `VideoHwndHost`
helper class derived from WPF's `HwndHost`.

## Troubleshooting

| Symptom | Possible Cause |
|---------|---------------|
| *"Csatlakozás sikertelen"* error | Invalid or missing App ID |
| Black video panel | Camera not connected or permission denied |
| No remote video | Different channel names, or remote user's camera is off |
| Echo in audio | Both instances on the same machine – use headphones |

## License

MIT – see [LICENSE](LICENSE) for details.
