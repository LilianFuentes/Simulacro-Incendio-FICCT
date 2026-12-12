using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class InstalarIncendioFICCT
{
    const string Carpeta = "Assets/Materiales/FICCT_Generados";
    [MenuItem("FICCT/4 - Instalar extintor, fuego y humo")]
    public static void Instalar()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Aviso("Deten Play primero."); return; }
        var escena = SceneManager.GetActiveScene();
        var edificio = GameObject.Find("Edificio_FICCT");
        var personas = Object.FindFirstObjectByType<PersonasFICCT>();
        var jugador = GameObject.Find("Jugador");
        if (escena.name != "Escenario_FICCT" || !edificio || !personas || !jugador) { Aviso("Abre Escenario_FICCT con las personas instaladas."); return; }
        var salud = jugador.GetComponent<SaludJugador>();
        var controlador = jugador.GetComponent<ControladorPrimeraPersona>();
        var fuegos = edificio.GetComponentsInChildren<Fuego>().OrderBy(f=>f.transform.position.y).ToArray();
        if (!salud || !controlador || !jugador.GetComponentInChildren<Camera>() || fuegos.Length < 2) { Aviso("Faltan el jugador, la salud, la camara o los dos focos originales."); return; }
        if (Object.FindFirstObjectByType<IncendioFICCT>()) { Aviso("Etapa 4 ya instalada. Presiona Play para probar."); return; }
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        var shaderPart = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (!shader || !shaderPart) { Aviso("No se encontraron los shaders URP. Revisa la configuracion de renderizado."); return; }
        if (!AssetDatabase.IsValidFolder(Carpeta)) AssetDatabase.CreateFolder("Assets/Materiales", "FICCT_Generados");
        var rojo = MaterialDe("Extintor_Rojo", shader, new Color(.76f,.035f,.025f));
        var gris = MaterialDe("Extintor_Gris", shader, new Color(.17f,.19f,.21f));
        var particulas = MaterialDe("Extintor_Particulas", shaderPart, Color.white);
        var obj = new GameObject("Sistema_Incendio_FICCT");
        Undo.RegisterCreatedObjectUndo(obj,"Instalar incendio FICCT");
        var sistema = obj.AddComponent<IncendioFICCT>();
        sistema.edificio=edificio.transform; sistema.personas=personas; sistema.salud=salud; sistema.controlador=controlador; sistema.originales=fuegos;
        sistema.rojo=rojo; sistema.gris=gris; sistema.particulas=particulas;
        // Acerca los focos originales a la puerta de sus respectivas aulas para facilitar la prueba.
        Undo.RecordObject(fuegos[0].transform,"Reubicar fuego pequeno");
        fuegos[0].transform.position=new Vector3(9,0,11.3f);
        Undo.RecordObject(fuegos[1].transform,"Reubicar fuego grande");
        fuegos[1].transform.position=new Vector3(27,14.4f,11.3f);
        PrefabUtility.RecordPrefabInstancePropertyModifications(fuegos[0].transform);
        PrefabUtility.RecordPrefabInstancePropertyModifications(fuegos[1].transform);
        EditorUtility.SetDirty(sistema);
        EditorSceneManager.MarkSceneDirty(escena); EditorSceneManager.SaveScene(escena); AssetDatabase.SaveAssets();
        Selection.activeGameObject=obj;
        Aviso("Etapa 4 instalada. Presiona Play. Extintor rojo a la derecha del jugador inicial (mira hacia el suelo): E para recoger. Clic izquierdo para rociar. Ctrl o C para agacharse. Fuego pequeno: aula izquierda de planta baja. Fuego grande: cuarto piso.");
    }
    static Material MaterialDe(string nombre,Shader shader,Color color)
    {
        string ruta=Carpeta+"/"+nombre+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (!m) { m=new Material(shader); m.name=nombre; AssetDatabase.CreateAsset(m,ruta); }
        if(m.HasProperty("_BaseColor")) m.SetColor("_BaseColor",color);
        if(m.HasProperty("_Color")) m.SetColor("_Color",color);
        EditorUtility.SetDirty(m); return m;
    }
    static void Aviso(string texto) { EditorUtility.DisplayDialog("FICCT",texto,"Aceptar"); }
}
