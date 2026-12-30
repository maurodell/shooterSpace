using UnityEngine;

namespace NavesShooter.UI
{
    // Fundido desde negro al entrar a una escena: baja el alfa del CanvasGroup y se desactiva.
    [RequireComponent(typeof(CanvasGroup))]
    public class ScreenFade : MonoBehaviour
    {
        [SerializeField, Min(0.01f)] private float duration = 0.35f;

        private CanvasGroup group;

        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            group.alpha = 1f;
            group.blocksRaycasts = false;
        }

        private void Update()
        {
            // El primer frame después de cargar la escena es largo: con tope, para que no se saltee el fundido.
            group.alpha -= Mathf.Min(Time.unscaledDeltaTime, 0.05f) / duration;
            if (group.alpha <= 0f) gameObject.SetActive(false);
        }
    }
}
