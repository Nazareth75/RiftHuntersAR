using UnityEngine;
using UnityEngine.SceneManagement;
using RiftHuntersAR.Audio;
namespace RiftHuntersAR.UI.Visual
{
    public sealed class VisualMainMenu : MonoBehaviour
    {
        bool iniciando;
        public void StartGame()
        {
            if (iniciando) return;
            iniciando = true;
            SonidoJuego.Reproducir("ui_confirmar", 0.9f);
            SceneManager.LoadSceneAsync("CinematicaInicio");
        }
        public void Quit()
        {
            SonidoJuego.Reproducir("ui_click", 0.8f);
            Application.Quit();
        }
    }
}
