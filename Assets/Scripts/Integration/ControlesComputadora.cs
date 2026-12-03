using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

namespace RiftHuntersAR.Integration
{
    // Controles de escritorio compartidos; se activan solo en modo computadora.
    public sealed class ControlesComputadora : MonoBehaviour
    {
        private const float SensibilidadRaton = 0.12f;
        private const float VelocidadFlechas = 70f;

        private ARPrototypeController controlador;
        private float giroHorizontal;
        private float giroVertical;
        private bool giroListo;
        private GUIStyle estiloAyuda;
        private MovimientoPC movimiento;

        public void Unir(ARPrototypeController valor)
        {
            controlador = valor;
            if (gameObject.scene.name == "PCGame")
            {
                var origen = controlador.CamaraJuego.transform.root.gameObject;
                movimiento = origen.GetComponent<MovimientoPC>() ?? origen.AddComponent<MovimientoPC>();
                movimiento.Configurar(controlador);
            }
        }

        private bool EnCombate => controlador.CurrentState == "WAVE" && !controlador.EnPausa;
        private bool Terminada => controlador.CurrentState == "GAME_OVER" || controlador.CurrentState == "VICTORY";

        private void Update()
        {
            if (controlador == null || !controlador.ModoComputadora) return;
            if (!Application.isFocused)
            {
                SoltarCursor();
                return;
            }
            PrepararGiro();
            Keyboard teclado = Keyboard.current;
            Mouse raton = Mouse.current;

            if (teclado != null)
            {
                if (teclado.pKey.wasPressedThisFrame || teclado.escapeKey.wasPressedThisFrame)
                    controlador.CambiarPausaPrueba();
                if (Terminada && (teclado.enterKey.wasPressedThisFrame || teclado.numpadEnterKey.wasPressedThisFrame))
                    controlador.ReintentarPrueba();
            }

            if (!EnCombate)
            {
                var residuos=controlador.GetComponent<RiftHuntersAR.Recycling.RecyclingGameplay>();
                if(teclado!=null && residuos!=null && residuos.Active)
                {
                    if(raton!=null && raton.rightButton.isPressed)
                    {
                        giroHorizontal+=raton.delta.ReadValue().x*SensibilidadRaton;
                        giroVertical-=raton.delta.ReadValue().y*SensibilidadRaton;
                        Girar();
                    }
                    if(teclado.eKey.wasPressedThisFrame)
                    {
                        if(residuos.Selected!=null)
                        {
                            RiftHuntersAR.Recycling.RecycleStation cercana=null;float distancia=2.8f;
                            foreach(var estacion in residuos.Stations)
                            {
                                float d=Vector3.Distance(controlador.CamaraJuego.transform.position,estacion.transform.position);
                                if(d<distancia){distancia=d;cercana=estacion;}
                            }
                            if(cercana!=null)residuos.Classify(cercana);
                        }
                        else
                        {
                            RiftHuntersAR.Recycling.RecyclableItem cercano=null;float distancia=2.7f;
                            foreach(var item in residuos.Items)
                            {
                                if(item==null || !item.Classifiable || !item.IsSettled)continue;
                                float d=Vector3.Distance(controlador.CamaraJuego.transform.position,item.transform.position);
                                if(d<distancia){distancia=d;cercano=item;}
                            }
                            if(cercano!=null)residuos.Select(cercano);
                        }
                    }
                }
                movimiento?.Mover(EntradaMovimiento(teclado), teclado != null && (teclado.leftShiftKey.isPressed || teclado.rightShiftKey.isPressed), Time.deltaTime);
                SoltarCursor();
                return;
            }

            bool capturado = Cursor.lockState == CursorLockMode.Locked;
            if (!capturado)
            {
                if (raton != null && raton.leftButton.wasPressedThisFrame
                    && (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
                    CapturarCursor();
            }
            else if (raton != null)
            {
                if (raton.leftButton.wasPressedThisFrame) controlador.DispararPrueba();
                Vector2 movimiento = raton.delta.ReadValue();
                giroHorizontal += movimiento.x * SensibilidadRaton;
                giroVertical -= movimiento.y * SensibilidadRaton;
                float rueda = raton.scroll.ReadValue().y;
                if (rueda > 0.1f) controlador.CambiarArma(1);
                else if (rueda < -0.1f) controlador.CambiarArma(-1);
            }

            if (teclado != null)
            {
                if (teclado.spaceKey.wasPressedThisFrame) controlador.DispararPrueba();
                if (teclado.rKey.wasPressedThisFrame) controlador.RecargarPrueba();
                if (teclado.digit1Key.wasPressedThisFrame || teclado.numpad1Key.wasPressedThisFrame) controlador.SeleccionarArma(0);
                if (teclado.digit2Key.wasPressedThisFrame || teclado.numpad2Key.wasPressedThisFrame) controlador.SeleccionarArma(1);
                if (teclado.digit3Key.wasPressedThisFrame || teclado.numpad3Key.wasPressedThisFrame) controlador.SeleccionarArma(2);
                float horizontal = (teclado.rightArrowKey.isPressed || (movimiento == null && teclado.dKey.isPressed) ? 1 : 0)
                    - (teclado.leftArrowKey.isPressed || (movimiento == null && teclado.aKey.isPressed) ? 1 : 0);
                float vertical = (teclado.upArrowKey.isPressed || (movimiento == null && teclado.wKey.isPressed) ? 1 : 0)
                    - (teclado.downArrowKey.isPressed || (movimiento == null && teclado.sKey.isPressed) ? 1 : 0);
                giroHorizontal += horizontal * VelocidadFlechas * Time.deltaTime;
                giroVertical -= vertical * VelocidadFlechas * Time.deltaTime;
                movimiento?.Mover(EntradaMovimiento(teclado),
                    teclado.leftShiftKey.isPressed || teclado.rightShiftKey.isPressed, Time.deltaTime);
            }
            else movimiento?.Mover(Vector2.zero, false, Time.deltaTime);

            Girar();
        }

        private static Vector2 EntradaMovimiento(Keyboard teclado) => teclado == null ? Vector2.zero : new Vector2(
            (teclado.dKey.isPressed ? 1 : 0) - (teclado.aKey.isPressed ? 1 : 0),
            (teclado.wKey.isPressed ? 1 : 0) - (teclado.sKey.isPressed ? 1 : 0));

        private void Girar()
        {
            PrepararGiro();
            giroVertical = Mathf.Clamp(giroVertical, -60f, 60f);
            controlador.CamaraJuego.transform.rotation = Quaternion.Euler(giroVertical, giroHorizontal, 0f);
        }

        private void PrepararGiro()
        {
            if (!giroListo)
            {
                Vector3 angulos = controlador.CamaraJuego.transform.eulerAngles;
                giroHorizontal = angulos.y;
                giroVertical = angulos.x > 180f ? angulos.x - 360f : angulos.x;
                giroListo = true;
            }
        }

        private static void CapturarCursor()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private static void SoltarCursor()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void OnDisable() => SoltarCursor();

        private void OnApplicationFocus(bool enfocado)
        {
            if (!enfocado) SoltarCursor();
        }

        private void OnGUI()
        {
            if (controlador == null || !controlador.ModoComputadora) return;
            if (movimiento != null) return; // PCGame tiene su propio HUD, sin cajas IMGUI.
            estiloAyuda ??= new GUIStyle(GUI.skin.box) { fontSize = 14, alignment = TextAnchor.MiddleLeft, wordWrap = true };
            string texto = controlador.CurrentState switch
            {
                "SCANNING" => "Enter o clic: colocar el portal",
                "GAME_OVER" or "VICTORY" => "Enter: reintentar",
                "PORTAL_PLACED" or "COUNTDOWN" => "Prepárate: al empezar, haz clic para apuntar con el mouse",
                _ => Cursor.lockState == CursorLockMode.Locked
                    ? "Mouse o flechas/WASD: apuntar | Clic o Espacio: disparar | R: recargar | 1/2/3 o rueda: arma | P o Esc: pausa"
                    : controlador.EnPausa ? "PAUSA | P o Esc: seguir" : "Haz clic en el juego para apuntar con el mouse",
            };
            GUI.Box(new Rect(10, Screen.height - 50, Mathf.Min(Screen.width - 20, 820), 40), texto, estiloAyuda);
        }
    }
}
