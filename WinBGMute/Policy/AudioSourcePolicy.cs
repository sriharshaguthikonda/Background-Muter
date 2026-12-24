using System;
using System.Collections.Generic;
using System.Linq;
using WinBGMuter.Abstractions;

namespace WinBGMuter.Policy
{
    internal static class AudioSourcePolicy
    {
        public static HashSet<string> Parse(string? value) =>
            new((value ?? string.Empty).Split(new[] { '\r', '\n', ';' },
                StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries),
                StringComparer.OrdinalIgnoreCase);

        public static string? GetIdentity(MediaSessionInfo session)
        {
            var id = session.Key.SourceAppUserModelId;
            if (string.IsNullOrWhiteSpace(id)) id = session.AppId;
            return string.IsNullOrWhiteSpace(id) ? null : id.Trim();
        }

        public static IReadOnlyList<MediaSessionInfo> GetBlockingSessions(
            IEnumerable<MediaSessionInfo> sessions, Func<MediaSessionInfo, bool> isTarget, string? ignored)
        {
            var exclusions = Parse(ignored);
            return sessions.Where(s => s.PlaybackState == MediaPlaybackState.Playing &&
                !isTarget(s) && !(GetIdentity(s) is string id && exclusions.Contains(id))).ToList();
        }
    }
}
