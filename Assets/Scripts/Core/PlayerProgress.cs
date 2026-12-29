using System;
using System.Collections.Generic;
using UnityEngine;

namespace NavesShooter.Core
{
    // Progreso del jugador, guardado como JSON en una clave de PlayerPrefs. Cada vuelta a los planetas es un sistema
    // (`Cycle`): se desbloquean en orden y, al completar el último, empieza la vuelta siguiente. Repetir un planeta ya
    // completado no cambia lo desbloqueado. Los ajustes van aparte (GameSettings): borrar el progreso los conserva.
    // Los campos que se agreguen (mejoras, mejores partidas) entran con su valor por defecto en los guardados viejos.
    public static class PlayerProgress
    {
        private const string Key = "NavesShooter.Progress";
        // Claves anteriores: nivel alcanzado y vuelta.
        private const string OldLevelKey = "NavesShooter.LevelIndex";
        private const string OldCycleKey = "NavesShooter.LevelCycle";

        [Serializable]
        private class Data
        {
            public int version = 1;
            public int cycle;
            public int completed; // planetas completados en esta vuelta
            public int planet;    // planeta elegido
            public List<Run> best = new List<Run>(); // de mayor a menor puntaje
            public Run last;
        }

        [Serializable]
        public struct Run
        {
            public int planet;
            public int cycle;
            public int score;
        }

        private const int BestCount = 5;

        private static Data data;

        private static Data Current => data ?? (data = Load());

        public static int Cycle => Current.cycle;
        public static int Completed => Current.completed;
        public static int Planet => Current.planet;

        public static IReadOnlyList<Run> BestRuns => Current.best;
        public static Run LastRun => Current.last;

        // Un intento terminado (muerte o nivel completado), para el ranking. Sin puntos no cuenta.
        public static void RecordRun(int planet, int cycle, int score)
        {
            if (score <= 0) return;
            var run = new Run { planet = planet, cycle = cycle, score = score };
            Current.last = run;
            int at = 0;
            while (at < Current.best.Count && Current.best[at].score >= score) at++;
            Current.best.Insert(at, run);
            if (Current.best.Count > BestCount) Current.best.RemoveAt(BestCount);
            Save();
        }

        public static void SelectPlanet(int index)
        {
            if (index < 0 || index > Current.completed) return;
            Current.planet = index;
            Save();
        }

        // Llegada a la nave nodriza del planeta `index`, de `planetCount` jugables. Deja elegido el que sigue.
        public static void CompletePlanet(int index, int planetCount)
        {
            if (index == Current.completed) Current.completed++;
            if (Current.completed >= planetCount)
            {
                Current.cycle++;
                Current.completed = 0;
                Current.planet = 0;
            }
            else Current.planet = Mathf.Min(index + 1, Current.completed);
            Save();
        }

        public static void Clear()
        {
            data = new Data();
            PlayerPrefs.DeleteKey(OldLevelKey);
            PlayerPrefs.DeleteKey(OldCycleKey);
            Save();
        }

        private static Data Load()
        {
            string json = PlayerPrefs.GetString(Key, "");
            if (json.Length > 0)
            {
                try
                {
                    Data loaded = JsonUtility.FromJson<Data>(json);
                    if (loaded != null) return loaded;
                }
                catch (ArgumentException)
                {
                    Debug.LogWarning("PlayerProgress: guardado ilegible, se empieza de cero.");
                }
            }

            var fresh = new Data();
            if (PlayerPrefs.HasKey(OldLevelKey) || PlayerPrefs.HasKey(OldCycleKey))
            {
                fresh.completed = fresh.planet = Mathf.Max(0, PlayerPrefs.GetInt(OldLevelKey, 0));
                fresh.cycle = Mathf.Max(0, PlayerPrefs.GetInt(OldCycleKey, 0));
            }
            return fresh;
        }

        private static void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(Current));
            PlayerPrefs.Save();
        }

        // Sin recarga de dominio la caché sobreviviría entre sesiones de Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache() => data = null;
    }
}
