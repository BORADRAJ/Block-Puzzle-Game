using System;
using System.Threading.Tasks;
using DG.Tweening;
using JigsawPuzzleGame.Cloud;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame.AppUI
{
    /// <summary>
    /// What the player sees of the account and cloud saving in Settings.
    ///
    /// The first button signs in with Google; once signed in it turns into a green-ticked "SIGNED IN" badge with the
    /// player's public number and cannot be pressed again. Sync Data stays available: it shows "Syncing Data..." with a
    /// turning icon, refuses a second tap meanwhile, then confirms. The account page (tap the avatar) shows the same
    /// status, the name, the last sync and a small sign-out link.
    /// </summary>
    public sealed class SyncStatusUI : MonoBehaviour
    {
        private enum Work { None, SigningIn, Syncing, SigningOut }

        private static readonly Color32 Green = new Color32(64, 186, 40, 255);
        private static readonly Color32 Ink = new Color32(62, 14, 85, 255);

        private TextMeshProUGUI signInLabel, syncLabel, accountTitle, nameText, statusText, idText, syncText, buttonText, signOutText;
        private Button signInButton;
        private GameObject signInGlyph, signInBadge, accountBadge, plateBadge;
        private RectTransform syncGlyph;
        private Image accountButton;
        private Action<string> toast;
        private Work current;
        private float confirmUntil;
        private float nextRefresh;
        private Tween spin;

        public void Build(TextMeshProUGUI save, TextMeshProUGUI sync, RectTransform accountPanel, TextMeshProUGUI title,
            Action<string> showToast)
        {
            signInLabel = save;
            syncLabel = sync;
            accountTitle = title;
            toast = showToast;

            Transform signIn = save.transform.parent;
            signInButton = signIn.GetComponent<Button>();
            signInGlyph = signIn.Find("Glyph").gameObject;
            RectTransform glyphRect = (RectTransform)signInGlyph.transform;
            signInBadge = VerifiedBadge(signIn, glyphRect.sizeDelta.x * 0.9f).gameObject;
            RectTransform badgeRect = (RectTransform)signInBadge.transform;
            badgeRect.anchorMin = badgeRect.anchorMax = glyphRect.anchorMin;
            badgeRect.anchoredPosition = glyphRect.anchoredPosition;
            signInLabel.richText = true;
            signInLabel.lineSpacing = -30f; // two short lines fit the button at a readable size
            syncGlyph = (RectTransform)sync.transform.parent.Find("Glyph");

            BuildAccount(accountPanel);
            DataSynchronizationManager.StatusChanged += Refresh;
            AuthenticationManager.Changed += Refresh;
            Refresh();
        }

        private void OnDestroy()
        {
            DataSynchronizationManager.StatusChanged -= Refresh;
            AuthenticationManager.Changed -= Refresh;
            spin?.Kill();
        }

        private void Update()
        {
            if (Time.unscaledTime < nextRefresh)
                return;
            nextRefresh = Time.unscaledTime + 1f;
            Refresh();
        }

        // ---------------------------------------------------------------- actions

        /// <summary>First button: a one-time sign-in that links this game to the Google account.</summary>
        public void Save()
        {
            if (AuthenticationManager.IsSignedIn)
                return; // already linked: the badge is not a button any more
            Run(Work.SigningIn, DataSynchronizationManager.SaveProgress, "cloud_saved", "cloud_save_failed");
        }

        /// <summary>Sync Data: brings cloud and this device together. Signs in first only if nobody is signed in.</summary>
        public void Sync() => Run(Work.Syncing, DataSynchronizationManager.SyncData, "data_synced", "cloud_sync_failed");

        private async void Run(Work work, Func<Task<SyncStatus>> task, string success, string failure)
        {
            if (current != Work.None)
                return; // one request at a time
            current = work;
            Refresh();
            SyncStatus result = SyncStatus.Failed;
            try { result = await task(); }
            catch (Exception e) { Debug.LogException(e); }
            if (this == null)
                return;
            current = Work.None;
            Refresh();
            string message = LanguageManager.T(MessageFor(result, success, failure));
            // A refused sign-in shows the reason Google or Firebase gave, so set-up problems can be told apart.
            string reason = AuthenticationManager.LastSignInError;
            if (result == SyncStatus.Failed && !AuthenticationManager.IsSignedIn && reason.Length > 0)
                message += "\n<size=70%>" + (reason.Length > 90 ? reason.Substring(0, 90) + "..." : reason) + "</size>";
            toast(message);
        }

        private static string MessageFor(SyncStatus result, string success, string failure)
        {
            switch (result)
            {
                case SyncStatus.Saved:
                case SyncStatus.Synced: return success;
                case SyncStatus.Offline: return "cloud_offline";
                case SyncStatus.Cancelled: return "cloud_cancelled";
                case SyncStatus.NotConfigured: return "cloud_unavailable";
                case SyncStatus.UpdateNeeded: return "cloud_update";
                default: return failure;
            }
        }

        private void OnAccountButton()
        {
            if (current == Work.None && !AuthenticationManager.IsSignedIn)
                Save();
        }

        private async void OnSignOut()
        {
            if (current != Work.None || !AuthenticationManager.IsSignedIn)
                return;
            if (Time.unscaledTime > confirmUntil)
            {
                confirmUntil = Time.unscaledTime + 4f;
                Refresh();
                return;
            }

            confirmUntil = 0f;
            current = Work.SigningOut;
            Refresh();
            bool done = false;
            try { done = await DataSynchronizationManager.SignOut(); }
            catch (Exception e) { Debug.LogException(e); }
            if (this == null)
                return;
            current = Work.None;
            Refresh();
            if (!done)
                toast(LanguageManager.T(MessageFor(DataSynchronizationManager.Status, "cloud_save_failed", "cloud_save_failed")));
        }

        // ---------------------------------------------------------------- display

        public void Refresh()
        {
            if (signInLabel == null)
                return;
            bool signedIn = AuthenticationManager.IsSignedIn;
            long id = DataSynchronizationManager.PlayerId;
            string idLine = LanguageManager.T("player_id") + ": " + (id > 0 ? "#" + id : "...");

            // First button: sign in, or the green-ticked badge.
            signInButton.interactable = !signedIn && current == Work.None;
            signInGlyph.SetActive(!signedIn);
            signInBadge.SetActive(signedIn);
            signInLabel.text = current == Work.SigningIn ? LanguageManager.T("cloud_signing_in")
                : !signedIn ? LanguageManager.T("sign_in")
                : LanguageManager.T("signed_in") + "\n<size=85%>ID " + (id > 0 ? "#" + id : "...") + "</size>";

            // Sync Data: busy state with a turning icon.
            bool syncing = current == Work.Syncing;
            syncLabel.text = LanguageManager.T(syncing ? "syncing_data" : "sync_data");
            SetSpinning(syncing);

            // Account page.
            bool confirming = signedIn && Time.unscaledTime <= confirmUntil;
            accountTitle.text = LanguageManager.T("account");
            nameText.text = !signedIn ? LanguageManager.T("guest")
                : AuthenticationManager.DisplayName.Length > 0 ? AuthenticationManager.DisplayName : LanguageManager.T("player");
            accountBadge.SetActive(signedIn);
            statusText.text = LanguageManager.T(!signedIn ? "guest_info" : confirming ? "sign_out_info" : StatusKey());
            idText.gameObject.SetActive(signedIn);
            idText.text = idLine;
            syncText.gameObject.SetActive(signedIn);
            syncText.text = LanguageManager.T("last_sync") + ": " + LastSync();
            signOutText.gameObject.SetActive(signedIn);
            signOutText.text = LanguageManager.T(current == Work.SigningOut ? "cloud_saving" : confirming ? "sign_out_confirm" : "sign_out");

            // Big account button: sign in, or a green "SIGNED IN" plate that is not a button.
            accountButton.sprite = UiKit.LoadSprite("UI/Settings2Purple/btn_green");
            accountButton.raycastTarget = !signedIn;
            accountButton.color = current == Work.None || signedIn ? Color.white : new Color(0.75f, 0.75f, 0.75f, 1f);
            plateBadge.SetActive(signedIn);
            buttonText.rectTransform.anchorMin = new Vector2(signedIn ? 0.2f : 0.07f, 0.16f);
            buttonText.text = signedIn ? LanguageManager.T("signed_in")
                : LanguageManager.T(current == Work.SigningIn ? "cloud_signing_in" : "sign_in_google");
        }

        private void SetSpinning(bool on)
        {
            if (syncGlyph == null)
                return;
            if (on && spin == null)
            {
                spin = syncGlyph.DOLocalRotate(new Vector3(0f, 0f, -360f), 1f, RotateMode.FastBeyond360)
                    .SetEase(Ease.Linear).SetLoops(-1).SetUpdate(true).SetLink(syncGlyph.gameObject);
            }
            else if (!on && spin != null)
            {
                spin.Kill();
                spin = null;
                syncGlyph.localRotation = Quaternion.identity;
            }
        }

        private static string StatusKey()
        {
            switch (DataSynchronizationManager.Status)
            {
                case SyncStatus.Saving: return "cloud_saving";
                case SyncStatus.Syncing: return "syncing_data";
                case SyncStatus.Offline: return "cloud_offline";
                case SyncStatus.Failed: return "cloud_sync_failed";
                case SyncStatus.UpdateNeeded: return "cloud_update";
                case SyncStatus.NotConfigured: return "cloud_unavailable";
                default: return DataSynchronizationManager.LastSyncUtc > 0 ? "data_synced" : "syncing_data";
            }
        }

        private static string LastSync()
        {
            long at = DataSynchronizationManager.LastSyncUtc;
            return at <= 0 ? LanguageManager.T("never") : DateTimeOffset.FromUnixTimeSeconds(at).LocalDateTime.ToString("g");
        }

        // ---------------------------------------------------------------- build

        private void BuildAccount(RectTransform panel)
        {
            // A short version of the settings card, with the same art.
            panel.offsetMin = new Vector2(0f, 330f);
            panel.offsetMax = new Vector2(0f, -330f);

            Image avatar = UiKit.MakeImage("Avatar", panel, UiKit.LoadSprite("UI/Settings2Purple/avatar_chef"), Color.white);
            avatar.preserveAspect = true;
            Place(avatar.rectTransform, -232f, 180f, 180f);
            Image frame = UiKit.MakeImage("AvatarFrame", panel, UiKit.LoadSprite("UI/Settings2Purple/avatar_frame"), Color.white);
            frame.preserveAspect = true;
            Place(frame.rectTransform, -232f, 220f, 225f);
            accountBadge = VerifiedBadge(frame.rectTransform, 74f).gameObject;
            UiKit.Place((RectTransform)accountBadge.transform, new Vector2(0.88f, 0.12f), Vector2.zero, new Vector2(74f, 74f));

            nameText = Text(panel, "Name", -385f, 760f, 72f, 62f);
            statusText = Text(panel, "Status", -445f, 760f, 52f, 38f);
            idText = Text(panel, "PlayerId", -505f, 760f, 64f, 54f);
            idText.color = new Color32(46, 140, 30, 255);
            syncText = Text(panel, "LastSync", -560f, 760f, 46f, 34f);

            accountButton = UiKit.MakeImage("AccountButton", panel, UiKit.LoadSprite("UI/Settings2Purple/btn_green"), Color.white, true);
            accountButton.preserveAspect = false;
            accountButton.pixelsPerUnitMultiplier = 1.03f;
            Place(accountButton.rectTransform, -665f, 600f, 124f);
            buttonText = Text(accountButton.rectTransform, "Label", 0f, 0f, 0f, 56f);
            buttonText.color = Color.white;
            buttonText.outlineWidth = 0.26f;
            buttonText.outlineColor = new Color32(30, 90, 12, 230);
            UiKit.Box(buttonText.rectTransform, 0.07f, 0.16f, 0.93f, 0.9f);
            accountButton.gameObject.AddComponent<Button>().onClick.AddListener(OnAccountButton);
            plateBadge = VerifiedBadge(accountButton.rectTransform, 84f).gameObject;
            UiKit.Place((RectTransform)plateBadge.transform, new Vector2(0.13f, 0.55f), Vector2.zero, new Vector2(84f, 84f));

            signOutText = Text(panel, "SignOut", -760f, 420f, 52f, 36f);
            signOutText.fontStyle |= FontStyles.Underline;
            signOutText.raycastTarget = true;
            signOutText.gameObject.AddComponent<Button>().onClick.AddListener(OnSignOut);
        }

        /// <summary>Green round badge with a white tick, drawn in code in the game's glossy style.</summary>
        private static RectTransform VerifiedBadge(Transform parent, float size)
        {
            Image disc = UiKit.MakeImage("Verified", parent, UiKit.Rounded("verified_disc", 64, 32, new Color32(118, 222, 72, 255),
                new Color32(46, 160, 30, 255), Color.white, 4, true), Color.white);
            disc.raycastTarget = false;
            RectTransform r = disc.rectTransform;
            r.sizeDelta = new Vector2(size, size);
            Sprite bar = UiKit.Rounded("verified_bar", 16, 8, Color.white, Color.white, Color.white, 0, false);
            // Short and long stroke of the tick, meeting at the bottom.
            Image a = UiKit.MakeImage("Short", r, bar, Color.white);
            a.raycastTarget = false;
            UiKit.Place(a.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-size * 0.13f, -size * 0.05f), new Vector2(size * 0.13f, size * 0.36f));
            a.rectTransform.localEulerAngles = new Vector3(0f, 0f, 45f);
            Image b = UiKit.MakeImage("Long", r, bar, Color.white);
            b.raycastTarget = false;
            UiKit.Place(b.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(size * 0.08f, size * 0.03f), new Vector2(size * 0.13f, size * 0.58f));
            b.rectTransform.localEulerAngles = new Vector3(0f, 0f, -38f);
            return r;
        }

        private static void Place(RectTransform r, float y, float width, float height) =>
            UiKit.Place(r, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(width, height));

        private static TextMeshProUGUI Text(RectTransform parent, string name, float y, float width, float height, float size)
        {
            TextMeshProUGUI t = UiKit.MakeText(name, parent, string.Empty, size, Ink, TextAlignmentOptions.Center, false);
            if (UiKit.BoldFont != null)
            {
                t.font = UiKit.BoldFont;
                t.fontStyle = FontStyles.Normal;
            }
            t.enableAutoSizing = true;
            t.fontSizeMin = 22f;
            t.fontSizeMax = size;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            Place(t.rectTransform, y, width, height);
            return t;
        }
    }
}
