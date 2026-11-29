using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame.AppUI
{
    /// <summary>On the Home screen's Piggy Bank button: a red "!" badge and a wiggle while the piggy is ready to break.</summary>
    public sealed class PiggyBankHomeBadge : MonoBehaviour
    {
        private RectTransform badge;
        private Tween wiggle, pulse;

        private void OnEnable()
        {
            PiggyBankManager.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            PiggyBankManager.Changed -= Refresh;
            Stop();
        }

        private void Refresh()
        {
            bool full = PiggyBankManager.IsFull;
            if (full && badge == null)
                BuildBadge();
            if (badge != null)
                badge.gameObject.SetActive(full);
            Stop();
            if (!full)
                return;
            RectTransform self = (RectTransform)transform;
            Sequence s = DOTween.Sequence().SetUpdate(true).SetLoops(-1).SetTarget(this);
            s.AppendInterval(1.6f);
            s.Append(self.DOLocalRotate(new Vector3(0, 0, 9f), 0.08f));
            s.Append(self.DOLocalRotate(new Vector3(0, 0, -9f), 0.16f));
            s.Append(self.DOLocalRotate(new Vector3(0, 0, 6f), 0.12f));
            s.Append(self.DOLocalRotate(Vector3.zero, 0.08f));
            wiggle = s;
            pulse = badge.DOScale(1.15f, 0.5f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(true);
        }

        private void Stop()
        {
            wiggle?.Kill();
            pulse?.Kill();
            transform.localRotation = Quaternion.identity;
            if (badge != null)
                badge.localScale = Vector3.one;
        }

        private void BuildBadge()
        {
            Sprite dot = UiKit.Rounded("piggy_badge", 64, 32, new Color32(255, 84, 84, 255), new Color32(214, 30, 40, 255),
                Color.white, 5, true);
            Image image = UiKit.MakeImage("ReadyBadge", transform, dot, Color.white);
            badge = image.rectTransform;
            badge.anchorMin = badge.anchorMax = new Vector2(0.86f, 0.86f);
            badge.sizeDelta = new Vector2(58f, 58f);
            TextMeshProUGUI mark = UiKit.MakeText("Mark", badge, "!", 44f, Color.white, TextAlignmentOptions.Center, false);
            if (UiKit.BoldFont != null)
                mark.font = UiKit.BoldFont;
            UiKit.Stretch(mark.rectTransform);
        }
    }
}
