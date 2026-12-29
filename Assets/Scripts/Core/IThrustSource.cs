namespace NavesShooter.Core
{
    // Nave con motores: lo que EngineFlames necesita para encender la estela. La implementan la del jugador y las enemigas.
    public interface IThrustSource
    {
        // Propulsión pedida (0 a 1).
        float Thrust { get; }
        // Fracción ya alcanzada de la velocidad que busca (0 a 1): mientras es menor que 1 la estela se alarga.
        float SpeedFraction { get; }
    }
}
