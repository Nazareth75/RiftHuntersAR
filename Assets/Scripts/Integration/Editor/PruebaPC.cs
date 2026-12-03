using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using RiftHuntersAR.UI.Visual;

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
        static RenderTexture captura;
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
                    Exigir(c.GetComponent<InterfazPC>()?.Lienzo != null, "Falta interfaz PC");
                    if(SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null && captura==null)
                    {
                        captura=new RenderTexture(1920,1080,24);captura.Create();
                        c.CamaraJuego.targetTexture=captura;c.CamaraJuego.aspect=16f/9;
                        var ui=c.GetComponent<InterfazPC>().Lienzo;
                        ui.renderMode=RenderMode.ScreenSpaceCamera;ui.worldCamera=c.CamaraJuego;ui.planeDistance=.2f;
                        var escala=ui.GetComponent<CanvasScaler>();escala.uiScaleMode=CanvasScaler.ScaleMode.ConstantPixelSize;escala.scaleFactor=1;
                        espera=ahora+.4;return;
                    }
                    if(ahora<espera)return;
                    var movimiento = c.CamaraJuego.transform.root.GetComponent<MovimientoPC>();
                    Exigir(movimiento != null && movimiento.Motor != null, "Falta movimiento con colisiones");
                    for(int i=0;i<120;i++)movimiento.Mover(Vector2.zero,false,1f/60);
                    posicion = c.CamaraJuego.transform.position;
                    Capturar(c,"PC-Inicio");
                    Exigir(c.GetComponent<InterfazPC>().MenuInicial,"Falta menu inicial");
                    c.GetComponent<InterfazPC>().IniciarJuego();
                    Exigir(c.PortalActivo != null, "No se coloco portal");
                    File.AppendAllText("Library/PruebaPC.txt", "PASS modo PC, controles, escenario y portal\n");
                    paso = 10;
                }
                else if(paso==10)
                {
                    if(c.CurrentState!="WAVE")return;
                    RiftHunters.Combate.ModeloDeIntegracion.MedirVisible(c.PortalActivo.gameObject,c.PortalActivo.transform,out var limitesPortal);
                    Exigir(Mathf.Abs(c.PortalActivo.transform.TransformPoint(new Vector3(0,limitesPortal.min.y,0)).y-GameObject.Find("Escenario PC/Piso").GetComponent<Collider>().bounds.max.y)<.03f,"Portal no apoyado en el piso");
                    Capturar(c,"PC-HUD");
                    ProbarMovimiento(c);
                    c.Player.TakeDamage(10);espera=ahora+.12;
                    paso=11;
                }
                else if(paso==11 && ahora>espera)
                {
                    var borde=c.GetComponent<InterfazPC>().Contenido.Find("Dano0").GetComponent<Image>();
                    Exigir(borde.color.a>0 && borde.color.r>.8f,"No aparece borde rojo de dano");
                    Capturar(c,"PC-Dano");
                    c.Player.ResetHealth();
                    File.AppendAllText("Library/PruebaPC.txt","PASS borde rojo al recibir dano\n");paso=1;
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
                    var movimiento = c.CamaraJuego.transform.root.GetComponent<MovimientoPC>();
                    var antes = movimiento.transform.position;
                    movimiento.Mover(Vector2.one,true,.2f);
                    Exigir(Vector3.Distance(antes,movimiento.transform.position)<.001f,"Movimiento durante pausa");
                    espera=ahora+.3;paso=30;
                }
                else if(paso==30&&ahora>espera)
                {
                    Exigir(c.GetComponent<InterfazPC>().PantallaActual=="pause","No aparece menu de pausa");
                    Capturar(c,"PC-Pausa");
                    c.CambiarPausaPrueba();
                    Exigir(!c.EnPausa, "No salio de pausa");
                    File.AppendAllText("Library/PruebaPC.txt", "PASS pausa, bloqueo de disparo y movimiento, interfaz de pausa\n");
                    c.Player.Die();
                    paso = 4;
                }
                else if (paso == 4)
                {
                    if (c.CurrentState != "GAME_OVER") return;
                    if(c.GetComponent<InterfazPC>().PantallaActual!="end")return;
                    Capturar(c,"PC-Resultado");
                    c.ReintentarPrueba();
                    paso = 5;
                }
                else if (paso == 5)
                {
                    if (c.CurrentState != "WAVE") return;
                    Exigir(!c.Player.IsDead, "Reintentar no recupero la vida");
                    File.AppendAllText("Library/PruebaPC.txt", "PASS Game Over y reintento\n");
                    // Termina los grupos de la oleada de forma controlada para probar el flujo de UI ECO.
                    var manager=RiftHunters.Game.GameManager.Instance;
                    var cola=typeof(RiftHunters.Game.GameManager).GetField("pendientes",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(manager);
                    cola.GetType().GetMethod("Clear").Invoke(cola,null);
                    c.Generador.Limpiar();
                    var zona=RiftHuntersAR.Recycling.PollutionZone.For(c.PortalActivo.transform.parent);
                    var prueba=new GameObject("Residuo de prueba PC");prueba.SetActive(false);prueba.transform.SetParent(zona.transform,false);
                    prueba.AddComponent<BoxCollider>();
                    var residuo=prueba.AddComponent<RiftHuntersAR.Recycling.RecyclableItem>();residuo.Configure(RiftHuntersAR.Recycling.RecyclingCategory.Plastic);prueba.SetActive(true);
                    manager.EnemigosAgotados();paso=60;
                }
                else if(paso==60)
                {
                    var flujo=c.GetComponent<RiftHuntersAR.Recycling.RecyclingGameplay>();
                    if(flujo.Stations.Count!=3 || !flujo.InputAvailable || flujo.Items.Count==0)return;
                    Exigir(!flujo.EsperandoColocacion,"PC sigue pidiendo colocar contenedores");
                    var motor=c.CamaraJuego.transform.root.GetComponent<MovimientoPC>();
                    motor.Motor.enabled=false;motor.transform.position+=flujo.Items[0].transform.position-c.CamaraJuego.transform.position+Vector3.up*1.5f;motor.Motor.enabled=true;
                    Exigir(flujo.Select(flujo.Items[0]),"No selecciona residuo");
                    var incorrecto=flujo.Stations[2];motor.Motor.enabled=false;motor.transform.position+=incorrecto.transform.position-c.CamaraJuego.transform.position+Vector3.up*1.5f;motor.Motor.enabled=true;
                    Exigir(!flujo.Classify(incorrecto),"Acepta material incorrecto");
                    var correcto=flujo.Stations[0];motor.Motor.enabled=false;motor.transform.position+=correcto.transform.position-c.CamaraJuego.transform.position+Vector3.up*1.5f;motor.Motor.enabled=true;
                    Exigir(flujo.Classify(correcto),"No clasifica material correcto");
                    Exigir(flujo.EcoPoints==50,"No entrega ECO");
                    File.AppendAllText("Library/PruebaPC.txt","PASS reciclaje PC con tres basureros fijos, recoger, entregar cerca, rechazo incorrecto y +50 ECO\n");
                    paso=6;
                }
                else if(paso==6)
                {
                    var interfaz=c.GetComponent<InterfazPC>();
                    if(interfaz.PantallaActual!="between")return;
                    interfaz.Contenido.Find("Pantalla between/Tarjeta/Tienda").GetComponent<Button>().onClick.Invoke();
                    paso=7;
                }
                else if(paso==7)
                {
                    var interfaz=c.GetComponent<InterfazPC>();
                    if(interfaz.PantallaActual!="shop")return;
                    Capturar(c,"PC-Arsenal");
                    interfaz.Contenido.Find("Pantalla shop/Tarjeta/ArmaTienda2").GetComponent<Button>().onClick.Invoke();
                    interfaz.Contenido.Find("Pantalla shop/Tarjeta/Cerrar").GetComponent<Button>().onClick.Invoke();
                    paso=8;
                }
                else if(paso==8)
                {
                    var interfaz=c.GetComponent<InterfazPC>();
                    if(interfaz.PantallaActual!="between")return;
                    interfaz.Contenido.Find("Pantalla between/Tarjeta/Siguiente").GetComponent<Button>().onClick.Invoke();
                    Exigir(RiftHunters.Game.GameManager.Instance.NumeroOleada==2,"Boton siguiente no avanzo");
                    Exigir(!error, "Hubo errores durante Play");
                    File.AppendAllText("Library/PruebaPC.txt", "PASS abrir arsenal, cambiar arma de tienda, cerrar y siguiente oleada desde botones reales\nPASS TOTAL\n");
                    Terminar(0);
                }
            }
            catch (Exception ex)
            {
                File.AppendAllText("Library/PruebaPC.txt", "FAIL " + ex + "\n");
                Terminar(1);
            }
        }

        static void ProbarMovimiento(ARPrototypeController c)
        {
            var m=c.CamaraJuego.transform.root.GetComponent<MovimientoPC>();
            var inicio=m.transform.position;
            for(int i=0;i<60;i++)m.Mover(Vector2.down,false,1f/60);
            var distancia=m.transform.position-inicio;distancia.y=0;
            Exigir(distancia.magnitude>3.2f && distancia.magnitude<3.8f,"Velocidad de caminar incorrecta: "+distancia);
            inicio=m.transform.position;
            for(int i=0;i<30;i++)m.Mover(Vector2.right,true,1f/60);
            distancia=m.transform.position-inicio;distancia.y=0;
            Exigir(distancia.magnitude>2.5f && distancia.magnitude<3,"Carrera incorrecta: "+distancia);
            inicio=m.transform.position;
            for(int i=0;i<30;i++)m.Mover(Vector2.one,false,1f/60);
            distancia=m.transform.position-inicio;distancia.y=0;
            Exigir(distancia.magnitude<1.85f,"Diagonal mas rapida");
            for(int i=0;i<600;i++)m.Mover(Vector2.right,true,1f/60);
            var piso=GameObject.Find("Escenario PC/Piso").GetComponent<Collider>().bounds;
            Exigir(m.transform.position.x<piso.max.x-.2f && m.transform.position.x>piso.min.x+.2f,"Atraveso pared");
            Exigir(c.CamaraJuego.transform.position.y>piso.max.y+.9f,"Camara atraveso el piso");
            m.Motor.enabled=false;m.transform.position=inicio;m.Motor.enabled=true;
            File.AppendAllText("Library/PruebaPC.txt","PASS caminar, correr, diagonal normalizada y colisiones de pared/piso\n");
        }

        static void Capturar(ARPrototypeController c,string nombre)
        {
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)return;
            var camara=c.CamaraJuego;
            var ui=c.GetComponent<InterfazPC>().Lienzo;
            var destino=captura;
            var anterior=RenderTexture.active;
            Canvas.ForceUpdateCanvases();
            foreach(var texto in ui.GetComponentsInChildren<TMPro.TextMeshProUGUI>())texto.ForceMeshUpdate();
            foreach(var marco in ui.GetComponentsInChildren<MarcoPC>())marco.Rebuild(CanvasUpdate.PreRender);
            var marca=ui.transform.Find("Zona segura/Identidad").GetComponent<MarcoPC>();
            var malla=marca.canvasRenderer.GetMesh();
            Exigir(malla.vertexCount>0,"El marco no tiene geometria");
            if(nombre=="PC-HUD")
            {
                var rotulo=marca.transform.Find("Nombre").GetComponent<TMPro.TextMeshProUGUI>();
                File.AppendAllText("Library/PruebaPC.txt",$"UI marca: {rotulo.text}, ancho requerido={rotulo.preferredWidth}, disponible={rotulo.rectTransform.rect.width}, cull={rotulo.canvasRenderer.cull}; marco color={marca.color}, shader={marca.materialForRendering.shader.name}\n");
            }
            RenderPipeline.SubmitRenderRequest(camara,new RenderPipeline.StandardRequest{destination=destino});
            RenderTexture.active=destino;
            var imagen=new Texture2D(1920,1080,TextureFormat.RGB24,false);
            imagen.ReadPixels(new Rect(0,0,1920,1080),0,0);imagen.Apply();
            File.WriteAllBytes("Library/"+nombre+".png",imagen.EncodeToPNG());
            RenderTexture.active=anterior;
            UnityEngine.Object.DestroyImmediate(imagen);
        }

        static void Terminar(int codigo)
        {
            SessionState.SetBool(Activa, false);
            EditorApplication.isPlaying = false;
            EditorApplication.delayCall += () => EditorApplication.Exit(codigo);
        }
    }
}
