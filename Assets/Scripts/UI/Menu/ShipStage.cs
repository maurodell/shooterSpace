using System;
using NavesShooter.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NavesShooter.UI.Menu
{
    // Naves holograma sobre sus proyectores (js/ship-view.js). Va en la zona táctil de la UI; las naves se crean en
    // runtime bajo `stage` (layer MenuShip) y las ve `shipCamera`, que dibuja en una RenderTexture del tamaño en
    // píxeles de `screen`. Deslizar o tocar un costado cambia de nave.
    public class ShipStage : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private MenuCatalog catalog;
        [SerializeField] private Camera shipCamera;
        [SerializeField] private Transform stage;
        [SerializeField] private RawImage screen;
        [SerializeField] private GameObject projectorPrefab;

        private const float ModelScale = 0.2313f;
        private const float ShipHeight = 1.55f * ModelScale;
        private const float Spacing = 4.3f;
        private const float Depth = 1.6f;    // cuánto se alejan las de los costados
        private const float Step = 420f;     // arrastre, en unidades del canvas, para pasar de nave
        private const float Yaw = 217f;
        private const float SpinSpeed = 26f; // grados por segundo
        private const float TapDistance = 12f;

        private static readonly int DimId = Shader.PropertyToID("_Dim");
        private static readonly int RevealId = Shader.PropertyToID("_Reveal");
        private static readonly int FlashId = Shader.PropertyToID("_Flash");
        private static readonly int LevelId = Shader.PropertyToID("_Level");
        private static readonly int TintId = Shader.PropertyToID("_Tint");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private static readonly Color Green = new Color32(0x39, 0xFF, 0x88, 0xFF);
        private static readonly Color Steel = new Color32(0x70, 0x92, 0xB2, 0xFF);

        private enum Part { Hologram, Light, Ring, Solid }

        private struct Piece
        {
            public Renderer renderer;
            public Part part;
            public bool ofShip;
            public Color color;
        }

        private class Slot
        {
            public Transform root;
            public Transform turn;
            public Piece[] pieces;
        }

        private Slot[] slots;
        private MaterialPropertyBlock block;
        private RenderTexture texture;
        private Canvas canvas;
        private float position;
        private float spin;
        private float flash;
        private float elapsed = -1000f; // hasta que el HUB arranca no se ven
        private bool dragging;
        private float from, travel, velocity, lastTime;

        public int Index { get; private set; }
        public event Action<int> Changed;

        public void Init(int index)
        {
            canvas = GetComponentInParent<Canvas>().rootCanvas;
            block = new MaterialPropertyBlock();
            Index = index;
            position = index;
            int layer = stage.gameObject.layer;
            slots = new Slot[catalog.ships.Length];
            for (int i = 0; i < slots.Length; i++)
            {
                var slot = new Slot { root = new GameObject(catalog.ships[i].id).transform };
                slot.root.SetParent(stage, false);
                slot.turn = new GameObject("Turn").transform;
                slot.turn.SetParent(slot.root, false);

                Transform projector = Instantiate(projectorPrefab, slot.turn).transform;
                projector.localScale *= ModelScale;
                GameObject prefab = catalog.ships[i].menuPrefab;
                Transform ship = null;
                if (prefab != null)
                {
                    ship = Instantiate(prefab, slot.turn).transform;
                    ship.localScale *= ModelScale;
                    ship.localPosition = new Vector3(0f, ShipHeight, 0f);
                }

                foreach (Transform child in slot.root.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = layer;
                slot.root.gameObject.layer = layer;

                Renderer[] renderers = slot.root.GetComponentsInChildren<Renderer>(true);
                slot.pieces = new Piece[renderers.Length];
                for (int r = 0; r < renderers.Length; r++)
                {
                    Material material = renderers[r].sharedMaterial;
                    Part part = material.HasProperty(RevealId) ? Part.Hologram
                        : !material.HasProperty(LevelId) ? Part.Solid
                        : renderers[r].name.StartsWith("Anillo") ? Part.Ring : Part.Light;
                    slot.pieces[r] = new Piece
                    {
                        renderer = renderers[r],
                        part = part,
                        ofShip = ship != null && renderers[r].transform.IsChildOf(ship),
                        color = part == Part.Ring ? material.GetColor(ColorId) : Color.white,
                    };
                }
                slots[i] = slot;
            }
        }

        // Entrada: se encienden los proyectores y después se materializan las naves.
        public void Open(float delay) => elapsed = -delay;

        public void Flash() => flash = 1f;

        private void OnDestroy() => Release();

        private void Release()
        {
            if (texture == null) return;
            // Al descargar la escena la cámara puede haberse destruido antes.
            if (shipCamera != null) shipCamera.targetTexture = null;
            texture.Release();
            Destroy(texture);
            texture = null;
        }

        private void FitTexture()
        {
            Rect rect = screen.rectTransform.rect;
            int width = Mathf.Max(16, Mathf.RoundToInt(rect.width * canvas.scaleFactor));
            int height = Mathf.Max(16, Mathf.RoundToInt(rect.height * canvas.scaleFactor));
            if (texture != null && texture.width == width && texture.height == height) return;
            Release();
            texture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            shipCamera.targetTexture = texture;
            screen.texture = texture;
        }

        private void Update()
        {
            if (slots == null) return;
            FitTexture();
            // Con un pop-up abierto queda la última imagen.
            bool covered = HoloPopup.AnyOpen;
            shipCamera.enabled = !covered;
            float dt = UiMotion.DeltaTime;
            elapsed += dt;
            if (covered) return;

            screen.enabled = elapsed > 0f;
            if (!dragging) position += (Index - position) * (1f - Mathf.Exp(-9f * dt));
            spin = Mathf.Repeat(spin + dt * SpinSpeed, 360f);
            flash = Mathf.Max(0f, flash - dt * 1.2f);

            for (int i = 0; i < slots.Length; i++)
            {
                float d = i - position, far = Mathf.Min(1f, Mathf.Abs(d));
                Slot slot = slots[i];
                slot.root.localPosition = new Vector3(d * Spacing, 0f, far * Depth);
                slot.turn.localEulerAngles = new Vector3(0f, Yaw + spin, 0f);
                float wait = Mathf.Abs(i - Index) * 0.15f;
                float power = UiMotion.Progress(elapsed, 0.9f + wait, 0.4f);
                float reveal = UiMotion.Progress(elapsed, 1.2f + wait, 0.9f);
                Paint(slot, 1f - 0.68f * far, far, power, reveal, i == Index ? flash : 0f);
            }
        }

        private void Paint(Slot slot, float light, float far, float power, float reveal, float spark)
        {
            foreach (Piece piece in slot.pieces)
            {
                piece.renderer.enabled = power > 0f && (!piece.ofShip || reveal > 0f);
                block.Clear();
                switch (piece.part)
                {
                    case Part.Hologram:
                        block.SetFloat(DimId, light);
                        block.SetFloat(RevealId, reveal);
                        block.SetFloat(FlashId, spark);
                        break;
                    case Part.Light:
                        block.SetFloat(DimId, light);
                        block.SetFloat(LevelId, power);
                        break;
                    case Part.Ring:
                        block.SetFloat(DimId, light);
                        block.SetFloat(LevelId, power);
                        Color color = Color.Lerp(piece.color, Steel, Mathf.InverseLerp(0.3f, 0.7f, far));
                        block.SetColor(ColorId, Color.Lerp(color, Green, spark));
                        break;
                    default:
                        float k = light * power;
                        block.SetColor(TintId, new Color(k, k, k, 1f));
                        break;
                }
                piece.renderer.SetPropertyBlock(block);
            }
        }

        private void Go(int index)
        {
            index = Mathf.Clamp(index, 0, slots.Length - 1);
            if (index == Index) return;
            Index = index;
            flash = 0f;
            Changed?.Invoke(index);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            dragging = true;
            from = position;
            travel = velocity = 0f;
            lastTime = Time.unscaledTime;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (slots == null) return;
            float delta = eventData.delta.x / canvas.scaleFactor;
            float dt = Time.unscaledTime - lastTime;
            if (dt > 0f)
            {
                velocity = velocity * 0.6f + delta / dt * 0.4f;
                lastTime = Time.unscaledTime;
            }
            travel += delta;
            float p = from - travel / Step, max = slots.Length - 1;
            position = p < 0f ? p * 0.3f : p > max ? max + (p - max) * 0.3f : p;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            dragging = false;
            if (slots == null) return;
            float moved = (eventData.position.x - eventData.pressPosition.x) / canvas.scaleFactor;
            if (Mathf.Abs(moved) < TapDistance)
            {
                var zone = (RectTransform)transform;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(zone, eventData.position, eventData.pressEventCamera, out Vector2 local);
                float side = Mathf.InverseLerp(zone.rect.xMin, zone.rect.xMax, local.x);
                if (side < 0.25f) Go(Index - 1);
                else if (side > 0.75f) Go(Index + 1);
                return;
            }
            float speed = Time.unscaledTime - lastTime > 0.08f ? 0f : Mathf.Abs(velocity);
            if (Mathf.Abs(moved) > Step * 0.35f || speed > 500f) Go(Index + (moved < 0f ? 1 : -1));
        }
    }
}
