using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NavesShooter.UI.Menu
{
    // Toque sobre un Graphic sin el aspecto ni la navegación de un Button.
    public class PointerClickRelay : MonoBehaviour, IPointerClickHandler
    {
        public event Action Clicked;

        public void OnPointerClick(PointerEventData eventData) => Clicked?.Invoke();
    }
}
