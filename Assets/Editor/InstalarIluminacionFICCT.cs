using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class InstalarIluminacionFICCT
{
    [MenuItem("FICCT/7 - Instalar iluminacion de emergencia")]
    public static void Instalar()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) { Aviso("Deten Play primero."); return; }
        var escena = SceneManager.GetActiveScene();
        var edificio = GameObject.Find("Edificio_FICCT");
        var personas = Object.FindFirstObjectByType<PersonasFICCT>();
        if(escena.name != "Escenario_FICCT" || !edificio || !personas || !Object.FindFirstObjectByType<SenalesFICCT>())
        { Aviso("Abre Escenario_FICCT con la etapa 6 instalada."); return; }
        if(Object.FindFirstObjectByType<IluminacionFICCT>()) { Aviso("Etapa 7 ya instalada."); return; }
        var normales = new List<Light>();
        for(int n=0;n<5;n++)
        {
            var nivel = edificio.transform.Find(n==0 ? "Planta_Baja" : "Piso_"+n);
            var grupo = nivel ? nivel.Find("Luces_Normales") : null;
            if(!grupo) { Aviso("No se encontraron las luces normales del nivel "+n); return; }
            normales.AddRange(grupo.GetComponentsInChildren<Light>(true));
        }
        if(normales.Count==0) { Aviso("No se encontraron luces normales."); return; }
        var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/SenalFICCT.shadergraph");
        if(!shader || !shader.isSupported || shader.FindPropertyIndex("_ColorFICCT")<0)
        { Aviso("Falta el Shader Graph de la etapa 6."); return; }
        const string ruta="Assets/Materiales/FICCT_Generados/Lampara_Emergencia_FICCT.mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if(!mat) { mat=new Material(shader); AssetDatabase.CreateAsset(mat,ruta); }
        mat.SetColor("_ColorFICCT",new Color(1f,.055f,.025f,1f));
        EditorUtility.SetDirty(mat);
        var raiz=new GameObject("Sistema_Iluminacion_FICCT");
        Undo.RegisterCreatedObjectUndo(raiz,"Instalar iluminacion FICCT");
        var luces=new List<Light>(); var indicadores=new List<Renderer>();
        for(int n=0;n<5;n++)
        {
            // Los niveles del constructor usan coordenadas locales absolutas, H=3.6 m.
            var grupo=new GameObject(n==0?"Emergencia_Planta_Baja":"Emergencia_Piso_"+n);
            grupo.transform.SetParent(raiz.transform,false);
            float y=n*3.6f+2.65f;
            foreach(float x in new[]{8f,18f,28f})
                Lampara(grupo.transform,edificio.transform.TransformPoint(new Vector3(x,y,8f)),"Pasillo",mat,luces,indicadores);
            foreach(float x in new[]{2f,34f})
                Lampara(grupo.transform,edificio.transform.TransformPoint(new Vector3(x,y,8f)),"Escalera",mat,luces,indicadores);
        }
        Lampara(raiz.transform,edificio.transform.TransformPoint(new Vector3(15f,2.5f,2f)),"Salida_Principal",mat,luces,indicadores);
        Lampara(raiz.transform,edificio.transform.TransformPoint(new Vector3(34.8f,2.5f,1.3f)),"Salida_Este",mat,luces,indicadores);
        var sistema=raiz.AddComponent<IluminacionFICCT>();
        sistema.personas=personas; sistema.normales=normales.ToArray(); sistema.emergencia=luces.ToArray(); sistema.indicadores=indicadores.ToArray();
        var sol=GameObject.Find("Directional Light");
        if(sol) { var l=sol.GetComponent<Light>(); if(l && l.type==LightType.Directional) sistema.luzExterior=l; }
        EditorUtility.SetDirty(sistema); AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(escena); EditorSceneManager.SaveScene(escena);
        Selection.activeGameObject=raiz;
        Aviso("Etapa 7 instalada. "+normales.Count+" luces normales y "+luces.Count+" luces de emergencia. Presiona Play, observa un pasillo y activa la alarma. Las luces normales se apagan y las rojas se encienden. No vuelvas a hornear NavMesh.");
    }
    static void Lampara(Transform padre,Vector3 pos,string nombre,Material mat,List<Light> luces,List<Renderer> indicadores)
    {
        var go=new GameObject("Luz_Roja_"+nombre); go.transform.SetParent(padre,false); go.transform.position=pos;
        var l=go.AddComponent<Light>(); l.type=LightType.Point; l.color=new Color(1f,.12f,.075f); l.range=7.5f; l.intensity=3f; l.shadows=LightShadows.None; l.enabled=false; luces.Add(l);
        var indicador=GameObject.CreatePrimitive(PrimitiveType.Sphere); indicador.name="Indicador_Rojo"; indicador.transform.SetParent(go.transform,false); indicador.transform.localScale=Vector3.one*.24f;
        Object.DestroyImmediate(indicador.GetComponent<Collider>());
        var r=indicador.GetComponent<Renderer>(); r.sharedMaterial=mat; r.enabled=false; indicadores.Add(r);
    }
    static void Aviso(string mensaje) { EditorUtility.DisplayDialog("FICCT",mensaje,"Aceptar"); }
}
