using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public static class InstalarRutasFICCT
{
    [MenuItem("FICCT/5 - Instalar bloqueo de rutas")]
    public static void Instalar()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) { Aviso("Deten Play primero."); return; }
        var escena=SceneManager.GetActiveScene();
        var personas=Object.FindFirstObjectByType<PersonasFICCT>();
        if(escena.name!="Escenario_FICCT" || !personas || !personas.salidaPrincipal || !personas.salidaEmergencia || !Object.FindFirstObjectByType<IncendioFICCT>()) { Aviso("Abre Escenario_FICCT con las etapas 3 y 4 instaladas."); return; }
        if(Object.FindFirstObjectByType<RutasFICCT>()) { Aviso("Etapa 5 ya instalada."); return; }
        var raiz=new GameObject("Sistema_Rutas_FICCT");
        Undo.RegisterCreatedObjectUndo(raiz,"Instalar bloqueo de rutas");
        var sistema=raiz.AddComponent<RutasFICCT>(); sistema.personas=personas;
        var derrumbe=new GameObject("Derrumbe_Salida_Principal"); derrumbe.transform.SetParent(raiz.transform,false);
        derrumbe.transform.position=personas.salidaPrincipal.position+Vector3.up*.95f;
        var obstaculo=derrumbe.AddComponent<NavMeshObstacle>(); obstaculo.shape=NavMeshObstacleShape.Box;
        obstaculo.size=new Vector3(5.4f,1.9f,1.35f); obstaculo.carving=true; obstaculo.carveOnlyStationary=false;
        var col=derrumbe.AddComponent<BoxCollider>(); col.size=obstaculo.size;
        var gris=AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/FICCT_Generados/Extintor_Gris.mat");
        var blanco=AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/FICCT_Generados/Blanco.mat");
        var rojo=AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/FICCT_Generados/Extintor_Rojo.mat");
        for(int i=0;i<6;i++)
        {
            var bloque=GameObject.CreatePrimitive(PrimitiveType.Cube); bloque.name="Escombro_"+(i+1); bloque.transform.SetParent(derrumbe.transform,false);
            bloque.transform.localPosition=new Vector3(-2.25f+i*.9f,-.15f+(i%2)*.13f,0);
            bloque.transform.localScale=new Vector3(.99f,1.65f,1.15f); bloque.transform.localRotation=Quaternion.Euler(0,(i%2==0?9:-9),i%2==0?5:-5);
            Object.DestroyImmediate(bloque.GetComponent<Collider>()); if(gris && blanco) bloque.GetComponent<Renderer>().sharedMaterial=i%2==0?gris:blanco;
        }
        var barra=GameObject.CreatePrimitive(PrimitiveType.Cube); barra.name="Aviso_Rojo"; barra.transform.SetParent(derrumbe.transform,false); barra.transform.localPosition=new Vector3(0,.45f,.65f); barra.transform.localScale=new Vector3(4.8f,.32f,.08f); Object.DestroyImmediate(barra.GetComponent<Collider>()); if(rojo) barra.GetComponent<Renderer>().sharedMaterial=rojo;
        var texto=new GameObject("Rotulo_Bloqueado"); texto.transform.SetParent(derrumbe.transform,false); texto.transform.localPosition=new Vector3(0,.45f,.71f); texto.transform.localRotation=Quaternion.Euler(0,180,0);
        var tm=texto.AddComponent<TextMesh>(); tm.text="SALIDA BLOQUEADA"; tm.anchor=TextAnchor.MiddleCenter; tm.alignment=TextAlignment.Center; tm.characterSize=.15f; tm.fontSize=48; tm.color=Color.white;
        derrumbe.SetActive(false); sistema.derrumbe=derrumbe;
        Undo.RecordObject(personas,"Conectar bloqueo de rutas"); personas.bloqueo=sistema; EditorUtility.SetDirty(personas); EditorUtility.SetDirty(sistema);
        EditorSceneManager.MarkSceneDirty(escena); EditorSceneManager.SaveScene(escena); Selection.activeGameObject=raiz;
        Aviso("Etapa 5 instalada. Presiona Play, activa la alarma y observa la salida principal (8 segundos). El derrumbe bloquea el acceso central y los NPC recalculan hacia la salida este. Revisa el contador de rutas y Console. No vuelvas a hornear NavMesh.");
    }
    static void Aviso(string s) { EditorUtility.DisplayDialog("FICCT",s,"Aceptar"); }
}
