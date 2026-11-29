# Google Play Billing — setup and testing

The game sells coins, Hints and Remove Ads through **Google Play Billing** (Unity In-App Purchasing 5.5.1,
Google Play Billing Library 9.0.0). Prices always come from Google Play; nothing is granted until Google's
signature on the purchase has been checked.

## Products

All ids live in one place: `Assets/TheVayuputra/JigsawPuzzle/Script/IAP/IAPCatalog.cs`.
Create every one in Play Console with **exactly** this Product ID.

The seven Play Console products (ids supplied 2026-11-28):

| Product ID | Shop button | Type in the game | Player gets |
|---|---|---|---|
| `com.playcity.picture.puzzle.solitaire.jigsaw_coins_500` | Shop row 1 "Small Pack" | Consumable | 500 coins + 2 Hints |
| `com.playcity.picture.puzzle.solitaire.jigsaw_coins_1200` | Shop row 2 "Coin Pack" | Consumable | 1,200 coins + 2 Hints |
| `com.playcity.picture.puzzle.solitaire.jigsaw_coins_2500` | Shop row 3 "Coin Bag" | Consumable | 2,500 coins + 2 Hints |
| `com.playcity.picture.puzzle.solitaire.jigsaw_coins_6000` | Shop row 4 "Chest Pack" | Consumable | 6,000 coins + 2 Hints |
| `com.playcity.picture.puzzle.solitaire.jigsaw_coins_15000` | Shop row 5 "Mega Pack" | Consumable | 15,000 coins + 2 Hints |
| `com.playcity.picture.puzzle.solitaire.jigsaw_coins_30000` | Shop row 6 "Ultra Pack" | Consumable | 30,000 coins + 2 Hints |
| `com.playcity.picture.puzzle.solitaire.jigsaw_remove_ads` | No Ads popup button | Non-consumable | No banner, interstitial, app-open or native ads (rewarded ads stay) |

Also registered, but **not in the supplied list** — it only works once a product with exactly this id is
active in Play Console (until then its button shows "—"):

| Product ID | Shop button | Type in the game | Player gets |
|---|---|---|---|
| `starter_bundle` | Special Offers popup | Non-consumable | 6,000 coins + 10 Hints + Remove Ads (once per player) |

Shop rows 7 "Hint Pack" and 8 "Hint Bundle" are **not purchases** (since 2026-11-29): their "Watch Ad" button
plays a rewarded video and adds 5 Hints (both rows) to the booster storage once the ad network reports the reward
(`RewardedHintButton`; amounts in `IAPShopSetup.HintPackAdReward` / `HintBundleAdReward`). They work after Remove
Ads too.

At every connection the game logs any catalog id Google Play did not return:
`[IAP] Not available from GooglePlay (on Google Play: missing or inactive in Play Console): <ids>`
(or `[IAP] All 10 products are available …`). That line is the check that the ids match Play Console.

A Remove Ads bought under its old id `remove_ads` (before 2026-11-28) stays owned on that device.

Play Console has no "consumable" switch: every product here is a **one-time product**. The game decides:
consumables are consumed after delivery (can be bought again), non-consumables are kept (bought once).

## 1. Licence key (required — without it no purchase is delivered)

1. Play Console → your app → **Monetize with Play → Monetization setup**.
2. Copy the **Licensing** key (long Base64 text). It is a *public* key and safe inside the app.
3. In Unity: **Tools → Jigsaw → IAP → Set Google Play Licence Key**, paste, **Save as GooglePlayTangle**.
   This writes `Assets/Scripts/UnityPurchasing/generated/GooglePlayTangle.cs` (commit it).

Never put a Google Cloud **service-account JSON** in the game. Server-side checks with the Google Play
Developer API need a backend (e.g. a Firebase Cloud Function); this project has none yet, so purchases are
verified on the device with Google's signature, as Unity IAP provides.

## 2. Create the products

1. Upload a build that contains billing (any track) — Play Console only allows products after that.
2. **Monetize with Play → Products → One-time products → Create product**.
3. **Product ID**: one of the ids above (cannot be changed later). **Name** and **Description**: what the
   player sees in the Google Play purchase sheet.
4. **Purchase option** → **Buy** → **Set prices**: enter a default price; Play converts it for every country
   (you can adjust per country). The game shows Google's localized price automatically.
5. Leave **Multi-quantity** off.
6. **Save**, then **Activate**. Inactive products don't appear in the game (the button shows "—").

## 3. License testers (test purchases without being charged)

1. Play Console (all apps) → **Settings → License testing**.
2. Add the Gmail accounts of your testers (the account signed in to the Play Store on the phone).
3. **License response**: `RESPOND_NORMALLY`.
Testers see "Test card, always approves / always declines / slow test card (approves after a few minutes)"
in the purchase sheet. Nothing is charged.

## 4. Test on an internal testing track

1. Build the AAB (version code higher than the last upload) and upload it to **Testing → Internal testing**.
2. Add the testers to the track's email list and open the **opt-in link** on the phone.
3. Install the game **from the Play Store** (a sideloaded APK can show prices but purchases need the Play copy,
   signed by Google Play).
4. Product changes can take up to a few hours to reach the phone; clearing the Play Store's cache helps.

| Test | How | Expected |
|---|---|---|
| Prices | Open Shop | Every row shows Google's price in local currency |
| Success | Buy with "always approves" | Toast "Purchase successful!", coins fly to the balance, Hints added |
| Cancel | Close the purchase sheet | "Purchase cancelled", nothing added |
| Declined | "always declines" | "Purchase failed", nothing added |
| Pending | "slow test card" | "Payment pending…", items arrive when it approves (also after a restart) |
| No duplicates | Buy, then kill the app during delivery and reopen | Items are delivered exactly once |
| Remove Ads | Buy `…jigsaw_remove_ads` | No more banner / interstitial / app-open / startup native ads; button shows "Owned" |
| Restore | Uninstall, reinstall, open the game | Remove Ads comes back (coins of old consumables don't) |
| Offline | Airplane mode, open Shop | Buttons show "—"; a tap explains the store is unavailable |

Check any build: `adb logcat -s Unity | findstr "[IAP]"`.

### Results so far (2026-11-28)

Unity Editor, Unity IAP's own test store (its Buy / Cancel prompt; no code fakes a success):

| Check | Result |
|---|---|
| All 10 ids registered once, correct types | Pass |
| Each Shop button bound to the product on its own row label (500 → `…coins_500` … 30,000 → `…coins_30000`, No Ads → `…remove_ads`) | Pass |
| Prices come from the store (test store shows its placeholder) | Pass |
| Buy `…coins_500` | +500 coins, +2 Hints, one transaction recorded, order confirmed. Pass |
| Cancel `…coins_30000` | "UserCancelled", nothing added, nothing recorded. Pass |
| Buy `…remove_ads` | Banner, every interstitial (incl. game start and play-time countdown), App Open and startup native ad off; rewarded still on; second purchase refused "AlreadyOwned". Pass |
| Restart after Remove Ads | Still owned, still ad-free. Pass |

**Not yet done:** real Google Play purchases with license testers on the internal track (needs the AAB uploaded
and installed from the Play Store), and confirming the seven ids exist and are active in Play Console — this
project cannot read Play Console; the `[IAP]` log line above reports it on the first launch of the Play copy.

## 5. Refunds

A purchase that the game cannot verify is **not confirmed**, and Google refunds unconfirmed purchases
automatically after 3 days. Refunds you issue in Play Console are not taken back from the player in the game
(that needs a server with Real-time developer notifications).
