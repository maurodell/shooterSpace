using System;
using UnityEngine;

namespace NavesShooter.UI.Menu
{
    // Carga y salida del menú: los HUB se abren en cascada sobre la imagen de carga, que después se funde con la del
    // menú. Al salir se cierran en cascada y la pantalla se va a negro. Tiempos de js/app.js y js/launch.js.
    public class MenuIntro : MonoBehaviour
    {
        [SerializeField, Tooltip("De arriba hacia abajo.")] private HubPanel[] hubs;
        [SerializeField] private CanvasGroup loadingBackground;
        [SerializeField, Tooltip("Negro a pantalla completa, delante de todo.")] private CanvasGroup blackout;

        private const float StartDelay = 0.4f;
        private const float Stagger = 0.35f;
        private const float LoadedAt = 3.2f;
        private const float CrossFade = 1f;
        private const float CloseStagger = 0.14f;
        private const float CloseAt = 1f; // antes aceleran los aros de START
        private const float BlackAt = 1.9f;
        private const float BlackFade = 0.3f;

        private float time;
        private Action onClosed;

        public bool Launching => onClosed != null;

        private void Start()
        {
            loadingBackground.alpha = 1f;
            blackout.alpha = 0f;
            blackout.blocksRaycasts = false;
            for (int i = 0; i < hubs.Length; i++) hubs[i].Open(StartDelay + i * Stagger);
        }

        public void Launch(Action closed)
        {
            if (Launching) return;
            onClosed = closed;
            time = 0f;
            blackout.blocksRaycasts = true;
            loadingBackground.alpha = 0f;
            for (int i = 0; i < hubs.Length; i++) hubs[i].Close(CloseAt + i * CloseStagger);
            enabled = true;
        }

        private void Update()
        {
            time += UiMotion.DeltaTime;
            if (!Launching)
            {
                float p = UiMotion.Progress(time, LoadedAt, CrossFade);
                loadingBackground.alpha = 1f - UiMotion.EaseInOut(p);
                if (p >= 1f) enabled = false;
                return;
            }

            blackout.alpha = UiMotion.Progress(time, BlackAt, BlackFade);
            if (time < BlackAt + BlackFade) return;
            enabled = false;
            onClosed();
        }
    }
}
