namespace AgoraVideoCall.Models;

/// <summary>
/// Agora application configuration.
/// </summary>
public class AgoraConfig
{
    /// <summary>Agora App ID obtained from the Agora Console.</summary>
    public string AppId { get; set; } = string.Empty;

    /// <summary>Optional token for secure channel joining (leave empty for testing).</summary>
    public string Token { get; set; } = string.Empty;

    /// <summary>Last used channel name (persisted between sessions).</summary>
    public string LastChannelName { get; set; } = string.Empty;

    /// <summary>Last used user name (persisted between sessions).</summary>
    public string LastUserName { get; set; } = string.Empty;
}
