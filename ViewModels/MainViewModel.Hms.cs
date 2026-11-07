using System.Collections.ObjectModel;
using Zapret2UI.Localization;
using Zapret2UI.Mvvm;
using Zapret2UI.Services.Engine;
using Zapret2UI.Services.Platform;
using Zapret2UI.Services.Warp;

namespace Zapret2UI.ViewModels;

/// <summary>
/// The HMS tab's way in: the first-run wizard, the chain's step-by-step status, the country chips and
/// the restart that follows a settings change.
///
/// <para><b>Why a wizard.</b> Switching the chain on needed, in this order and on three different tabs:
/// the bypass running, a WARP device created, an entrance picked, a country typed as a two-letter code,
/// the routing switch on. Each missing piece showed up as a greyed-out switch or a failure minutes later.
/// The wizard asks the three questions only the user can answer — the entrance, the country, the sites —
/// and does the rest itself.</para>
/// </summary>
public partial class MainViewModel
{
    // ---- the wizard ----------------------------------------------------------

    private int _hmsWizardStep = 1;

    /// <summary>True until the wizard has been finished once. Users who set the chain up before the
    /// wizard existed are counted as finished (see <see cref="InitHmsState"/>).</summary>
    public bool ShowHmsWizard => !Settings.HmsSetupDone;

    public int HmsWizardStep
    {
        get => _hmsWizardStep;
        private set
        {
            _hmsWizardStep = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HmsWizardStepText));
            OnPropertyChanged(nameof(HmsWizardOnEntrance));
            OnPropertyChanged(nameof(HmsWizardOnCountry));
            OnPropertyChanged(nameof(HmsWizardOnSites));
            OnPropertyChanged(nameof(HmsWizardOnFinish));
            OnPropertyChanged(nameof(HmsWizardSummary));
            HmsWizardBackCommand.RaiseCanExecuteChanged();
            HmsWizardNextCommand.RaiseCanExecuteChanged();
        }
    }

    public string HmsWizardStepText => Loc.T("Шаг {0} из 4", HmsWizardStep);
    public bool HmsWizardOnEntrance => HmsWizardStep == 1;
    public bool HmsWizardOnCountry => HmsWizardStep == 2;
    public bool HmsWizardOnSites => HmsWizardStep == 3;
    public bool HmsWizardOnFinish => HmsWizardStep == 4;

    /// <summary>What the last step is about to do, in words — the user should see what one click will
    /// start before it starts it.</summary>
    public string HmsWizardSummary
    {
        get
        {
            string entrance = Entrance.Kind == MasqueEntranceKind.Tor
                ? Loc.T("Вход — Tor, страна — {0}.", CountryName(Settings.MasqueTorCountry))
                : Loc.T("Вход — ваш прокси {0}.", Settings.MasqueIngressProxy);
            string sites = Settings.MasqueAiRouting
                ? Loc.T("Через цепочку пойдут сайтов: {0}.", RoutedDomains.Count)
                : Loc.T("Сайты не направляются — только прокси на порту {0}.", ChainPort);
            return entrance + " " + sites;
        }
    }

    /// <summary>The routed list as one line for the wizard's third step. The whole list stays editable on
    /// the tab itself; here it only has to be recognisable.</summary>
    public string HmsWizardSites => string.Join(", ", RoutedDomains);

    public RelayCommand HmsWizardNextCommand { get; private set; } = null!;
    public RelayCommand HmsWizardBackCommand { get; private set; } = null!;
    public RelayCommand HmsWizardFinishCommand { get; private set; } = null!;
    public RelayCommand HmsWizardSkipCommand { get; private set; } = null!;
    public RelayCommand HmsWizardRestartCommand { get; private set; } = null!;

    /// <summary>Set once the sites step has switched routing on by itself, so going back and turning it
    /// off is not undone on the next «Далее».</summary>
    private bool _hmsRoutingOffered;

    private void InitHmsCommands()
    {
        _chain.Stage += stage => OnUi(() => EnterStage(stage switch
        {
            ChainStage.Tor => HmsStep.Tor,
            ChainStage.Entrance => HmsStep.Entrance,
            ChainStage.Cloudflare => HmsStep.Cloudflare,
            _ => HmsStep.Exit,
        }));

        HmsWizardNextCommand = new RelayCommand(_ => HmsWizardNext(), _ => CanHmsWizardNext);
        HmsWizardBackCommand = new RelayCommand(_ => HmsWizardStep--, _ => HmsWizardStep > 1);
        HmsWizardFinishCommand = new RelayCommand(_ => FinishHmsWizard(start: true), _ => !IsChainBusy);
        HmsWizardSkipCommand = new RelayCommand(_ => FinishHmsWizard(start: false));
        HmsWizardRestartCommand = new RelayCommand(_ => RestartHmsWizard(), _ => !IsChainBusy && !IsChainOn);
        ToggleHmsAdvancedCommand = new RelayCommand(_ => ShowHmsAdvanced = !ShowHmsAdvanced);
        ForgetAutoBridgesCommand = new RelayCommand(_ => ForgetAutoBridges(), _ => HasAutoBridges);
        GoToHmsListCommand = new RelayCommand(_ => GoToHmsList());
    }

    /// <summary>Count a chain set up before the wizard existed as set up: someone who already picked an
    /// entrance or switched routing on knows the tab, and walking them through it again would be a
    /// regression wearing a feature's clothes.</summary>
    private void InitHmsState()
    {
        InitHmsList();
        if (Settings.HmsSetupDone) return;
        if (Settings.MasqueIngress == "direct" && !Settings.MasqueAiRouting) return;
        Settings.HmsSetupDone = true;
        _settingsSvc.Save();
    }

    /// <summary>The entrance step needs an entrance that changes the country; the country step, for the
    /// user's own proxy, an address that parses. Tor always has a country chip selected.</summary>
    private bool CanHmsWizardNext => HmsWizardStep switch
    {
        1 => UsesExternalEntrance,
        2 => Entrance.Kind != MasqueEntranceKind.Proxy
             || ProxyEndpoint.TryParse(Settings.MasqueIngressProxy, out _, out _),
        3 => true,
        _ => false,
    };

    private void HmsWizardNext()
    {
        if (!CanHmsWizardNext) return;
        // The sites step starts with routing on: sending the listed sites through the chain is what the
        // chain is FOR, and an unchecked switch on the way would leave a chain that changes nothing the
        // browser can see.
        if (HmsWizardStep == 2 && !_hmsRoutingOffered)
        {
            _hmsRoutingOffered = true;
            if (!Settings.MasqueAiRouting) MasqueAiRouting = true;
        }
        HmsWizardStep++;
    }

    private void FinishHmsWizard(bool start)
    {
        Settings.HmsSetupDone = true;
        _settingsSvc.Save();
        OnPropertyChanged(nameof(ShowHmsWizard));
        if (start && UsesExternalEntrance && !IsChainOn) IsChainEnabled = true;
    }

    private void RestartHmsWizard()
    {
        Settings.HmsSetupDone = false;
        _settingsSvc.Save();
        _hmsRoutingOffered = false;
        HmsWizardStep = 1;
        OnPropertyChanged(nameof(ShowHmsWizard));
    }

    /// <summary>The wizard's controls are bound to the same settings as the tab's, so every change made
    /// in it has to reach the buttons that judge whether the step is complete.</summary>
    private void NotifyHmsWizard()
    {
        OnPropertyChanged(nameof(HmsWizardSummary));
        OnPropertyChanged(nameof(HmsWizardSites));
        HmsWizardNextCommand?.RaiseCanExecuteChanged();
        HmsWizardFinishCommand?.RaiseCanExecuteChanged();
        HmsWizardRestartCommand?.RaiseCanExecuteChanged();
    }

    // ---- «Дополнительно» -------------------------------------------------------

    private bool _showHmsAdvanced;

    /// <summary>The entrance, bridges and exit pin, folded away once the wizard has set them. Not saved:
    /// opened when needed, closed by the next launch, so the tab a user comes back to is the short one.</summary>
    public bool ShowHmsAdvanced
    {
        get => _showHmsAdvanced;
        private set
        {
            _showHmsAdvanced = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HmsAdvancedButtonText));
        }
    }

    public string HmsAdvancedButtonText => ShowHmsAdvanced ? Loc.T("Скрыть") : Loc.T("Показать");

    public RelayCommand ToggleHmsAdvancedCommand { get; private set; } = null!;

    // ---- only the list, or everything -----------------------------------------------

    /// <summary>«Весь трафик»: the chain carries every host while it runs, not only the listed sites.
    /// The newer of the two «everything» switches wins — Windows holds one rule — so turning this on
    /// turns WARP's off, visibly.</summary>
    public bool HmsRouteAll
    {
        get => Settings.HmsRouteAll;
        set
        {
            if (value == Settings.HmsRouteAll) return;
            Settings.HmsRouteAll = value;
            if (value && Settings.MasqueSystemProxy)
            {
                Settings.MasqueSystemProxy = false;
                OnPropertyChanged(nameof(MasqueSystemProxy));
                AppendLog(Loc.T("«Весь трафик» на вкладке WARP выключен: теперь весь трафик ведёт цепочка HMS, а "
                                + "Windows держит только одно правило."));
            }
            _settingsSvc.Save();
            NotifyRouteAll();
            SyncSystemProxy();
        }
    }

    /// <summary>The same switch, as the second chip: «только список».</summary>
    public bool HmsRouteListOnly
    {
        get => !Settings.HmsRouteAll;
        set { if (value) HmsRouteAll = false; }
    }

    /// <summary>«Не выпускать напрямую»: with everything routed, nothing falls back to the user's own
    /// address when the chain stops answering.</summary>
    public bool HmsRouteAllStrict
    {
        get => Settings.HmsRouteAllStrict;
        set
        {
            if (value == Settings.HmsRouteAllStrict) return;
            Settings.HmsRouteAllStrict = value;
            _settingsSvc.Save();
            OnPropertyChanged();
            _proxyApplied = default;            // the journal line differs between the two
            SyncSystemProxy();
        }
    }

    private void NotifyRouteAll()
    {
        OnPropertyChanged(nameof(HmsRouteAll));
        OnPropertyChanged(nameof(HmsRouteListOnly));
        OnPropertyChanged(nameof(ChainRouteNote));
        NotifyChain();
    }

    /// <summary>What goes the long way, said under the diagram — it depends on the switch.</summary>
    public string ChainRouteNote => Settings.HmsRouteAll
        ? Loc.T("Длинным путём идёт весь трафик, который слушается настройки Windows. Мимо — локальная сеть, "
                + "исключения и запросы самой программы.")
        : Loc.T("Длинным путём идут только сайты из списка. Остальное — как обычно, на полной скорости.");

    // ---- the site list: lists/hms.txt -----------------------------------------------

    /// <summary>The routed sites as last read from the file — what the rule, the wizard and the counters
    /// use. Held in memory because the rule is rebuilt on every switch, and the file only changes here.</summary>
    private List<string> _hmsDomains = new();

    /// <summary>Create <c>lists/hms.txt</c> on the first launch of 1.6.0 from where the list lived before
    /// (the setting, empty meaning the shipped list), and keep an untouched shipped list in step with the
    /// app on every launch after — the promise the old empty setting made.</summary>
    private void InitHmsList()
    {
        string shipped = string.Join("\n", AiDomains.Default);
        if (!_hostlists.Exists(HostlistService.HmsList))
        {
            bool own = Settings.MasqueAiDomains.Trim().Length > 0;
            _hostlists.Write(HostlistService.HmsList, own ? Settings.MasqueAiDomains : shipped);
            Settings.HmsListSeeded = own ? "" : _hostlists.Read(HostlistService.HmsList);
            Settings.MasqueAiDomains = "";
            _settingsSvc.Save();
        }
        else if (Settings.HmsListSeeded.Length > 0
                 && _hostlists.Read(HostlistService.HmsList) == Settings.HmsListSeeded
                 && Settings.HmsListSeeded != shipped)
        {
            // Untouched since this app wrote it, and the shipped list has moved on: follow it.
            _hostlists.Write(HostlistService.HmsList, shipped);
            Settings.HmsListSeeded = _hostlists.Read(HostlistService.HmsList);
            _settingsSvc.Save();
        }
        _hmsDomains = Lines(_hostlists.Read(HostlistService.HmsList));
    }

    /// <summary>Save the list, from the Хостлисты editor or the reset button, and let everything that is
    /// built from it follow at once: the Windows rule, the counters, the wizard.</summary>
    private void WriteHmsList(string text)
    {
        _hostlists.Write(HostlistService.HmsList, text.Trim());
        string written = _hostlists.Read(HostlistService.HmsList);
        _hmsDomains = Lines(written);
        // The shipped list saved as it is keeps following the app; anything else is the user's own.
        Settings.HmsListSeeded = _hmsDomains.SequenceEqual(AiDomains.Default, StringComparer.OrdinalIgnoreCase)
            ? written
            : "";
        _settingsSvc.Save();
        if (IsEditingHmsList) HostlistContent = _hostlists.Read(HostlistService.HmsList);
        NotifyHmsList();
        SyncSystemProxy();                  // the rule follows the list immediately
    }

    private void NotifyHmsList()
    {
        OnPropertyChanged(nameof(HmsListSummary));
        OnPropertyChanged(nameof(HmsListRoomLine));
        NotifyHmsWizard();
    }

    /// <summary>The HMS tab's line about the list: how many sites, the first few of them.</summary>
    public string HmsListSummary
    {
        get
        {
            var domains = RoutedDomains;
            string first = string.Join(", ", domains.Take(4)) + (domains.Count > 4 ? ", …" : "");
            return Loc.T("Сайтов в списке: {0} — {1}", domains.Count, first);
        }
    }

    /// <summary>How much more the Windows rule can take. The rule is a URL with a hard ceiling, and a
    /// list past it is not applied at all — so the room left is shown where the list is edited, and
    /// counted from what is in the editor right now, before it is saved.</summary>
    public string HmsListRoomLine
    {
        get
        {
            var domains = IsEditingHmsList ? Lines(HostlistContent) : RoutedDomains.ToList();
            if (domains.Count == 0) domains = AiDomains.Default.ToList();
            var bypass = BypassDomains;
            return SystemProxyService.Overflows(domains, bypass)
                ? Loc.T("Список не помещается в правило Windows — уберите часть сайтов. Пока он такой, правило "
                        + "не применяется, и эти сайты идут мимо цепочки.")
                : Loc.T("Поместится ещё примерно {0} — правило Windows ограничено по длине, и исключения "
                        + "занимают то же место.", SystemProxyService.RoomFor(domains, bypass));
        }
    }

    private bool _isEditingHmsList;

    /// <summary>True while the Хостлисты editor shows the HMS list rather than an engine list. A mode of
    /// its own instead of a selection in the engine list: selecting a list there makes it the ENGINE's
    /// list, and this one must never become that.</summary>
    public bool IsEditingHmsList
    {
        get => _isEditingHmsList;
        set
        {
            if (value == _isEditingHmsList) return;
            _isEditingHmsList = value;
            HostlistContent = value
                ? _hostlists.Read(HostlistService.HmsList)
                : SelectedHostlist is null ? "" : _hostlists.Read(SelectedHostlist);
            OnPropertyChanged();
            OnPropertyChanged(nameof(SelectedSpecialList));
            OnPropertyChanged(nameof(EditedListTitle));
            OnPropertyChanged(nameof(HmsListRoomLine));
            RaiseCommandStates();
        }
    }

    /// <summary>The one item of the HMS group on the Хостлисты tab, for its list box.</summary>
    public IReadOnlyList<string> HmsListNames { get; } = new[] { HostlistService.HmsList };

    /// <summary>The HMS group's selection: the list while it is being edited, nothing otherwise.</summary>
    public string? SelectedSpecialList
    {
        get => IsEditingHmsList ? HostlistService.HmsList : null;
        set { if (value is not null) IsEditingHmsList = true; }
    }

    /// <summary>What the editor's title says.</summary>
    public string EditedListTitle => IsEditingHmsList ? HostlistService.HmsList : SelectedHostlistOrHint;

    /// <summary>From the HMS tab to the list itself.</summary>
    public RelayCommand GoToHmsListCommand { get; private set; } = null!;

    private void GoToHmsList()
    {
        IsSimpleMode = false;
        SelectedTabIndex = HostlistsTabIndex;
        IsEditingHmsList = true;
    }

    // ---- bridges the chain picks itself ---------------------------------------------

    /// <summary>True while the user's own bridge box is empty, i.e. the chain picks its bridges.</summary>
    public bool PicksBridges => TorRuntime.ParseBridges(Settings.MasqueTorBridges).Count == 0;

    /// <summary>What the chain has picked, in one line, for «Дополнительно».</summary>
    public string AutoBridgesLine
    {
        get
        {
            var picked = TorRuntime.ParseBridges(Settings.MasqueTorAutoBridges);
            return picked.Count == 0
                ? Loc.T("Мосты подбираются сами при подключении: свежие берутся у Tor Project, остаются те, что ответили.")
                : Loc.T("Подобраны автоматически: {0}, всего {1}. Перестанут отвечать — программа возьмёт свежие.",
                        BridgeKinds(picked), picked.Count);
        }
    }

    public bool HasAutoBridges => Settings.MasqueTorAutoBridges.Length > 0;

    public RelayCommand ForgetAutoBridgesCommand { get; private set; } = null!;

    /// <summary>Keep what answered in the last start. Only when the chain picked the bridges itself, and
    /// only when something is known — a warm start whose log named no bridge leaves the list alone rather
    /// than wiping a set that evidently still works.</summary>
    private void RememberBridges()
    {
        if (!PicksBridges || _chain.LearnedBridges.Count == 0) return;
        string text = string.Join("\n", _chain.LearnedBridges);
        if (text == Settings.MasqueTorAutoBridges) return;

        Settings.MasqueTorAutoBridges = text;
        _settingsSvc.Save();
        AppendLog(Loc.T("[мосты] запомнены ответившие: {0}", BridgeKinds(_chain.LearnedBridges)));
        NotifyAutoBridges();
    }

    /// <summary>Drop the picked set so the next start fetches fresh bridges from scratch.</summary>
    private void ForgetAutoBridges()
    {
        if (Settings.MasqueTorAutoBridges.Length == 0) return;
        Settings.MasqueTorAutoBridges = "";
        _settingsSvc.Save();
        NotifyAutoBridges();
    }

    private void NotifyAutoBridges()
    {
        OnPropertyChanged(nameof(AutoBridgesLine));
        OnPropertyChanged(nameof(HasAutoBridges));
        ForgetAutoBridgesCommand.RaiseCanExecuteChanged();
        NotifyChain();
    }

    // ---- the exit the chain pins itself ----------------------------------------------

    /// <summary>After a chain through Tor: pin the exit it came out at, or forget a pin that stopped
    /// working.
    ///
    /// <para><b>Why pin by itself.</b> Without a pin every connection draws a new exit — a new address for
    /// the service each time (the anti-fraud scoring this whole tab exists for sees «a new visitor») — and
    /// the chain opens one session where a pin allows two (measured 3.6 → 5.5 Mbit/s). The exit the last
    /// connection used is one that just carried this very traffic, so it is the best guess there is.
    /// Only an address the consensus lists as a stable exit in the chosen country is kept: the trace
    /// shows the address Cloudflare saw, and a relay that sends from another address cannot be pinned by
    /// it.</para>
    ///
    /// <para>A pin that stops carrying is dropped by Tor itself, which falls back to the whole country
    /// (see <c>TorRuntime.StartAsync</c>); seeing that here, the remembered one is forgotten, so the cost
    /// of a dead pin is one slower start, not every start.</para></summary>
    private async Task RememberExitAsync(bool connected)
    {
        // The user's own pin is theirs to manage. And a chain that failed tells nothing about the pin:
        // Tor has been stopped, so «no pin in force» would read as «the pin was dropped».
        if (Settings.MasqueTorExit.Length > 0 || !connected) return;

        string asked = Settings.MasqueTorAutoExit;
        if (asked.Length > 0 && _chain.ActiveTorPin.Length == 0)
        {
            Settings.MasqueTorAutoExit = "";
            _settingsSvc.Save();
            AppendLog(Loc.T("[выход] {0} больше не отвечает — забыт, выход снова любой в стране", asked));
            NotifyExit();
            return;
        }

        if (asked.Length > 0) return;

        string ip = ExitDirectory.SanitiseAddress(_chain.LastIngressIp);
        string country = Settings.MasqueTorCountry;
        // Off the UI thread: the check parses tor's consensus and the GeoIP table, megabytes both.
        if (ip.Length == 0 || !await Task.Run(() => ExitDirectory.IsStableExitIn(country, ip))) return;
        // The world may have moved while that ran: a pin of the user's own, or another country.
        if (Settings.MasqueTorExit.Length > 0 || Settings.MasqueTorCountry != country) return;

        Settings.MasqueTorAutoExit = ip;
        _settingsSvc.Save();
        AppendLog(Loc.T("[выход] закреплён автоматически {0}: со следующего подключения адрес не меняется, "
                        + "соединений с Cloudflare два", ip));
        NotifyExit();
    }

    // ---- the country ---------------------------------------------------------

    private IReadOnlyList<CountryChoice>? _torCountries;

    /// <summary>The countries as chips. A chip cannot hold a typo, which is the whole fix: the old text box
    /// took anything, and a code torrc does not know left the exit unpinned — the chain then came out
    /// wherever Tor liked and the country check, having nothing to compare with, let it through.
    ///
    /// <para>A code saved by an older version that is not on the list stays selectable as its own chip:
    /// the user picked it, and dropping it silently would change their country.</para></summary>
    public IReadOnlyList<CountryChoice> TorCountries => _torCountries ??= BuildTorCountries();

    private List<CountryChoice> BuildTorCountries()
    {
        var list = Countries.Select(c => new CountryChoice(this, c.Code, c.Name)).ToList();
        string saved = TorRuntime.SanitiseCountry(Settings.MasqueTorCountry);
        if (saved.Length > 0 && list.All(c => c.Code != saved))
            list.Add(new CountryChoice(this, saved, saved.ToUpperInvariant()));
        return list;
    }

    private static string CountryName(string code) =>
        Countries.FirstOrDefault(c => string.Equals(c.Code, code, StringComparison.OrdinalIgnoreCase))?.Name
        ?? code.ToUpperInvariant();

    private void NotifyCountries()
    {
        foreach (var c in TorCountries) c.Refresh();
    }

    // ---- the step-by-step status ----------------------------------------------

    /// <summary>The parts of the connection under way or last attempted. Empty until the chain is first
    /// switched on; kept after a failure, because the red row is the answer to «что не так».</summary>
    public ObservableCollection<ChainStageRow> ChainStages { get; } = new();

    public bool HasChainStages => ChainStages.Count > 0;

    /// <summary>Lay out the rows for the connection about to be made. Only the parts this connection
    /// actually has: no engine row for the user's own proxy (it needs no bypass), no device row once a
    /// device exists, no Tor row without Tor.</summary>
    private void BeginStages(bool needsEngine, bool needsDevice)
    {
        ChainStages.Clear();
        void Add(HmsStep step, string title) => ChainStages.Add(new ChainStageRow(step, title));

        if (needsEngine) Add(HmsStep.Bypass, Loc.T("Обход"));
        if (needsDevice) Add(HmsStep.Device, Loc.T("Устройство WARP"));
        if (Entrance.Kind == MasqueEntranceKind.Tor)
        {
            Add(HmsStep.Tor, "Tor");
            Add(HmsStep.Entrance, Loc.T("Вход в выбранной стране"));
        }
        else
        {
            Add(HmsStep.Entrance, Loc.T("Ваш прокси"));
        }
        Add(HmsStep.Cloudflare, "Cloudflare WARP");
        Add(HmsStep.Exit, Loc.T("Страна выхода"));
        OnPropertyChanged(nameof(HasChainStages));
    }

    /// <summary>Move the status to <paramref name="step"/>: everything before it is done, it is running,
    /// everything after waits. Going BACK is legitimate — the transport sweep asks the entrance again
    /// before each new attempt — and the later rows return to waiting with it.</summary>
    private void MarkStage(HmsStep step)
    {
        int at = ChainStages.ToList().FindIndex(r => r.Step == step);
        if (at < 0) return;
        for (int i = 0; i < ChainStages.Count; i++)
            ChainStages[i].State = i < at ? StageState.Done : i == at ? StageState.Running : StageState.Pending;
    }

    /// <summary>A stage reported by the service: the rows move, and the line under them says what is
    /// being waited for. Tor writes its own lines (download, percent), so its stage leaves the line to
    /// it.</summary>
    private void EnterStage(HmsStep step)
    {
        MarkStage(step);
        string line = step switch
        {
            HmsStep.Entrance => Loc.T("Проверка входа…"),
            HmsStep.Cloudflare => Loc.T("Подключение к Cloudflare…"),
            HmsStep.Exit => Loc.T("Проверка страны выхода…"),
            _ => "",
        };
        if (line.Length > 0) ChainStatus = line;
    }

    /// <summary>The row that was running is the one that failed.</summary>
    private void FailStage()
    {
        foreach (var row in ChainStages.Where(r => r.State == StageState.Running))
            row.State = StageState.Failed;
    }

    private void CompleteStages()
    {
        foreach (var row in ChainStages) row.State = StageState.Done;
        if (Stage(HmsStep.Entrance) is { } entrance && _chain.LastIngressLocation.Length > 0)
            entrance.Detail = _chain.LastIngressLocation;
        if (Stage(HmsStep.Exit) is { } exit && _chain.LastExit is { } e)
            exit.Detail = e.Location;
    }

    private ChainStageRow? Stage(HmsStep step) => ChainStages.FirstOrDefault(r => r.Step == step);

    /// <summary>For the screenshot harness: the status of a Tor connection caught half way, so the rows
    /// can be seen in every state without a real Tor behind them.</summary>
    internal void PreviewChainStages()
    {
        BeginStages(needsEngine: true, needsDevice: false);
        EnterStage(HmsStep.Cloudflare);
        if (Stage(HmsStep.Entrance) is { } entrance) entrance.Detail = "DE";
    }

    // ---- what the chain needs before it can start ---------------------------------

    /// <summary>Start the bypass for a chain that needs it, and wait until it runs.
    ///
    /// <para>Started rather than asked for: without it Tor's bridges and the WARP registration are cut on
    /// the very networks this is for, and the old behaviour — let the user find out from a failure a
    /// minute later — cost more than the click it saved. The strategy is the one selected on «Главная»,
    /// exactly what the start button there would have used.</para></summary>
    private async Task<bool> EnsureEngineRunningAsync()
    {
        if (IsRunning) return true;
        if (!CanStart) return false;

        AppendLog(Loc.T("Для цепочки нужен обход — запускается со стратегией «{0}».",
                        SelectedPreset is { } p ? Loc.T(p.Name) : "—"));
        Start();
        // Start() reports Running as soon as the process exists. A strategy winws2 refuses exits within a
        // moment, so give it one before calling the bypass up — a chain built on an engine that already
        // died would fail a minute later at the bridges, which is the very failure this is here to avoid.
        await Task.Delay(1000);
        return IsRunning;
    }

    // ---- settings changed under a running chain ----------------------------------

    private CancellationTokenSource? _chainRestart;

    /// <summary>True while the chain is down only to come straight back with new settings.</summary>
    private bool _chainRestarting;

    /// <summary>Whether Windows' rule should still point at the chain: while it runs, and while it is
    /// being reconnected. Without the second half, anything that re-synced the rule mid-restart — a list
    /// saved, the routing switch touched — saw no chain and removed the rule, and the listed sites left
    /// from the user's own address for the minute a Tor reconnect takes.</summary>
    private bool ChainHoldsRule => _chain.IsRunning || _chainRestarting;

    /// <summary>Reconnect the chain shortly after one of its settings changed. Shortly rather than at
    /// once: a country clicked twice, or a bridge list pasted in pieces, should cost one reconnection,
    /// not one per change.</summary>
    private void ScheduleChainRestart()
    {
        if (!IsChainOn) return;
        _chainRestart?.Cancel();
        var cts = _chainRestart = new CancellationTokenSource();
        ChainStatus = Loc.T("Настройки изменились — цепочка сейчас переподключится.");
        _ = RestartChainAfterAsync(cts.Token);
    }

    private async Task RestartChainAfterAsync(CancellationToken ct)
    {
        try
        {
            await Task.Delay(1500, ct);
            while (IsChainBusy) await Task.Delay(500, ct);
        }
        catch (OperationCanceledException) { return; }

        if (!IsChainOn) return;

        // «Напрямую» changes no country, so there is no chain to reconnect — only one to switch off.
        if (!UsesExternalEntrance)
        {
            await ToggleChainAsync(false);
            ChainStatus = Loc.T("Выбран вход «Напрямую» — цепочка выключена: этот вход страну не меняет.");
            return;
        }

        // The chain goes down and comes back up WITHOUT passing through «off»: the routing rule keeps
        // pointing at it in between, so the listed sites wait instead of leaving from the user's own
        // address, and the bypass scope is not narrowed and widened again for nothing.
        _chainRestarting = true;
        try
        {
            IsChainBusy = true;
            try { await Task.Run(_chain.Stop); }
            finally { IsChainBusy = false; }
            await ToggleChainAsync(true);
        }
        finally
        {
            // Cleared before the final sync, so a restart that FAILED takes the rule down with it.
            _chainRestarting = false;
            SyncSystemProxy();
        }
    }
}

/// <summary>One country chip on the HMS tab. Selecting it is what stores the country.</summary>
public sealed class CountryChoice : ObservableObject
{
    private readonly MainViewModel _owner;

    internal CountryChoice(MainViewModel owner, string code, string name)
    {
        _owner = owner;
        Code = code;
        Name = name;
    }

    public string Code { get; }
    public string Name { get; }

    public bool IsSelected
    {
        get => string.Equals(_owner.MasqueTorCountry, Code, StringComparison.OrdinalIgnoreCase);
        set { if (value) _owner.MasqueTorCountry = Code; }
    }

    internal void Refresh() => OnPropertyChanged(nameof(IsSelected));
}
