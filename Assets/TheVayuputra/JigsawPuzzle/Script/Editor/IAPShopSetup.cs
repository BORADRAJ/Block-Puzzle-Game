// Connects the existing shop UI to Google Play Billing (IAPButton on every price button) without changing its design:
//  - Shop coin rows 1-6 -> IAPCatalog.Coins500 ... Coins30000 (com.playcity.picture.puzzle.solitaire.jigsaw_coins_*);
//    their two bonus slots show the Hint bulb (2 Hints are given);
//  - two rows in the same style under them: Hint Pack x5 and Hint Bundle x15, free with a rewarded video
//    (RewardedHintButton, not purchases);
//  - No Ads popup -> IAPCatalog.RemoveAds (..._remove_ads); Special Offers popup -> starter_bundle.
//  Product ids come from IAPCatalog only.
// The "Coming soon" placeholders (PopupUnavailableAction) on these buttons are removed. Safe to run more than once.
using System;
using System.Reflection;
using JigsawPuzzleGame.AppUI;
using JigsawPuzzleGame.IAP;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

internal static class IAPShopSetup
{
    private const string ShellPath = "Assets/TheVayuputra/JigsawPuzzle/Prefab/AppUI/AppShell.prefab";
    private const string HintSprite = "Assets/TheVayuputra/JigsawPuzzle/GUI/Popups/Purple/Spinner/bulb_hint.png";
    private const float RowStep = 289.94f;

    private static readonly string[] CoinRows =
    {
        IAPCatalog.Coins500, IAPCatalog.Coins1200, IAPCatalog.Coins2500,
        IAPCatalog.Coins6000, IAPCatalog.Coins15000, IAPCatalog.Coins30000,
    };

    [MenuItem("Tools/Jigsaw/IAP/Connect Shop Buttons")]
    public static void Apply()
    {
        var log = new System.Text.StringBuilder();
        Sprite hint = LoadSprite(HintSprite);
        GameObject root = PrefabUtility.LoadPrefabContents(ShellPath);
        try
        {
            Transform overlay = root.transform.Find("SafeArea/PopupOverlay");
            RectTransform content = (RectTransform)overlay.Find("CoinPacksPopup/PackList/Viewport/Content");

            for (int i = 0; i < CoinRows.Length; i++)
            {
                Transform row = content.Find("PackRow" + (i + 1));
                if (row == null) { log.AppendLine("Missing PackRow" + (i + 1)); continue; }
                Bind(row.Find("PriceButton"), CoinRows[i], log);
                foreach (string slot in new[] { "Slot1", "Slot2" })
                {
                    Transform s = row.Find(slot);
                    if (s == null) continue;
                    s.gameObject.SetActive(true);
                    SetSprite(s.Find("Icon"), hint);
                    SetText(s.Find("Count"), "x1");
                }
            }

            Transform template = content.Find("PackRow6");
            RectTransform last = (RectTransform)template;
            RectTransform row7 = HintRow(content, template, "PackRow7", "Hint Pack", HintPackAdReward, hint, last.anchoredPosition.y - RowStep, log);
            RectTransform row8 = HintRow(content, template, "PackRow8", "Hint Bundle", HintBundleAdReward, hint, row7.anchoredPosition.y - RowStep, log);
            content.sizeDelta = new Vector2(content.sizeDelta.x, -(row8.anchoredPosition.y - row8.rect.height) + 16f);
            log.AppendLine("Shop content height " + content.sizeDelta.y);

            Transform noAds = overlay.Find("NoAdsPopup");
            Bind(noAds.Find("ActionButton"), IAPCatalog.RemoveAds, log);

            Transform offers = overlay.Find("OffersPopup");
            Bind(offers.Find("PriceButton"), IAPCatalog.StarterBundle, log);
            // The bundle's cards say exactly what it gives (6,000 coins + 10 Hints + No Ads).
            SetText(offers.Find("CoinTitle"), "6,000 Coins");
            SetText(offers.Find("CoinBody"), "+ 10 Hints");

            PrefabUtility.SaveAsPrefabAsset(root, ShellPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        Debug.Log("[IAPShopSetup]\n" + log);
    }

    // Hints given by one rewarded video on the Hint Pack / Hint Bundle rows (the number each row shows).
    public const int HintPackAdReward = 5;
    public const int HintBundleAdReward = 5;

    private static RectTransform HintRow(RectTransform content, Transform template, string name, string title, int hints,
        Sprite hint, float y, System.Text.StringBuilder log)
    {
        Transform existing = content.Find(name);
        GameObject go = existing != null ? existing.gameObject : UnityEngine.Object.Instantiate(template.gameObject, content);
        go.name = name;
        RectTransform rt = (RectTransform)go.transform;
        rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, y);
        SetText(go.transform.Find("Name"), title);
        SetText(go.transform.Find("Amount"), hints.ToString());
        SetSprite(go.transform.Find("Coin"), hint);
        SetSprite(go.transform.Find("Thumb/Pack"), hint);
        foreach (string slot in new[] { "Slot1", "Slot2" })
        {
            Transform s = go.transform.Find(slot);
            if (s != null)
                s.gameObject.SetActive(false); // a hint pack has no bonus items
        }
        BindRewardedHints(go.transform.Find("PriceButton"), hints, log);
        return rt;
    }

    /// <summary>Makes a row's price button a free "Watch Ad" button that gives <paramref name="hints"/> Hints.</summary>
    internal static void BindRewardedHints(Transform buttonTransform, int hints, System.Text.StringBuilder log)
    {
        if (buttonTransform == null)
        {
            log.AppendLine("Hint button missing");
            return;
        }
        GameObject button = buttonTransform.gameObject;
        foreach (PopupUnavailableAction placeholder in button.GetComponents<PopupUnavailableAction>())
            UnityEngine.Object.DestroyImmediate(placeholder, true);
        foreach (IAPButton iap in button.GetComponents<IAPButton>())
            UnityEngine.Object.DestroyImmediate(iap, true); // no longer a purchase
        RewardedHintButton rewarded = button.GetComponent<RewardedHintButton>() ?? button.AddComponent<RewardedHintButton>();
        TMP_Text label = buttonTransform.Find("Label")?.GetComponent<TMP_Text>();
        var so = new SerializedObject(rewarded);
        so.FindProperty("hints").intValue = hints;
        so.FindProperty("label").objectReferenceValue = label;
        so.ApplyModifiedPropertiesWithoutUndo();
        if (label != null)
            label.text = "Watch Ad"; // localized at runtime
        log.AppendLine(buttonTransform.parent.name + "/" + button.name + " -> rewarded video, +" + hints + " Hints");
    }

    /// <summary>Only switches the Hint Pack / Hint Bundle buttons to rewarded videos; nothing else in the Shop is touched.</summary>
    [MenuItem("Tools/Jigsaw/IAP/Make Hint Rows Rewarded Videos")]
    public static void ApplyRewardedHintRows()
    {
        var log = new System.Text.StringBuilder();
        GameObject root = PrefabUtility.LoadPrefabContents(ShellPath);
        try
        {
            Transform content = root.transform.Find("SafeArea/PopupOverlay/CoinPacksPopup/PackList/Viewport/Content");
            BindRewardedHints(content.Find("PackRow7/PriceButton"), HintPackAdReward, log);
            BindRewardedHints(content.Find("PackRow8/PriceButton"), HintBundleAdReward, log);
            // Each row shows the number of Hints its video really gives.
            SetText(content.Find("PackRow7/Amount"), HintPackAdReward.ToString());
            SetText(content.Find("PackRow8/Amount"), HintBundleAdReward.ToString());
            PrefabUtility.SaveAsPrefabAsset(root, ShellPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        Debug.Log("[IAPShopSetup]\n" + log);
    }

    private static void Bind(Transform buttonTransform, string productId, System.Text.StringBuilder log)
    {
        if (buttonTransform == null)
        {
            log.AppendLine("Button missing for " + productId);
            return;
        }
        GameObject button = buttonTransform.gameObject;
        foreach (PopupUnavailableAction placeholder in button.GetComponents<PopupUnavailableAction>())
            UnityEngine.Object.DestroyImmediate(placeholder, true);
        IAPButton iap = button.GetComponent<IAPButton>() ?? button.AddComponent<IAPButton>();
        TMP_Text label = buttonTransform.Find("Label")?.GetComponent<TMP_Text>();
        var so = new SerializedObject(iap);
        so.FindProperty("productId").stringValue = productId;
        so.FindProperty("priceLabel").objectReferenceValue = label;
        so.ApplyModifiedPropertiesWithoutUndo();
        if (label != null)
            label.text = "..."; // Google Play's price replaces it at runtime; no hardcoded price
        log.AppendLine(buttonTransform.parent.name + "/" + button.name + " -> " + productId);
    }

    private static void SetText(Transform t, string text)
    {
        TMP_Text tmp = t != null ? t.GetComponent<TMP_Text>() : null;
        if (tmp != null)
            tmp.text = text;
    }

    private static void SetSprite(Transform t, Sprite sprite)
    {
        Image image = t != null ? t.GetComponent<Image>() : null;
        if (image != null && sprite != null)
        {
            image.sprite = sprite;
            image.preserveAspect = true;
        }
    }

    private static Sprite LoadSprite(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null && importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}

/// <summary>
/// Stores the app's Google Play licence key (Play Console > Monetize with Play > Monetization setup > Licensing) as
/// Unity IAP's obfuscated GooglePlayTangle class, which the game uses to check Google's signature on every purchase.
/// It is a public key: safe to ship. Never put a service-account key in the game.
/// </summary>
internal sealed class IAPLicenceKeyWindow : EditorWindow
{
    private string key = string.Empty;
    private string status = string.Empty;

    [MenuItem("Tools/Jigsaw/IAP/Set Google Play Licence Key")]
    private static void Open() => GetWindow<IAPLicenceKeyWindow>(true, "Google Play Licence Key").minSize = new Vector2(520, 220);

    private void OnGUI()
    {
        EditorGUILayout.HelpBox("Paste the Base64 licence key from Play Console > Monetize with Play > Monetization setup.", MessageType.Info);
        key = EditorGUILayout.TextArea(key, GUILayout.Height(90));
        if (GUILayout.Button("Save as GooglePlayTangle"))
            status = Generate(key.Trim());
        if (!string.IsNullOrEmpty(status))
            EditorGUILayout.HelpBox(status, MessageType.None);
    }

    internal static string Generate(string licenceKey)
    {
        if (string.IsNullOrEmpty(licenceKey))
            return "No key entered.";
        Type generator = Type.GetType("UnityEditor.Purchasing.ObfuscationGenerator, UnityEditor.Purchasing");
        MethodInfo method = generator?.GetMethod("ObfuscateGoogleSecrets", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        if (method == null)
            return "Unity IAP's obfuscator was not found; use Services > In-App Purchasing > Receipt Validation Obfuscator.";
        string error = method.Invoke(null, new object[] { licenceKey }) as string;
        AssetDatabase.Refresh();
        return string.IsNullOrEmpty(error) ? "Saved. Purchases are now verified with this key." : "Error: " + error;
    }
}
