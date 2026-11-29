# Cloud save: connect your Firebase project

The game code is finished. These steps connect it to your own Firebase project (the free Spark plan is enough).

## 1. Android app in Firebase

Firebase console > Project settings > Your apps > Android.

The package name must be **exactly** the game's: `com.playcity.picture.puzzle.solitaire.jigsaw`
(Unity: Edit > Project Settings > Player > Android > Other Settings > Package Name). It already matches the app
in your Firebase project.

## 2. SHA-1 fingerprints

Same page > Add fingerprint. Add all that apply:

- Debug builds from this PC: `57:61:4B:C9:80:05:B9:92:19:02:7E:32:FC:A5:70:AA:E8:20:52:F6`
- Your upload key (`Playcity.keystore`, alias `playcity_release`): `7C:98:AD:00:30:44:F8:41:F0:C0:CD:35:DB:37:FB:64:59:37:47:D8`
- Or read any keystore with `keytool -list -v -keystore your.keystore`
- Google Play: Play Console > Test and release > App integrity > App signing key certificate > SHA-1.
  Without this one, sign-in fails in the version downloaded from Google Play.

## 3. Google Sign-In

Firebase console > Authentication > Get started > Sign-in method > Google > Enable > choose a support e-mail > Save.

## 4. Database

Firebase console > Firestore Database > Create database > Production mode > choose a location.

Rules tab: replace everything with the contents of `CloudSave/firestore.rules` > Publish.
Do not use test mode: it lets anyone read and change every player's data.

## 5. Download the file again and import it

Project settings > your Android app > download `google-services.json` (after steps 2 and 3: before them it has no OAuth
clients in it).

Unity: Tools > Jigsaw > Cloud Save > Import google-services.json. The importer says if something is missing.

## 6. Try it on a phone

1. Build and install. Play a little, Settings > Save Progress > choose your Google account.
2. Firestore Database > Data > Players: one document with your progress.
3. Uninstall, install again, Settings > Sync Data: everything is back.
4. Same on a second phone with the same account.

## Before publishing on Google Play

- Data safety form: the game now collects an account identifier, name and game progress.
- Google Play requires a way to delete the account and its data, in the game and on a web page. The Settings button
  "Delete Data" does not do this yet.
- Privacy policy: mention Google Sign-In and cloud saving.

## Tests on this PC (no Firebase project needed)

    cd CloudSave
    npx firebase-tools@13 emulators:start --project demo-puzzle --only auth,firestore

Java 11 or newer must be on the PATH. Then in Unity: Tools > Jigsaw > Cloud Save > Run Emulator Tests.
Your own save is set aside and put back.
