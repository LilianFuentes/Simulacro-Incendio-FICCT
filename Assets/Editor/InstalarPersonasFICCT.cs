using System.Reflection;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using Unity.AI.Navigation;

// Colocar en Assets/Editor. No sustituye el constructor del edificio.
public static class InstalarPersonasFICCT
{
    [MenuItem("FICCT/3 - Instalar personas y rescates")]
    public static void Instalar()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) { Aviso("Deten Play antes de instalar."); return; }
        var escena=SceneManager.GetActiveScene();
        var edificio=GameObject.Find("Edificio_FICCT"); var jugador=GameObject.Find("Jugador");
        var gestor=Object.FindFirstObjectByType<GestorEmergencia>();
        if(escena.name!="Escenario_FICCT" || !edificio || !jugador || !gestor) { Aviso("Abre Escenario_FICCT."); return; }
        var superficie=edificio.GetComponent<NavMeshSurface>();
        if(!superficie || !superficie.navMeshData) { Aviso("Ejecuta FICCT/2 para hornear NavMesh primero."); return; }
        if(Object.FindFirstObjectByType<PersonasFICCT>()) { Aviso("El sistema de personas ya esta instalado."); return; }
        var marcas=edificio.transform.Find("Marcadores_Generales");
        if(!marcas || !marcas.Find("PuntoEncuentro_FICCT") || !marcas.Find("Salida_Principal") || !marcas.Find("Salida_Emergencia")) { Aviso("Faltan marcadores del constructor."); return; }
        var campo=typeof(GestorEmergencia).GetField("alIniciarEmergencia",BindingFlags.Instance|BindingFlags.NonPublic);
        var evento=campo?.GetValue(gestor) as UnityEvent;
        if(evento==null) { Aviso("No se encontro el evento original de emergencia."); return; }
        var obj=new GameObject("Sistema_Personas_FICCT");
        Undo.RegisterCreatedObjectUndo(obj,"Instalar personas FICCT");
        var sistema=obj.AddComponent<PersonasFICCT>();
        sistema.edificio=edificio.transform; sistema.jugador=jugador.transform; sistema.gestor=gestor;
        sistema.puntoEncuentro=marcas.Find("PuntoEncuentro_FICCT"); sistema.salidaPrincipal=marcas.Find("Salida_Principal"); sistema.salidaEmergencia=marcas.Find("Salida_Emergencia");
        // Pulsador visible delante del jugador al iniciar la partida, sin bloquear el pasillo.
        var boton=GameObject.CreatePrimitive(PrimitiveType.Cube); boton.name="Pulsador_Alarma_E"; boton.transform.SetParent(obj.transform,false); boton.transform.position=new Vector3(15,1.2f,6.1f); boton.transform.localScale=new Vector3(.33f,.38f,.12f);
        Object.DestroyImmediate(boton.GetComponent<Collider>());
        var mat=AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/FICCT_Generados/Salmon_Fachada.mat");
        if(mat) boton.GetComponent<Renderer>().sharedMaterial=mat;
        sistema.pulsador=boton.transform;
        var rotulo=new GameObject("Rotulo_Alarma"); rotulo.transform.SetParent(obj.transform,false); rotulo.transform.position=new Vector3(15,1.65f,6.1f); rotulo.transform.rotation=Quaternion.Euler(0,180,0);
        var texto=rotulo.AddComponent<TextMesh>(); texto.text="ALARMA [E]"; texto.anchor=TextAnchor.MiddleCenter; texto.alignment=TextAlignment.Center; texto.characterSize=.12f; texto.fontSize=48; texto.color=Color.red;
        Undo.RecordObject(gestor,"Conectar personas a alarma");
        UnityEventTools.AddPersistentListener(evento,sistema.ActivarEmergencia);
        EditorUtility.SetDirty(gestor); EditorUtility.SetDirty(sistema);
        EditorSceneManager.MarkSceneDirty(escena); EditorSceneManager.SaveScene(escena);
        Selection.activeGameObject=obj;
        Aviso("Sistema instalado. Presiona Play. Se intentaran crear 23 personas. E activa la alarma y ayuda a personas atrapadas o desorientadas. Revisa Console y el contador.");
    }
    static void Aviso(string texto) { EditorUtility.DisplayDialog("FICCT",texto,"Aceptar"); }
}
