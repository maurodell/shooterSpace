using UnityEngine;

namespace NavesShooter.Core
{
    // Ajustes del jugador (PlayerPrefs). Aparte del progreso, para que borrarlo no los pierda.
    public static class GameSettings
    {
        private const string VibrationKey = "NavesShooter.Vibration";
        private const string FloatingJoystickKey = "NavesShooter.FloatingJoystick";

        public static bool Vibration
        {
            get => PlayerPrefs.GetInt(VibrationKey, 1) != 0;
            set => Set(VibrationKey, value);
        }

        // Apagado: joystick fijo.
        public static bool FloatingJoystick
        {
            get => PlayerPrefs.GetInt(FloatingJoystickKey, 0) != 0;
            set => Set(FloatingJoystickKey, value);
        }

        private static void Set(string key, bool value)
        {
            PlayerPrefs.SetInt(key, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
