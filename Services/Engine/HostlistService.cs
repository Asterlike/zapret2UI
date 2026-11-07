using System.IO;
using Zapret2UI.Services.Infrastructure;
using Zapret2UI.Services.Telegram;

namespace Zapret2UI.Services.Engine;

/// <summary>
/// Manages domain hostlists stored as plain .txt files under the lists folder,
/// one domain per line — exactly the format winws2 expects for --hostlist.
/// </summary>
public sealed class HostlistService
{
    /// <summary>The sites the HMS chain routes. A list in the same folder and format, edited on the same
    /// tab — but never one the engine can be pointed at: it goes into Windows' proxy rule, not into
    /// <c>--hostlist</c>. So <see cref="GetLists"/> leaves it out and the tab shows it in a group of its
    /// own.</summary>
    public const string HmsList = "hms";

    public HostlistService() => AppPaths.EnsureCreated();

    /// <summary>Names (without extension) of all available lists.</summary>
    public IReadOnlyList<string> GetLists()
    {
        try
        {
            return Directory.EnumerateFiles(AppPaths.ListsDir, "*.txt")
                .Select(Path.GetFileNameWithoutExtension)
                .Where(n => !string.IsNullOrEmpty(n))
                .Select(n => n!)
                // ipset-*.txt are resolved IP sets, not domain hostlists — hide them from the list UI.
                .Where(n => !n.StartsWith("ipset-", StringComparison.OrdinalIgnoreCase))
                // Custom-target machinery (managed on the Диагностика tab) — hide from the hostlist UI.
                .Where(n => !n.StartsWith("target-", StringComparison.OrdinalIgnoreCase)
                            && !n.Equals("targets", StringComparison.OrdinalIgnoreCase)
                            && !n.Equals("exclude-eff", StringComparison.OrdinalIgnoreCase)
                            // app-managed Telegram-proxy fronts (re-synced each launch) — not user-editable
                            && !n.Equals("tgproxy-fronts", StringComparison.OrdinalIgnoreCase)
                            // same for the WARP service domains, which the engine always covers
                            && !n.Equals("warp-api", StringComparison.OrdinalIgnoreCase)
                            // the HMS sites: listed apart, and never an engine list (see HmsList)
                            && !n.Equals(HmsList, StringComparison.OrdinalIgnoreCase))
                .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
        catch { return Array.Empty<string>(); }
    }

    public string GetPath(string name) => Path.Combine(AppPaths.ListsDir, name + ".txt");

    public bool Exists(string name) => File.Exists(GetPath(name));

    public string Read(string name)
    {
        string p = GetPath(name);
        return File.Exists(p) ? File.ReadAllText(p) : "";
    }

    public List<string> ReadDomains(string name) =>
        Read(name)
            .Split('\n')
            .Select(l => l.Trim())
            .Where(l => l.Length > 0 && !l.StartsWith('#'))
            .ToList();

    public void Write(string name, string content)
    {
        AppPaths.EnsureCreated();
        File.WriteAllText(GetPath(name), NormalizeNewlines(content));
    }

    public void Create(string name)
    {
        if (!Exists(name)) Write(name, "");
    }

    public void Delete(string name)
    {
        string p = GetPath(name);
        if (File.Exists(p)) File.Delete(p);
    }

    public void AddDomain(string name, string domain)
    {
        domain = domain.Trim();
        if (domain.Length == 0) return;
        var domains = Exists(name) ? ReadDomains(name) : new List<string>();
        if (!domains.Contains(domain, StringComparer.OrdinalIgnoreCase))
        {
            domains.Add(domain);
            Write(name, string.Join('\n', domains));
        }
    }

    /// <summary>Re-sync the bundled lists from code on EVERY launch, so domain updates reach existing
    /// installs (the user shouldn't be stuck on an old 4-host version). These are app-managed;
    /// user-created lists are never touched here.</summary>
    public void SeedDefaults()
    {
        Write("youtube", string.Join('\n', DefaultYoutube));
        Write("discord", string.Join('\n', DefaultDiscord));
        Write("exclude", string.Join('\n', DefaultExclude));
        Write("general", string.Join('\n', DefaultGeneral));
        // Every domain the built-in Telegram proxy opens TLS to — the engine desyncs those connections so
        // the proxy survives mobile DPI (TSPU). Both upstreams belong here: the Cloudflare fronts AND
        // web.telegram.org, which the direct path uses. The direct one was missing, and since it is the
        // path preferred for DC2/DC4 (i.e. most connections), the coverage profile was quietly guarding
        // the upstream users mostly DON'T take. Single-sourced from the proxy so it can't drift; the
        // hostlist UI hides it (see GetLists) since it's app-managed, not a list the user edits.
        Write("tgproxy-fronts", string.Join('\n',
            CfProxyBalancer.AllBaseDomains.Append(TgProxyProto.DirectWsDomain)));
        // Cloudflare's WARP service domains. Registering a device is an ordinary HTTPS request to
        // api.cloudflareclient.com, and on a censored network that name is cut by SNI — measured: TCP to
        // its address connects in 51 ms, the TLS handshake then times out, which is the DPI signature.
        // In allow-list mode (the default) nothing covered it, so «сгенерировать конфигурацию» only
        // worked with the scope widened to every site — a setting nobody should have to find to use the
        // tab. App-managed like the fronts list, so the hostlist UI hides it (see GetLists).
        Write("warp-api", string.Join('\n', WarpDomains));
        // WARP's MASQUE entry points, by ADDRESS. The name is already covered by warp-api above (winws2
        // matches subdomains, and the tunnel opens under consumer-masque.cloudflareclient.com) — but that
        // profile carries the gentle, gateway-safe pipeline chosen for registration, and it is not enough
        // to get the tunnel itself through. Measured: MASQUE connected only with the scope widened to
        // every site, i.e. only when the strategy's own full pipeline handled it. A separate ipset lets
        // the strong profile be aimed at exactly these two addresses and nothing else.
        Write("ipset-masque", string.Join('\n', MasqueEntryPoints));
    }

    /// <summary>Cloudflare WARP's own service domain. One entry, because winws2 matches subdomains: this
    /// covers <c>api.cloudflareclient.com</c> (registration, the part that is SNI-blocked) and
    /// <c>engage.cloudflareclient.com</c> (the entry point — its handshake is UDP and untouched by a TLS
    /// profile, but the name still gets looked up first).</summary>
    private static readonly string[] WarpDomains = { "cloudflareclient.com" };

    /// <summary>Cloudflare's MASQUE entry points. The whole pool: two addresses over IPv4, and that is
    /// not a sample — MASQUE answers on these and nothing else. Kept as a literal rather than resolved at
    /// runtime, because the name that resolves to them is itself SNI-blocked.</summary>
    private static readonly string[] MasqueEntryPoints = { "162.159.198.1/32", "162.159.198.2/32" };

    // ---- bundled default lists (synced from Flowseal/zapret-discord-youtube, июнь 2026) ----

    /// <summary>YouTube/Google domains (Flowseal list-google.txt).</summary>
    private static readonly string[] DefaultYoutube =
    {
        "yt3.ggpht.com", "yt4.ggpht.com", "ggpht.com", "yt3.googleusercontent.com", "googlevideo.com",
        // googlevideo streams also rotate through the gvt1/2/3 edge CDNs; without these the throttle
        // survives on the media path even when youtube.com works (RU CDN rotation, июль 2026).
        "gvt1.com", "gvt2.com", "gvt3.com",
        // NB: stable.dl2.discordapp.net was here in the upstream Flowseal list-google, but it's a Discord
        // distro CDN — it belongs to (and is already covered by) the discord list's "discordapp.net"
        // (subdomains match automatically). Kept out of youtube so the Discord profile owns it.
        "jnn-pa.googleapis.com", "wide-youtube.l.google.com",
        "youtube-nocookie.com", "youtube-ui.l.google.com", "youtube.com",
        "youtubeembeddedplayer.googleapis.com", "youtubekids.com", "youtube.googleapis.com",
        "youtubei.googleapis.com", "youtu.be", "yt-video-upload.l.google.com", "ytimg.com",
        "ytimg.l.google.com", "play.google.com", "google.ru",
    };

    /// <summary>Full Discord domain set (Flowseal list-general.txt, Discord entries).
    /// zapret matches subdomains, so the base domains are enough.</summary>
    private static readonly string[] DefaultDiscord =
    {
        "dis.gd", "discord.com", "discord.gg", "discord.media", "discord.app", "discord.co",
        "discord.dev", "discord.design", "discord.gift", "discord.gifts",
        "discord.new", "discord.store", "discord.status",
        "discordapp.com", "discordapp.net", "discordcdn.com", "discordstatus.com",
        "discordmerch.com", "discord-activities.com", "discordactivities.com",
        "discordsays.com", "discordsez.com", "discordpartygames.com",
        "discord-attachments-uploads-prd.storage.googleapis.com",
        // Cloudflare Turnstile widget — Discord's login bot-challenge loads from here
        // (challenges.cloudflare.com). In allow-list mode it wasn't desynced by anything, so the
        // challenge couldn't render → login stuck on net::ERR_CONNECTION_RESET. Ride the Discord desync.
        "challenges.cloudflare.com",
        // ECH (Encrypted ClientHello): Discord is behind Cloudflare, which forces ECH. When the browser
        // uses ECH the real SNI (discord.com) is ENCRYPTED, so winws2's SNI-routed desync never fires and
        // the site won't open — even though the plaintext-SNI probe reports ✓ (a false positive). The
        // browser's OUTER SNI for a Cloudflare-ECH handshake is one of these public names, so routing them
        // through the Discord desync lets the ECH handshake be bypassed without disabling ECH client-side.
        "cloudflare-ech.com", "encryptedsni.com",
    };

    /// <summary>General "everything else worth bypassing" domains (Flowseal list-general.txt, the
    /// non-Discord part): Cloudflare ECH/edge, Twitch ecosystem (BTTV/FFZ/7TV), CDNs. The catch-all
    /// profile already covers unknown SNIs, so this list is a reference users can attach explicitly.</summary>
    private static readonly string[] DefaultGeneral =
    {
        "cloudflare-ech.com", "encryptedsni.com", "cloudflareaccess.com", "cloudflareapps.com",
        "cloudflarebolt.com", "cloudflareclient.com", "cloudflareinsights.com", "cloudflareok.com",
        "cloudflarepartners.com", "cloudflareportal.com", "cloudflarepreview.com", "cloudflareresolve.com",
        "cloudflaressl.com", "cloudflarestatus.com", "cloudflarestorage.com", "cloudflarestream.com",
        "cloudflaretest.com", "cloudfront.net",
        "frankerfacez.com", "ffzap.com", "betterttv.net", "7tv.app", "7tv.io",
        "localizeapi.com", "klipy.com",
    };

    /// <summary>Domains that must NEVER be desynced (Flowseal list-exclude.txt) — banks, gov,
    /// big RU services, Microsoft/Steam/Riot/Epic, etc. Wired into catch-all profiles via
    /// --hostlist-exclude so a broad fallback strategy can't break them.</summary>
    private static readonly string[] DefaultExclude =
    {
        "pusher.com", "live-video.net", "ttvnw.net", "twitch.tv", "mail.ru", "citilink.ru",
        "yandex.com", "yandex.net", "yandex.org", "yandex.md", "yandex.ru", "yandexadexchange.net",
        "yandexcloud.net", "yandexcom.net", "yandexmetrica.com", "yandexwebcache.net",
        "yandexwebcache.org", "yastat.net", "yastatic-net.ru", "yastatic.net", "ya.ru",
        "adfox.ru", "admetrica.ru", "naydex.net", "rostaxi.org", "turbopages.org", "webvisor.com",
        "webvisor.org", "nvidia.com", "donationalerts.com", "vk.com", "yandex.kz", "mts.ru",
        "multimc.org", "dns-shop.ru", "habr.com", "3dnews.ru", "microsoft.com", "microsoftonline.com",
        "live.com", "sharepoint.com", "minecraft.net", "xboxlive.com", "akamaitechnologies.com",
        "msi.com", "2ip.ru", "boosty.to", "tanki.su", "lesta.ru", "korabli.su", "tanksblitz.ru",
        "reg.ru", "epicgames.dev", "epicgames.com", "unrealengine.com", "riotgames.com", "riotcdn.net",
        "leagueoflegends.com", "playvalorant.com", "marketplace.visualstudio.com", "gallery.vsassets.io",
        "gallerycdn.vsassets.io", "gosuslugi.ru", "gov.ru", "nalog.ru", "spb.ru", "mos.ru", "vk.ru",
        "vk.me", "vkvideo.ru", "ok.ru", "mycdn.me", "okcdn.ru", "odkl.ru", "wb.ru", "geobasket.ru",
        "paywb.com", "rwb.ru", "wb-basket.ru", "wbbasket.ru", "wbpay.ru", "wibes.ru", "wildberries.ru",
        "ozon.by", "ozon.com", "ozon.com.by", "ozon.com.kz", "ozon.kz", "ozon.ru", "ozon.tm",
        "ozone.ru", "ozonru.me", "ozonusercontent.com", "alfabank.ru", "gazprombank.ru", "gpb.ru",
        "dbo-dengi.online", "mtsdengi.ru", "psbank.ru", "bankline.ru", "rosbank.ru", "abr.ru",
        "rshb.ru", "sber.ru", "sberbank.com", "sberbank.ru", "cdn-tinkoff.ru", "tbank-online.com",
        "tbank.ru", "t-bank-app.ru", "tochka-tech.com", "tochka.com", "vtb.ru", "steamcommunity.com",
        // --- Game services (extended): the game filter is port-based, but these domains are also
        //     excluded so a catch-all desync never touches game logins/CDNs even with the filter ON.
        "steampowered.com", "steamstatic.com", "steamcontent.com", "steamusercontent.com",
        "steamserver.net", "valvesoftware.com", "steamgames.com",
        "ea.com", "eaassets-a.akamaihd.net", "origin.com", "dice.se",
        "battle.net", "battlenet.com.cn", "blizzard.com", "blz-contentstack.com",
        "ubisoft.com", "ubi.com", "ubisoftconnect.com",
        "rockstargames.com", "socialclub.rockstargames.com",
        "playstation.com", "playstation.net", "sonyentertainmentnetwork.com",
        "xbox.com", "nintendo.com", "nintendo.net", "nintendowifi.net",
        "gog.com", "gog-statics.com", "mojang.com",
        "wargaming.net", "faceit.com", "supercell.com",
        "hoyoverse.com", "mihoyo.com", "yuanshen.com",
        // --- Xbox / Microsoft sign-in (fixes "infinite Xbox login" e.g. in Forza). The token
        //     endpoints live under *.xboxlive.com / live.com / microsoftonline.com (already above),
        //     but the embedded sign-in web-view loads its assets from these CDNs — if the catch-all
        //     desyncs their TLS the login page never finishes and spins forever.
        "xboxservices.com", "msftauth.net", "msauth.net", "msftauthimages.net", "msauthimages.net",
        "microsoftonline-p.com", "s-microsoft.com", "login.windows.net", "gamepass.com",
        // --- Forza + Azure PlayFab (Forza Motorsport/Horizon backend & matchmaking).
        "forzamotorsport.net", "forzaracing.com", "playfab.com", "playfabapi.com",
        // --- Anti-cheat: mangled TLS here blocks game LAUNCH (not just login), so never desync.
        "easyanticheat.net", "eac-cdn.com", "battleye.com",
        // --- More launchers / publishers / online backends (auth, CDN, matchmaking) for the future.
        "fortnite.com", "activision.com", "callofduty.com", "demonware.net",
        "roblox.com", "rbxcdn.com", "2k.com", "take2games.com",
        "bethesda.net", "bethesda.com", "zenimax.com", "easports.com",
        "square-enix.com", "finalfantasyxiv.com", "bungie.net", "minecraftservices.com",
        "pubg.com", "krafton.com", "garena.com", "levelinfinite.com",
        "gaijin.net", "warthunder.com", "vkplay.ru", "hoyolab.com", "nvidiagrid.net",
        // --- Riot full set (LoL/TFT/LoR/Wild Rift): pvp.net is the League login/chat backend.
        "pvp.net", "teamfighttactics.com", "legendsofruneterra.com", "wildrift.com",
        // --- NetEase (Marvel Rivals, Naraka; easebar = NetEase anti-cheat) + Kuro (Wuthering Waves).
        "netease.com", "neteasegames.com", "easebar.com", "marvelrivals.com",
        "kurogames.com", "kurogame.com",
        // --- Other popular online games / publishers.
        "warframe.com", "digitalextremes.com", "pathofexile.com",
        "amazongames.com", "playlostark.com", "deadbydaylight.com", "bhvr.com",
        "escapefromtarkov.com", "battlestategames.com", "halowaypoint.com",
        "jagex.com", "arena.net", "guildwars2.com", "ncsoft.com",
        "nexon.com", "nexon.net", "pearlabyss.com", "embark-studios.com",
        "moonton.com", "mobilelegends.com",
        // --- Anti-cheat (mangled TLS blocks game launch): Denuvo, Wellbia (Xigncode3), GameGuard.
        "denuvo.com", "wellbia.com", "nprotect.com",
        // --- Third-party multiplayer backends / netcode: one platform powers MANY indie & AAA
        //     games (most don't run their own servers), so a single mangled host breaks multiplayer
        //     everywhere. EOS (epicgames.dev) + Azure PlayFab (playfab*) are already covered above.
        "photonengine.com", "exitgames.com",       // Photon — the biggest Unity/UE netcode SaaS
        "unity.com", "unity3d.com", "vivox.com",    // Unity Gaming Services + Vivox in-game voice
        "heroiclabs.com", "accelbyte.io",           // Nakama / AccelByte backends
        // --- Dedicated game-server hosting / orchestration (rented community servers).
        "nitrado.net", "gamefabric.com", "g-portal.com", "i3d.net", "edgegap.com",
    };

    private static string NormalizeNewlines(string s) =>
        s.Replace("\r\n", "\n").Replace('\r', '\n');
}
