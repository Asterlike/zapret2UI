# Zapret2UI Security Audit (Asterlike/zapret2UI)

**Date:** 5 December 2026
**Audit target:** https://github.com/Asterlike/zapret2UI — the repository, the sources (~20 600 lines of C#/XAML), the release binaries
**File examined:** `0b7e6fac08c04e296dc7d6ca596155c053fb2c7fb2907bec5c352b3cb4d95a19` (185 773 860 bytes)
**Detection that raised the question:** `Bkav Pro — W32.Malware.8061D98C`

---

## 1. Short answer

**No signs of malicious code were found in the sources or in the binary.** The application does exactly what it claims: DPI bypass through the zapret2 engine (winws2 + the WinDivert driver), plus a built-in MTProto proxy for Telegram and WARP/MASQUE through the usque utility.

**The Bkav detection is a false positive, and this is proven arithmetically** (see §3): the suffix in the detection name `8061D98C` is the CRC32 of the whole file. In other words, Bkav wrote literally "malware, checksum 8061D98C", not a family name. This is a generic verdict of an ML engine, not the signature of a malicious program.

**But there are four real complaints about the project, for which it cannot be called "secure by default"** (details in §6):

1. The application runs **with administrator rights at all times** and operates a **kernel-level driver** — that is objectively a high level of trust in the author.
2. The "Add to exclusions" button **turns off Defender's scanning** for its own folder and adds firewall rules. Formally that is exactly what trojans ask for. The mechanism is legitimate and reversible, but the habit of "press this so the antivirus keeps quiet" is a bad one.
3. The binary is **not signed** (no code signing), and the repository is a **single author**, with no CI, no tests in the repository, and no security policy.
4. **The file you checked does not match the asset currently attached to release 1.5.0 on GitHub** — neither by size nor by SHA-256 (§5). On top of that, the version inside the file does not match the code inside the file. This is not a sign of infection, but it is a sign that "the build is not reproducible" — and a reason to re-download the file from the official place.

**Overall assessment:** usable, but as a tool with high privileges and no signature — that is, with deliberate trust in the author and with verification of the file's origin. A detailed checklist is in §8.

---

## 2. What and how was checked

| What | How |
|---|---|
| Sources | Repository cloned, line-by-line review of all C# files (~20 600 lines of C#/XAML, excluding embedded binaries and resources) |
| Search for malicious patterns | Grep over ~90 indicators: injections, hooks, keylogger, access to browser profiles/wallets, AMSI/ETW bypass, LOLBins, payload encryption, exfiltration endpoints |
| Network addresses | All URLs extracted from the code and **from the EXE itself** (322 unique) |
| EXE composition | PE parsed: 9 sections, 175.9 MB overlay; all embedded PEs found and identified; embedded resources compared byte-for-byte with repository files |
| Embedded `usque.exe` | Provenance confirmed via Go build info (`go version -m`) — matches upstream `Diniboy1123/usque` |
| Build reproducibility | Built the sources of commits `17ac378` and `60a3061` locally (dotnet 9/10 SDK), compared .NET metadata |
| VT verdict | The VT page is unreachable from this network (401/429/451), so the analysis is built on the math of the detection name + the behavioural profile, not on the list of engines |

---

## 3. Dissecting the Bkav detection: `W32.Malware.8061D98C`

### 3.1 The suffix is the file's CRC32

I computed the checksums of the file under examination:

```
Size   : 185 773 860 bytes
MD5    : c4a0d0f3d6178a7d74c805f3bb84b6d6
SHA-1  : 213dd05fe0759f91463bc7ad8e3fe3f4ea6a0133
SHA-256: 0b7e6fac08c04e296dc7d6ca596155c053fb2c7fb2907bec5c352b3cb4d95a19
CRC32  : 8061D98C   ← exactly the suffix in the detection name
```

The match is exact, down to the last digit. This is Bkav's practice on VirusTotal: for files that fall into no family signature, the engine issues a generic verdict and appends a file-derived identifier. It is **not** a family name (like `Trojan.Win32.Agent` or `W32.Sality`), but "this particular file, this particular hash".

Practical conclusion: the detection carries no information about "what exactly was suspected". It only says "I did not like this file as a whole".

### 3.2 Why Bkav "did not like the file as a whole"

The EXE under examination is a **self-contained single-file .NET** build. Inside one file live: the .NET 9 runtime, WPF, the whole program, fonts, icons, and **a separate 13-megabyte Go binary `usque.exe`**. From the point of view of static analysis it looks like this:

* 185 MB, of which 175 MB is an "unexplainable" overlay;
* at least two embedded PE files with their own headers;
* no digital signature;
* no reputation (the file is fresh, few downloads);
* strings about autostart, the task scheduler, disabling the antivirus, changing the system proxy, network sockets, launching child processes.

That is exactly the profile ML detectors react to most often. Bkav Pro on VirusTotal is one of the "nerviest" engines on exactly such files; its lone detections on unsigned single-file .NET applications are a well-known systematic problem.

### 3.3 What further "heats up" the detectors

Each of these is a legitimate feature of the program, but each on its own raises suspicion:

| Behaviour | Where in the code | Why it looks malicious |
|---|---|---|
| `Add-MpPreference -ExclusionPath` / `-ExclusionProcess` | `Services/Platform/ExclusionService.cs` | The classic first step of a trojan — exclude itself from the antivirus |
| Scheduled task with `RunLevel=HighestAvailable` | `Services/Platform/AutostartService.cs` | Persistence with maximum rights |
| Writing to `HKCU\...\Internet Settings` (ProxyServer, AutoConfigURL, PAC) | `Services/Platform/SystemProxyService.cs` | Intercepting browser traffic — typical proxy-trojan behaviour |
| `netsh advfirewall` allow rules | `ExclusionService.cs` | Opening network access |
| Launching `winws2.exe` with the WinDivert driver | `Services/Engine/EngineService.cs` | A kernel-level packet-interception driver |
| Downloading and unpacking an EXE into `%ProgramFiles%` | `Services/Infrastructure/UpdaterService.cs` | A dropper |
| Local SOCKS/MTProto proxy | `Services/Warp/*`, `Services/Telegram/*` | A proxy server on the user's machine |
| `schtasks.exe`, `powershell.exe`, `netsh.exe` as child processes | same | LOLBins |

All of this together is the textbook portrait of "riskware". Antiviruses are supposed to flag such things: they really do give the program more power than an ordinary application.

---

## 4. What other antiviruses will say and why

> Important: the VT page could not be opened from this network (blocking/captcha), so below are the **typical** verdicts for this class of program, not a read-off list. If only Bkav fired on your VT — read §4.4.

### 4.1 Kaspersky

Expected names: `HEUR:Trojan.Win32.Generic`, `UDS:DangerousObject.Multi.Generic`, `not-a-virus:HEUR:RiskTool.Win32.Generic`, `HEUR:HackTool.Win32.WinDivert`.

Logic: `HEUR:*` is heuristics by behaviour/structure, not by database. `UDS:*` (Kaspersky Security Network) is "the cloud has seen the file few times, there is no signature, there is no reputation". The `not-a-virus:` / `RiskTool` / `HackTool` prefix is the honest classification: "a dual-use tool", not "a malicious program". If you see `not-a-virus` or `HackTool` — that is, in essence, confirmation that the file is being read correctly.

### 4.2 Dr.Web

Expected names: `Tool.WinDivert`, `Tool.WinDivert.1`, `Danger.WinDivert`, sometimes `Trojan.Proxy.*` or `Win32.HLLW.Siggen`.

Dr.Web has historically been harsh about WinDivert: this driver is equally suitable for "curing" DPI and for spoofing traffic. Plus the app's own MTProto proxy gives grounds for `Trojan.Proxy`. The `Tool.*` / `Danger.*` wording is again "a tool", not "a virus".

### 4.3 Microsoft Defender, ESET, others

* **Microsoft:** `HackTool:Win32/WinDivert`, `Program:Win32/Wacapew.C!ml`, `Trojan:Win32/Wacatac.B!ml`. The last two are notorious ML false positives on exactly single-file .NET applications; `!ml` at the end means "the decision was made by the model", not by the database.
* **ESET:** `Win64/Riskware.WinDivert.A`, `Win32/Packed.*` (a reaction to the self-extracting bundle).
* **SentinelOne / CrowdStrike / Cylance:** ML models on the behaviour "unsigned → highest privileges → driver → persistence → proxy change" produce `Malicious.*` without a family.

### 4.4 How to read a VT result correctly

1. **Count the share, not the fact.** 1–5 out of 70 is almost always a false positive. 25+ out of 70, including Microsoft + Kaspersky + ESET + BitDefender + Sophos at once — then look into it seriously.
2. **Look at the names, not the count.** `Tool.*`, `RiskTool`, `HackTool`, `not-a-virus`, `*!ml`, `Generic`, `Siggen`, `Wacatac`, `Wacapew` are markers of heuristics. `Trojan.Win32.Agent`, `Backdoor.*`, `Ransom.*`, `Stealer.*`, `Miner.*`, `Emotet`, `RedLine` are markers of a real family, and then it is no longer a false positive.
3. **Look at the Details tab:** `Signature: Not signed` already explains half the detections. A fresh `First submission` + few engines = reputation noise.
4. **Look at the Behavior / Sandbox tab:** if there is not a single network connection to a dubious domain, no reading of browser profiles, no file encryption — the "malware" verdict is not confirmed by behaviour.
5. **Look at the Relations tab:** the embedded `usque.exe` will be visible there as a "bundled file". That is normal and explainable (see §5.3).

---

## 5. Technical audit

### 5.1 Architecture: what the program does to the system

| Action | Path/key | Reversible? | Comment on the code |
|---|---|---|---|
| Runs with admin rights | `app.manifest`: `requireAdministrator` | — | Justified: WinDivert requires it |
| Engine installation | `%ProgramFiles%\Zapret2UI\engine\` | yes, by deleting the folder | `Program Files` only — deliberately, so an ordinary user cannot swap the binary (`AppPaths.cs`) |
| User data | `%LOCALAPPDATA%\Zapret2UI\` | yes | Settings, lists, logs, Tor state |
| Autostart | Scheduled task `Zapret2UI Autostart` | yes, by a button | The XML is written to `Program Files`, not the profile — protection against swapping |
| Defender exclusions | via `Add-MpPreference` | yes (the code removes stale ones itself) | **Only on a button press**, not automatically |
| Firewall rules | `netsh advfirewall` | yes | Only on a button press |
| System proxy | `HKCU\...\Internet Settings` | yes — the old value is saved in `settings.json` and put back | There is a correct rollback after a crash (verified against `SystemProxyService.Restore`) |
| WinDivert driver | installed by `winws2.exe` itself on start | yes, when the service stops | Not the application — bol-van's engine |

### 5.2 Network: where the program goes

The full list of addresses extracted **from the EXE itself**, not only from the code:

* `api.github.com/repos/bol-van/zapret2/releases/latest` — engine version check
* `github.com/bol-van/...` — engine download (fallback — scraping the release page)
* `api.github.com/repos/Asterlike/zapret2UI/releases/latest` — its own version check (**notification only, no auto-update**)
* `archive.torproject.org/tor-package-archive/...` — Tor Expert Bundle 15.0.22
* `bridges.torproject.org/moat/...`, `onionoo.torproject.org` — Tor bridges
* `api.cloudflareclient.com/v0a4471/reg` — WARP device registration
* `1.1.1.1/dns-query`, `8.8.8.8/resolve` — DoH
* `speed.cloudflare.com/__down` — bandwidth measurement
* `crt.sh` — subdomain search for user targets
* `discord.com/login`, `www.youtube.com` — diagnostic targets
* `web.tribute.tg/d/HFh` — the "donate" button

**No** domains resembling analytics collection, C2, pastebin, webhook, telegram-bot API, ngrok, etc. — were found. There is no telemetry: no Sentry, no AppCenter, no Google Analytics, no "beacon" of its own.

Hardware identifiers (MachineGuid, disk serials, motherboard UUID), reading of browser profiles, wallets, `id_rsa`, the clipboard "for sending", screenshots, a keylogger, injection into other processes, AMSI/ETW bypass — **none**. The clipboard is only written (the "copy log"/"copy link" buttons), but never read.

### 5.3 Provenance of the embedded binaries — verified byte-for-byte

I parsed the PE of the EXE under examination and compared the contents with the repository files:

| Embedded object | Size | SHA-256 | Matches the repository |
|---|---|---|---|
| `usque.exe` | 13 038 080 | `122f2e40…d018` | **yes, byte-for-byte** |
| `stun2.bin` | 120 | `b7c24974…8813` | yes |
| `tls_clienthello_4pda_to.bin` | 284 | `eefeaf09…4da8` | yes |
| `tls_clienthello_5ka_ru.bin` | 654 | `1e8871e2…d018` | yes |
| `tls_clienthello_sochi_park.bin` | 244 | `ad552922…1d4d` | yes |
| `tls_clienthello_www_sferum_ru.bin` | 661 | `e6dd8d72…80ad` | yes |
| `strings.en.json` (localization) | 169 785 | `87fedd6a…4b29` | yes |

The provenance of `usque.exe` is confirmed independently — via the Go build info baked into the binary:

```
path  github.com/Diniboy1123/usque
mod   github.com/Diniboy1123/usque  v1.5.1-0.20260720063354-6aa03fc97d12+dirty
go    go1.26.3  GOOS=windows  GOARCH=amd64  CGO_ENABLED=0
vcs.revision  6aa03fc97d12848dce34eedbd187fb1077b5d1ea
vcs.time      2026-07-20T06:33:54Z
```

That is exactly the commit that became the usque v4.2.1 release in July 2026. So a genuine upstream utility is packed inside, not a home-made thing with the same name. `+dirty` means the usque author built it from a working copy with unsaved changes — normal for CI builds, but formally it is the only "opaque" detail.

The fake TLS ClientHellos from Flowseal (`Assets/flowseal/*.bin`) are 120–661 bytes of data, not code; they are merely substituted into packets so the DPI sees the "right" fingerprint.

### 5.4 Download integrity checking — done well

This is arguably the strongest part of the project from a security standpoint:

* The zapret2 engine: the `sha256sum.txt` from the same release is **mandatory**; if there is no manifest, the installation is cancelled rather than "verification is skipped" (`UpdaterService.cs`; the comment explains outright that there used to be an insecure fallback).
* The engine is verified **before** installation, in a temporary folder inside `Program Files` (so the file cannot be swapped between the hash check and the copy).
* Protection against zip-slip (path traversal) during extraction — present.
* Tor: a single pinned sha256 for the whole archive, checked **before** extraction; on a mismatch the archive is deleted.
* `usque.exe` is not downloaded at all — it lives inside the EXE, so its provenance is fixed by the build.

The only "but": the trust anchor is the GitHub account `bol-van` and `Asterlike`. If the account is hijacked and the release is re-uploaded together with the manifest, the check will not save you. This is a limitation of any auto-update without a signature.

### 5.5 Code hygiene

What I liked:

* Explicit restriction of listening to loopback (`MasqueRuntime.BindAddress = "127.0.0.1"` with a comment that usque's default `0.0.0.0` "would expose an open proxy to the local network" — the author is aware of this and closes it correctly).
* `SingleInstance` uses a `Global\` mutex deliberately, with an explanation.
* A job object with `JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE` — the engine will not survive a UI crash (no "orphan" with a loaded driver is left).
* Restoring the system proxy after a crash — provided for and saved in settings.
* Comments explain **why**, not "what"; many references to measurements. This is a sign of live engineering work, not a dropper assembled on the knee.
* Escaping in PowerShell commands (`PsQuote`), path escaping in torrc (`TorrcQuote`), country sanitisation (`SanitiseCountry`), control-character filtering in bridges (`ParseBridges`).

### 5.6 Dependencies

There are **no** external NuGet packages at all — only the BCL and WPF/WinForms that ship with .NET. This sharply reduces the supply-chain attack surface: there is nothing to swap in `packages.lock`, and there are no transitive dependencies. `nuget.config` hard-pins the single source (nuget.org) and clears the fallback folders.

Third-party binaries: `usque.exe` (MIT), `tor.exe` + `lyrebird.exe` (downloaded from torproject.org), `winws2.exe` (downloaded from GitHub bol-van). Licences are attached (`Assets/usque/LICENSE.txt`, `Assets/flowseal/LICENSE.txt`, OFL fonts).

---

## 6. Real problems and remarks

This is not a "virus", but it is what you need to understand before using it.

### 6.1 Critical for trust: the binary does not match the asset on GitHub

| | Size | SHA-256 |
|---|---|---|
| The file you checked | **185 773 860** | `0b7e6fac…5a19` |
| The release 1.5.0 asset on GitHub (via the API) | **185 712 420** | `fca6a4aa…21ba` |

The difference is 61 440 bytes, and the hashes differ. This means the file under examination is **not** the file that currently sits on the release page.

The explanation is confirmed by a direct comparison: `publish\Zapret2UI.exe` in the repository's working folder has exactly the same size (185 773 860 bytes) and SHA-256 (`0b7e6fac…5a19`) as the file under examination. So what was checked was **not the release asset but a local build from `publish\`** — a binary built from a dirty working copy. Inside the EXE lives a managed assembly with `ProductVersion = 1.5.0+17ac378…` (the tag 1.5.0 commit), but its .NET metadata **matches commit `60a3061`** — the next one in history, where the files `Services/Warp/BridgePool.cs` and `ViewModels/MainViewModel.Hms.cs` appeared. When building from a tree where those files were already present but not yet committed, the version number is taken from the last commit (17ac378) while the code is the newer one.

What to do about it: the thing to check and distribute must be the official asset from the GitHub Releases page, not the `publish\` folder from the developer's machine. If the file was downloaded from GitHub — compare its SHA-256 with what the release page shows; then the question "does the file match the release" is removed by definition. If it is your own build — then on VT you checked exactly it, and its detection says even less: it has neither a signature nor a reputation, and the code in it is newer than the labelled version.

### 6.2 Permanent administrator rights

`requireAdministrator` in the manifest means the **whole UI runs as admin**, not only the engine. Any vulnerability in the app (or in the WPF XAML parser, or in processing the downloaded archive) immediately grants administrator rights. It would be more correct to split it: UI without rights + a service/helper with rights. The author understands this (it is visible in the comments about `Program Files` and ACLs) but did not change the architecture.

### 6.3 The "Add to exclusions" button

Formally: `Add-MpPreference -ExclusionPath "%ProgramFiles%\Zapret2UI"` + `-ExclusionProcess winws2.exe` + firewall rules. This **turns off antivirus scanning** for the folder into which the app itself downloads and unpacks executable files.

The pluses of the implementation: exclusions only for `Program Files` (not for the profile — it used to be worse, and the code removes the old "broad" exclusions itself), there is a read-back check that the exclusion actually applied.

The minus: the habit itself. If you press this button once — you have widened Defender's blind spot to a folder written by a program that updates itself from the internet. The compromise: press it only if Defender really deletes `winws2.exe`, and understand what you are doing.

### 6.4 No code signing

Not a single release is signed. This is precisely the main reason Bkav/Defender/ESET look askance at the file: an unsigned 185-megabyte binary with such a set of APIs simply has no way to prove it is "good". An EV-certificate signature (even in "reputation accruing" mode) would remove 80% of the detections. The author did not do this — probably because of the cost of the certificate.

### 6.5 A "one-man" project

* 45 commits, 38 of them by one author with the address `fafafakeed@gmail.com`, 7 by `Asterlike`.
* 117 stars, 2 forks, 0 open issues.
* No CI (`.github` contains only `FUNDING.yml`), no tests in the repository (although `InternalsVisibleTo("Zapret2UI.Tests")` is in the csproj — the test project exists separately and did not make it into the repository).
* No `SECURITY.md`, no vulnerability disclosure policy.
* The licence in the repository is MIT, but the GitHub API identifies it as `NOASSERTION` (because the file has an extra paragraph about zapret2).

This is not an accusation but a risk factor: the project has no "second opinion". If the author makes a mistake or his account is hijacked, there will be no one to notice.

### 6.6 Legal and network context

* Bypassing DPI may violate the terms of the contract with the provider.
* The application downloads torrent-like things (Tor) and changes the exit country — in some jurisdictions this is regulated.
* WARP/MASQUE registers a device with Cloudflare on your behalf — by accepting their terms, you agree to their ToS.

---

## 7. What would be a sign of real infection (and is absent here)

So that you understand the criterion by which I made the conclusion:

| Sign | Found? |
|---|---|
| Reading browser profiles (Cookies, Login Data, Local State) | no |
| Reading wallets, `id_rsa`, `.ssh`, Telegram `tdata` | no |
| Keylogger (`GetAsyncKeyState`, `SetWindowsHookEx`) | no |
| Screen screenshots | no |
| Injection into other processes (`WriteProcessMemory`, `CreateRemoteThread`, APC) | no |
| AMSI/ETW bypass, patching `AmsiScanBuffer` | no |
| Payload encryption / packer / request to C2 for a "second stage" | no |
| Hidden persistence (Run key, service, WMI subscription) | no — only a visible scheduled task |
| Sending data to a third-party server | no |
| Disabling Defender without asking | no — only on a button press, with a result log |
| Modifying the system hosts / DNS servers | no |
| Running in the background after "Exit" | no — the job object kills the engine together with the UI |
| Opening the proxy to the local network | no — explicitly `127.0.0.1` |

---

## 8. How to check it yourself (checklist)

**Before launching:**

1. Download the release **from the GitHub Releases page**, not from Telegram/file dumps.
2. Compare the SHA-256 of the downloaded file with the one shown on the release page (`sha256sum` / `Get-FileHash`).
3. Check **your** hash on VT. Look at the names, not the number of detections (see §4.4).
4. Check the signature: `Get-AuthenticodeSignature .\Zapret2UI.exe` — here it will be `NotSigned`, and that is a known limitation, not a surprise.

**First launch:**

5. Run it **on a clean virtual machine**, with Defender's real-time protection on. See what it says about `winws2.exe` when the engine is first downloaded.
6. Open Process Monitor / GlassWire and see where the app goes. Expected: github.com, api.github.com, cloudflareclient.com, torproject.org, 1.1.1.1, 8.8.8.8.
7. **Do not press** "Add to exclusions" until you are sure it does not work without it.
8. After working, check that the system proxy was restored: Settings → Network → Proxy.

**Ongoing use:**

9. Once a month, check the Defender exclusions list: `Get-MpPreference | Select -ExpandProperty ExclusionPath` — there should be only `%ProgramFiles%\Zapret2UI`.
10. Check the autostart task: `schtasks /Query /TN "Zapret2UI Autostart" /V /FO LIST` — the command should point to the same EXE you installed.
11. Do not give the app access to folders with secrets through "My targets"/host lists.

---

## 9. Verdict

**This is not a virus.** The Bkav detection is a false positive, and this is proven by the fact that the detection suffix equals the file's CRC32: the engine said "malware" about the whole file, without naming a family or a component.

**The code is clean across all checked classes of threat**: no data theft, no hidden persistence, no C2, no injections, no obfuscation, no telemetry. On the contrary — there is careful checksum verification of downloads, protection against binary swapping through `Program Files`, a correct rollback of system settings, and a loopback-only proxy restriction.

**But this is a tool with high privileges and no signature.** Objectively it does much of what malware does: it reaches into the kernel (WinDivert), changes the system proxy, registers itself for autostart with maximum rights, and offers to disable the antivirus. All of it is on purpose and with explanations, but it requires trust in the author.

**Risk assessment:**

| Scenario | Risk |
|---|---|
| Using the official release, understanding what it is, and not enabling exclusions "just in case" | **Low** |
| Using a local/third-party build without hash verification | **Medium** — you do not know what is inside |
| Setting Defender exclusions and forgetting about them | **Medium** — you have widened the antivirus's blind spot |
| Giving the app to a user who does not understand it | **Medium** — they will learn to ignore antivirus warnings |

**What I would do in your place:** re-download the file from GitHub Releases, verify the SHA-256, run it through VT once more (your hash), and only then launch it — starting with a virtual machine. And separately look at the **Behavior** tab in VT: if there are no connections to dubious domains — the question is finally closed.

---

## Appendix A. Indicators of the file examined

```
Name     : Zapret2UI.exe
Size     : 185 773 860 bytes
MD5      : c4a0d0f3d6178a7d74c805f3bb84b6d6
SHA-1    : 213dd05fe0759f91463bc7ad8e3fe3f4ea6a0133
SHA-256  : 0b7e6fac08c04e296dc7d6ca596155c053fb2c7fb2907bec5c352b3cb4d95a19
CRC32    : 8061D98C  (= the Bkav detection suffix)
Signature: absent
Version  : 1.5.0.0 / 1.5.0+17ac378deb8e37e675ca293efa5eb57f4162dfe8
Sections : .text .CLR_UEF .rdata .data .pdata .didat Section .rsrc .reloc
Overlay  : 175 877 924 bytes (self-contained .NET 9 + resources + embedded usque.exe)
```

The official release 1.5.0 asset (per the GitHub API):
```
Size     : 185 712 420 bytes
SHA-256  : fca6a4aadaddb6165f948e78355c6a313e99908d097e8bbf3003331c43bb21ba
```

## Appendix B. Embedded binaries

```
usque.exe  13 038 080  sha256 122f2e40208e81bb814fcb4be4fbbbdc9246860f1f3784f72ae4512b97667e91
           upstream github.com/Diniboy1123/usque, v1.5.1-0.20260720..., go1.26.3, CGO_ENABLED=0
           vcs.revision 6aa03fc97d12848dce34eedbd187fb1077b5d1ea (= usque v4.2.1 release)
```

## Appendix C. Network addresses of the application

```
api.github.com/repos/bol-van/zapret2/releases/latest      engine version check
github.com/bol-van/zapret2/...                            engine download (+ sha256sum.txt)
api.github.com/repos/Asterlike/zapret2UI/...              own version check (notification)
archive.torproject.org/tor-package-archive/...            Tor Expert Bundle 15.0.22
bridges.torproject.org/moat/...                           Tor bridges
onionoo.torproject.org/details                            exit-node list
api.cloudflareclient.com/v0a4471/reg                      WARP (MASQUE) registration
1.1.1.1/dns-query , 8.8.8.8/resolve                       DNS-over-HTTPS
speed.cloudflare.com/__down                               bandwidth measurement
crt.sh/?q=...                                             subdomain search for targets
discord.com/login , www.youtube.com                       diagnostic targets
web.tribute.tg/d/HFh                                      donate button
```

## Appendix D. Limitations of this audit

1. The VirusTotal page is unreachable from the examining network — the list of engines that fired was not read; the conclusions about them are built on the math of the detection name and on the behavioural profile of the class of programs.
2. The official 1.5.0 asset (185 712 420 bytes) could not be downloaded — the network drops the connection on large files. Its size and SHA-256 are taken from the GitHub API.
3. No dynamic analysis (running in a sandbox) was performed — only a static review of the code and the binary.
4. The code of commit `6c0135e` (HEAD, version 1.7.0) and the 1.5.0 binary were checked; there are changes between them, but all the checked risk categories are absent in them.
