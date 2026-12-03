using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using RiftHuntersAR.Integration;
using RiftHuntersAR.Recycling;
using RiftHunters.Game;

namespace RiftHuntersAR.UI.Visual
{
    // Presentacion exclusiva de PCGame. Comparte los modelos de combate y ECO existentes.
    [DefaultExecutionOrder(600)]
    public sealed class InterfazPC : MonoBehaviour
    {
        public TMP_FontAsset fuente;
        public Sprite portal, mira;
        public Sprite[] iconosArmas, corazones;
        public Canvas Lienzo { get; private set; }
        public RectTransform Contenido => raiz;
        public string PantallaActual => pantalla;
        ARPrototypeController c;
        VisualHUD anterior;
        RecyclingGameplay reciclaje;
        TiendaECO tienda;
        RectTransform raiz, modal, recuperacion;
        TextMeshProUGUI puntos, eco, oleada, enemigos, vida, municion, nombreArma, ayuda, aviso, jefe;
        TextMeshProUGUI mensajeModal, saldo, pendiente;
        Image barraVida, barraRecarga, barraJefe;
        readonly Image[] vidas = new Image[3];
        readonly MarcoPC[] ranuras = new MarcoPC[3];
        readonly TextMeshProUGUI[] precios = new TextMeshProUGUI[3];
        readonly Button[] compras = new Button[3], categorias = new Button[3];
        Button desplegar, confirmar, compacto, reubicar, curar;
        Image reticula;
        string pantalla = "";
        int armaTienda;
        bool menuInicial = true;
        public bool MenuInicial => menuInicial;
        public void IniciarJuego()
        {
            if (!menuInicial) return;
            menuInicial=false;
            c.IniciarPruebaEscritorio(new Vector3(0,0,5));
        }
        float danoHasta, vidaAnterior = 100;
        Sprite portalRecortado;
        Image[] bordesDano;
        static readonly Color Cian = new(.26f, .88f, 1f);
        static readonly Color Blanco = new(.88f, .95f, 1f);
        static readonly Color Tenue = new(.45f, .62f, .72f);
        static readonly Color Verde = new(.45f, 1f, .72f);

        void Start()
        {
            if (gameObject.scene.name != "PCGame") { enabled = false; return; }
            c = GetComponent<ARPrototypeController>();
            anterior = FindFirstObjectByType<VisualHUD>();
            reciclaje = c.GetComponent<RecyclingGameplay>();
            tienda = c.GetComponent<TiendaECO>();
            // El icono aprobado incluye el nombre de archivo en su franja inferior.
            var region=portal.rect;region.y+=region.height*.29f;region.height*=.71f;
            portalRecortado=Sprite.Create(portal.texture,region,new Vector2(.5f,.5f),portal.pixelsPerUnit);
            portal=portalRecortado;
            Construir();
            c.Player.Changed+=AlCambiarVida;
        }

        RectTransform Rect(string nombre, Transform padre, Vector2 ancla, Vector2 posicion, Vector2 tamano)
        {
            var go = new GameObject(nombre, typeof(RectTransform));
            go.transform.SetParent(padre, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = ancla;
            rt.anchoredPosition = posicion; rt.sizeDelta = tamano;
            return rt;
        }

        MarcoPC Marco(string nombre, Transform padre, Vector2 ancla, Vector2 posicion, Vector2 tamano, float opacidad = .88f)
        {
            var marco = Rect(nombre, padre, ancla, posicion, tamano).gameObject.AddComponent<MarcoPC>();
            marco.color = new Color(.018f, .038f, .068f, opacidad); marco.raycastTarget = false;
            return marco;
        }

        TextMeshProUGUI Texto(string nombre, Transform padre, string valor, Vector2 ancla, Vector2 posicion,
            Vector2 tamano, float medida, Color color, TextAlignmentOptions alineacion = TextAlignmentOptions.Left)
        {
            var t = Rect(nombre, padre, ancla, posicion, tamano).gameObject.AddComponent<TextMeshProUGUI>();
            t.font = fuente; t.fontSize = medida; t.text = valor; t.color = color; t.alignment = alineacion;
            t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Ellipsis;
            return t;
        }

        Image Imagen(string nombre, Transform padre, Sprite sprite, Vector2 ancla, Vector2 posicion, Vector2 tamano, Color color)
        {
            var image = Rect(nombre, padre, ancla, posicion, tamano).gameObject.AddComponent<Image>();
            image.sprite = sprite; image.color = color; image.preserveAspect = sprite != null; image.raycastTarget = false;
            return image;
        }

        Image Barra(string nombre, Transform padre, Vector2 posicion, Vector2 tamano, Color color)
        {
            Imagen(nombre + "Base", padre, null, new Vector2(.5f,.5f), posicion, tamano, new Color(.1f,.2f,.25f,.65f));
            var b = Imagen(nombre, padre, null, new Vector2(.5f,.5f), posicion, tamano, color);
            // El ancho se actualiza con anchor/pivot: no depende de un sprite para rellenarse.
            b.rectTransform.pivot = new Vector2(0,.5f);
            b.rectTransform.anchoredPosition = posicion - new Vector2(tamano.x / 2, 0);
            return b;
        }

        Button Boton(string nombre, Transform padre, string etiqueta, Vector2 posicion, Vector2 tamano, Action accion)
        {
            var marco = Marco(nombre, padre, new Vector2(.5f,.5f), posicion, tamano, 1);
            marco.raycastTarget = true; marco.borde = new Color(.25f,.8f,1,.8f);
            var b = marco.gameObject.AddComponent<Button>(); b.targetGraphic = marco;
            var colores = b.colors;
            colores.normalColor = new Color(.025f,.11f,.17f,1);
            colores.highlightedColor = new Color(.045f,.25f,.34f,1);
            colores.selectedColor = colores.highlightedColor;
            colores.pressedColor = new Color(.06f,.35f,.43f,1);
            colores.disabledColor = new Color(.035f,.055f,.07f,.6f); b.colors = colores;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            b.onClick.AddListener(() => accion());
            Texto("Etiqueta", marco.transform, etiqueta, new Vector2(.5f,.5f), Vector2.zero, tamano - new Vector2(24,8), 19, Blanco, TextAlignmentOptions.Center);
            return b;
        }

        void Construir()
        {
            var go = new GameObject("Interfaz PC", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Lienzo = go.GetComponent<Canvas>(); Lienzo.renderMode = RenderMode.ScreenSpaceOverlay; Lienzo.sortingOrder = 100;
            var escala = go.GetComponent<CanvasScaler>(); escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            escala.referenceResolution = new Vector2(1920,1080); escala.matchWidthOrHeight = .5f;
            raiz = Rect("Zona segura", go.transform, new Vector2(.5f,.5f), Vector2.zero, Vector2.zero);
            raiz.anchorMin = Vector2.zero; raiz.anchorMax = Vector2.one;
            raiz.offsetMin = new Vector2(32,26); raiz.offsetMax = new Vector2(-32,-26);

            var marca = Marco("Identidad", raiz, new Vector2(0,1), new Vector2(177,-42), new Vector2(354,84));
            Imagen("Portal", marca.transform, portal, new Vector2(.5f,.5f), new Vector2(-135,0), new Vector2(54,54), Cian);
            Texto("Nombre", marca.transform, "RIFT HUNTERS", new Vector2(.5f,.5f), new Vector2(32,12), new Vector2(255,42),27,Blanco).fontStyle = FontStyles.Bold;
            Texto("Subtitulo", marca.transform, "DEFENSA DEL NEXO  /  PC", new Vector2(.5f,.5f), new Vector2(32,-17), new Vector2(255,22),13,Tenue).characterSpacing=2;

            var mision = Marco("Mision",raiz,new Vector2(.5f,1),new Vector2(0,-40),new Vector2(370,80));
            Texto("Rotulo",mision.transform,"OLEADA",new Vector2(.5f,.5f),new Vector2(-96,17),new Vector2(130,22),13,Tenue).characterSpacing=3;
            oleada=Texto("Oleada",mision.transform,"01 <size=20><color=#698596>/ 12</color></size>",new Vector2(.5f,.5f),new Vector2(-90,-10),new Vector2(142,45),36,Blanco);
            enemigos=Texto("Enemigos",mision.transform,"0 HOSTILES",new Vector2(.5f,.5f),new Vector2(84,0),new Vector2(160,35),18,Cian,TextAlignmentOptions.Right);

            var datos=Marco("Marcador",raiz,new Vector2(1,1),new Vector2(-177,-42),new Vector2(354,84));
            Texto("RotuloPuntos",datos.transform,"PUNTUACION",new Vector2(.5f,.5f),new Vector2(-63,20),new Vector2(180,20),12,Tenue).characterSpacing=3;
            puntos=Texto("Puntos",datos.transform,"000000",new Vector2(.5f,.5f),new Vector2(-65,-9),new Vector2(180,38),30,Blanco);
            eco=Texto("ECO",datos.transform,"0 ECO",new Vector2(.5f,.5f),new Vector2(91,0),new Vector2(125,30),19,Verde,TextAlignmentOptions.Right);

            var salud=Marco("Vitales",raiz,new Vector2(0,0),new Vector2(177,84),new Vector2(354,142));
            Texto("RotuloVida",salud.transform,"INTEGRIDAD",new Vector2(.5f,.5f),new Vector2(-15,45),new Vector2(270,20),13,Tenue).characterSpacing=3;
            for(int i=0;i<3;i++) vidas[i]=Imagen("Vida"+i,salud.transform,corazones[0],new Vector2(.5f,.5f),new Vector2(-126+i*45,4),new Vector2(34,34),Blanco);
            vida=Texto("Vida",salud.transform,"100 <size=17>HP</size>",new Vector2(.5f,.5f),new Vector2(78,4),new Vector2(140,44),31,Blanco,TextAlignmentOptions.Right);
            barraVida=Barra("Integridad",salud.transform,new Vector2(0,-34),new Vector2(292,4),Cian);

            for(int i=0;i<3;i++)
            {
                ranuras[i]=Marco("Arma"+i,raiz,new Vector2(.5f,0),new Vector2((i-1)*122,61),new Vector2(110,96));
                Imagen("Icono",ranuras[i].transform,iconosArmas[i],new Vector2(.5f,.5f),new Vector2(0,8),new Vector2(70,52),Blanco);
                Texto("Tecla",ranuras[i].transform,(i+1).ToString(),new Vector2(.5f,.5f),new Vector2(0,-29),new Vector2(60,22),15,Tenue,TextAlignmentOptions.Center);
                // El HUD es informativo; las teclas y rueda seleccionan el arma sin capturar clics.
            }

            var arma=Marco("Municion",raiz,new Vector2(1,0),new Vector2(-207,84),new Vector2(414,142));
            nombreArma=Texto("NombreArma",arma.transform,"PLASMA",new Vector2(.5f,.5f),new Vector2(0,44),new Vector2(350,22),14,Cian); nombreArma.characterSpacing=3;
            municion=Texto("Municion",arma.transform,"30 <size=24><color=#698596>/ 30</color></size>",new Vector2(.5f,.5f),new Vector2(-40,-1),new Vector2(270,65),54,Blanco);
            Texto("Recargar",arma.transform,"R  RECARGAR",new Vector2(.5f,.5f),new Vector2(115,-2),new Vector2(130,30),13,Tenue,TextAlignmentOptions.Right);
            barraRecarga=Barra("Carga",arma.transform,new Vector2(0,-43),new Vector2(350,3),Cian);

            reticula=Imagen("Reticula",raiz,mira,new Vector2(.5f,.5f),Vector2.zero,new Vector2(42,42),new Color(.65f,.92f,1,.85f));
            ayuda=Texto("Ayuda",raiz,"WASD  MOVER   /   SHIFT  CORRER   /   MOUSE  APUNTAR   /   ESC  PAUSA",new Vector2(.5f,0),new Vector2(0,-6),new Vector2(1060,24),13,Tenue,TextAlignmentOptions.Center);
            aviso=Texto("Aviso",raiz,"",new Vector2(.5f,.5f),new Vector2(0,175),new Vector2(1100,96),34,Blanco,TextAlignmentOptions.Center);
            jefe=Texto("Jefe",raiz,"",new Vector2(.5f,1),new Vector2(0,-136),new Vector2(700,40),17,new Color(1,.43f,.56f),TextAlignmentOptions.Center);
            barraJefe=Imagen("VidaJefe",raiz,null,new Vector2(.5f,1),new Vector2(-300,-168),new Vector2(600,4),new Color(1,.24f,.43f));barraJefe.rectTransform.pivot=new Vector2(0,.5f);
            desplegar=Boton("Desplegar",raiz,"ENTER  /  DESPLEGAR PORTAL",new Vector2(0,-140),new Vector2(390,54),()=>c.SendMessage("ColocarPortalSimulado"));
            ConstruirReciclaje();
            bordesDano=new Image[4];
            for(int i=0;i<4;i++)
            {
                var b=Imagen("Dano"+i,raiz,null,new Vector2(.5f,.5f),Vector2.zero,Vector2.zero,Color.clear);
                b.rectTransform.anchorMin=i==0?new Vector2(0,0):i==1?new Vector2(1,0):i==2?new Vector2(0,1):Vector2.zero;
                b.rectTransform.anchorMax=i<2?new Vector2(i,1):i==2?Vector2.one:new Vector2(1,0);
                b.rectTransform.sizeDelta=i<2?new Vector2(45,0):new Vector2(0,40);
                bordesDano[i]=b;
            }
        }

        void ConstruirReciclaje()
        {
            recuperacion=Rect("Recuperacion",raiz,new Vector2(.5f,0),new Vector2(0,250),new Vector2(850,170));
            Marco("Base",recuperacion,new Vector2(.5f,.5f),Vector2.zero,new Vector2(850,170));
            pendiente=Texto("Pendientes",recuperacion,"",new Vector2(.5f,.5f),new Vector2(0,50),new Vector2(790,45),20,Verde,TextAlignmentOptions.Center);
            confirmar=Boton("Confirmar",recuperacion,"COLOCAR CONTENEDORES",new Vector2(-170,-10),new Vector2(310,48),()=>reciclaje.ConfirmarContenedores());
            compacto=Boton("Compacto",recuperacion,"CLASIFICAR CON BOTONES",new Vector2(170,-10),new Vector2(310,48),()=>reciclaje.UsarBotonesClasificacion());
            string[] nombres={"1  PLASTICO","2  PAPEL","3  METAL"};
            for(int i=0;i<3;i++){int k=i;categorias[i]=Boton("Categoria"+i,recuperacion,nombres[i],new Vector2((i-1)*235,-10),new Vector2(220,48),()=>reciclaje.ClasificarCategoria((RecyclingCategory)k));}
            reubicar=Boton("Reubicar",recuperacion,"REUBICAR",new Vector2(0,-61),new Vector2(230,30),()=>reciclaje.ReubicarContenedores());
        }

        void CambiarPantalla(string tipo)
        {
            if(tipo==pantalla)return;
            pantalla=tipo;
            if(modal!=null){modal.gameObject.SetActive(false);Destroy(modal.gameObject);}
            if(tipo=="")return;
            modal=Rect("Pantalla "+tipo,raiz,new Vector2(.5f,.5f),Vector2.zero,Vector2.zero);
            modal.anchorMin=Vector2.zero;modal.anchorMax=Vector2.one;modal.offsetMin=modal.offsetMax=Vector2.zero;
            var sombra=Imagen("Velo",modal,null,new Vector2(.5f,.5f),Vector2.zero,new Vector2(4000,2400),new Color(.003f,.009f,.022f,.85f));sombra.raycastTarget=true;
            bool shop=tipo=="shop";
            var tarjeta=Marco("Tarjeta",modal,new Vector2(.5f,.5f),Vector2.zero,new Vector2(shop?1000:880,shop?650:510),.97f);
            tarjeta.corte=30;
            Imagen("PortalDecorativo",tarjeta.transform,portal,new Vector2(.5f,.5f),new Vector2(shop?365:310,55),new Vector2(170,170),new Color(.18f,.6f,1,.16f));
            string titulo=tipo=="menu"?"RIFT HUNTERS":tipo=="pause"?"EN PAUSA":tipo=="end"?(c.CurrentState=="VICTORY"?"NEXO PROTEGIDO":"NEXO PERDIDO"):shop?"ARSENAL ECO":"ZONA RECUPERADA";
            Texto("Seccion",tarjeta.transform,"RIFT HUNTERS   /   "+(shop?"MEJORAS":"MISION"),new Vector2(.5f,.5f),new Vector2(0,shop?267:190),new Vector2(shop?880:740,28),13,Cian).characterSpacing=3;
            Texto("Titulo",tarjeta.transform,titulo,new Vector2(.5f,.5f),new Vector2(0,shop?209:124),new Vector2(shop?880:740,70),45,Blanco).fontStyle=FontStyles.Bold;
            mensajeModal=Texto("Detalle",tarjeta.transform,"",new Vector2(.5f,.5f),new Vector2(0,shop?151:45),new Vector2(shop?880:740,76),21,Tenue);
            mensajeModal.textWrappingMode=TextWrappingModes.Normal;
            if(tipo=="menu")
            {
                mensajeModal.text="Protege el nexo. Sobrevive a doce oleadas y recupera la zona.\nWASD: mover · Shift: correr · Mouse: apuntar · R: recargar";
                Boton("Jugar",tarjeta.transform,"JUGAR",new Vector2(-190,-78),new Vector2(360,60),IniciarJuego);
                Boton("Salir",tarjeta.transform,"SALIR",new Vector2(190,-78),new Vector2(360,60),()=>Application.Quit());
            }
            else if(tipo=="pause")
            {
                mensajeModal.text="WASD para moverte. Shift para correr.\nMouse para apuntar; clic o Espacio para disparar.";
                Boton("Continuar",tarjeta.transform,"VOLVER A LA PARTIDA",new Vector2(-190,-78),new Vector2(360,60),()=>c.CambiarPausaPrueba());
                Boton("Menu",tarjeta.transform,"MENU PRINCIPAL",new Vector2(190,-78),new Vector2(360,60),()=>SceneManager.LoadScene("PCGame"));
            }
            else if(tipo=="end")
            {
                mensajeModal.text=$"{anterior.score.Score:N0} PUNTOS   /   {c.EnemigosDerrotados} ENEMIGOS\n{Tiempo(c.TiempoPartida)} DE MISION   /   {reciclaje.EcoTotal} ECO RECUPERADO";
                Boton("Reintentar",tarjeta.transform,"ENTER  /  REINTENTAR",new Vector2(-190,-78),new Vector2(360,60),()=>c.ReintentarPrueba());
                Boton("Menu",tarjeta.transform,"MENU PRINCIPAL",new Vector2(190,-78),new Vector2(360,60),()=>SceneManager.LoadScene("PCGame"));
            }
            else if(tipo=="between")
            {
                mensajeModal.text="El portal esta contenido. Invierte tu ECO en el arsenal\no preparate para la siguiente oleada.";
                Boton("Tienda",tarjeta.transform,"ABRIR ARSENAL",new Vector2(-190,-78),new Vector2(360,60),()=>tienda.Abrir());
                Boton("Siguiente",tarjeta.transform,"SIGUIENTE OLEADA",new Vector2(190,-78),new Vector2(360,60),()=>GameManager.Instance.SiguienteOleada());
            }
            else if(shop)
            {
                saldo=Texto("Saldo",tarjeta.transform,"",new Vector2(.5f,.5f),new Vector2(260,151),new Vector2(340,50),22,Verde,TextAlignmentOptions.Right);
                for(int i=0;i<3;i++){int k=i;Boton("ArmaTienda"+i,tarjeta.transform,new[]{"01  PLASMA","02  ELECTRICA","03  EXPLOSIVA"}[i],new Vector2((i-1)*295,78),new Vector2(280,48),()=>armaTienda=k);}
                for(int i=0;i<3;i++)
                {
                    int k=i;float y=10-i*69;
                    Texto("Atributo"+i,tarjeta.transform,new[]{"POTENCIA","CARGADOR","RECARGA"}[i],new Vector2(.5f,.5f),new Vector2(-235,y),new Vector2(410,45),20,Blanco);
                    compras[i]=Boton("Comprar"+i,tarjeta.transform,"",new Vector2(230,y),new Vector2(410,49),()=>tienda.Comprar(armaTienda,k));
                    precios[i]=compras[i].GetComponentInChildren<TextMeshProUGUI>();
                }
                curar=Boton("Curar",tarjeta.transform,"RECUPERAR VIDA",new Vector2(-225,-218),new Vector2(430,50),()=>tienda.ComprarVida());
                Boton("Cerrar",tarjeta.transform,"VOLVER",new Vector2(225,-218),new Vector2(430,50),()=>tienda.Cerrar());
            }
            Texto("Pie",tarjeta.transform,"DEFENSA • RECUPERACION • SUPERVIVENCIA",new Vector2(.5f,.5f),new Vector2(0,shop?-284:-200),new Vector2(740,30),12,Tenue).characterSpacing=2;
        }

        void AlCambiarVida()
        {
            if(c.Player.CurrentHealth<vidaAnterior)
            {
                danoHasta=Time.unscaledTime+.5f;
                foreach(var borde in bordesDano)borde.color=new Color(.9f,.025f,.04f,.3f);
            }
            vidaAnterior=c.Player.CurrentHealth;
        }

        void LateUpdate()
        {
            if(c==null || Lienzo==null || anterior==null)return;
            // Conservar callbacks, efectos y datos del HUD de AR; sustituir solo su lienzo en PC.
            foreach(var lienzo in anterior.GetComponentsInChildren<Canvas>(true))lienzo.enabled=false;
            foreach(var raycaster in anterior.GetComponentsInChildren<GraphicRaycaster>(true))raycaster.enabled=false;
            float hp=c.Player.CurrentHealth;
            if(hp<vidaAnterior)danoHasta=Time.unscaledTime+.35f;vidaAnterior=hp;
            foreach(var borde in bordesDano)borde.color=new Color(.9f,.025f,.04f,Mathf.Clamp01((danoHasta-Time.unscaledTime)/.5f)*.3f);
            vida.text=$"{Mathf.CeilToInt(hp)} <size=17>HP</size>";barraVida.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,292*Mathf.Clamp01(hp/100));
            barraVida.color=Time.unscaledTime<danoHasta?new Color(1,.25f,.4f):Cian;
            int llenas=Mathf.CeilToInt(hp/(100f/3f));for(int i=0;i<3;i++)vidas[i].sprite=i<llenas?corazones[0]:corazones[1];
            puntos.text=anterior.score.Score.ToString("D6");eco.text=reciclaje.EcoPoints+" ECO";
            oleada.text=$"{Mathf.Max(1,c.CurrentWave):00} <size=20><color=#698596>/ 12</color></size>";enemigos.text=c.AliveEnemies+" HOSTILES";
            var actual=c.Armas?.Actual;
            if(actual!=null)
            {
                nombreArma.text=actual.NombreVisible.ToUpperInvariant();municion.text=$"{actual.Municion:00} <size=24><color=#698596>/ {actual.CapacidadCargador:00}</color></size>";
                municion.color=actual.Municion==0?new Color(1,.35f,.43f):Blanco;
                barraRecarga.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,350*(actual.EstaRecargando?actual.ProgresoRecarga:(float)actual.Municion/actual.CapacidadCargador));
                for(int i=0;i<3;i++){ranuras[i].color=c.Armas.ObtenerArma(i)==actual?new Color(.035f,.17f,.23f,.96f):new Color(.018f,.038f,.068f,.85f);}
            }
            string state=c.CurrentState;
            bool fin=state=="GAME_OVER"||state=="VICTORY";
            bool entre=GameManager.Instance!=null&&GameManager.Instance.EntreOleadas;
            CambiarPantalla(menuInicial?"menu":fin?"end":c.EnPausa?"pause":tienda.Abierta?"shop":entre?"between":"");
            desplegar.gameObject.SetActive(false);
            reticula.gameObject.SetActive(state=="WAVE"&&!c.EnPausa);
            reticula.sprite=anterior.crosshair!=null?anterior.crosshair.sprite:mira;
            jefe.gameObject.SetActive(c.EsJefe&&state=="WAVE");barraJefe.gameObject.SetActive(c.EsJefe&&state=="WAVE"&&c.FraccionJefe>=0);
            jefe.text=c.NucleosJefe!=null?"RIFT GUARDIAN   /   "+c.NucleosJefe.Pista:"RIFT GUARDIAN";
            barraJefe.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,600*Mathf.Clamp01(c.FraccionJefe));
            aviso.text=state=="SCANNING"?"":state=="COUNTDOWN"?c.TextoCuenta:
                state=="WAVE"&&!string.IsNullOrEmpty(c.AnuncioOleada)?c.AnuncioOleada:"";
            ayuda.text=state=="WAVE"&&Cursor.lockState!=CursorLockMode.Locked&&!c.EnPausa?"CLIC EN EL ESCENARIO PARA APUNTAR  /  WASD PARA MOVERTE":"WASD  MOVER   /   SHIFT  CORRER   /   MOUSE  APUNTAR   /   ESC  PAUSA";
            recuperacion.gameObject.SetActive(reciclaje.Active&&!entre&&!fin);
            if(reciclaje.Active)
            {
                ayuda.text="E  RECOGER / ENTREGAR   �   WASD  MOVER   �   MANTEN CLIC DERECHO PARA MIRAR";

                pendiente.text=$"RECUPERACION ECO   /   {reciclaje.PendingCount} RESIDUOS   /   "+(reciclaje.Selected!=null?"LLEVALO A SU BASURERO Y PULSA E":"ACERCATE A UN RESIDUO Y PULSA E");
                confirmar.gameObject.SetActive(reciclaje.EsperandoColocacion);confirmar.interactable=reciclaje.PuedeConfirmarContenedores;
                compacto.gameObject.SetActive(reciclaje.EsperandoColocacion);
                for(int i=0;i<3;i++){categorias[i].gameObject.SetActive(reciclaje.ClasificacionCompacta);categorias[i].interactable=reciclaje.InputAvailable&&reciclaje.Selected!=null;}
                reubicar.gameObject.SetActive(false);
            }
            if(pantalla=="shop")
            {
                saldo.text=tienda.Saldo+" ECO";mensajeModal.text=new[]{"PLASMA","ELECTRICA","EXPLOSIVA"}[armaTienda]+"  /  "+tienda.Mensaje;
                for(int i=0;i<3;i++){compras[i].interactable=tienda.PuedeComprar(armaTienda,i);precios[i].text=tienda.Nivel(armaTienda,i)>=3?"NIVEL MAXIMO":$"NIVEL {tienda.Nivel(armaTienda,i)+1}   /   {tienda.Precio(armaTienda,i)} ECO";}
                curar.interactable=tienda.PuedeCurar;curar.GetComponentInChildren<TextMeshProUGUI>().text="RECUPERAR VIDA   /   "+tienda.PrecioCuracion+" ECO";
            }
        }

        static string Tiempo(float segundos){int s=Mathf.FloorToInt(segundos);return $"{s/60:00}:{s%60:00}";}
        void OnDestroy(){if(c!=null && c.Player!=null)c.Player.Changed-=AlCambiarVida;if(Lienzo!=null)Destroy(Lienzo.gameObject);if(portalRecortado!=null)Destroy(portalRecortado);}
    }
}
