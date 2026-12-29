using UnityEngine;
using UnityEngine.SceneManagement;

namespace NavesShooter.Core
{
    // Cambio entre el menú y la partida. `GameManager` restaura `Time.timeScale` al destruirse.
    public static class SceneFlow
    {
        public const string MenuScene = "MainMenu";
        public const string GameScene = "Game";

        public static void LoadMenu() => SceneManager.LoadScene(MenuScene);
        public static void LoadGame() => SceneManager.LoadScene(GameScene);

        // Carga la partida sin mostrarla: el que llama la activa con `allowSceneActivation`.
        public static AsyncOperation PreloadGame()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(GameScene);
            load.allowSceneActivation = false;
            return load;
        }
    }
}
