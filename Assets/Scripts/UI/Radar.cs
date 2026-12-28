using System;
using System.Collections.Generic;
using NavesShooter.Core;
using UnityEngine;
using UnityEngine.UI;

namespace NavesShooter.UI
{
    // Radar circular del HUD con la nave del jugador en el centro. Dibuja los contactos de RadarRegistry: dentro de
    // `range` a escala en su posición real; más lejos, en el borde del círculo en su dirección. Orientado al mundo
    // (norte arriba, el ícono de la nave gira); con `rotateWithShip` el frente de la nave queda arriba y gira el resto.
    // Un barrido gira en sentido horario; los contactos con `sweepFade` se encienden cuando pasa y se apagan hasta
    // `minBlipAlpha` (la posición es siempre la actual, no la del último barrido).
    // El aro exterior se llena con el progreso del nivel, con un cursor en la punta.
    // Va en un RectTransform cuadrado: el círculo se inscribe en él y los marcadores son hijos centrados.
    public class Radar : MonoBehaviour
    {
        [Serializable]
        private struct ContactStyle
        {
            public RadarContactType type;
            public Sprite sprite;
            public Color color;
            [Min(0f)] public float size;
            [Tooltip("Se apaga entre pasadas del barrido.")] public bool sweepFade;
        }

        [SerializeField] private LevelManager levelManager;
        [SerializeField, Tooltip("Centro del radar (la nave del jugador).")] private Transform ship;
        [SerializeField, Min(0.1f), Tooltip("Distancia en unidades de mundo que cubre el radio del radar.")]
        private float range = 40f;
        [SerializeField, Tooltip("Rotar el radar con la nave (su frente arriba) en vez de mantener el norte arriba.")]
        private bool rotateWithShip;

        [Header("Visual")]
        [SerializeField, Tooltip("Ícono de la nave, apuntando hacia arriba en reposo.")] private RectTransform shipIcon;
        [SerializeField, Tooltip("Marcador inactivo que se clona por contacto (hijo centrado del radar).")]
        private Image markerTemplate;
        [SerializeField, Min(0), Tooltip("Marcadores precreados en Awake (nave nodriza + oleada completa), para no instanciar en juego.")]
        private int initialMarkers = 8;
        [SerializeField, Min(0f), Tooltip("Distancia del borde del círculo a la que quedan los contactos fuera de alcance.")]
        private float edgeInset = 12f;
        [SerializeField] private ContactStyle[] styles;

        [Header("Barrido")]
        [SerializeField, Tooltip("Sprite con la línea hacia arriba y la estela a su izquierda.")] private RectTransform sweep;
        [SerializeField, Min(0.1f), Tooltip("Segundos por vuelta.")] private float sweepPeriod = 3f;
        [SerializeField, Range(0f, 1f), Tooltip("Opacidad percibida de un contacto justo antes de que vuelva a pasar el barrido.")]
        private float minBlipAlpha = 0.45f;

        [Header("Progreso")]
        [SerializeField, Tooltip("Aro Filled Radial360: arranca abajo, sentido horario; su rotación fija dónde empieza.")]
        private Image progressRing;
        [SerializeField, Tooltip("Pivote centrado del cursor (0 = donde empieza el aro).")] private RectTransform progressCursor;

        private readonly List<Image> markers = new List<Image>();
        private RectTransform rectTransform;
        private float sweepAngle;
        private float shownProgress = -1f;

        public float Range
        {
            get => range;
            set => range = Mathf.Max(value, 0.1f);
        }

        public bool RotateWithShip
        {
            get => rotateWithShip;
            set => rotateWithShip = value;
        }

        private void Awake()
        {
            rectTransform = (RectTransform)transform;
            if (markerTemplate != null) markerTemplate.gameObject.SetActive(false);
            // Los clones salen inactivos, como el molde.
            for (int i = 0; i < initialMarkers; i++) GetMarker(i);
        }

        private void LateUpdate()
        {
            UpdateProgress();

            // Ángulo horario desde arriba.
            sweepAngle = Mathf.Repeat(sweepAngle + 360f / sweepPeriod * Time.deltaTime, 360f);
            if (sweep != null) sweep.localRotation = Quaternion.Euler(0f, 0f, -sweepAngle);

            if (ship == null) return;

            float heading = ship.eulerAngles.z;
            Quaternion toRadar = Quaternion.Euler(0f, 0f, rotateWithShip ? -heading : 0f);
            if (shipIcon != null) shipIcon.localRotation = Quaternion.Euler(0f, 0f, rotateWithShip ? 0f : heading);

            Rect rect = rectTransform.rect;
            float radius = Mathf.Max(Mathf.Min(rect.width, rect.height) * 0.5f - edgeInset, 0f);
            float scale = radius / range;
            Vector2 origin = ship.position;

            int used = 0;
            IReadOnlyList<RadarRegistry.Contact> contacts = RadarRegistry.Contacts;
            for (int i = 0; i < contacts.Count; i++)
            {
                RadarRegistry.Contact contact = contacts[i];
                if (!contact.IsVisible) continue;
                Image marker = GetMarker(used++);
                if (marker == null) break;

                Vector2 local = (Vector2)(toRadar * (contact.Position - origin)) * scale;
                if (local.sqrMagnitude > radius * radius) local = local.normalized * radius;

                ContactStyle style = StyleFor(contact);
                marker.sprite = style.sprite;
                marker.color = style.color;
                var markerRect = marker.rectTransform;
                var size = new Vector2(style.size, style.size);
                if (markerRect.sizeDelta != size) markerRect.sizeDelta = size;
                markerRect.anchoredPosition = local;
                if (!marker.gameObject.activeSelf) marker.gameObject.SetActive(true);
                marker.canvasRenderer.SetAlpha(style.sweepFade ? BlipAlpha(local) : 1f);
            }

            for (int i = used; i < markers.Count; i++)
                if (markers[i].gameObject.activeSelf) markers[i].gameObject.SetActive(false);
        }

        // 1 cuando el barrido acaba de pasar por el contacto, hasta minBlipAlpha justo antes de que vuelva.
        private float BlipAlpha(Vector2 local)
        {
            float angle = Mathf.Atan2(local.x, local.y) * Mathf.Rad2Deg;
            float remaining = 1f - Mathf.Repeat(sweepAngle - angle, 360f) / 360f;
            float alpha = Mathf.Lerp(minBlipAlpha, 1f, remaining * remaining);
            return QualitySettings.activeColorSpace == ColorSpace.Linear ? Mathf.GammaToLinearSpace(alpha) : alpha;
        }

        private void UpdateProgress()
        {
            if (levelManager == null) return;
            float progress = levelManager.Progress;
            // Menos de un cuarto de grado no se ve: evita reconstruir la malla del aro cada frame.
            if (Mathf.Abs(progress - shownProgress) < 0.0007f) return;
            shownProgress = progress;
            if (progressRing != null) progressRing.fillAmount = progress;
            if (progressCursor != null) progressCursor.localRotation = Quaternion.Euler(0f, 0f, -360f * progress);
        }

        private Image GetMarker(int index)
        {
            if (index < markers.Count) return markers[index];
            if (markerTemplate == null) return null;
            Image marker = Instantiate(markerTemplate, markerTemplate.transform.parent);
            marker.name = $"Marker_{index}";
            markers.Add(marker);
            return marker;
        }

        // Sin estilo definido: el sprite del molde con el color del contacto.
        private ContactStyle StyleFor(RadarRegistry.Contact contact)
        {
            if (styles != null)
                foreach (ContactStyle style in styles)
                    if (style.type == contact.Type) return style;
            return new ContactStyle { type = contact.Type, sprite = markerTemplate.sprite, color = contact.Color, size = 24f };
        }
    }
}
