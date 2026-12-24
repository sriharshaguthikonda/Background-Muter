using WinBGMuter.Abstractions;
using WinBGMuter.Policy;

static MediaSessionInfo Session(string? id, MediaPlaybackState state = MediaPlaybackState.Playing) =>
    new(new MediaSessionKey(id ?? "transient", id), id, id, state, DateTimeOffset.UtcNow);
static void Check(bool result, string label)
{
    if (!result) throw new Exception("FAILED: " + label);
    Console.WriteLine("PASS: " + label);
}
var target = Session("Spotify");
var relay = Session("Desktop Audio Streamer.exe");
var browser = Session("Edge");
var unknown = Session(null);
bool IsTarget(MediaSessionInfo s) => ReferenceEquals(s, target);
int Count(string? ignored, params MediaSessionInfo[] sessions) =>
    AudioSourcePolicy.GetBlockingSessions(sessions, IsTarget, ignored).Count;
Check(Count("", target, relay) == 1, "Empty list preserves existing behavior");
Check(Count(" desktop audio streamer.EXE \r\n", target, relay) == 0, "Exact identity, case and whitespace");
Check(Count("Desktop Audio Streamer.exe", target, relay, browser) == 1, "Real playback still blocks");
Check(Count("Desktop", target, relay) == 1, "No broad substring exclusions");
Check(Count("Desktop Audio Streamer.exe;Edge", target, relay, browser) == 0, "Multiple entries");
Check(Count("transient", target, unknown) == 1, "Unidentified session still blocks");
Check(Count("", target, Session("Edge", MediaPlaybackState.Paused)) == 0, "Paused source does not block");
Check(Count("Desktop Audio Streamer.exe", target, relay) == 0 && Count("", target, relay) == 1, "Live removal restores detection");
