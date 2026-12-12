using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class InstalarSenalesFICCT
{
    [MenuItem("FICCT/6 - Instalar senales Shader Graph")]
    public static void Instalar()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) { Aviso("Deten Play primero."); return; }
        var escena=SceneManager.GetActiveScene();
        var personas=Object.FindFirstObjectByType<PersonasFICCT>();
        var rutas=Object.FindFirstObjectByType<RutasFICCT>();
        if(escena.name!="Escenario_FICCT" || !personas || !rutas) { Aviso("Abre Escenario_FICCT con la etapa 5 instalada."); return; }
        if(Object.FindFirstObjectByType<SenalesFICCT>()) { Aviso("Etapa 6 ya instalada."); return; }
        var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/SenalFICCT.shadergraph");
        if(!shader || shader.FindPropertyIndex("_ColorFICCT")<0) { Aviso("Crea y guarda Assets/SenalFICCT.shadergraph. Propiedad Color con Reference _ColorFICCT conectada a Fragment/Base Color."); return; }
        if(!shader.isSupported) { Aviso("El Shader Graph no es compatible. Revisa Console y el target Universal/Unlit."); return; }
        var a=GameObject.Find("Rotulo_SALIDA PRINCIPAL"); var b=GameObject.Find("Rotulo_SALIDA EMERGENCIA");
        if(!a || !b) { Aviso("No se encontraron los rotulos del edificio."); return; }
        var pa=a.transform.Find("Placa"); var pb=b.transform.Find("Placa");
        var ta=a.GetComponentInChildren<TextMesh>(); var tb=b.GetComponentInChildren<TextMesh>();
        if(!pa || !pb || !ta || !tb) { Aviso("Faltan las placas o textos de salida."); return; }
        var ra=pa.GetComponent<Renderer>(); var rb=pb.GetComponent<Renderer>();
        if(!ra || !rb) { Aviso("Faltan los renderers de las placas."); return; }
        const string path="Assets/Materiales/FICCT_Generados/SenalFICCT.mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!mat) { mat=new Material(shader); AssetDatabase.CreateAsset(mat,path); } else mat.shader=shader;
        mat.SetColor("_ColorFICCT",new Color(.04f,.60f,.15f,1f)); EditorUtility.SetDirty(mat);
        Undo.RecordObjects(new Object[]{ra,rb},"Asignar Shader Graph a senales"); ra.sharedMaterial=mat; rb.sharedMaterial=mat;
        var raiz=new GameObject("Sistema_Senales_FICCT"); Undo.RegisterCreatedObjectUndo(raiz,"Instalar senales FICCT");
        var s=raiz.AddComponent<SenalesFICCT>(); s.personas=personas; s.rutas=rutas; s.principal=ra; s.alternativa=rb; s.textoPrincipal=ta; s.textoAlternativa=tb;
        EditorUtility.SetDirty(ra); EditorUtility.SetDirty(rb); EditorUtility.SetDirty(s); AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(escena); EditorSceneManager.SaveScene(escena);
        Selection.activeGameObject=raiz;
        Aviso("Etapa 6 instalada. Senales verdes antes de la alarma, ambar parpadeante durante la emergencia y roja en la salida principal bloqueada. Presiona Play y activa la alarma.");
    }
    static void Aviso(string s) { EditorUtility.DisplayDialog("FICCT",s,"Aceptar"); }
}
