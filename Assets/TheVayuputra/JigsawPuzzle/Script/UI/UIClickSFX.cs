using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace JigsawPuzzleGame
{
    public class UIClickSFX : MonoBehaviour, IPointerClickHandler
    {
        public void OnPointerClick(PointerEventData pointerEventData)
        {
            SoundManager.Instance.PlayUIClickSFX();
        }
    }
}