# Client store notes

- **Bluetooth multiplayer: Android only** (hidden on iOS / PC / WebGL / Editor).
- Soft currency comes from tournaments, IAP, and rewarded ads — not from normal match wins.
- Crash reporting: `CrashReporter` → API; wire Firebase Crashlytics or Sentry for production builds.
- Client sends `X-Client-Version` (`ClientGate.ClientVersion`) on every API call.
- Store for statistics: set `YahtzeeConfig.storeChannel` (or scripting define `YAHTZEE_STORE_GOOGLE_PLAY`, `YAHTZEE_STORE_VK`, `YAHTZEE_STORE_RUSTORE`, `YAHTZEE_STORE_HUAWEI`, `YAHTZEE_STORE_SAMSUNG`, `YAHTZEE_STORE_APP_STORE`, `YAHTZEE_STORE_STEAM`, `YAHTZEE_STORE_WEB`) before each store build. Without it, Android is stored as `android` and cannot be split by store.
