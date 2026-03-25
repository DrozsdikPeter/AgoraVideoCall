using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using AgoraVideoCall.Helpers;
using AgoraVideoCall.Models;
using AgoraVideoCall.Services;

namespace AgoraVideoCall.ViewModels;

/// <summary>
/// Main ViewModel for the video call UI.
/// Implements INotifyPropertyChanged to support WPF data binding.
/// </summary>
public sealed class MainViewModel : INotifyPropertyChanged, IDisposable
{
    private readonly AgoraService _agoraService = new();
    private bool _disposed;

    // ---------------------------------------------------------------
    // Backing fields
    // ---------------------------------------------------------------

    private string _appId = string.Empty;
    private string _channelName = string.Empty;
    private string _userName = string.Empty;
    private bool _isConnected;
    private bool _isMuted;
    private bool _isCameraOff;
    private string _statusMessage = "Nincs csatlakozás";
    private string _statusColor = "#F44336";
    private int _participantCount;

    // ---------------------------------------------------------------
    // Constructor
    // ---------------------------------------------------------------

    public MainViewModel()
    {
        // Wire up service events
        _agoraService.LocalUserJoined += OnLocalUserJoined;
        _agoraService.RemoteUserJoined += OnRemoteUserJoined;
        _agoraService.RemoteUserLeft += OnRemoteUserLeft;
        _agoraService.RemoteVideoStateChanged += OnRemoteVideoStateChanged;
        _agoraService.ErrorOccurred += OnErrorOccurred;
        _agoraService.ChannelLeft += OnChannelLeft;

        // Build commands
        JoinCommand = new RelayCommand(ExecuteJoin, () => CanJoin);
        LeaveCommand = new RelayCommand(ExecuteLeave, () => IsConnected);
        ToggleMuteCommand = new RelayCommand(ExecuteToggleMute, () => IsConnected);
        ToggleCameraCommand = new RelayCommand(ExecuteToggleCamera, () => IsConnected);

        // Load saved settings
        LoadSettings();
    }

    // ---------------------------------------------------------------
    // Properties bound to the UI
    // ---------------------------------------------------------------

    public string AppId
    {
        get => _appId;
        set { _appId = value; OnPropertyChanged(); RelayCommand.RaiseCanExecuteChanged(); }
    }

    public string ChannelName
    {
        get => _channelName;
        set { _channelName = value; OnPropertyChanged(); RelayCommand.RaiseCanExecuteChanged(); }
    }

    public string UserName
    {
        get => _userName;
        set { _userName = value; OnPropertyChanged(); RelayCommand.RaiseCanExecuteChanged(); }
    }

    public bool IsConnected
    {
        get => _isConnected;
        private set { _isConnected = value; OnPropertyChanged(); RelayCommand.RaiseCanExecuteChanged(); }
    }

    public bool IsMuted
    {
        get => _isMuted;
        private set { _isMuted = value; OnPropertyChanged(); }
    }

    public bool IsCameraOff
    {
        get => _isCameraOff;
        private set { _isCameraOff = value; OnPropertyChanged(); }
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set { _statusMessage = value; OnPropertyChanged(); }
    }

    public string StatusColor
    {
        get => _statusColor;
        private set { _statusColor = value; OnPropertyChanged(); }
    }

    public int ParticipantCount
    {
        get => _participantCount;
        private set { _participantCount = value; OnPropertyChanged(); }
    }

    /// <summary>Collection of remote users currently in the channel.</summary>
    public ObservableCollection<RemoteUserModel> RemoteUsers { get; } = new();

    // ---------------------------------------------------------------
    // Commands
    // ---------------------------------------------------------------

    public RelayCommand JoinCommand { get; }
    public RelayCommand LeaveCommand { get; }
    public RelayCommand ToggleMuteCommand { get; }
    public RelayCommand ToggleCameraCommand { get; }

    // ---------------------------------------------------------------
    // Public methods called by the View (code-behind)
    // ---------------------------------------------------------------

    /// <summary>Called by the View after the local video host is ready.</summary>
    public void SetLocalVideoHandle(IntPtr hwnd)
    {
        try
        {
            _agoraService.SetupLocalVideo(hwnd);
        }
        catch (Exception ex)
        {
            ShowError($"Helyi videó beállítási hiba: {ex.Message}");
        }
    }

    /// <summary>Called by the View when a new remote video host is ready for a given UID.</summary>
    public void SetRemoteVideoHandle(uint uid, IntPtr hwnd)
    {
        try
        {
            _agoraService.SetupRemoteVideo(uid, hwnd);
        }
        catch (Exception ex)
        {
            ShowError($"Távoli videó beállítási hiba (uid={uid}): {ex.Message}");
        }
    }

    // ---------------------------------------------------------------
    // CanJoin helper
    // ---------------------------------------------------------------

    private bool CanJoin =>
        !IsConnected &&
        !string.IsNullOrWhiteSpace(AppId) &&
        !string.IsNullOrWhiteSpace(ChannelName);

    // ---------------------------------------------------------------
    // Command implementations
    // ---------------------------------------------------------------

    private void ExecuteJoin()
    {
        try
        {
            SetStatus("Csatlakozás…", "#FF9800");

            _agoraService.Initialize(AppId);

            int result = _agoraService.JoinChannel(ChannelName.Trim(), 0);
            if (result != 0)
            {
                ShowError($"Csatlakozás sikertelen. Kód: {result}");
                SetStatus("Hiba", "#F44336");
            }
        }
        catch (Exception ex)
        {
            ShowError($"Csatlakozási hiba: {ex.Message}");
            SetStatus("Hiba", "#F44336");
        }
    }

    private void ExecuteLeave()
    {
        try
        {
            _agoraService.LeaveChannel();
        }
        catch (Exception ex)
        {
            ShowError($"Kilépési hiba: {ex.Message}");
        }
    }

    private void ExecuteToggleMute()
    {
        IsMuted = !IsMuted;
        _agoraService.MuteLocalAudio(IsMuted);
    }

    private void ExecuteToggleCamera()
    {
        IsCameraOff = !IsCameraOff;
        _agoraService.EnableLocalVideo(!IsCameraOff);
    }

    // ---------------------------------------------------------------
    // Service event handlers  (called from SDK threads)
    // ---------------------------------------------------------------

    private void OnLocalUserJoined(uint uid)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            IsConnected = true;
            SetStatus("Csatlakozva", "#4CAF50");
            UpdateParticipantCount();
        });
    }

    private void OnRemoteUserJoined(uint uid)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            if (RemoteUsers.All(u => u.Uid != uid))
            {
                RemoteUsers.Add(new RemoteUserModel
                {
                    Uid = uid,
                    IsVideoEnabled = true,
                    IsAudioEnabled = true
                });
            }
            UpdateParticipantCount();
        });
    }

    private void OnRemoteUserLeft(uint uid)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            var user = RemoteUsers.FirstOrDefault(u => u.Uid == uid);
            if (user != null)
                RemoteUsers.Remove(user);
            UpdateParticipantCount();
        });
    }

    private void OnRemoteVideoStateChanged(uint uid, bool isActive)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            var user = RemoteUsers.FirstOrDefault(u => u.Uid == uid);
            if (user != null)
                user.IsVideoEnabled = isActive;
        });
    }

    private void OnErrorOccurred(string message)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            ShowError(message);
        });
    }

    private void OnChannelLeft()
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            IsConnected = false;
            IsMuted = false;
            IsCameraOff = false;
            RemoteUsers.Clear();
            SetStatus("Nincs csatlakozás", "#F44336");
            UpdateParticipantCount();
        });
    }

    // ---------------------------------------------------------------
    // Helpers
    // ---------------------------------------------------------------

    private void SetStatus(string message, string color)
    {
        StatusMessage = message;
        StatusColor = color;
    }

    private void UpdateParticipantCount()
    {
        ParticipantCount = IsConnected ? RemoteUsers.Count + 1 : 0;
    }

    private static void ShowError(string message)
    {
        MessageBox.Show(message, "Hiba", MessageBoxButton.OK, MessageBoxImage.Error);
    }

    private void LoadSettings()
    {
        var config = App.Configuration;
        AppId = config["Agora:AppId"] ?? string.Empty;
        ChannelName = config["Agora:LastChannelName"] ?? string.Empty;
        UserName = config["Agora:LastUserName"] ?? string.Empty;
    }

    // ---------------------------------------------------------------
    // INotifyPropertyChanged
    // ---------------------------------------------------------------

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    // ---------------------------------------------------------------
    // IDisposable
    // ---------------------------------------------------------------

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _agoraService.Dispose();
    }
}
