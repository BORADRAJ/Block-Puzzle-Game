# Jigsaw Puzzle - Template Documentation

Last Updated: 2026-03-12
Package Root: Assets/TheVayuputra
Primary Gameplay Folder: Assets/TheVayuputra/JigsawPuzzle
Core Systems Folder: Assets/TheVayuputra/TheVayuputra Core
Main Scene: Assets/TheVayuputra/JigsawPuzzle/Scene/Main.unity

## 1. Template Overview

This package is a complete jigsaw puzzle game template with:
- Collection-based progression
- ScriptableObject-driven levels
- Level image source support: local Sprite or web URL download/cache
- Piece drag/swap puzzle board with auto-merge feedback
- Hint system (place one correct piece)
- Home/Game/Complete popup flow
- Settings (Music, SFX, Vibration)
- Optional rewarded/interstitial/banners via Google Mobile Ads abstraction

Default data currently includes 22 collections with 25 levels each (550 total levels).

## 2. Requirements

- Unity Editor: `6000.0.67f1`
- Render Pipeline: URP
- Key packages already in project:
  - `com.unity.ugui`
  - `com.unity.render-pipelines.universal`
  - `com.google.ads.mobile` (OpenUPM)

## 3. Quick Start

1. Open the project in Unity `6000.0.67f1`.
2. Open scene: `Assets/TheVayuputra/JigsawPuzzle/Scene/Main.unity`.
3. Press Play.
4. Click Play on Home popup to load current level.

## 4. Project Structure

- `Assets/TheVayuputra/JigsawPuzzle/Scene`
  - Main gameplay scene.
- `Assets/TheVayuputra/JigsawPuzzle/Script/Core`
  - Core level and board systems (`LevelManager`, `PuzzleBoard`, `PuzzlePiece`, `Level`, `LevelCollection`).
- `Assets/TheVayuputra/JigsawPuzzle/Script/UI`
  - Popup and UI logic (`CanvasUIManager`, `LevelBoardUI`, `CollectionBoardUI`).
- `Assets/TheVayuputra/JigsawPuzzle/Script/Other`
  - Game-level services (`GameManager`, `GameData`, `SoundManager`, `LoadingManager`).
- `Assets/TheVayuputra/JigsawPuzzle/Levels`
  - Collection folders with `LevelCollection_*.asset`, `Level_*.asset`, and images.
- `Assets/TheVayuputra/TheVayuputra Core/Script/Ads`
  - Ads abstraction and Google Ads implementation.

## 5. Runtime Flow

1. `CanvasUIManager` initializes UI and boards.
2. On Play, `LevelManager.LoadCurrentLevel()` fetches level by `GameData.CurrentLevel`.
3. If level uses web image, image is downloaded/cached first (or loaded from cache if available).
4. `PuzzleBoard.GenerateGrid(level)` slices source sprite and shuffles piece positions.
5. Player drags pieces; board resolves group movement, locks matching neighbors, and checks completion.
6. On completion, board animation triggers `LevelManager.CompleteLevel()`.
7. Current level increments and complete popup is shown.

## 6. Level Data Model

### 6.1 `Level` (ScriptableObject)
Path: `Assets/TheVayuputra/JigsawPuzzle/Script/Core/Level.cs`
- `useWebImage` (bool)
- `sourceImage` (Sprite)
- `imageUrl` (string)
- `difficulty` (`Easy`, `Medium`, `Hard`)
- `gridSizeX`, `gridSizeY` (2..10)

Image source rules:
- If `useWebImage = false`, assign `sourceImage` and keep `imageUrl` empty.
- If `useWebImage = true`, set `imageUrl` and leave `sourceImage` empty.
- In Editor, `OnValidate()` enforces this mode switch automatically.

### 6.2 `LevelCollection` (ScriptableObject)
Path: `Assets/TheVayuputra/JigsawPuzzle/Script/Core/LevelCollection.cs`
- `collectionImage` (preview image)
- `gridSizeX`, `gridSizeY` (board UI mosaic layout)
- `levels` (`List<Level>`)

### 6.3 Level Routing
`LevelManager` uses the ordered `levelCollections` list to map global level number to a collection/local level.

## 7. Adding or Editing Content

## 7.1 Manual Method
1. Create or duplicate a `LevelCollection` asset.
2. Add `Level` assets and assign `sourceImage`, `difficulty`, and grid size.
3. Assign `collectionImage` for collection UI preview.
4. Add the collection asset to `LevelManager.levelCollections` in `Main.unity`.

## 7.2 Generator Tool (Recommended)
Editor menu:
- `Tools/Jigsaw/Create Levels From Folder`

How to use:
1. Select a `LevelCollection` asset in Project window.
2. Run `Tools/Jigsaw/Create Levels From Folder`.
3. Pick folder containing `.jpg` files.
4. Optional: include one image with `collection` in filename; it becomes `collectionImage`.
5. Tool creates `Level_*.asset`, auto-assigns difficulty/grid presets, and fills collection list.

## 7.3 Batch Difficulty Tool
Editor menu:
- `Tools/Jigsaw/Update Level Difficulty (All Collections)`

This reassigns difficulty/grid presets for all collections under:
`Assets/TheVayuputra/JigsawPuzzle/Levels`

## 7.4 How To Create New Collection and Levels

Recommended folder pattern:
`Assets/TheVayuputra/JigsawPuzzle/Levels/Collection_<N>/Levels`

Step-by-step:
1. Duplicate any existing `Collection_<N>` folder, then rename it (example: `Collection_23`).
2. Rename the collection asset to match (example: `LevelCollection_23.asset`).
3. Replace images inside `Levels` folder:
   - Add puzzle images as `.jpg` (`Image_1.jpg`, `Image_2.jpg`, ...).
   - Add one collection preview image (name can include `Collection`, for example `CollectionImage.jpg`).
4. Select `LevelCollection_23.asset` in Project window.
5. Run `Tools/Jigsaw/Create Levels From Folder`.
6. Choose the `Collection_23/Levels` folder in the popup.
7. Open `Main.unity`, select `LevelManager`, and add `LevelCollection_23.asset` to `levelCollections` list (at the end, or where you want it in progression order).
8. Press Play and verify:
   - New collection appears in Collection board.
   - Levels load in correct order.
   - Completion moves to the next global level correctly.

## 7.5 Using Web Image Levels

Use this when level images must come from remote URLs instead of bundled Sprites.

Per level setup:
1. Open `Level_*.asset`.
2. Enable `useWebImage`.
3. Paste full image URL into `imageUrl`.
4. Keep `sourceImage` unassigned for this level.
5. Keep difficulty/grid values as usual.

Runtime behavior:
- `LevelManager` checks `level.CanLoadLevel()` before generating board.
- If not cached, it calls `level.DownloadSourceImage(...)` and shows small loading popup.
- If cached, it calls `level.LoadDownloadedImage(...)` and continues without remote fetch.
- On download error, user gets toast and flow returns to Home popup.

Pre-download behavior:
- `LevelManager.PreLoadLevels()` pre-downloads upcoming level images.
- Count is controlled by `preDownloadLevel` on `LevelManager`.

## 8. Gameplay Tuning

Key values in `LevelManager`:
- `levelCollections`: progression order.
- `repeatLevelFrom`: level to restart from after finishing all content.
- `preDownloadLevel`: how many upcoming levels to pre-download (web image mode).

Current scene default:
- `repeatLevelFrom = 1`

Puzzle behavior and feel are tuned in `PuzzleBoard`:
- Drag pickup/drop timings
- Snap/return tween durations
- Merge feedback scale and border transitions
- Hint placement duration

## 9. UI and Popup Customization

Main controller: `CanvasUIManager`
- Home/Game/Complete/Collection popup flow
- Level label and hard-mode badge
- Hint button behavior and ad fallback
- Settings toggles (Music/SFX/Vibration)
- Privacy/Terms button URLs

Update these serialized fields in `Main.unity`:
- `privacyPolicyUrl`
- `termsOfServiceUrl`

## 10. Hint System

Entry point: `CanvasUIManager.OnHintClick()`
- Uses local hint count first.
- If zero, attempts rewarded ad.
- On success, `PuzzleBoard.TryUseHintPlaceOnePiece()` places one unsolved piece correctly.

Saved hint count key:
- `JigsawPuzzleGame_HintCount`

## 11. Audio and Vibration

`SoundManager` controls:
- Background music source
- UI/gameplay SFX
- Vibration on match (mobile only)

Settings are backed by `GameData` PlayerPrefs values.

## 12. Save Data

All save keys use prefix:
- `JigsawPuzzleGame_`

Stored values:
- `CurrentLevel`
- `CompletedLevel`
- `MusicOn`
- `SfxOn`
- `VibrationOn`
- `HintCount`

Resetting data:
- `DeveloperPanel.OnClick_ResetData()` calls `PlayerPrefs.DeleteAll()`.

## 13. Ads Setup (Google Mobile Ads)

Scripts:
- `Assets/TheVayuputra/TheVayuputra Core/Script/Ads/Comman/AdsManagerBase.cs`
- `Assets/TheVayuputra/TheVayuputra Core/Script/Ads/AdsManagerGoogleAds.cs`

Important:
- `AdsManagerGoogleAds.cs` uses compile define `IS_ADMOB_PLUGIN_SETUP`.
- Without this define, ad calls are stubbed and rewarded callback still returns success.

To enable real AdMob flow:
1. Ensure package `com.google.ads.mobile` is installed.
2. Add scripting define symbol: `IS_ADMOB_PLUGIN_SETUP`.
3. Set production ad unit IDs (Android/iOS) in `AdsManagerGoogleAds` component.
4. Test ads on real device.

## 14. Build Checklist

1. Confirm `Main.unity` is in Build Settings.
2. Verify all `LevelManager.levelCollections` references are assigned.
3. Set valid `privacyPolicyUrl` and `termsOfServiceUrl`.
4. Replace test ad IDs with production IDs if monetization is enabled.
5. Verify no missing references/errors in Console.
6. Build and test on target devices.

## 15. Troubleshooting

Level does not load:
- Check `LevelManager.levelCollections` list in scene.
- Confirm each collection has valid `levels` references.

Hint button shows no ad:
- Verify ads manager exists in scene.
- Verify rewarded is enabled and loaded.
- If using AdMob, confirm `IS_ADMOB_PLUGIN_SETUP` is set.

No sound:
- Check `GameData.SfxOn` / `GameData.MusicOn` toggles.
- Confirm `SoundManager` audio sources and clips are assigned.

Collection board not updating:
- Confirm `collectionImage` is assigned per `LevelCollection`.
- Confirm collection order and level counts are correct.

