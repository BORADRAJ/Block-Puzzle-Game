# Firebase Remote Config – ad control

Firebase Remote Config is the control panel for every ad in the game. Change a value in the Firebase Console,
publish, and players get it on their next fetch (at launch, or when they return to the app; at most once an hour in
release builds) — no new APK/AAB.

## Files

| File | What it is |
|---|---|
| `Assets/TheVayuputra/JigsawPuzzle/Script/RemoteConfig/FirebaseRemoteConfigManager.cs` | Fetch, activate, cache, typed getters (`GetBooleanValue`, `GetIntegerValue`, `GetFloatValue`, `GetStringValue`), `RefreshAdConfiguration` |
| `Assets/TheVayuputra/JigsawPuzzle/Script/RemoteConfig/RemoteAdConfig.cs` | What each parameter does; the only place ad code reads switches from |
| `Assets/Resources/RemoteConfig/remote_config_defaults.json` | In-app defaults **and** the file to import into the Console |
| `Assets/TheVayuputra/JigsawPuzzle/Script/RemoteConfig/RemoteConfigDebugOverlay.cs` | Development builds: tap the top-left corner 5× to see live values |
| `Assets/TheVayuputra/JigsawPuzzle/Script/Editor/RemoteConfigWindow.cs` | Editor: **Tools > Jigsaw > Remote Config** |

The project has no Firebase Unity SDK. Like cloud save, Remote Config uses Firebase's REST services
(Firebase Installations + Remote Config fetch) with the project, API key and Android app ID in
`Assets/Resources/CloudConfig.asset` (filled by **Tools > Jigsaw > Cloud Save > Import google-services.json**).
No second Firebase project or app was created.

## Parameter mapping

All 12 keys are read with their exact Console spelling.

| Parameter | Type | Default | Controls in this game |
|---|---|---|---|
| `intertitial_ad_show` | Boolean | true | Every interstitial: next level, level exit, time's up, play-time countdown, game start. Off also stops preloading them. |
| `IntertitialTimeInSec` | Number | 10 | Minimum seconds between two interstitials, and after any other full-screen ad (rewarded, App Open). Was a fixed 30 s. |
| `firsttime_intertitial_ad` | Boolean | true | Whether interstitials may show during a **new player's first launch** (first app start with no level progress). |
| `start_intertitial_ad` | Boolean | true | Interstitial after **Play** on the startup screen. Was switched off in code; now on by default. |
| `start_native` | Boolean | true | Native ad on the startup (loading) screen only. Off: none requested or shown and no wait; the game-start interstitial is unaffected. `starting_ad_flow = false` also turns it off. |
| `starting_ad_flow` | Boolean | true | The startup ad sequence: native ad on the loading screen + game-start interstitial. Off: neither is requested. The startup screen has no banner. |
| `waitTimeInSec` | Number | 10 | Longest wait for a startup ad: the native ad on the loading screen (was 25 s), and the game-start interstitial after Play. |
| `playareacountingad` | Boolean | false | The play-time "Ad is loading 3-2-1" interstitial during a level. **Default false turns this existing ad off** until the Console turns it on. |
| `banner_ad_show` | Boolean | true | The play-area banner (the only banner). Off destroys it and the board/buttons move down into the space; on loads it again. |
| `appOpen_ad` | Boolean | true | Every App Open ad (launch and return from background). Off also stops preloading. |
| `firsttime_AppOpen_ad` | Boolean | false | Whether App Open ads may show during a new player's first launch. Default: none on the first launch. |
| `int_rw_internal` | String | "1" | Fetched and shown in the debug views. **No behaviour**: this game has no matching ad logic; tell us what it should control. |
| `build_version` | String | "0.4.3" | Fetched and shown in the debug views as a configuration reference. **No behaviour.** |

Unchanged rules that still apply on top: no App Open ad during gameplay, loading screens or right after another ad;
one interstitial per Next transition (Level Complete → Next → Loading → Interstitial → Next Level); never two
full-screen ads at once; Google's own ad-unit limits.

## When values change

* **Fetch:** at launch (the startup screen waits up to 3 s for it) and when the app returns from the background,
  never more often than 1 hour in release builds (30 s in the Editor and development builds), never in the middle of a
  level (deferred until the player leaves the play area). Firebase "too many requests" pauses fetching for 15 min.
* **Activate:** immediately after a successful fetch. If an ad is on screen, it waits until the ad closes; nothing on
  screen is interrupted. The banner, preloading and every later ad decision follow at once — no restart.
* **Offline / failure:** the last activated values (saved on the device) stay in force; on a fresh install the
  defaults file applies. Log: `[RemoteConfig] Configuration fetch failed. Using cached values.`
* **Nothing published:** Firebase answers `NO_TEMPLATE` and the in-app defaults apply. This is the project's state
  today.

## Importing into the Firebase Console

Project **picture-puzzle-solitairejigsaw**, Android app `1:891441192685:android:ef95d421c59c9bfff236e4`.

1. Firebase Console → **Remote Config**.
2. If it shows "Create configuration", create it once with any parameter (it will be replaced).
3. Menu (⋮) → **Publish from a file** → choose `Assets/Resources/RemoteConfig/remote_config_defaults.json` → publish.
4. Change values in the Console and **Publish changes**.

About the supplied `remote_config_tile_match 3_68.json`: it comes from a different Firebase project (project
number 444671369666). Its condition "Ads Flow AB Variant B" targets that project's app
(`1:444671369666:android:5740c425…`), which never matches this game. The bundled file keeps the condition, name and
colour but targets this game's app ID instead. No parameter uses the condition (no conditional values), so it has no
effect until you add a conditional value in the Console. The `version` block (another account's metadata) is left
out; Firebase writes its own on publish. Parameter names, types, defaults and descriptions are unchanged.

Keep the bundled file in step with the Console defaults: it is what a player gets before their first fetch.

## Testing

**Editor:** Tools > Jigsaw > Remote Config shows each value, its source (default / remote / override) and the
resulting ad rules. In Play mode, edit a value to override it locally; overrides stay set across Play sessions until
**Clear test overrides**, so startup settings can be tried from the first frame.

**Device:** a development build shows the live values after 5 quick taps in the top-left corner. Logs:
`adb logcat -s Unity | findstr "RemoteConfig Interstitial Startup"`.

### Results (Unity Editor Play mode, 2026-11-27, placeholder ads)

| Test | Setting | Result |
|---|---|---|
| Real fetch | – | Installation registered, token issued, fetch answered `NO_TEMPLATE`; defaults applied. Pass |
| A | `intertitial_ad_show = false` | Every interstitial refused ("intertitial_ad_show = false"), preloading stopped, game-start and countdown ads off. Pass |
| B | `IntertitialTimeInSec = 60` | After one interstitial the next is refused ("interval (60s …)"); with 0 it is available. Pass |
| C | `appOpen_ad = false` | App Open controller refuses ("appOpen_ad = false"), no preload. Pass |
| D | `banner_ad_show = false` | Banner destroyed, footer 150 → 0 px, board and buttons moved down; back on: banner returns, buttons above it. Pass |
| E | `starting_ad_flow = false` | Full launch: no native ad requested or shown, no game-start interstitial. Pass |
| F | `firsttime_intertitial_ad = false` (first launch) | Interstitials refused on a new player's first launch; allowed when true. Pass |
| G | `playareacountingad = true` | Countdown ad does not start by default; with true it starts, shows, and play resumes after it. Pass |
| H | offline | Fetch fails, last activated values stay; they also reload on the next launch. Pass |
| Defaults | all defaults | Launch: native ad shown, Play → game-start interstitial → home; launch App Open held back (ad just closed). Pass |

Activation was tested by handing the manager a fetched result (as from a published Console change); a real Console
publish could not be tested because nothing is published in the project yet. Not yet tested on a phone.
