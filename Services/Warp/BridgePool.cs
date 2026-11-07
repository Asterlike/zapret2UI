using System.Text.RegularExpressions;

namespace Zapret2UI.Services.Warp;

/// <summary>
/// The bridges the chain picks for itself when the user has not given any.
///
/// <para><b>Why Tor does the testing.</b> Given several <c>Bridge</c> lines, tor contacts all of them at
/// once at startup and bootstraps through whichever answers — which IS the parallel test, done by the
/// program that has to use the result, on the real handshake rather than an imitation of it. What tor
/// does not do is tell anyone which ones answered, except in its own log: every bridge it reached
/// produces <c>new bridge descriptor 'nick' (fresh): $FINGERPRINT~nick … at address</c>. Seen in tor
/// 0.4.9's notice log in the Phase 0 runs; a warm start says <c>(cached)</c> instead, read from disk, and
/// proves nothing about today.</para>
///
/// <para><b>Why only three are kept.</b> The ones kept are tried first next time, and a short list of
/// bridges that answered recently bootstraps faster than twelve lines of which most are dead. When fewer
/// than two are left, fresh ones are fetched and added behind them.</para>
/// </summary>
internal static class BridgePool
{
    /// <summary>How many answering bridges are remembered for the next start.</summary>
    internal const int Keep = 3;

    /// <summary>Below this many remembered bridges, fresh ones are fetched to go with them.</summary>
    internal const int TopUpBelow = 2;

    /// <summary>How many ordinary relays ride along with the distributor's bridges. A couple: where tor's
    /// handshake is cut by protocol they cost nothing but a refused connection, and where it is not they
    /// are the fastest way in (measured: median 5.4 Mbit/s against 3.2 for a live obfs4 bridge).</summary>
    internal const int Relays = 2;

    private static readonly Regex Descriptor = new(
        @"new bridge descriptor '[^']*' \((fresh|cached)\): \$([0-9A-Fa-f]{40})",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>The fingerprint in one of tor's descriptor lines, and whether it came off the network
    /// (<c>fresh</c>) rather than out of tor's cache.</summary>
    internal static bool TryReadDescriptor(string logLine, out string fingerprint, out bool fresh)
    {
        Match m = Descriptor.Match(logLine ?? "");
        fingerprint = m.Success ? m.Groups[2].Value.ToUpperInvariant() : "";
        fresh = m.Success && m.Groups[1].Value == "fresh";
        return m.Success;
    }

    /// <summary>The 40-hex fingerprint in a bridge line, upper case, or empty. Found by shape, not by
    /// position: an obfs4 line has the transport first, an ordinary relay does not, and a WebTunnel line's
    /// address is a placeholder — the fingerprint is what all three share with tor's log.</summary>
    internal static string Fingerprint(string bridgeLine)
    {
        foreach (string token in (bridgeLine ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries))
            if (token.Length == 40 && token.All(Uri.IsHexDigit)) return token.ToUpperInvariant();
        return "";
    }

    /// <summary>The bridge set for one start: the remembered ones first (they answered last time), then
    /// the distributor's WebTunnel, then its obfs4 — WebTunnel is what the distributor hands Russia and
    /// looks like ordinary HTTPS — then a couple of ordinary relays. One line per fingerprint, capped at
    /// what a torrc takes.</summary>
    internal static List<string> Compose(IEnumerable<string> remembered, IEnumerable<string> fetched,
                                         IEnumerable<string> relays)
    {
        var fresh = fetched.ToList();
        var ordered = remembered
            .Concat(fresh.Where(b => Kind(b) == "webtunnel"))
            .Concat(fresh.Where(b => Kind(b) != "webtunnel"))
            .Concat(relays.Take(Relays));

        var result = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string line in ordered)
        {
            string key = Fingerprint(line);
            if (!seen.Add(key.Length > 0 ? key : line)) continue;
            result.Add(line);
            if (result.Count >= TorRuntime.MaxBridges) break;
        }
        return result;
    }

    /// <summary>The bridges worth remembering after a start: those that answered fresh, in the order they
    /// answered — the first to answer is the closest — and then those tor had cached, since tor only
    /// keeps a descriptor for a bridge it has reached. At most <see cref="Keep"/>.</summary>
    internal static List<string> Answered(IReadOnlyList<string> launched,
                                          IReadOnlyList<string> freshOrder, IReadOnlyList<string> cached)
    {
        var byPrint = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (string line in launched)
        {
            string key = Fingerprint(line);
            if (key.Length > 0) byPrint.TryAdd(key, line);
        }

        return freshOrder.Concat(cached)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Where(byPrint.ContainsKey)
            .Select(fp => byPrint[fp])
            .Take(Keep)
            .ToList();
    }

    /// <summary>The transport word of a bridge line; a plain relay has none and reads as «relay».</summary>
    internal static string Kind(string bridgeLine)
    {
        string first = (bridgeLine ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "";
        return first.Contains(':') ? "relay" : first.ToLowerInvariant();
    }
}
