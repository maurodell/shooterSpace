using System;
using UnityEngine;

namespace NavesShooter.Core
{
    // Misión temporal: ventanas fijas de 4 h en hora UTC (la misma cuenta para todos, sin servidor). Cada ventana
    // apunta a un planeta que se pueda jugar; completarlo dentro de la ventana multiplica los minerales, una sola vez.
    public static class TimedMission
    {
        public const int WindowSeconds = 4 * 3600;

        public static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        public static long Window(long now) => now / WindowSeconds;

        // Planeta de la ventana, entre los desbloqueados de los `playable` que tienen nivel.
        public static int Target(long now, int playable) =>
            (int)(Window(now) % Mathf.Max(1, Mathf.Min(PlayerProgress.Completed + 1, playable)));
    }
}
