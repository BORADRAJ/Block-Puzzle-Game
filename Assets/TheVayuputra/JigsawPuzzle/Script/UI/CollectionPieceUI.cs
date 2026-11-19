using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

namespace JigsawPuzzleGame
{
    public class CollectionPieceUI : MonoBehaviour
    {
        public enum CollectionState
        {
            Running,
            Completed,
            Locked
        }

        [SerializeField] private RawImage revealedImage;
        [SerializeField] private GameObject maskObject;
        [SerializeField] private GameObject lockOverlay;
        [SerializeField] private GameObject runningHighlight;
        [SerializeField] private Button playButton;

        private int collectionNo;

        public int GetCollectionNo() => collectionNo;

        public void Setup(int collectionNo, Texture texture)
        {
            this.collectionNo = collectionNo;
            if (revealedImage != null)
                revealedImage.texture = texture;

            if (playButton != null)
            {
                playButton.onClick.RemoveAllListeners();
                playButton.onClick.AddListener(OnClickPlay);
            }
        }

        void OnClickPlay()
        {
            GameManager.Instance?.ReportEvent(
                "CLICK_COLLECTION_PLAY",
                new Dictionary<string, string>
                {
                    { "CollectionNo", $"{collectionNo}" },
                    { "CurrentLevel", $"{GameData.CurrentLevel}" }
                });
            CollectionPanelManager.Instance.CloseCollectionPopup();
            ScenceHandler.Instance.LoadScene(SceneName.GamePlay);
        }   
        public CollectionState s;
        public void SetState(CollectionState state)
        {
            s=state;
            switch (state)
            {
                case CollectionState.Running:
                    if (maskObject != null) maskObject.SetActive(true);
                    if (lockOverlay != null) lockOverlay.SetActive(false);
                    if (runningHighlight != null) runningHighlight.SetActive(true);
                    if (playButton != null) playButton.interactable = true;
                    break;

                case CollectionState.Completed:
                    if (maskObject != null) maskObject.SetActive(true);
                    if (lockOverlay != null) lockOverlay.SetActive(false);
                    if (runningHighlight != null) runningHighlight.SetActive(false);
                    if (playButton != null) playButton.interactable = false;
                    break;

                case CollectionState.Locked:
                    if (maskObject != null) maskObject.SetActive(false);
                    if (lockOverlay != null) lockOverlay.SetActive(true);
                    if (runningHighlight != null) runningHighlight.SetActive(false);
                    if (playButton != null) playButton.interactable = false;
                    break;
            }
        }
    }
}
