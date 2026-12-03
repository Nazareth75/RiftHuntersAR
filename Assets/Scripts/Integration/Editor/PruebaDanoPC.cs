using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using RiftHuntersAR.UI.Visual;
namespace RiftHuntersAR.Integration.Editor
{
 [InitializeOnLoad] public static class PruebaDanoPC
 {
  static double inicio, siguiente;static bool arranco;
  static PruebaDanoPC(){EditorApplication.update+=Tick;}
  public static void Ejecutar(){File.WriteAllText("Library/PruebaDano.txt","Inicio dano real\n");SessionState.SetBool("DanoRealPC",true);EditorSceneManager.OpenScene("Assets/Scenes/Gameplay/PCGame.unity");EditorApplication.isPlaying=true;}
  static void Tick()
  {
   if(!SessionState.GetBool("DanoRealPC",false)||!EditorApplication.isPlaying)return;
   var c=UnityEngine.Object.FindFirstObjectByType<ARPrototypeController>();if(c==null||Time.time<1)return;
   if(!arranco){c.GetComponent<InterfazPC>().IniciarJuego();inicio=EditorApplication.timeSinceStartup;arranco=true;}
   double ahora=EditorApplication.timeSinceStartup;
   if(ahora>siguiente)
   {
    siguiente=ahora+1;
    string enemigos=string.Join(";",UnityEngine.Object.FindObjectsByType<RiftHunters.Combate.Enemigo>(FindObjectsSortMode.None).Select(e=>$"{e.name} pos={e.transform.position} v={e.Velocidad} preparando={e.PreparandoAtaque} activo={e.enabled}"));
    File.AppendAllText("Library/PruebaDano.txt",$"t={ahora-inicio:F1} state={c.CurrentState} hp={c.Player.CurrentHealth} cam={c.CamaraJuego.transform.position} pause={c.Generador.EstaPausado} enemigos={enemigos}\n");
   }
   if(c.CurrentState=="GAME_OVER" || ahora-inicio>40)
   {
    bool bien=c.CurrentState=="GAME_OVER";
    File.AppendAllText("Library/PruebaDano.txt",bien?$"PASS ataques reales hasta Game Over, vida final={c.Player.CurrentHealth}\n":"FAIL no llego a Game Over\n");
    SessionState.SetBool("DanoRealPC",false);EditorApplication.isPlaying=false;EditorApplication.delayCall+=()=>EditorApplication.Exit(bien?0:1);
   }
  }
 }
}
