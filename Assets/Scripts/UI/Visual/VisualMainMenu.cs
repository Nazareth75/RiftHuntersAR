using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using RiftHuntersAR.Audio;
namespace RiftHuntersAR.UI.Visual
{
    public sealed class VisualMainMenu : MonoBehaviour
    {
        bool iniciando;
        void Awake() => CrearBotonPc();
        public void StartGame()
        {
            if (iniciando) return;
            iniciando = true;
            SonidoJuego.Reproducir("ui_confirmar", 0.9f);
            SceneManager.LoadSceneAsync("CinematicaInicio");
        }
        public void StartPcGame()
        {
            if (iniciando) return;
            iniciando = true;
            SonidoJuego.Reproducir("ui_confirmar", 0.9f);
            SceneManager.LoadSceneAsync("PCGame");
        }
        void CrearBotonPc()
        {
            Transform area = transform.Find("SafeArea");
            if (area == null || area.Find("JugarPc") != null) return;
            var boton = new GameObject("JugarPc", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            boton.transform.SetParent(area, false);
            var rect = boton.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.56f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(650f, 130f);
            var imagen = boton.GetComponent<Image>();
            imagen.color = new Color(0.04f, 0.14f, 0.2f, 0.95f);
            var click = boton.GetComponent<Button>();
            click.targetGraphic = imagen;
            click.onClick.AddListener(StartPcGame);
            var textoGo = new GameObject("Texto", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            textoGo.transform.SetParent(boton.transform, false);
            var textoRect = textoGo.GetComponent<RectTransform>();
            textoRect.anchorMin = Vector2.zero;
            textoRect.anchorMax = Vector2.one;
            textoRect.offsetMin = Vector2.zero;
            textoRect.offsetMax = Vector2.zero;
            var texto = textoGo.GetComponent<Text>();
            texto.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            texto.text = "JUGAR EN PC";
            texto.fontSize = 42;
            texto.alignment = TextAnchor.MiddleCenter;
            texto.color = new Color(0.45f, 0.95f, 1f, 1f);
            texto.raycastTarget = false;
        }
        public void Quit()
        {
            SonidoJuego.Reproducir("ui_click", 0.8f);
            Application.Quit();
        }
    }
}
