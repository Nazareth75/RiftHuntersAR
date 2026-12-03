using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.ARFoundation;
using RiftHuntersAR.AR;
using RiftHuntersAR.UI.Visual;
using TMPro;

namespace RiftHuntersAR.Integration.Editor
{
    public static class EscenarioPCBuilder
    {
        const string Escena = "Assets/Scenes/Gameplay/PCGame.unity";
        const string Carpeta = "Assets/Scenes/Gameplay/PCMaterials";

        public static void ConfigurarInterfaz()
        {
            var escena = EditorSceneManager.OpenScene(Escena);
            var controlador = UnityEngine.Object.FindFirstObjectByType<ARPrototypeController>();
            var interfaz = controlador.GetComponent<InterfazPC>() ?? controlador.gameObject.AddComponent<InterfazPC>();
            const string arte = "Assets/Art/UI/Approved/";
            interfaz.fuente = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            interfaz.portal = AssetDatabase.LoadAssetAtPath<Sprite>(arte + "icon_portal.png");
            interfaz.mira = AssetDatabase.LoadAssetAtPath<Sprite>(arte + "crosshair_normal.png");
            interfaz.iconosArmas = new[] { "icon_plasma", "icon_electrica", "icon_energia_pesada" }.Select(n => AssetDatabase.LoadAssetAtPath<Sprite>(arte+n+".png")).ToArray();
            interfaz.corazones = new[] { "heart_full", "heart_empty" }.Select(n => AssetDatabase.LoadAssetAtPath<Sprite>(arte+n+".png")).ToArray();
            if (interfaz.fuente == null || interfaz.portal == null || interfaz.mira == null || interfaz.iconosArmas.Any(s=>s==null) || interfaz.corazones.Any(s=>s==null))
                throw new Exception("Faltan recursos de la interfaz PC");
            EditorUtility.SetDirty(interfaz);
            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
        }

        [MenuItem("Rift Hunters/PC/Preparar escenario")]
        public static void Preparar()
        {
            var escena = EditorSceneManager.OpenScene(Escena);
            var controlador = UnityEngine.Object.FindFirstObjectByType<ARPrototypeController>();
            if (controlador == null) throw new Exception("PCGame no tiene controlador");
            var datos = new SerializedObject(controlador);
            if (!datos.FindProperty("modoComputadoraEscena").boolValue)
                throw new Exception("PCGame debe conservar el modo PC de Jose");

            var previo = GameObject.Find("Escenario PC");
            if (previo != null) UnityEngine.Object.DestroyImmediate(previo);
            if (!AssetDatabase.IsValidFolder(Carpeta))
                AssetDatabase.CreateFolder("Assets/Scenes/Gameplay", "PCMaterials");
            var suelo = Material("Suelo", new Color(.07f, .11f, .16f));
            var muro = Material("Muros", new Color(.10f, .16f, .23f));
            var cian = Material("Guias", new Color(.08f, .68f, .76f));
            var raiz = new GameObject("Escenario PC");
            var camara = controlador.CamaraJuego;
            float altura = camara.transform.position.y - 1.6f;
            Vector3 centro = new Vector3(camara.transform.position.x, altura, camara.transform.position.z);
            raiz.transform.position = centro;

            Caja(raiz.transform, "Piso", new Vector3(0, -.15f, 0), new Vector3(26, .3f, 26), suelo);
            Caja(raiz.transform, "Fondo", new Vector3(0, 2, 13), new Vector3(26, 4, .3f), muro);
            Caja(raiz.transform, "Lateral izquierdo", new Vector3(-13, 2, 0), new Vector3(.3f, 4, 26), muro);
            Caja(raiz.transform, "Lateral derecho", new Vector3(13, 2, 0), new Vector3(.3f, 4, 26), muro);
            Caja(raiz.transform, "Fondo posterior", new Vector3(0, 2, -13), new Vector3(26, 4, .3f), muro);
            for (int i = -12; i <= 12; i += 3)
            {
                Caja(raiz.transform, "Guia piso X " + i, new Vector3(i, .005f, 0), new Vector3(.025f, .01f, 26), cian, false);
                Caja(raiz.transform, "Guia piso Z " + i, new Vector3(0, .005f, i), new Vector3(26, .01f, .025f), cian, false);
            }
            var luz = new GameObject("Luz de relleno PC").AddComponent<Light>();
            luz.transform.SetParent(raiz.transform, false);
            luz.transform.rotation = Quaternion.Euler(45, -30, 0);
            luz.type = LightType.Directional;
            luz.color = new Color(.72f, .88f, 1f);
            luz.intensity = .7f;
            luz.shadows = LightShadows.None;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.45f, .5f, .6f);
            camara.clearFlags = CameraClearFlags.SolidColor;
            camara.backgroundColor = new Color(.025f, .04f, .075f);
            // En esta escena el fondo es 3D; los componentes de ARGame no se tocan.
            foreach (var fondo in camara.GetComponents<ARCameraBackground>()) fondo.enabled = false;
            foreach (var gestor in camara.GetComponents<ARCameraManager>()) gestor.enabled = false;
            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
            AssetDatabase.SaveAssets();
            Validar();
        }

        static Material Material(string nombre, Color color)
        {
            string ruta = Carpeta + "/" + nombre + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (material == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) throw new Exception("Falta shader URP Lit");
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, ruta);
            }
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", .15f);
            EditorUtility.SetDirty(material);
            return material;
        }

        static void Caja(Transform raiz, string nombre, Vector3 posicion, Vector3 escala, Material material, bool colision = true)
        {
            var objeto = GameObject.CreatePrimitive(PrimitiveType.Cube);
            objeto.name = nombre;
            objeto.transform.SetParent(raiz, false);
            objeto.transform.localPosition = posicion;
            objeto.transform.localScale = escala;
            objeto.GetComponent<Renderer>().sharedMaterial = material;
            if (!colision) UnityEngine.Object.DestroyImmediate(objeto.GetComponent<Collider>());
        }

        [MenuItem("Rift Hunters/PC/Validar escenario")]
        public static void Validar()
        {
            var escena = EditorSceneManager.OpenScene(Escena);
            var raiz = escena.GetRootGameObjects().SingleOrDefault(o => o.name == "Escenario PC");
            if (raiz == null || raiz.transform.Find("Piso") == null) throw new Exception("Falta piso PC");
            if (raiz.GetComponentsInChildren<Light>().Length == 0) throw new Exception("Falta luz PC");
            if (raiz.GetComponentsInChildren<PortalSpawnPoint>().Length != 0) throw new Exception("No duplicar portal");
            if (raiz.GetComponentsInChildren<Renderer>().Any(r => r.sharedMaterial == null)) throw new Exception("Falta material");
            var controlador = UnityEngine.Object.FindFirstObjectByType<ARPrototypeController>();
            if (!new SerializedObject(controlador).FindProperty("modoComputadoraEscena").boolValue) throw new Exception("Falta modo PC");
            Directory.CreateDirectory("Temp");
            File.WriteAllText("Library/ValidacionPC.txt", "PASS: PCGame con modo PC, piso, luz y materiales; sin portal duplicado.\n");
            Debug.Log("PASS escenario PC");
        }

        public static void Vista()
        {
            EditorSceneManager.OpenScene(Escena);
            var camara = UnityEngine.Object.FindFirstObjectByType<ARPrototypeController>().CamaraJuego;
            camara.aspect = 16f / 9f;
            camara.transform.rotation = Quaternion.Euler(12, 0, 0);
            var destino = new RenderTexture(1280, 720, 24);
            destino.Create();
            var solicitud = new RenderPipeline.StandardRequest { destination = destino };
            RenderPipeline.SubmitRenderRequest(camara, solicitud);
            var anterior = RenderTexture.active;
            RenderTexture.active = destino;
            var imagen = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            imagen.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            imagen.Apply();
            Directory.CreateDirectory("Temp");
            File.WriteAllBytes("Library/PCGame.png", imagen.EncodeToPNG());
            RenderTexture.active = anterior;
            UnityEngine.Object.DestroyImmediate(imagen);
            destino.Release();
            UnityEngine.Object.DestroyImmediate(destino);
        }
    }
}
