<p align="center">
  <img src="docs/imgs/icon.png" alt="Streak Saver app icon" width="128" height="128"/>
</p>

<h1 align="center">🔥 Streak Saver</h1>

<p align="center"><strong>Automatically send TikTok messages to keep your streaks alive!</strong></p>

Streak Saver is an open-source Android app that sends messages to your TikTok friends on a schedule so you never lose your streaks.

<p align="center">
  <img src="docs/imgs/main_screen.png" alt="Streak Saver main screen" width="300"/>
</p>

## ✨ Features

- **🕐 Automatic scheduling**: hours-only interval (1–23 h, default 23 h) or a fixed daily time
- **👥 Multiple friends**: add, edit, import, and export your streak list
- **📱 Background service**: runs even when the app is closed
- **🔔 Notifications**: progress while sending, plus a separate completion or offline alert
- **🌐 Offline resilience**: if there is no network when an alarm fires, the run is skipped and retried in 1 hour
- **🔄 Boot persistence**: reschedules the next run after a device restart
- **🔐 Cookie-based session**: log in once via WebView; cookies stay on the device
- **⚡ Battery optimized**: can request a battery-optimization exemption for reliable background runs
- **🎲 Randomized messages**: optional pool of 50 short streak variants
- **📊 Run history & stats**: per-run success rate and exportable run logs
- **📦 In-app updates**: checks for new APK releases and installs them via the system installer

## 📋 Requirements

- Android 7.0 (API 24) or higher
- A TikTok account
- Internet connection

## 📥 Installation

1. Go to the [Releases](../../releases) page
2. Download the latest `StreakSaver.apk` (or a versioned `StreakSaver-vX.X.X.apk`)
3. Allow installs from unknown sources on your device
4. Install the APK

See the [changelog](CHANGELOG.md) for what changed in each version.

## 🛠 Building

Requirements: .NET 9 SDK, the `maui-android` workload, and JDK 17.

```bash
dotnet workload install maui-android
dotnet build src/TiktokStreakSaver/TiktokStreakSaver.csproj -f net9.0-android -c Debug
dotnet test src/TiktokStreakSaver.Tests/TiktokStreakSaver.Tests.csproj
```

## 🚀 Releasing

Releases are built by [`.github/workflows/android-release.yml`](.github/workflows/android-release.yml).
Push a tag like `v2.3.1`, or run the workflow manually and enter the version number. The workflow:

1. Builds and signs the APK with the keystore stored in repository secrets
2. Creates the GitHub Release `vX.X.X` with the release notes from `CHANGELOG.md`
3. Attaches `StreakSaver-vX.X.X.apk` and the stable `StreakSaver.apk`

Required repository secrets: `ANDROID_KEYSTORE_BASE64` and `ANDROID_SIGNING_PASSWORD`.

## 🔐 Privacy

No servers, no ads, no analytics. See [PRIVACY.md](PRIVACY.md).

## 📄 License

MIT. See [LICENSE](LICENSE).

---

Streak Saver is an unofficial open-source tool and is not affiliated with, endorsed by, or sponsored by TikTok Inc.
