using NavesShooter.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NavesShooter.UI.Menu
{
    // HUB 2: carrusel de tecnologías, saldo de minerales y la nave que se está viendo, con sus barras. Los minerales
    // son compartidos; las mejoras, de cada nave. Una nave sin modelo se puede mirar, pero no elegir ni mejorar.
    public class BaseHub : MonoBehaviour
    {
        [SerializeField] private MenuCatalog catalog;
        [SerializeField] private HubPanel hub;
        [SerializeField] private ShipStage stage;
        [SerializeField] private BuyPanel buyPanel;
        [SerializeField] private TechCarousel carousel;
        [SerializeField, Tooltip("Una por mejora del catálogo, en el mismo orden.")] private TechCard[] cards;
        [SerializeField] private TMP_Text message;
        [SerializeField] private CrystalLabel balance;
        [SerializeField] private PointerClickRelay balanceTap;
        [SerializeField] private TMP_Text shipName;
        [SerializeField] private TMP_Text shipUpgrades;
        [SerializeField, Tooltip("Velocidad, resistencia, ataque.")] private RectTransform[] topBars;
        [SerializeField] private RectTransform[] nowBars;
        [SerializeField] private RectTransform[] baseBars;
        [SerializeField, Tooltip("Parpadea al cambiar de nave.")] private CanvasGroup swapGroup;

        private const float MessageTime = 2.2f;
        private const float SwapTime = 0.35f;
        private const float CardSlide = 260f;
        private static readonly Color White = new Color32(0xE8, 0xF2, 0xFA, 0xFF);
        private static readonly Color Orange = new Color32(0xE0, 0x92, 0x2F, 0xFF);

        private float elapsed = -1000f; // hasta que el HUB arranca las tarjetas no se ven
        private float notice;
        private float swap = SwapTime;
        private int bought = -1; // tarjeta que destella cuando se cierra el panel

        private ShipDefinition ShownShip => catalog.ships[stage.Index];

        private void Awake()
        {
            hub.Opening += delay =>
            {
                elapsed = -delay;
                stage.Open(delay);
            };
            for (int i = 0; i < cards.Length; i++)
            {
                int index = i;
                cards[i].Button.onClick.AddListener(() => Choose(index));
                cards[i].Group.alpha = 0f;
            }
            balanceTap.Clicked += AddDebugMinerals;
            stage.Init(SelectedShip());
            stage.Changed += OnShipChanged;
        }

        private void Start()
        {
            Say(null);
            Refresh();
        }

        // La elegida, o la primera con modelo.
        private int SelectedShip()
        {
            for (int i = 0; i < catalog.ships.Length; i++)
                if (catalog.ships[i].id == PlayerProgress.Ship && catalog.ships[i].menuPrefab != null) return i;
            for (int i = 0; i < catalog.ships.Length; i++)
                if (catalog.ships[i].menuPrefab != null) return i;
            return 0;
        }

        private void OnShipChanged(int index)
        {
            if (ShownShip.menuPrefab != null) PlayerProgress.SelectShip(ShownShip.id);
            swap = 0f;
            bought = -1;
            Say(null);
            Refresh();
        }

        public void Refresh()
        {
            ShipDefinition ship = ShownShip;
            bool built = ship.menuPrefab != null;
            int completed = PlayerProgress.TotalCompleted(PlayableCount());
            float speed = ship.speed, armor = ship.armor, attack = ship.attack;
            float topSpeed = speed, topArmor = armor, topAttack = attack;
            int owned = 0, total = 0;

            for (int i = 0; i < cards.Length; i++)
            {
                UpgradeDefinition upgrade = catalog.upgrades[i];
                int cap = Cap(ship, upgrade);
                int level = Level(ship, upgrade);
                owned += level;
                total += cap;
                speed += upgrade.barSpeed * level;
                armor += upgrade.barArmor * level;
                attack += upgrade.barAttack * level;
                topSpeed += upgrade.barSpeed * cap;
                topArmor += upgrade.barArmor * cap;
                topAttack += upgrade.barAttack * cap;

                TechState state = completed < upgrade.planetsRequired ? TechState.Locked
                    : !built ? TechState.Unavailable
                    : level >= cap ? TechState.Max
                    : PlayerProgress.Minerals < Cost(upgrade, level) ? TechState.Poor : TechState.Available;
                string price = state == TechState.Locked ? RequiredPlanet(upgrade)
                    : state == TechState.Unavailable ? "-"
                    : state == TechState.Max ? "MÁXIMO" : Cost(upgrade, level).ToString();
                cards[i].Show(upgrade, state, level, cap, price);
            }

            balance.Show(PlayerProgress.Minerals.ToString(), true);
            shipName.text = ship.displayName + " <space=0.5em><size=72%><color=#C4D6E4>" + ship.role;
            shipUpgrades.text = built ? "MEJORAS " + owned + "/" + total : "EN CONSTRUCCIÓN";
            SetBar(0, topSpeed, speed, ship.speed);
            SetBar(1, topArmor, armor, ship.armor);
            SetBar(2, topAttack, attack, ship.attack);
        }

        private void SetBar(int index, float top, float now, float factory)
        {
            topBars[index].anchorMax = new Vector2(Mathf.Clamp01(top / 10f), 1f);
            nowBars[index].anchorMax = new Vector2(Mathf.Clamp01(now / 10f), 1f);
            baseBars[index].anchorMax = new Vector2(Mathf.Clamp01(factory / 10f), 1f);
        }

        private int PlayableCount()
        {
            int count = 0;
            foreach (PlanetDefinition planet in catalog.planets)
                if (planet.level != null) count++;
            return count;
        }

        private static int Cap(ShipDefinition ship, UpgradeDefinition upgrade)
        {
            foreach (ShipDefinition.UpgradeCap cap in ship.caps)
                if (cap.upgrade == upgrade) return cap.maxLevel;
            return 0;
        }

        private static int Level(ShipDefinition ship, UpgradeDefinition upgrade) =>
            Mathf.Min(Cap(ship, upgrade), PlayerProgress.UpgradeLevel(ship.id, upgrade.id));

        private static int Cost(UpgradeDefinition upgrade, int level) => upgrade.cost * (level + 1);

        private string RequiredPlanet(UpgradeDefinition upgrade) =>
            catalog.planets[Mathf.Clamp(upgrade.planetsRequired - 1, 0, catalog.planets.Length - 1)].displayName;

        private void Choose(int index)
        {
            if (HoloPopup.AnyOpen) return;
            ShipDefinition ship = ShownShip;
            UpgradeDefinition upgrade = catalog.upgrades[index];
            int level = Level(ship, upgrade);

            if (PlayerProgress.TotalCompleted(PlayableCount()) < upgrade.planetsRequired)
            {
                cards[index].Shake();
                Say("COMPLETÁ " + RequiredPlanet(upgrade) + " PARA HABILITAR");
            }
            else if (ship.menuPrefab == null) Say(ship.displayName + " EN CONSTRUCCIÓN");
            else if (level >= Cap(ship, upgrade)) Say(upgrade.displayName + " AL MÁXIMO EN ESTA NAVE");
            else
            {
                int cost = Cost(upgrade, level);
                buyPanel.Open(upgrade, level, cost, PlayerProgress.Minerals, () =>
                {
                    if (!PlayerProgress.TryBuyUpgrade(ship.id, upgrade.id, level, cost)) return;
                    Refresh();
                    bought = index;
                });
            }
        }

        // null: vuelve el rótulo.
        private void Say(string text)
        {
            notice = text != null ? MessageTime : 0f;
            message.text = text ?? "TECNOLOGÍAS";
            message.color = text != null ? Orange : White;
        }

        // Para probar las compras hasta que la partida dé minerales: tocar el saldo (Editor y builds de desarrollo).
        private void AddDebugMinerals()
        {
#if UNITY_EDITOR || DEBUG
            PlayerProgress.AddMinerals(500);
            Refresh();
#endif
        }

        private void Update()
        {
            elapsed += UiMotion.DeltaTime;
            for (int i = 0; i < cards.Length; i++)
            {
                float p = UiMotion.Snap(UiMotion.Progress(elapsed, 1f + i * 0.1f, 0.5f));
                cards[i].Group.alpha = UiMotion.Light(p);
                cards[i].Content.anchoredPosition = new Vector2((1f - p) * CardSlide, 0f);
            }

            if (swap <= SwapTime)
            {
                swap += UiMotion.DeltaTime;
                float alpha = UiMotion.Light(UiMotion.Flicker(Mathf.Clamp01(swap / SwapTime)));
                swapGroup.alpha = alpha;
            }

            // La tarjeta y la nave destellan con el panel ya cerrado, para que se vea.
            if (bought >= 0 && !HoloPopup.AnyOpen)
            {
                UpgradeDefinition upgrade = catalog.upgrades[bought];
                cards[bought].Flash();
                stage.Flash();
                Say(upgrade.displayName + " NIVEL " + Level(ShownShip, upgrade) + " INSTALADO");
                bought = -1;
            }

            if (notice <= 0f) return;
            notice -= Time.unscaledDeltaTime;
            if (notice <= 0f) Say(null);
        }
    }
}
