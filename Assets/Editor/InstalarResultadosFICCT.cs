using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class InstalarResultadosFICCT
{
    [MenuItem("FICCT/8 - Instalar resultados y reinicio")]
    public static void Instalar()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) { Aviso("Deten Play antes de instalar."); return; }
        var escena=SceneManager.GetActiveScene();
        var personas=Object.FindFirstObjectByType<PersonasFICCT>();
        var salud=Object.FindFirstObjectByType<SaludJugador>();
        var controlador=Object.FindFirstObjectByType<ControladorPrimeraPersona>();
        var incendio=Object.FindFirstObjectByType<IncendioFICCT>();
        if(escena.name!="Escenario_FICCT" || !personas || !salud || !controlador || !incendio || !personas.puntoEncuentro || !Object.FindFirstObjectByType<IluminacionFICCT>())
        { Aviso("Abre Escenario_FICCT con las etapas anteriores instaladas."); return; }
        var r=Object.FindFirstObjectByType<ResultadosFICCT>();
        if(!r)
        {
            var g=new GameObject("Sistema_Resultados_FICCT"); Undo.RegisterCreatedObjectUndo(g,"Instalar resultados FICCT");
            r=g.AddComponent<ResultadosFICCT>();
        }
        Undo.RecordObject(r,"Configurar resultados FICCT");
        r.personas=personas; r.salud=salud; r.controlador=controlador; r.incendio=incendio;
        EditorUtility.SetDirty(r);
        var lista=EditorBuildSettings.scenes.Where(x=>x.path!=escena.path).ToList();
        lista.Insert(0,new EditorBuildSettingsScene(escena.path,true)); EditorBuildSettings.scenes=lista.ToArray();
        EditorSceneManager.MarkSceneDirty(escena); EditorSceneManager.SaveScene(escena); AssetDatabase.SaveAssets();
        Selection.activeGameObject=r.gameObject;
        Aviso("Etapa 8 instalada. Presiona Play. En el patio verde, pulsa F para finalizar; exito si estas a salvo y rescataste a las tres personas. Si pierdes la vida, aparece el resultado automaticamente. R o boton para reiniciar. No vuelvas a hornear NavMesh.");
    }
    static void Aviso(string texto) { EditorUtility.DisplayDialog("FICCT",texto,"Aceptar"); }
}
