using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame.AppUI
{
    /// <summary>Event Center > Playtime Bonus: today's play time and the coins for each time reached (PlaytimeBonusService).</summary>
    public sealed class PlaytimeBonusPopup : MonoBehaviour
    {
        private const float RowWidth = 890f, RowHeight = 168f, RowStep = 184f, FirstRow = 478f;

        private sealed class Row
        {
            public RectTransform fill;
            public TextMeshProUGUI barLabel, buttonLabel;
            public Button button;
            public CanvasGroup buttonGroup;
        }

        private readonly Row[] rows = new Row[PlaytimeBonusService.Tiers.Length];
        private TextMeshProUGUI playedLabel;
        private float nextRefresh;

        public static void Show(AppPopupHost host)
        {
            if (host == null)
                return;

            if (host.Get(AppPopupId.PlaytimeBonus) == null)
            {
                GameObject go = new GameObject("PlaytimeBonusPopup", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(host.PopupLayer, false);
                go.AddComponent<PlaytimeBonusPopup>().Build(host);
                host.Register(AppPopupId.PlaytimeBonus, go);
            }
            host.Open(AppPopupId.PlaytimeBonus);
        }

        private void OnEnable()
        {
            if (playedLabel != null)
                Refresh();
        }

        private void Update()
        {
            if (playedLabel != null && Time.unscaledTime >= nextRefresh)
                Refresh();
        }

        private void Refresh()
        {
            nextRefresh = Time.unscaledTime + 0.25f;
            float played = PlaytimeBonusService.SecondsToday;
            playedLabel.text = "Played today: " + Clock(played);

            for (int i = 0; i < rows.Length; i++)
            {
                Row row = rows[i];
                float goal = PlaytimeBonusService.Tiers[i].minutes * 60f;
                bool claimed = PlaytimeBonusService.IsClaimed(i), ready = PlaytimeBonusService.CanClaim(i);
                float done = Mathf.Clamp01(played / goal);
                row.fill.anchorMax = new Vector2(Mathf.Lerp(0.09f, 1f, done), 1f);
                row.fill.gameObject.SetActive(done > 0.005f);
                row.barLabel.text = Clock(Mathf.Min(played, goal)) + " / " + Clock(goal);
                row.button.interactable = ready;
                row.buttonGroup.alpha = ready ? 1f : 0.5f;
                row.buttonLabel.text = claimed ? "CLAIMED" : ready ? "CLAIM" : "LOCKED";
            }
        }

        private static string Clock(float secondsValue)
        {
            int s = Mathf.FloorToInt(secondsValue);
            return s >= 3600 ? $"{s / 3600}:{s / 60 % 60:00}:{s % 60:00}" : $"{s / 60:00}:{s % 60:00}";
        }

        // ------------------------------------------------------------------ build

        private void Build(AppPopupHost host)
        {
            RectTransform panel = RuntimePopupKit.BuildFrame(transform, "PLAYTIME BONUS", 1000f, 1190f,
                () => host.Close(AppPopupId.PlaytimeBonus));

            Image watch = UiKit.MakeImage("Stopwatch", panel, UiKit.LoadSprite("UI/GameplayPurple/stopwatch"), Color.white);
            watch.preserveAspect = true;
            RuntimePopupKit.FromTop(watch.rectTransform, 0f, 230f, 170f, 180f);

            for (int i = 0; i < rows.Length; i++)
                rows[i] = BuildRow(panel, i);

            playedLabel = RuntimePopupKit.InkText("Played", panel, string.Empty, 50f, TextAlignmentOptions.Center);
            RuntimePopupKit.FromTop(playedLabel.rectTransform, 0f, 358f, 800f, 60f);

            Refresh();
            RuntimePopupKit.AddEntrance(panel);
        }

        private Row BuildRow(RectTransform panel, int index)
        {
            PlaytimeBonusService.Tier tier = PlaytimeBonusService.Tiers[index];
            Row row = new Row();

            Image card = UiKit.MakeImage("Row" + index, panel, UiKit.Rounded("playtime-row", 128, 44, new Color32(255, 253, 246, 255),
                new Color32(255, 246, 230, 255), new Color32(216, 170, 248, 255), 6, false), Color.white);
            RectTransform r = card.rectTransform;
            RuntimePopupKit.FromTop(r, 0f, FirstRow + index * RowStep, RowWidth, RowHeight);

            TextMeshProUGUI title = RuntimePopupKit.InkText("Title", r, "Play " + tier.minutes + " min", 52f, TextAlignmentOptions.MidlineLeft);
            RuntimePopupKit.FromTop(title.rectTransform, -225f, 54f, 370f, 60f);

            RectTransform bar = UiKit.NewRect("Bar", r);
            RuntimePopupKit.FromTop(bar, -225f, 116f, 370f, 50f);
            RuntimePopupKit.Layer("Track", bar, UiKit.Rounded("playtime-track", 64, 25, new Color32(222, 196, 246, 255),
                new Color32(234, 214, 250, 255), new Color32(148, 84, 214, 255), 4, false), 0f, 0f, 0f, 0f);
            RectTransform area = UiKit.NewRect("Area", bar);
            UiKit.Stretch(area, 5f);
            row.fill = RuntimePopupKit.Layer("Fill", area, UiKit.Rounded("playtime-fill", 64, 20, new Color32(190, 84, 250, 255),
                new Color32(122, 30, 188, 255), new Color32(206, 128, 255, 255), 3, false), 0f, 0f, 0f, 0f).rectTransform;
            row.barLabel = RuntimePopupKit.ButtonLabel(bar, string.Empty, 34f);
            UiKit.Stretch(row.barLabel.rectTransform);

            Image coin = UiKit.MakeImage("Coin", r, UiKit.LoadSprite("UI/Coins/coin"), Color.white);
            coin.preserveAspect = true;
            RuntimePopupKit.FromTop(coin.rectTransform, 20f, 84f, 82f, 82f);
            TextMeshProUGUI amount = RuntimePopupKit.InkText("Amount", r, tier.coins.ToString(), 58f, TextAlignmentOptions.MidlineLeft);
            RuntimePopupKit.FromTop(amount.rectTransform, 125f, 84f, 110f, 70f);

            row.button = RuntimePopupKit.GlossyButton("Claim", r, 305f, 82f, 236f, 108f, "playtime-claim",
                new Color32(132, 214, 48, 255), new Color32(54, 158, 24, 255), new Color32(190, 244, 120, 255),
                new Color32(20, 96, 14, 255), 14f);
            row.buttonGroup = row.button.gameObject.AddComponent<CanvasGroup>();
            row.buttonLabel = RuntimePopupKit.ButtonLabel((RectTransform)row.button.transform, string.Empty, 50f);
            UiKit.Box(row.buttonLabel.rectTransform, 0.07f, 0.14f, 0.93f, 0.96f);
            row.button.onClick.AddListener(() =>
            {
                if (PlaytimeBonusService.TryClaim(index, (RectTransform)row.button.transform))
                    Refresh();
            });
            return row;
        }
    }
}
