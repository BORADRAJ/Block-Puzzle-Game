using System.Collections.Generic;
using TMPro;
using UnityEngine;
using DG.Tweening;
namespace JigsawPuzzleGame
{
    public class FeedbackAnimation : MonoBehaviour
    {
        [Header("References")]
        public TextMeshProUGUI textLabel;

        [Header("Text Gradients")]
        public List<VertexGradient> colorGradients = new List<VertexGradient>()
    {
        new VertexGradient(
            new Color32(255,230,120,255),
            new Color32(255,230,120,255),
            new Color32(255,170,60,255),
            new Color32(255,170,60,255)
        ),
        new VertexGradient(
            new Color32(120,230,255,255),
            new Color32(120,230,255,255),
            new Color32(60,150,255,255),
            new Color32(60,150,255,255)
        ),
        new VertexGradient(
            new Color32(255,170,240,255),
            new Color32(255,170,240,255),
            new Color32(200,90,180,255),
            new Color32(200,90,180,255)
        ),
        new VertexGradient(
            new Color32(180,255,160,255),
            new Color32(180,255,160,255),
            new Color32(70,200,120,255),
            new Color32(70,200,120,255)
        )
    };

        public List<string> feedbackWords = new List<string>()
    {
        "Nice!",
        "Great!",
        "Perfect!",
        "Excellent!",
        "Amazing!",
        "Brilliant!",
        "Awesome!"
    };

        [Header("Animation")]
        public float popDuration = 0.15f;
        public float holdDuration = 0.35f;
        public float fadeDuration = 0.25f;

        Sequence currentSequence;

        [ContextMenu("PlayFeedbackAnimation")]
        public void PlayFeedbackAnimation()
        {
            if (feedbackWords.Count == 0 || colorGradients.Count == 0)
                return;

            if (currentSequence != null && currentSequence.IsActive())
                currentSequence.Kill();

            Transform labelTransform = textLabel.transform;

            labelTransform.localScale = Vector3.zero;

            // Random word
            textLabel.text = feedbackWords[Random.Range(0, feedbackWords.Count)];

            // Random gradient
            textLabel.colorGradient = colorGradients[Random.Range(0, colorGradients.Count)];

            // Reset alpha
            Color c = textLabel.color;
            c.a = 0;
            textLabel.color = c;

            currentSequence = DOTween.Sequence();

            // Pop
            currentSequence.Append(labelTransform.DOScale(1f, popDuration).SetEase(Ease.OutBack));

            // Fade in
            currentSequence.Join(textLabel.DOFade(1f, popDuration));

            // Hold
            currentSequence.AppendInterval(holdDuration);

            // Fade out
            currentSequence.Append(textLabel.DOFade(0f, fadeDuration));
        }
    }
}