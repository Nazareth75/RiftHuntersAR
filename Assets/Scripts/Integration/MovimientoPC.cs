using UnityEngine;
using RiftHunters.Combate;
using RiftHuntersAR.AR;

namespace RiftHuntersAR.Integration
{
    // Se instala exclusivamente en PCGame. El origen XR se mueve junto a su camara.
    public sealed class MovimientoPC : MonoBehaviour
    {
        public const float Velocidad = 3.5f;
        public const float VelocidadCarrera = 5.5f;
        ARPrototypeController controlador;
        CharacterController motor;
        float caida;
        Vector3 inicio;
        bool estabaTerminada;
        Collider piso;
        Transform portalAjustado;
        GeneradorEnemigos generador;
        public CharacterController Motor => motor;

        public void Configurar(ARPrototypeController valor)
        {
            controlador = valor;
            motor = GetComponent<CharacterController>();
            if (motor == null) motor = gameObject.AddComponent<CharacterController>();
            motor.height = 1.75f;
            motor.radius = .28f;
            motor.center = transform.InverseTransformPoint(valor.CamaraJuego.transform.position) - Vector3.up * .75f;
            motor.stepOffset = .25f;
            motor.slopeLimit = 45;
            motor.skinWidth = .03f;
            piso = GameObject.Find("Escenario PC/Piso")?.GetComponent<Collider>();
            if (piso != null)
            {
                float baseCapsula = transform.TransformPoint(motor.center).y - motor.height * .5f;
                motor.enabled = false;
                transform.position += Vector3.up * (piso.bounds.max.y - baseCapsula + motor.skinWidth);
                motor.enabled = true;
            }
            inicio = transform.position;
            generador = valor.Generador;
            if (generador != null) generador.EnemigoGenerado += AjustarEnemigo;
        }

        void LateUpdate()
        {
            if (controlador == null || piso == null || controlador.PortalActivo == null) return;
            var reciclaje=controlador.GetComponent<RiftHuntersAR.Recycling.RecyclingGameplay>();
            if(reciclaje.Selected!=null)
                reciclaje.Selected.transform.position=controlador.CamaraJuego.transform.TransformPoint(new Vector3(.3f,-.3f,.7f));
            var portal = controlador.PortalActivo.transform;
            if (portal == portalAjustado) return;
            // Escala de PC y apoyo real de la geometria, conservando el prefab compartido de AR.
            var origen = portal.parent != null ? portal.parent : portal;
            var punto = piso.bounds.center + Vector3.forward * 5;
            punto.x=Mathf.Clamp(punto.x,piso.bounds.min.x+2,piso.bounds.max.x-2);
            punto.z=Mathf.Clamp(punto.z,piso.bounds.min.z+2,piso.bounds.max.z-2);
            origen.position=new Vector3(punto.x,piso.bounds.max.y,punto.z);
            if(ModeloDeIntegracion.MedirVisible(portal.gameObject,portal,out var medidas) && medidas.size.y>.001f)
                portal.localScale *= 1.6f / (medidas.size.y*Mathf.Abs(portal.lossyScale.y));
            if(ModeloDeIntegracion.MedirVisible(portal.gameObject,portal,out medidas))
                portal.position += Vector3.up * (piso.bounds.max.y-portal.TransformPoint(new Vector3(0,medidas.min.y,0)).y);
            var spawn=controlador.PortalActivo.SpawnPoint;
            spawn.position=new Vector3(spawn.position.x,piso.bounds.max.y,spawn.position.z);
            if(origen.GetComponent<SueloCombateAR>()==null)origen.gameObject.AddComponent<SueloCombateAR>();
            portalAjustado = portal;
        }

        void AjustarEnemigo(Enemigo enemigo)
        {
            int oleada=RiftHunters.Game.GameManager.Instance!=null?RiftHunters.Game.GameManager.Instance.NumeroOleada:1;
            enemigo.ConfigurarEstadisticas(enemigo.VidaMaxima,Mathf.Max(1.15f,enemigo.Velocidad*2f)*(1f+.09f*(oleada-1)),enemigo.DanoAtaque,enemigo.Puntos);
            float altura=enemigo.GetComponent<NucleosJefe>()!=null?1.9f:enemigo.name.Contains("Tanque")?1.5f:enemigo.name.Contains("Rapido")?1.05f:1.25f;
            if(ModeloDeIntegracion.MedirVisible(enemigo.gameObject,enemigo.transform,out var medidas) && medidas.size.y>.001f)
                enemigo.transform.localScale *= altura/(medidas.size.y*Mathf.Abs(enemigo.transform.lossyScale.y));
        }

        void OnDestroy(){if(generador!=null)generador.EnemigoGenerado-=AjustarEnemigo;}

        public void Mover(Vector2 entrada, bool correr, float delta)
        {
            if (controlador == null || motor == null || !motor.enabled) return;
            string estado = controlador.CurrentState;
            bool terminada = estado == "GAME_OVER" || estado == "VICTORY";
            if (estabaTerminada && !terminada)
            {
                motor.enabled = false;
                transform.position = inicio;
                motor.enabled = true;
                caida = 0;
            }
            estabaTerminada = terminada;
            if (controlador.GetComponent<RiftHuntersAR.UI.Visual.InterfazPC>()?.MenuInicial == true) return;
            if (terminada || controlador.EnPausa || !controlador.SeguimientoDisponible) return;
            var adelante = controlador.CamaraJuego.transform.forward;
            adelante.y = 0;
            if (adelante.sqrMagnitude < .001f) adelante = Vector3.forward;
            adelante.Normalize();
            var derecha = Vector3.Cross(Vector3.up, adelante);
            entrada = Vector2.ClampMagnitude(entrada, 1);
            var desplazamiento = (adelante * entrada.y + derecha * entrada.x) * (correr ? VelocidadCarrera : Velocidad);
            caida = motor.isGrounded && caida < 0 ? -2f : Mathf.Max(caida - 20f * delta, -30f);
            motor.Move((desplazamiento + Vector3.up * caida) * delta);
        }
    }
}
