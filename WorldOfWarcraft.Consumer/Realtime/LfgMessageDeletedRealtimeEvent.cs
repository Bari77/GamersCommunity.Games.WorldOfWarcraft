namespace WorldOfWarcraft.Consumer.Realtime;

public sealed class LfgMessageDeletedRealtimeEvent
{
    public string Type { get; init; } = RealtimeEventTypes.LfgMessageDeleted;

    public string Game { get; init; } = RealtimeGames.WorldOfWarcraft;

    public required LfgMessageDeletedRealtimePayload Message { get; init; }
}
