<h1 align="center">Streak Saver</h1>

<p align="center"><strong>Automatically send TikTok messages to keep your streaks alive!</strong></p>

Streak Saver is an open-source Android app that helps maintain TikTok message streaks by sending scheduled messages to selected friends.

## Features

- **Automatic Scheduling** — Hours-only run interval (1–23 h, default 23 h)
- **Multiple Friends** — Add, edit, import, export, and automatically back up your streak list
- **Background Service** — Runs even when the app is closed
- **Smart Notifications** — Foreground progress notification while sending; separate completion / offline alert
- **Offline Resilience** — If the device has no Wi-Fi or mobile data when an alarm fires, the run is skipped, the user is notified, and a retry is automatically scheduled in 1 hour (no streak slot wasted)
- **Boot Persistence** — Automatically reschedules the next run after device restart
- **Cookie-Based Session** — Login once via WebView; the captured user agent is reused for every background run so cookies stay valid
- **Battery Optimized** — Requests battery-optimization exemption for reliable background execution
- **Randomized Messages** — Optional pool of 50 short built-in streak variants ("streak", "yo streak", "hey", …) so you don't always send the same text
- **Skip Unreachable** — Optional behavior (on by default for new installs) to continue with other friends when a chat cannot be opened
- **Multi-Page UI** — Dashboard, Friends, History, and Profile pages with a custom floating nav bar
- **Developer Accounts** — Open the developer's TikTok, Instagram, and GitHub profiles from the Profile page
- **Run History & Stats** — Per-run success rate, last-run summary, and exportable run logs
- **Secure In-App Updates** — APK downloads are verified with an optional SHA-256 checksum before installation
- **Up-to-Date Automation** — TikTok WebView automation script maintained for current inbox behavior

## Requirements

- **Android:** 7.0 (API 24) or higher
- TikTok account
- Internet connection

## Installation

### Download APK

Download the [debug APK](https://github.com/Patr10on/Streak-Saver-Tiktok/releases/download/debug-v1.0.0/StreakSaver-v1.0.0-debug.apk) or view its [release page](https://github.com/Patr10on/Streak-Saver-Tiktok/releases/tag/debug-v1.0.0). Verify the download with the [SHA-256 checksum](https://github.com/Patr10on/Streak-Saver-Tiktok/releases/download/debug-v1.0.0/StreakSaver-v1.0.0-debug.apk.sha256).

This is a debug-signed test build. A future release signed with a different key may require uninstalling this build first.

1. Enable "Install from unknown sources" on your Android device
2. Install the APK

### Build from Source

```bash
# From the repository root, build a development APK
cd src/TiktokStreakSaver
dotnet build -f net9.0-android -c Debug
```

## Getting Started

1. **Open the app** and sign in to TikTok in the in-app WebView
2. **Add friends** on the **Friends** page (TikTok username; optional display name). Use **Yedek** to export or import JSON and restore the latest automatic backup.
3. **Pick a message** on the **Dashboard**: type your own, or enable **Randomize messages** in **Profile** to use the built-in variants
4. **Configure scheduling** on the **Profile** page: enable **Background automation** and pick a **Run interval** (1–23 hours)
5. **Grant permissions** when prompted (exact alarms, battery exemption, notifications)
6. Use **Run Now** on the Dashboard for an immediate send, or rely on background automation when scheduled

## How It Works

```
┌─────────────────────────────────────────────────────────────┐
│                      Streak Saver                           │
├─────────────────────────────────────────────────────────────┤
│                                                             │
│  [App Start] → Schedule next-run alarm (1–23 h)             │
│        ↓                                                    │
│  [Alarm fires] → AlarmReceiver triggers                     │
│        ↓                                                    │
│  [StreakService] → Start foreground service                 │
│        ↓                                                    │
│  [Network check] → No internet? Skip + retry in 1 h         │
│        ↓                                                    │
│  [WebView] → Load tiktok.com/messages                       │
│        ↓                                                    │
│  [For each friend] → Find chat → Send message               │
│        ↓                                                    │
│  [Complete] → Schedule next run → Stop service              │
│                                                             │
└─────────────────────────────────────────────────────────────┘
```

## Tech Stack

- **.NET 9 MAUI** — Cross-platform UI
- **Android WebView** — TikTok web automation
- **AlarmManager** (Android) — Exact-alarm scheduling for precise hourly triggers
- **Foreground Service** (Android) — Reliable background execution with wake-lock
- **JavaScript Injection** — Web page automation
- **Shell + custom FloatingNavBar** — Multi-page navigation

## Public repository

The public source repository is [Patr10on/Streak-Saver-Tiktok](https://github.com/Patr10on/Streak-Saver-Tiktok). The Android application ID is `com.xenci.streaksaver`; the app updater, website links, and GitHub Pages base path are already configured for this repository.

To publish signed APK releases, configure `ANDROID_KEYSTORE_BASE64` and `ANDROID_SIGNING_PASSWORD` as repository Actions secrets. Enable GitHub Pages for the repository to publish the website.

Release builds publish `.sha256` files next to APKs; the in-app updater verifies the checksum when one is available.

## Project Structure

```
TiktokStreakSaver/
├── src/TiktokStreakSaver/
│   ├── Models/                    # Data models (FriendConfig, StreakRunResult)
│   ├── Services/                  # SettingsService, SessionService,
│   │                              # TikTokWebViewHelper, UpdateService
│   ├── Pages/                     # DashboardPage, FriendsPage,
│   │                              # HistoryPage, ProfilePage, DeveloperPage
│   ├── Views/                     # FloatingNavBar + custom drawables
│   ├── Platforms/Android/
│   │   ├── Services/              # StreakService (foreground)
│   │   ├── Receivers/             # AlarmReceiver, BootReceiver
│   │   └── Resources/             # Android resources, splash, themes
│   ├── Resources/                 # MAUI resources (icons, fonts, styles)
│   ├── AppShell.xaml              # Multi-tab Shell host (TabBar hidden)
│   ├── LoginPage.xaml             # TikTok login WebView
│   └── AboutPopupPage.xaml        # About / changelog / update modal
├── .github/workflows/             # CI/CD pipelines (see below)
├── .github/dependabot.yml         # Dependency update PRs (Actions + NuGet)
└── docs/                          # Documentation & screenshots
```

### Continuous integration

| Workflow | When it runs | What it does |
|----------|----------------|----------------|
| [`ci.yml`](.github/workflows/ci.yml) | Push to `main` / `master`, all pull requests, manual | `dotnet build` for **Android** (Debug, no signing) |
| [`android-release.yml`](.github/workflows/android-release.yml) | Git tag `v*`, manual dispatch | Signed Release APK, artifact upload, GitHub Release |

## Configuration

### Run interval

On the **Profile** page, the **Run interval** stepper sets how many hours to wait after each successful run before the next automatic background run. Allowed range is **1–23 hours**, default **23 h** (the classic streak window).

### Randomized messages

On **Profile**, toggle **Randomize messages** to send a random short variant from a built-in pool of 50 streak phrases instead of your custom text. The pool is reshuffled when exhausted so a sequence is never repeated within a run.

### Custom message

On **Dashboard**, the **Run Configuration** card lets you type any message. The default is:

```
Streak
```

## Contributing

Contributions are welcome! Here's how you can help:

1. **Fork** the repository
2. **Create** a feature branch (`git checkout -b feature/amazing-feature`)
3. **Commit** your changes (`git commit -m 'Add amazing feature'`)
4. **Push** to the branch (`git push origin feature/amazing-feature`)
5. **Open** a Pull Request

## Developer accounts

- TikTok: [@__byrm](https://www.tiktok.com/@__byrm)
- Instagram: [@sgepv](https://www.instagram.com/sgepv/)
- GitHub: [@patr10on](https://github.com/Patr10on)

### Development Setup

```bash
# Prerequisites
- .NET 9 SDK
- Visual Studio 2022 or VS Code with C# extension
- Android SDK (API 24+)

# Install MAUI workload
dotnet workload install maui-android

# Restore and build
cd src/TiktokStreakSaver
dotnet restore
dotnet build -f net9.0-android
```

## Disclaimer

This app is for educational purposes only. Use responsibly and in accordance with TikTok's Terms of Service.

## Privacy

Streak Saver does not collect, transmit, sell, or share any personal data. There are no analytics, no advertising, no third-party tracking SDKs, and no developer-owned servers — everything you configure stays on your device. See the full policy in [PRIVACY.md](PRIVACY.md).

## License

This project is licensed under the MIT License — see the [LICENSE](LICENSE) file for details.

## Source attribution 

The original source code was obtained from [eulfn's streak-tiktok project](https://github.com/eulfn/streak-tiktok). The original license notice is retained in [LICENSE](LICENSE).

---

<p align="center">
  Streak Saver
</p>
