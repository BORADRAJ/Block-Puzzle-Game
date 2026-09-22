using System.Collections;
using UnityEngine;
using TheVayuputra.Core;
using UnityEngine.UI;
using DG.Tweening;
namespace JigsawPuzzleGame
{
    public class LoadingManager : MonoBehaviour
    {

        [SerializeField] private VayuPopup loadingPanel;
        [SerializeField] private VayuPopup smallLoadingPanel;
        [SerializeField] private Image smallLoadingImage;

        private bool isOpen = false;
        private Coroutine hideRoutine;
        public void Show(bool isInstant = false)
        {
            if (isOpen)
                return;
            isOpen = true;
            if (isInstant)
                loadingPanel.SetToOpen();
            else
                loadingPanel.Open();
        }
        public void Hide(bool isInstant = false)
        {
            if (!isOpen)
                return;
            isOpen = false;
            if (isInstant)
                loadingPanel.SetToClose();
            else
                loadingPanel.Close();
        }

        public void ShowFor(float duration)
        {
            Show();
            if (hideRoutine != null)
                StopCoroutine(hideRoutine);
            hideRoutine = StartCoroutine(HideAfter(duration));
        }

        IEnumerator HideAfter(float t)
        {
            yield return new WaitForSeconds(t);
            Hide();
            hideRoutine = null;
        }



        private Tween rotateTween;
        public void ShowSmall(bool isInstant = false)
        {
            if (smallLoadingPanel.isOpen)
                return;

            if (isInstant)
                smallLoadingPanel.SetToOpen();
            else
                smallLoadingPanel.Open();

            StartRotate();
        }

        public void HideSmall(bool isInstant = false)
        {
            if (!smallLoadingPanel.isOpen)
                return;

            StopRotate();

            if (isInstant)
                smallLoadingPanel.SetToClose();
            else
                smallLoadingPanel.Close();
        }

        private void StartRotate()
        {
            if (rotateTween != null && rotateTween.IsActive())
                return;

            rotateTween = smallLoadingImage.transform
                .DORotate(new Vector3(0, 0, -360), 3f, RotateMode.FastBeyond360)
                .SetEase(Ease.Linear)
                .SetLoops(-1);
        }

        private void StopRotate()
        {
            if (rotateTween != null)
            {
                rotateTween.Kill();
                rotateTween = null;
            }
        }
    }
}