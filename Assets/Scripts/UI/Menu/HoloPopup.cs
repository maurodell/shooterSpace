using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace NavesShooter.UI.Menu
{
    // Pop-up común a los paneles del menú: oscurece el fondo, traza una línea en el centro que se abre a lo alto y
    // enciende el contenido. Se cierra tocando afuera (Dismiss) o con atrás/Escape. Uno a la vez.
    // Tiempos de las transiciones .pop y .pop.open de css/ui.css.
    public class HoloPopup : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private RectTransform box;
        [SerializeField] private RectMask2D clip;
        [SerializeField] private CanvasGroup body;
        [SerializeField] private RectTransform lineTop;
        [SerializeField] private RectTransform lineBottom;
        [SerializeField] private CanvasGroup lineTopGroup;
        [SerializeField] private CanvasGroup lineBottomGroup;
        [SerializeField] private PointerClickRelay dismiss;

        private const float OpenTime = 1.25f;
        private const float CloseTime = 0.85f;
        // Lo que el recorte deja ver fuera de la caja con el panel abierto (adornos del marco).
        private const float SideBleed = 30f;
        private const float TopBleed = 90f;
        private const float BottomBleed = 10f;

        private static HoloPopup current;

        private float time;
        private bool open;
        // Valores al empezar la animación en curso: cerrar a mitad de la apertura sigue desde ahí.
        private float fromOverlay, fromOpening, fromWidth, fromBody, fromLine;
        private float overlay, opening, lineWidth, bodyAlpha, lineAlpha = 1f;

        public static bool AnyOpen => current != null;

        // Devuelve true si atrás ya quedó resuelto (p. ej. volver a la vista anterior del panel).
        public Func<bool> Back;

        private void Awake() => dismiss.Clicked += Close;

        private void OnDestroy()
        {
            if (current == this) current = null;
        }

        public void Open()
        {
            if (current != null) return;
            current = this;
            overlay = opening = lineWidth = bodyAlpha = 0f;
            lineAlpha = 1f;
            gameObject.SetActive(true);
            EventSystem.current?.SetSelectedGameObject(null);
            Begin(true);
        }

        public void Close()
        {
            if (current != this || !open) return;
            Begin(false);
        }

        private void Begin(bool opens)
        {
            open = opens;
            time = 0f;
            fromOverlay = overlay;
            fromOpening = opening;
            fromWidth = lineWidth;
            fromBody = bodyAlpha;
            fromLine = lineAlpha;
            group.interactable = opens;
            Apply();
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (open && keyboard != null && keyboard.escapeKey.wasPressedThisFrame && !(Back != null && Back()))
                Close();

            float duration = open ? OpenTime : CloseTime;
            if (time >= duration) return;
            time = Mathf.Min(time + UiMotion.DeltaTime, duration);

            if (open)
            {
                overlay = Mathf.Lerp(fromOverlay, 1f, UiMotion.Ease(UiMotion.Progress(time, 0f, 0.25f)));
                lineWidth = Mathf.Lerp(fromWidth, 1f, UiMotion.EaseOut(UiMotion.Progress(time, 0.1f, 0.3f)));
                opening = Mathf.Lerp(fromOpening, 1f, UiMotion.Snap(UiMotion.Progress(time, 0.45f, 0.45f)));
                lineAlpha = Mathf.Lerp(fromLine, 0f, UiMotion.Ease(UiMotion.Progress(time, 0.85f, 0.3f)));
                bodyAlpha = UiMotion.Flicker(UiMotion.Progress(time, 0.8f, 0.45f));
            }
            else
            {
                bodyAlpha = Mathf.Lerp(fromBody, 0f, UiMotion.Ease(UiMotion.Progress(time, 0f, 0.12f)));
                lineAlpha = Mathf.Lerp(fromLine, 1f, UiMotion.Ease(UiMotion.Progress(time, 0f, 0.12f)));
                opening = Mathf.Lerp(fromOpening, 0f, UiMotion.EaseIn(UiMotion.Progress(time, 0.12f, 0.35f)));
                lineWidth = Mathf.Lerp(fromWidth, 0f, UiMotion.EaseIn(UiMotion.Progress(time, 0.5f, 0.25f)));
                overlay = Mathf.Lerp(fromOverlay, 0f, UiMotion.Ease(UiMotion.Progress(time, 0.6f, 0.25f)));
            }
            Apply();

            if (open || time < CloseTime) return;
            current = null;
            gameObject.SetActive(false);
        }

        private void Apply()
        {
            group.alpha = overlay;
            body.alpha = UiMotion.Light(bodyAlpha);

            float half = box.rect.height * 0.5f;
            clip.padding = new Vector4(-SideBleed, Mathf.Lerp(half, -BottomBleed, opening), -SideBleed, Mathf.Lerp(half, -TopBleed, opening));

            SetLine(lineTop, lineTopGroup, 0.5f + 0.5f * opening);
            SetLine(lineBottom, lineBottomGroup, 0.5f - 0.5f * opening);
        }

        private void SetLine(RectTransform line, CanvasGroup lineGroup, float height)
        {
            line.anchorMin = new Vector2(0f, height);
            line.anchorMax = new Vector2(1f, height);
            line.localScale = new Vector3(lineWidth, 1f, 1f);
            lineGroup.alpha = lineAlpha;
        }
    }
}
