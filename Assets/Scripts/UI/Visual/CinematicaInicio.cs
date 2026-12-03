using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

namespace RiftHuntersAR.UI.Visual
{
    // Escena de introducción: termina o se salta antes de iniciar la sesión AR.
    public sealed class CinematicaInicio : MonoBehaviour
    {
        [SerializeField] VideoPlayer reproductor;
        [SerializeField] RawImage pantalla;
        [SerializeField] Button saltar;
        [SerializeField] Text estado;
        RenderTexture imagen;
        bool entrandoAlJuego;
        float preparandoDesde;

        void Start()
        {
            saltar.onClick.AddListener(Saltar);
            if (reproductor == null || reproductor.clip == null)
            {
                Fallo(reproductor, "No se encuentra el video de introducción."); return;
            }
            int ancho = Mathf.Max(1, (int)reproductor.clip.width);
            int alto = Mathf.Max(1, (int)reproductor.clip.height);
            imagen = new RenderTexture(ancho, alto, 0, RenderTextureFormat.ARGB32);
            imagen.Create();
            var anterior = RenderTexture.active;
            RenderTexture.active = imagen; GL.Clear(true, true, Color.black); RenderTexture.active = anterior;
            pantalla.texture = imagen;
            pantalla.GetComponent<AspectRatioFitter>().aspectRatio = (float)ancho / alto;
            reproductor.playOnAwake = false;
            reproductor.isLooping = false;
            reproductor.renderMode = VideoRenderMode.RenderTexture;
            reproductor.targetTexture = imagen;
            reproductor.audioOutputMode = VideoAudioOutputMode.Direct;
            reproductor.SetDirectAudioVolume(0, 1f);
            reproductor.prepareCompleted += Preparado;
            reproductor.loopPointReached += Terminado;
            reproductor.errorReceived += Fallo;
            preparandoDesde = Time.unscaledTime;
            reproductor.Prepare();
        }
        void Update()
        {
            // Si el dispositivo no logra preparar el video, el jugador puede continuar.
            if (!entrandoAlJuego && reproductor != null && !reproductor.isPrepared
                && Time.unscaledTime - preparandoDesde > 15f)
                Fallo(reproductor, "El video tardó demasiado en prepararse.");
        }
        void Preparado(VideoPlayer video)
        {
            if (entrandoAlJuego) return;
            estado.gameObject.SetActive(false);
            video.Play();
        }
        void Terminado(VideoPlayer video) => EntrarAlJuego();
        void Fallo(VideoPlayer video, string motivo)
        {
            Debug.LogWarning("Cinemática: " + motivo + " Se continuará al juego.", this);
            EntrarAlJuego();
        }
        public void Saltar() => EntrarAlJuego();
        void EntrarAlJuego()
        {
            if (entrandoAlJuego) return;
            entrandoAlJuego = true;
            saltar.interactable = false;
            estado.text = "Cargando juego…";
            estado.gameObject.SetActive(true);
            if (reproductor != null) reproductor.Stop();
            SceneManager.LoadSceneAsync("ARGame");
        }
        void OnDestroy()
        {
            if (saltar != null) saltar.onClick.RemoveListener(Saltar);
            if (reproductor != null)
            {
                reproductor.prepareCompleted -= Preparado;
                reproductor.loopPointReached -= Terminado;
                reproductor.errorReceived -= Fallo;
                reproductor.targetTexture = null;
            }
            if (imagen != null) { imagen.Release(); Destroy(imagen); }
        }
    }
}
