using UnityEngine;

namespace NavesShooter.Core
{
    // Configuración global de runtime para mobile. Va en un GameObject de cada escena.
    public class GameBootstrap : MonoBehaviour
    {
        [SerializeField] private int targetFrameRate = 60;
        [SerializeField, Tooltip("En la partida sí; en el menú la pantalla se apaga como de costumbre.")]
        private bool keepScreenAwake = true;

        private void Awake()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = targetFrameRate;
            Screen.sleepTimeout = keepScreenAwake ? SleepTimeout.NeverSleep : SleepTimeout.SystemSetting;
        }
    }
}
