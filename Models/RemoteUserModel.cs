namespace AgoraVideoCall.Models;

/// <summary>
/// Represents a remote participant in the video call.
/// </summary>
public class RemoteUserModel
{
    /// <summary>Agora user UID.</summary>
    public uint Uid { get; set; }

    /// <summary>Whether the remote user's video stream is active.</summary>
    public bool IsVideoEnabled { get; set; }

    /// <summary>Whether the remote user's audio stream is active.</summary>
    public bool IsAudioEnabled { get; set; }

    /// <summary>Display name derived from the UID.</summary>
    public string DisplayName => $"Résztvevő {Uid}";
}
