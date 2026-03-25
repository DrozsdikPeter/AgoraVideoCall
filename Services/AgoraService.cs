using Agora.Rtc;
using AgoraVideoCall.Models;

namespace AgoraVideoCall.Services;

/// <summary>
/// Wraps the Agora RTC SDK (agora_rtc_sdk 4.x), providing a clean interface
/// for the ViewModel.  All events are raised from SDK threads; callers must
/// marshal updates back to the UI thread if needed.
/// </summary>
public sealed class AgoraService : IDisposable
{
    private IRtcEngine? _rtcEngine;
    private AgoraEngineEventHandler? _eventHandler;
    private bool _disposed;

    // ---------------------------------------------------------------
    // Public events
    // ---------------------------------------------------------------

    /// <summary>Raised when the local user successfully joins the channel.</summary>
    public event Action<uint>? LocalUserJoined;

    /// <summary>Raised when a remote user joins the channel.</summary>
    public event Action<uint>? RemoteUserJoined;

    /// <summary>Raised when a remote user leaves the channel.</summary>
    public event Action<uint>? RemoteUserLeft;

    /// <summary>Raised when the remote video state changes for a given user.</summary>
    public event Action<uint, bool>? RemoteVideoStateChanged;

    /// <summary>Raised when an SDK error occurs.</summary>
    public event Action<string>? ErrorOccurred;

    /// <summary>Raised when the local user leaves the channel.</summary>
    public event Action? ChannelLeft;

    // ---------------------------------------------------------------
    // Initialisation
    // ---------------------------------------------------------------

    /// <summary>
    /// Initialises the Agora RTC engine with the given <paramref name="appId"/>.
    /// </summary>
    public void Initialize(string appId)
    {
        if (string.IsNullOrWhiteSpace(appId))
            throw new ArgumentException("Az Agora App ID nem lehet üres.", nameof(appId));

        _rtcEngine = RtcEngine.CreateAgoraRtcEngine();
        if (_rtcEngine == null)
            throw new InvalidOperationException("Az Agora RTC engine létrehozása sikertelen.");

        var context = new RtcEngineContext
        {
            appId = appId,
            channelProfile = CHANNEL_PROFILE_TYPE.CHANNEL_PROFILE_LIVE_BROADCASTING,
            audioScenario = AUDIO_SCENARIO_TYPE.AUDIO_SCENARIO_DEFAULT
        };

        int ret = _rtcEngine.Initialize(context);
        if (ret != 0)
            throw new InvalidOperationException($"Az Agora engine inicializálása sikertelen. Kód: {ret}");

        _eventHandler = new AgoraEngineEventHandler(this);
        _rtcEngine.InitEventHandler(_eventHandler);

        _rtcEngine.EnableVideo();
        _rtcEngine.EnableAudio();
    }

    // ---------------------------------------------------------------
    // Channel operations
    // ---------------------------------------------------------------

    /// <summary>Joins the specified <paramref name="channelName"/>.</summary>
    /// <remarks>
    /// Token is passed as empty string for development / testing mode.
    /// For production, generate a token server-side and pass it via
    /// <c>appsettings.json → Agora:Token</c> (future enhancement).
    /// </remarks>
    public int JoinChannel(string channelName, uint uid = 0)
    {
        EnsureEngine();

        var options = new ChannelMediaOptions();
        options.publishCameraTrack.SetValue(true);
        options.publishMicrophoneTrack.SetValue(true);
        options.clientRoleType.SetValue(CLIENT_ROLE_TYPE.CLIENT_ROLE_BROADCASTER);
        options.autoSubscribeAudio.SetValue(true);
        options.autoSubscribeVideo.SetValue(true);

        return _rtcEngine!.JoinChannel(string.Empty, channelName, uid, options);
    }

    /// <summary>Leaves the current channel and stops the local preview.</summary>
    public void LeaveChannel()
    {
        _rtcEngine?.StopPreview();
        _rtcEngine?.LeaveChannel();
    }

    // ---------------------------------------------------------------
    // Video / Audio control
    // ---------------------------------------------------------------

    /// <summary>Sets up local video rendering using the provided native window handle.</summary>
    public void SetupLocalVideo(IntPtr hwnd)
    {
        EnsureEngine();
        var canvas = new VideoCanvas
        {
            view = hwnd.ToInt64(),
            renderMode = RENDER_MODE_TYPE.RENDER_MODE_FIT,
            uid = 0
        };
        _rtcEngine!.SetupLocalVideo(canvas);
        _rtcEngine.StartPreview();
    }

    /// <summary>Sets up remote video rendering for the user identified by <paramref name="uid"/>.</summary>
    public void SetupRemoteVideo(uint uid, IntPtr hwnd)
    {
        EnsureEngine();
        var canvas = new VideoCanvas
        {
            view = hwnd.ToInt64(),
            renderMode = RENDER_MODE_TYPE.RENDER_MODE_FIT,
            uid = uid
        };
        _rtcEngine!.SetupRemoteVideo(canvas);
    }

    /// <summary>Mutes or unmutes the local microphone.</summary>
    public void MuteLocalAudio(bool mute) => _rtcEngine?.MuteLocalAudioStream(mute);

    /// <summary>Enables or disables the local camera.</summary>
    public void EnableLocalVideo(bool enable) => _rtcEngine?.EnableLocalVideo(enable);

    // ---------------------------------------------------------------
    // Private helpers
    // ---------------------------------------------------------------

    private void EnsureEngine()
    {
        if (_rtcEngine == null)
            throw new InvalidOperationException(
                "Az Agora engine nincs inicializálva. Hívja meg az Initialize() metódust.");
    }

    // ---------------------------------------------------------------
    // Internal event forwarding (called from AgoraEngineEventHandler)
    // ---------------------------------------------------------------

    internal void RaiseLocalUserJoined(uint uid) => LocalUserJoined?.Invoke(uid);
    internal void RaiseRemoteUserJoined(uint uid) => RemoteUserJoined?.Invoke(uid);
    internal void RaiseRemoteUserLeft(uint uid) => RemoteUserLeft?.Invoke(uid);
    internal void RaiseRemoteVideoStateChanged(uint uid, bool active) => RemoteVideoStateChanged?.Invoke(uid, active);
    internal void RaiseError(string msg) => ErrorOccurred?.Invoke(msg);
    internal void RaiseChannelLeft() => ChannelLeft?.Invoke();

    // ---------------------------------------------------------------
    // IDisposable
    // ---------------------------------------------------------------

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        if (_rtcEngine != null)
        {
            _rtcEngine.StopPreview();
            _rtcEngine.LeaveChannel();
            _rtcEngine.Dispose();
            _rtcEngine = null;
        }
    }

    // ---------------------------------------------------------------
    // Nested event-handler class
    // ---------------------------------------------------------------

    private sealed class AgoraEngineEventHandler : IRtcEngineEventHandler
    {
        private readonly AgoraService _service;

        public AgoraEngineEventHandler(AgoraService service) => _service = service;

        public override void OnJoinChannelSuccess(RtcConnection connection, int elapsed)
            => _service.RaiseLocalUserJoined(connection.localUid);

        public override void OnUserJoined(RtcConnection connection, uint remoteUid, int elapsed)
            => _service.RaiseRemoteUserJoined(remoteUid);

        public override void OnUserOffline(RtcConnection connection, uint remoteUid, USER_OFFLINE_REASON_TYPE reason)
            => _service.RaiseRemoteUserLeft(remoteUid);

        public override void OnLeaveChannel(RtcConnection connection, RtcStats stats)
            => _service.RaiseChannelLeft();

        public override void OnError(int err, string msg)
            => _service.RaiseError($"Agora hiba [{err}]: {msg}");

        public override void OnRemoteVideoStateChanged(
            RtcConnection connection,
            uint remoteUid,
            REMOTE_VIDEO_STATE state,
            REMOTE_VIDEO_STATE_REASON reason,
            int elapsed)
        {
            bool isActive = state == REMOTE_VIDEO_STATE.REMOTE_VIDEO_STATE_DECODING
                         || state == REMOTE_VIDEO_STATE.REMOTE_VIDEO_STATE_STARTING;
            _service.RaiseRemoteVideoStateChanged(remoteUid, isActive);
        }
    }
}
