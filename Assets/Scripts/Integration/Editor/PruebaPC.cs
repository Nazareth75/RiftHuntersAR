using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RiftHuntersAR.Integration.Editor
{
    // Prueba de integracion sin teclado fisico: usa las mismas acciones del controlador.
    [InitializeOnLoad]
    public static class PruebaPC
    {
        const string Activa = "RiftPruebaPC";
        static int paso, arma;
        static double inicio, espera;
        static Vector3 posicion;
        static bool error;
        static PruebaPC()
        {
            EditorApplication.update += Actualizar;
            Application.logMessageReceived += (texto, pila, tipo) =>
            {
                if (SessionState.GetBool(Activa, false) && (tipo == LogType.Error || tipo == LogType.Exception))
                {
                    // Fallo conocido del indice del editor al abrir una copia sin Library.
                    if (pila.Contains("UnityEditor.Search.SearchDatabase"))
                    { File.AppendAllText("Library/PruebaPC.txt", "AVISO indice del editor: " + texto + "\n"); return; }
                    error = true;
                    File.AppendAllText("Library/PruebaPC.txt", "ERROR " + texto + "\n" + pila + "\n");
                }
            };
        }

        public static void Ejecutar()
        {
            Directory.CreateDirectory("Temp");
            File.WriteAllText("Library/PruebaPC.txt", "Inicio prueba de PC\n");
            EditorSceneManager.OpenScene("Assets/Scenes/Gameplay/PCGame.unity");
            SessionState.SetBool(Activa, true);
            EditorApplication.isPlaying = true;
        }

        static void Exigir(bool valor, string mensaje)
        {
            if (!valor) throw new Exception(mensaje);
        }

        static void Actualizar()
        {
            if (!SessionState.GetBool(Activa, false) || !EditorApplication.isPlaying) return;
            try
            {
                double ahora = EditorApplication.timeSinceStartup;
                if (inicio == 0) inicio = ahora;
                Exigir(ahora - inicio < 70, "Tiempo de prueba excedido");
                var c = UnityEngine.Object.FindFirstObjectByType<ARPrototypeController>();
                if (c == null || Time.time < .5f) return;
                // Se prueba municion y pausa sin que ataques aleatorios interrumpan la prueba.
                foreach (var enemigo in UnityEngine.Object.FindObjectsByType<RiftHunters.Combate.Enemigo>(FindObjectsSortMode.None))
                    enemigo.enabled = false;
                if (paso == 0)
                {
                    Exigir(c.ModoComputadora, "No se activo modo PC");
                    Exigir(c.GetComponent<ControlesComputadora>() != null, "Faltan controles");
                    Exigir(GameObject.Find("Escenario PC/Piso") != null, "Falta escenario");
                    posicion = c.CamaraJuego.transform.position;
                    // La misma funcion que ejecutan Enter y clic.
                    typeof(ARPrototypeController).GetMethod("ColocarPortalSimulado", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(c, null);
                    Exigir(c.PortalActivo != null, "No se coloco portal");
                    File.AppendAllText("Library/PruebaPC.txt", "PASS modo PC, controles, escenario y portal\n");
                    paso = 1;
                }
                else if (paso == 1)
                {
                    if (c.CurrentState != "WAVE") return;
                    c.CamaraJuego.transform.rotation = Quaternion.Euler(-45, 180, 0);
                    c.SeleccionarArma(arma);
                    Exigir(c.Armas.Actual == c.Armas.ObtenerArma(arma), "No cambio arma");
                    int municion = c.Armas.Actual.Municion;
                    c.DispararPrueba();
                    Exigir(c.Armas.Actual.Municion == municion - 1, "Disparo no gasto municion");
                    c.RecargarPrueba();
                    Exigir(c.Armas.Actual.EstaRecargando, "No comenzo recarga");
                    espera = ahora + c.Armas.Actual.TiempoRecarga + .3;
                    paso = 2;
                }
                else if (paso == 2 && ahora > espera)
                {
                    Exigir(c.Armas.Actual.Municion == c.Armas.Actual.CapacidadCargador, "Recarga no completo");
                    File.AppendAllText("Library/PruebaPC.txt", "PASS arma " + arma + ": seleccion, disparo, recarga\n");
                    arma++;
                    paso = arma < 3 ? 1 : 3;
                }
                else if (paso == 3)
                {
                    c.CambiarPausaPrueba();
                    Exigir(c.EnPausa, "No entro en pausa");
                    int municion = c.Armas.Actual.Municion;
                    c.DispararPrueba();
                    Exigir(c.Armas.Actual.Municion == municion, "Disparo durante pausa");
                    c.CambiarPausaPrueba();
                    Exigir(!c.EnPausa, "No salio de pausa");
                    Exigir(Vector3.Distance(posicion, c.CamaraJuego.transform.position) < .01f, "Camara se desplazo");
                    File.AppendAllText("Library/PruebaPC.txt", "PASS pausa, bloqueo de disparo y camara fija\n");
                    c.Player.Die();
                    paso = 4;
                }
                else if (paso == 4)
                {
                    if (c.CurrentState != "GAME_OVER") return;
                    c.ReintentarPrueba();
                    paso = 5;
                }
                else if (paso == 5)
                {
                    if (c.CurrentState != "COUNTDOWN" && c.CurrentState != "WAVE") return;
                    Exigir(!c.Player.IsDead, "Reintentar no recupero la vida");
                    Exigir(!error, "Hubo errores durante Play");
                    File.AppendAllText("Library/PruebaPC.txt", "PASS Game Over y reintento\nPASS TOTAL\n");
                    Terminar(0);
                }
            }
            catch (Exception ex)
            {
                File.AppendAllText("Library/PruebaPC.txt", "FAIL " + ex + "\n");
                Terminar(1);
            }
        }

        static void Terminar(int codigo)
        {
            SessionState.SetBool(Activa, false);
            EditorApplication.isPlaying = false;
            EditorApplication.delayCall += () => EditorApplication.Exit(codigo);
        }
    }
}
