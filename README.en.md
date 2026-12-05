<div align="center">

**EN** | [RU](README.md "Читать по-русски")

<img src="Assets/app-256.png" width="96" alt="Zapret2UI"/>

# Zapret2UI

**A program that brings Discord, YouTube and Telegram back on Windows with one button.**

<p>
  <img src="docs/discord.svg" width="46" alt="Discord" title="Discord"/>
  &nbsp;&nbsp;&nbsp;&nbsp;
  <img src="docs/youtube.svg" width="46" alt="YouTube" title="YouTube"/>
  &nbsp;&nbsp;&nbsp;&nbsp;
  <img src="docs/telegram.svg" width="46" alt="Telegram" title="Telegram"/>
</p>

<p>
  <a href="https://github.com/Asterlike/zapret2UI/releases/latest"><img alt="Version" src="https://img.shields.io/github/v/release/Asterlike/zapret2UI?style=for-the-badge&labelColor=12151c&color=8B7FF5&display_name=release&label=version"></a>
  <a href="https://github.com/Asterlike/zapret2UI/releases"><img alt="Downloads" src="https://img.shields.io/github/downloads/Asterlike/zapret2UI/total?style=for-the-badge&labelColor=12151c&color=34D399&label=downloads"></a>
  <a href="https://github.com/Asterlike/zapret2UI/stargazers"><img alt="Stars" src="https://img.shields.io/github/stars/Asterlike/zapret2UI?style=for-the-badge&labelColor=12151c&color=F5A623&label=stars"></a>
  <a href="https://t.me/Zapret2UI"><img alt="Telegram" src="https://img.shields.io/badge/Telegram-Zapret2UI-2AABEE?style=for-the-badge&labelColor=12151c&logo=telegram&logoColor=white"></a>
</p>

<p>
  <a href="https://github.com/Asterlike/zapret2UI/releases/latest"><img alt="Download the latest release" src="https://img.shields.io/badge/Download%20the%20latest%20release-8B7FF5?style=for-the-badge&logo=github&logoColor=white"></a>
  &nbsp;
  <a href="https://asterlike.github.io/zapret2UI/en/"><img alt="Documentation" src="https://img.shields.io/badge/Documentation-12151c?style=for-the-badge&logo=readthedocs&logoColor=8B7FF5"></a>
</p>

A convenient shell for the [zapret2](https://github.com/bol-van/zapret2) DPI-bypass engine (`winws2`).
No editing `.cmd` files, no wrestling with the command line, no picking parameters by hand — press a
button and it works. And if it does not work with your provider straight away, the program works
through the bypass methods itself and adapts to your network.

Chat, news and the changelog are in the [Zapret2UI Telegram channel](https://t.me/Zapret2UI) (in Russian).

**Note on language:** the program is available in **Russian and English** — switch with the RU | EN
toggle at the top of the Home screen or in Settings (switching restarts the app to apply). This README
and the [English documentation](https://asterlike.github.io/zapret2UI/en/) describe every screen in
detail. The engine's raw log output stays technical, as it comes straight from `winws2`.

<img src="docs/en/home-simple.png" width="780" alt="Main screen, simple mode"/>

</div>

> ⚠️ A tool for research and educational purposes, for restoring access to legal resources and for
> network testing. Use it in accordance with the laws of your country.

---

## Documentation

This is the short version. Everything is covered in detail on the
**[documentation site](https://asterlike.github.io/zapret2UI/en/)**:

| Section | What it covers |
|---|---|
| [How it works](https://asterlike.github.io/zapret2UI/en/how-it-works.html) | Theory without formulas: SNI and DPI, splitting, fake packets, fooling, zapret2 versus zapret, why it is not a VPN |
| [Quick start](https://asterlike.github.io/zapret2UI/en/quickstart.html) | Installation, first launch, selection and generation, autostart |
| [Interface](https://asterlike.github.io/zapret2UI/en/interface.html) | Every screen with a screenshot, host lists, the Telegram proxy, all settings, files on disk |
| [Strategies explained](https://asterlike.github.io/zapret2UI/en/strategies.html) | All twelve built-in strategies line by line: what each argument does and why it is assembled that way |
| [WARP and HMS](https://asterlike.github.io/zapret2UI/en/warp.html) | Changing your address through Cloudflare, changing your country with a chain through Tor or your own proxy, bridges and the exit node |
| [Reference](https://asterlike.github.io/zapret2UI/en/reference.html) | The `winws2` argument format: desync verbs, fooling, tokens, markers, blobs, orchestrators |
| [Troubleshooting](https://asterlike.github.io/zapret2UI/en/troubleshooting.html) | What to try in order, engine exit codes, frequent questions |
| [Support](https://asterlike.github.io/zapret2UI/en/support.html) · [Credits](https://asterlike.github.io/zapret2UI/en/credits.html) | Donations, feedback, and everyone the project stands on |

The site has search (`Ctrl K`), a dark theme, and screenshots that open full size.
The same material as a single file for offline reading: [manual_zapret2UI.en.md](manual_zapret2UI.en.md).

Русская версия: **[README.md](README.md)** · [документация](https://asterlike.github.io/zapret2UI/).

---

## Contents

- [This is zapret2, not the ordinary zapret](#this-is-zapret2-not-the-ordinary-zapret)
- [What the program does](#what-the-program-does)
- [Quick start](#quick-start)
- [Screen by screen](#screen-by-screen)
- [Telegram](#telegram)
- [How it works](#how-it-works)
- [If it does not work](#if-it-does-not-work)
- [Frequent questions](#frequent-questions)
- [Security and antiviruses](#security-and-antiviruses)
- [Files and removal](#files-and-removal)
- [Building](#building)
- [Support](#support)

---

## This is zapret2, not the ordinary zapret

The program works with **zapret2** (the `winws2` engine), the new generation of bol-van's project. It
is **not compatible** with the old zapret (`winws`): different argument names, a different strategy
format, its own driver.

If you used the ordinary zapret before, or builds such as "Zapret 2 GUI" (which, despite the digit in
the name, most often run the first zapret inside), **your old configs do not apply here** and simply
will not start.

More in the documentation: [How it works → This is zapret2, not the ordinary zapret](https://asterlike.github.io/zapret2UI/en/how-it-works.html#ne-zapret1).
The official engine manual: [manual.en.md](https://github.com/bol-van/zapret2/blob/master/docs/manual.en.md).

---

## What the program does

- **One-click bypass** for Discord and YouTube, with no manual configuration.
- **A separate built-in Telegram proxy** (MTProto) that works on its own, independently of the bypass.
- **12 ready-made bypass strategies** plus **automatic selection** of the best one plus **generation of
  a personal strategy** assembled specifically for your provider.
- **Per-network memory**: the program remembers the working strategy for each network (home Wi-Fi,
  work, mobile internet) and turns it on by itself next time.
- **Auto-repair**: if the bypass stops working because the provider updated its filters, the program
  notices and quietly re-selects a working variant.
- **Diagnostics**: an availability table plus a separate check for whether the provider is interfering
  via DPI specifically.
- **Built-in Cloudflare WARP** as a local SOCKS5 proxy: the other half of the job. The bypass removes
  the first obstacle — a provider that will not let you reach the site. The second obstacle is the site
  itself: it looks at the address you came from and checks its reputation. Russian home ranges score
  badly with anti-fraud systems, and the low score lands on the whole range at once — hence the endless
  captchas, the "access restricted" pages and the refusals at sign-up or payment, even though the site
  opens and the provider has nothing to do with it. WARP's addresses belong to Cloudflare, which already
  carries a sizeable share of the web, so they sit differently in those reputation lists: **you arrive
  not from a bad range but as a Cloudflare client** — and the same check lets you through.
  The client is carried inside the program, so **there is nothing to install**: no adapter, no routes, nothing changed in the system, so a failure cannot leave
  you without internet. It speaks MASQUE — the same protocol Cloudflare's own app uses.
  *WARP by itself does not change your country:* the free service exits through the nearest node, and
  from Russia the address will be Russian — what changes is the address's reputation. For "not available
  in your region" there is HMS (the next item). While the proxy is on, **the bypass scope widens to every site
  by itself** — otherwise the connection to Cloudflare does not come up; your setting is kept and comes
  back when you switch the proxy off. Normally only what you point at the proxy uses it, but a separate
  switch writes it into Windows' settings and sends **all system traffic** through it (Firefox reads its
  own setting and is not covered).
- **HMS — changing your country** (the HMS tab; the community picked the name: Hide My Ass).
  Cloudflare chooses the exit country from **wherever the connection came from** — that is measured. HMS
  uses it: a second connection to WARP goes through an entrance in another country — **Tor** (free) or
  **your own SOCKS5 proxy** — and the exit lands there too. The chain: **your browser → Zapret2UI →
  entrance (bridge → Tor, or your proxy) → Cloudflare WARP → site**; the tab draws it on the right from
  your settings. Only the listed sites take it — the shipped list is ChatGPT, Gemini and Grok, which
  refuse by country — and everything else goes as usual. The first time, the tab is a four-step wizard:
  entrance, country, sites, "Switch on"; the program takes care of the bypass, the WARP device and the Tor
  download itself and shows the connection step by step. The program picks bridges itself: fresh
  ones from the Tor Project and ordinary Tor relays, handed to Tor all at once, and the ones that answered
  are remembered and go first next time. An
  exit node pins itself after the first connection (or, at a button, the fastest is measured), and then there are two connections to Cloudflare. Through
  Tor it measured 2–6 Mbit/s — enough for a conversation. **All traffic** can go through the chain too:
  the local network, the exceptions and the program's own requests go past it, and the "Never go out
  directly" switch decides whether anything leaves from your address if it drops.
- **Your own site lists** (host lists) and **your own targets**: any domain can be added.
- **Autostart** at Windows logon — straight into the tray with no window and, if ticked, with the
  bypass and the Telegram proxy on; minimise to tray, quiet notifications in the corner.
- **A backup of your settings and strategies** in a single file — for a reinstall or a move to another
  computer — plus a **settings reset** that leaves your own strategies untouched.
- **One file, no installation.** The engine is downloaded on first launch and verified against SHA-256.

---

## Quick start

Download a single **`Zapret2UI.exe`** from the
[releases page](https://github.com/Asterlike/zapret2UI/releases/latest) — no installation, no .NET to
install. The first two steps are usually enough.

**1. Run it as administrator.**
Right-click the icon → "Run as administrator" (or accept the UAC prompt). The engine has to load a
network driver into the Windows kernel; without administrator rights the bypass will not turn on.

**2. Press the big "Включить обход" (Turn on bypass) button.**
The status dot turns green and the caption changes to "Работает" (Running). Check Discord and YouTube:
in most cases that is where it ends.

**3. Did not open? The "Диагностика" (Diagnostics) tab → "Подобрать" (Select).**
The program works through the ready-made strategies, checks availability and keeps the best one. Did
not help? In the same place, **"Сгенерировать" (Generate)**: slower, but it assembles a strategy for
your network.

**4. Settings → "Добавить в исключения" (Add to exclusions).**
The antivirus is the most common reason a bypass "does not work" or the engine "disappears". One click
registers the program and the engine folder with Windows Defender and the firewall.

> 💡 You normally do not have to set it up again: the program remembers the successful strategy for
> each network (by the router's address; nothing is sent to the internet).

More in the documentation: [Quick start](https://asterlike.github.io/zapret2UI/en/quickstart.html).

---

## Screen by screen

At the top centre is the **Простой / Расширенный** (Simple / Advanced) switch. Simple leaves the toggle,
the Telegram and WARP cards and the target selector; advanced adds nine tabs.

<img src="docs/en/home-advanced.png" width="820" alt="Advanced mode"/>

| Tab | What is there |
|---|---|
| **Главная** (Home) | The bypass toggle, the state, the target (Discord / YouTube / both), the Telegram and WARP cards, the selection and generation buttons |
| **Стратегии** (Strategies) | The list of ready-made bypass methods and your saved ones. Select a row → "Применить" (Apply) |
| **Хостлисты** (Host lists) | Domain lists the bypass applies to. Built-in ones refresh themselves; yours are left alone. A separate group holds the site list for HMS |
| **Диагностика** (Diagnostics) | The availability table by service, selection, generation and the DPI check |
| **Журнал** (Journal) | Live output from the engine and the proxy. The first place to look if the bypass did not start |
| **Telegram** | The built-in proxy: address, secret, port, autostart |
| **WARP** | The Cloudflare proxy for changing your address: create a device, turn it on, where to point it |
| **HMS** | Changing your country: a chain to WARP through Tor or your own proxy, a diagram of the connection, bridges, the exit node, which sites take this route |
| **Настройки** (Settings) | Four sections: **Appearance** (language, scale, notifications), **Bypass** (scope, game filter, QUIC, Telegram through the engine), **System** (engine, startup, auto-repair, environment check), **Maintenance** (IP list, exclusions, backup, reset, logs) |

More in the documentation: [Interface](https://asterlike.github.io/zapret2UI/en/interface.html) — every
screen with a screenshot, the full settings table and a breakdown of host lists.

---

## Telegram

Telegram is blocked differently from websites — often **by IP address** rather than by name. An
ordinary DPI bypass does not help there, so the program has **a separate built-in proxy** (MTProto). It
works on its own, **independently of the main bypass button**.

1. Turn on the **Telegram switch** (on Home or on the Telegram tab).
2. Press **"Открыть в Telegram"** (Open in Telegram) — the proxy is registered in the app
   automatically.
3. Done. Leave the switch on while you use Telegram.

> 💡 The proxy keeps working even when the window is minimised to the tray. If Telegram did not pick it
> up automatically, go to **Settings → Data and Storage → Proxy** and add it by hand: the address, port
> and secret are shown on the Telegram tab, with a copy button next to them.

The mechanism is the same as in [Flowseal/tg-ws-proxy](https://github.com/Flowseal/tg-ws-proxy):
MTProto over WebSocket-TLS, and through domains behind Cloudflare when the direct path is closed. The
difference is that the original is a separate Python program, while here the protocol is **rewritten in
C#** and built into the application: no second process and no Python runtime.

A second difference: **chat and media travel by different routes.** Telegram downloads files separately
from the chat and over several connections at once. The original sends both the same way, piling them
into one node — which produces the familiar picture where messages arrive instantly but photos and
videos never load.

Here the route depends on what is travelling. Chat goes **straight to Telegram**: faster, with no
intermediary, and messages are small. Media prefers the **Cloudflare-fronted domains** — they carry bulk
at full speed, and parallel transfers spread across several nodes. Each route backs the other up, so one
being unavailable never leaves you cut off. The difference between them is that the direct road leads to
Telegram's own addresses, which are more often **rate-limited** than closed outright: the connection
opens as if nothing were wrong, yet bulk over it barely crawls.

A third: **large messages are reassembled.** The channel may cut a single message into several pieces,
and only large ones get cut — that is, files. A lost continuation breaks the stream cipher beyond
recovery, which from the outside looks like "media loads sometimes and sometimes not".

More in the documentation: [Interface → Telegram](https://asterlike.github.io/zapret2UI/en/interface.html#telegram).

---

## How it works

- **How you are blocked.** At the start of a secure connection the browser announces the site name in
  plain text (the **SNI** field). The provider's equipment (**DPI/TSPU**) reads it and cuts the
  connection.
- **What the bypass does.** The `winws2` engine alters the first packets slightly so the DPI **does not
  recognise the site name** while the server understands everything correctly. A set of such techniques
  is what a **strategy** is.
- **Why there are twelve strategies.** Providers filter differently: a technique that punches through for
  one is useless with another. Hence selection and generation.
- **What the bypass cannot do.** It lifts blocking **by name**. If a resource is cut off **by IP**, only
  a VPN helps (or the built-in proxy, if it is Telegram).

More in the documentation: [How it works](https://asterlike.github.io/zapret2UI/en/how-it-works.html) —
splitting, fake packets, fooling, and why the fake must die on the way.

---

## If it does not work

Work through the steps from the top — one of the first three almost always does it.

1. **Go through the strategies by hand** (Стратегии → select → Применить), in this order:
   `Комбо (рекомендуемый)` → `отечественный (VK)` → `ALT10` → `ALT11` → `ALT11 (сферум)` → `ALT12` →
   `ALT13` → `Flowseal (multisplit)` → `Flowseal ALT` → `окно (wssize)` → `адаптивный`.
   > Discord voice "connects but nobody can be heard" — try `Discord — голос (QUIC-фейк)` separately.
2. **Select or generate** — Диагностика → Подобрать; nothing found → Сгенерировать.
3. **Add to exclusions** — Settings → "Добавить в исключения" (the antivirus).
4. **Turn QUIC off** — Settings → disable **QUIC / HTTP-3**. The classic recipe for "YouTube keeps
   buffering".
5. **Check the journal** — if there is a start-up error there, the problem is the engine, not the
   strategy.
6. **Run the DPI check with the bypass off** — if it says "нет соединения" (no connection), the
   blocking is by IP and only a VPN will help.

More in the documentation: [Troubleshooting](https://asterlike.github.io/zapret2UI/en/troubleshooting.html) —
symptom-by-symptom breakdowns for Discord and YouTube, engine exit codes, and the "all green but the
site will not open" case.

---

## Frequent questions

**The antivirus deletes `winws2.exe`, or it says the engine was not found.**
A false positive, routine for bypass tools. Settings → "Добавить в исключения", then update the engine
in the same place or restart the program — it will download again. For why antiviruses complain and how
to check the file yourself, see [Security and antiviruses](#security-and-antiviruses).

**It worked and then stopped.**
The provider updated its filters. Turn **auto-repair** on in Settings, or press "Подобрать" again.

**Discord text works but voice does not.**
Voice runs over UDP on high ports. Try `Discord — голос (QUIC-фейк)` or `ALT10` / `ALT11`.

**YouTube opens but video loads forever.**
QUIC is often to blame. Settings → disable **QUIC / HTTP-3**.

**Diagnostics is all green but the site will not open.**
The site may be cut off some other way (ECH, IP blocking) — try another strategy or turn QUIC off. If
the page loads forever while `curl` returns it instantly, that is QUIC: add the domain to "Свои цели"
(My targets) and turn on "Отключить QUIC" (Disable QUIC). And if the site opens but refuses *you* — an
endless captcha, "access restricted", a refusal at sign-up — the provider is not the problem, your
address's reputation is: that is a job for **WARP**.

**A site says "not available in your region".**
That is a refusal by country, and neither the bypass nor plain WARP lifts it. It is a job for the
**HMS** tab: a chain through Tor or your own proxy, so the site sees the entrance's country. Add the site
to its list.

**Are administrator rights required?**
Yes: the program asks for them at startup — the engine loads a network driver into the Windows kernel.
Without them it does not start at all, the Telegram proxy and WARP included, even though they do not
need the rights themselves.

Other questions: [Troubleshooting → Frequent questions](https://asterlike.github.io/zapret2UI/en/troubleshooting.html#voprosy).

---

## Security and antiviruses

**In short: there is no malicious code in the program, and the antivirus detections are false
positives.** This was confirmed by an independent static audit of the sources and of the binary
itself: the full report lives next to this file — **[SECURITY-AUDIT.en.md](SECURITY-AUDIT.en.md)**
(the Russian original is [SECURITY-AUDIT.md](SECURITY-AUDIT.md)). It explains where every suspicious
detection name comes from, exactly what was examined, and how to check it yourself.

**Why antiviruses complain at all.** By its very nature the program does things an antivirus is
obliged to treat as suspicious: it runs as administrator and loads a kernel-level packet-interception
driver (WinDivert), writes to Windows' system proxy, registers itself for autostart, and downloads and
unpacks executable files. For a DPI-bypass application that is unavoidable — every equivalent tool does
the same. On top of that the build is **not code-signed** and is packed into a single 185 MB file that
contains another executable (`usque.exe`) inside it — for ML detectors that is the textbook portrait of
a "risky" file.

The most common hit is `Bkav Pro: W32.Malware.8061D98C`. The arithmetic matters here: `8061D98C` is
the **CRC32 of the file itself**. In other words, the engine wrote "I did not like this file as a
whole", without naming a family or a component. That is a heuristic verdict, not a virus signature.
Similar marks from other engines — `HackTool:Win32/WinDivert`, `not-a-virus:RiskTool`, `Tool.WinDivert`,
`Trojan:Win32/Wacatac.B!ml`, `Win32/Packed.*` — also mean "a dual-use tool" or "an ML model's
decision", not "a virus".

**How to read a VirusTotal result.** Look at the names of the detections, not their count.

- **1–5 detections out of ~70** is almost always a false positive, especially when only ML engines
  (Bkav, Cylance) and heuristics fired.
- **Names like** `Tool.*`, `RiskTool`, `HackTool`, `not-a-virus`, `Generic`, `Siggen`, `Wacatac`,
  `Wacapew`, `*!ml` are markers of heuristics, not of a family.
- **Names like** `Trojan.Win32.Agent`, `Backdoor.*`, `Stealer.*`, `Ransom.*`, `Miner.*`, `Emotet` —
  those are a reason to look into it seriously.
- On the **Details** tab, `Signature: Not signed` explains half the detections in advance.

**What the program does to the system — and all of it is reversible:**

| Action | Where | Reversible |
|---|---|---|
| Administrator rights | the `requireAdministrator` manifest | — (needed for the driver) |
| The engine and its files | `C:\Program Files\Zapret2UI\` | yes, by deleting the folder |
| Your data | `%LOCALAPPDATA%\Zapret2UI\` | yes |
| Autostart | the `Zapret2UI Autostart` scheduled task | yes, with a button in Settings |
| Defender exclusions and firewall rules | `Add-MpPreference`, `netsh advfirewall` | yes, **only on a button press** |
| Windows' system proxy | `HKCU\...\Internet Settings` | yes, the previous value is put back, including after a crash |
| The WinDivert driver | installed by `winws2.exe` itself on start | yes, when the service stops |

**Where the program goes on the network.** Only where it needs to download or check something:
GitHub (`api.github.com`, `github.com` — the engine and its own updates), `torproject.org` (Tor and
bridges), `api.cloudflareclient.com` (WARP device registration), `1.1.1.1`/`8.8.8.8` (DNS-over-HTTPS),
`speed.cloudflare.com` (bandwidth measurement), `crt.sh` (subdomains for your targets), plus the
diagnostic targets themselves. **There is no telemetry:** no analytics, no "beacons", no sending your
data anywhere. The program does not read passwords, cookies, wallets or the clipboard — the clipboard is
only written to, by the "copy" buttons.

**What you should know, stated honestly in the audit:**

- **Administrator rights are permanent.** The whole interface runs as admin, not only the engine: that
  is deliberate, because the driver requires it. This raises the cost of any vulnerability — the program
  has to be trusted as one with high privileges.
- **The binary is not signed.** So it has no way to "prove" it is good, and antiviruses react to
  reputation rather than to code.
- **The "Add to exclusions" button** widens Defender's blind spot to the engine's folder. Press it only
  if Defender really deletes `winws2.exe`, and remember that you did.

**How to check it yourself (a short checklist):**

1. Download the file **from the GitHub Releases page**, not from Telegram or file dumps.
2. Compare the SHA-256 with the one shown on the release page: `Get-FileHash .\Zapret2UI.exe -Algorithm SHA256`.
3. Run **your** hash through VirusTotal and look at the detection names (see above).
4. `Get-AuthenticodeSignature .\Zapret2UI.exe` will show `NotSigned` — a known limitation, not a surprise.
5. The first launch is best done on a clean virtual machine with Defender turned on.
6. Once a month, check that Defender's exclusions contain only the program's folder:
   `Get-MpPreference | Select -ExpandProperty ExclusionPath`.

**The audit's conclusion:** the code is clean across all checked classes of threat — no data theft, no
hidden persistence, no C2, no injections, no obfuscation, no telemetry. On the contrary: checksum
verification of downloads is mandatory and cannot be skipped, the engine is installed in `Program Files`
so it cannot be swapped, system settings are rolled back correctly, and the proxy listens on
`127.0.0.1` only. The risk of using the official release is **low**. The full details, including the
"what would be a sign of real infection" table and the audit's own limitations, are in
**[SECURITY-AUDIT.en.md](SECURITY-AUDIT.en.md)**.

---

## Files and removal

The program installs nothing and barely touches the system, but it keeps its files in two folders. The
programs it runs with administrator's rights live in **`C:\Program Files\Zapret2UI\`**: only an
administrator can write there, so nobody can quietly swap the engine. Your data lives in
**`%LOCALAPPDATA%\Zapret2UI\`** (to open it quickly: `Win+R` → paste the path → Enter).

| What | Where |
|---|---|
| The `winws2` engine and its files (downloaded on first launch) | `C:\Program Files\Zapret2UI\engine\` |
| The WARP client `usque.exe` | `C:\Program Files\Zapret2UI\masque\` |
| Tor for HMS (downloaded the first time the chain goes through Tor) | `C:\Program Files\Zapret2UI\tor\` |
| Host lists and IP lists | `%LOCALAPPDATA%\Zapret2UI\lists\` |
| Engine journals (`engine-*.log`) | `%LOCALAPPDATA%\Zapret2UI\logs\` |
| The WARP device key | `%LOCALAPPDATA%\Zapret2UI\masque\` |
| Tor's cache | `%LOCALAPPDATA%\Zapret2UI\tor\data\` |
| Your strategies and settings | `%LOCALAPPDATA%\Zapret2UI\presets.json`, `settings.json` |

**How to remove the program completely:**

1. Close it — right-click the tray icon → "Выход" (Exit).
2. If you enabled autostart, remove it: Settings → turn "Запускать вместе с Windows — в трее, без окна"
   off (or by hand:
   `schtasks /delete /tn "Zapret2UI Autostart" /f`).
3. Delete `Zapret2UI.exe` itself.
4. Delete the `%LOCALAPPDATA%\Zapret2UI\` and `C:\Program Files\Zapret2UI\` folders (the second asks for
   administrator's confirmation) — after that nothing is left of the program.

**Windows says `WinDivert64.sys` is in use?** That is a kernel driver and it stays loaded until it is
unloaded.

1. Quit the application completely: **tray → Выход** (the close button only minimises). Make sure there
   is no `winws2.exe` in Task Manager.
2. Open **PowerShell as administrator** and unload the driver:
   ```powershell
   sc.exe stop WinDivert
   sc.exe delete WinDivert
   ```
   > ⚠️ Specifically **`sc.exe`**, not `sc`! In PowerShell `sc` is an alias for `Set-Content`, so
   > `sc stop WinDivert` silently does nothing. (In classic `cmd.exe` plain `sc` works too.)
3. The `C:\Program Files\Zapret2UI\engine` folder will now delete.

**Simpler:** reboot and then delete the folder — the driver is configured not to load on its own, so
after a restart the file is free.

> If you added exclusions through Settings, harmless Windows Defender and firewall rules named
> `Zapret2UI` will remain — you can remove them from the Windows security settings if you like.

---

## Building

The ready-made binary is `publish\Zapret2UI.exe` (self-contained, no .NET to install; on first launch
the engine is downloaded and verified against SHA-256).

From source you need the **.NET 9 SDK**:

```powershell
# run for development
dotnet run --project ZapretUI/ZapretUI.csproj

# release self-contained single-file exe
dotnet publish ZapretUI/ZapretUI.csproj -c Release -o publish
```

**Requirements:** Windows 10/11 x64, administrator rights (the engine loads a driver into the kernel),
an internet connection on first launch. Built with .NET 9 and WPF; the build has no external packages.

---

## Support

- **The author's VPN** (for IP-based blocking): **[makeitfree.online](https://makeitfree.online)** ·
  [t.me/makeitfreevpn](https://t.me/makeitfreevpn)
- **Support the project:** **[web.tribute.tg/d/HFh](https://web.tribute.tg/d/HFh)**

You can help without money too: tell the [channel](https://t.me/Zapret2UI) which strategy worked with
which provider, or open an [issue](https://github.com/Asterlike/zapret2UI/issues) with the journal
output. More in the documentation: [Support](https://asterlike.github.io/zapret2UI/en/support.html).

---

## Credits

- [bol-van/zapret2](https://github.com/bol-van/zapret2) — the DPI-bypass engine itself (`winws2`) and
  its documentation.
- [Flowseal/zapret-discord-youtube](https://github.com/Flowseal/zapret-discord-youtube) — working
  strategies, five fake packets (MIT) and [tg-ws-proxy](https://github.com/Flowseal/tg-ws-proxy).
- [Lucide](https://lucide.dev) — the line icons on the buttons (ISC).
- [RaccoonLaptop/ZapretUI](https://github.com/RaccoonLaptop/ZapretUI) — the inspiration for the project.
- [hyperion-cs/dpi-checkers](https://github.com/hyperion-cs/dpi-checkers) — the volume-limit detection
  method.

The full list, with what specifically came from where:
[Credits](https://asterlike.github.io/zapret2UI/en/credits.html).

## Licence

MIT (see `LICENSE`). The `winws2` engine ships under its own licence — see the zapret2 repository.
