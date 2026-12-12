// Unity 6000.4.9f1 / URP / AI Navigation 2.0.16.
// Colocar en Assets/Editor/ConstruirFICCT.cs y sustituir la version anterior.
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.AI.Navigation;

public static class ConstruirFICCT
{
    const string RutaEscena = "Assets/Scenes/Escenario_FICCT.unity";
    const string RutaMateriales = "Assets/Materiales/FICCT_Generados";
    const string RutaNav = RutaMateriales + "/NavMesh_FICCT.asset";
    const string Nombre = "Edificio_FICCT";
    const float H = 3.6f;
    static Material blanco, piso, azul, salmon, vidrio, gris, metal, negro, madera, ladrillo, verde, pantalla;

    [MenuItem("FICCT/1 - Construir edificio de cinco niveles")]
    public static void Construir()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Aviso("Deten Play antes de construir."); return; }
        Scene origen = SceneManager.GetActiveScene();
        if (origen.path == RutaEscena || AssetDatabase.LoadAssetAtPath<SceneAsset>(RutaEscena) != null)
        { Aviso("Escenario_FICCT ya existe. Abre esa escena desde Assets/Scenes. No se sobreescribira."); return; }
        if (GameObject.Find("Edificio") == null || GameObject.Find("Jugador") == null || string.IsNullOrEmpty(origen.path))
        { Aviso("Abre primero la escena Escenario original."); return; }
        if (!EditorUtility.DisplayDialog("FICCT", "Se creara Escenario_FICCT como copia. Se conservara la escena original. El edificio nuevo tendra planta baja y cuatro pisos.", "Construir", "Cancelar")) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!EditorSceneManager.SaveScene(origen, RutaEscena, true)) { Aviso("No se pudo crear la copia de la escena."); return; }
        Scene escena = EditorSceneManager.OpenScene(RutaEscena, OpenSceneMode.Single);
        Materiales();
        GameObject anterior = GameObject.Find("Edificio");
        GameObject jugador = GameObject.Find("Jugador");
        // Conserva componentes y UnityEvents del ejercicio original.
        Fuego[] fuegos = UnityEngine.Object.FindObjectsByType<Fuego>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        Transform raiz = Grupo(Nombre, null);
        Transform incendios = Grupo("Focos_Originales", raiz);
        for (int i=0; i<fuegos.Length; i++)
        {
            fuegos[i].transform.SetParent(incendios, true);
            fuegos[i].transform.position = i == 0 ? new Vector3(9,0,14.5f) : new Vector3(27,4*H,14.5f);
        }
        anterior.SetActive(false);
        for (int n=0; n<5; n++) Nivel(raiz,n);
        Losa(raiz,"Cubierta",0,36,0,16,5*H);
        Exterior(raiz);
        Transform marcas = Grupo("Marcadores_Generales",raiz);
        Marca(marcas,"PuntoEncuentro_FICCT",18,0,-8);
        Marca(marcas,"Salida_Principal",15,0,-.7f);
        Marca(marcas,"Salida_Emergencia",37,0,1);
        Marca(marcas,"Inicio_Jugador",15,0,8);
        // Se mantienen las referencias serializadas de camara, salud y HUD.
        jugador.transform.position = new Vector3(15,0.06f,8);
        jugador.transform.rotation = Quaternion.Euler(0,180,0);
        LimiteEscenario limite = jugador.GetComponent<LimiteEscenario>();
        if (limite != null)
        {
            SerializedObject so = new SerializedObject(limite);
            SerializedProperty p = so.FindProperty("limites");
            if (p != null) { p.boundsValue = new Bounds(new Vector3(18,9,4),new Vector3(54,26,36)); so.ApplyModifiedProperties(); }
        }
        GestorEmergencia gestor = UnityEngine.Object.FindFirstObjectByType<GestorEmergencia>();
        if (gestor != null)
        {
            SerializedObject so = new SerializedObject(gestor);
            SerializedProperty p = so.FindProperty("segundosAntesDeEmpezar");
            if (p != null) { p.floatValue = 45; so.ApplyModifiedProperties(); }
        }
        // Reubicar las luces de alarma existentes y mantener sus eventos.
        LucesAlarma alarma = UnityEngine.Object.FindFirstObjectByType<LucesAlarma>();
        if (alarma != null)
        {
            var luces = alarma.GetComponentsInChildren<Light>(true);
            for (int i=0; i<luces.Length; i++) luces[i].transform.position = new Vector3(i==0?9:27,2.8f+(i==0?0:4*H),8);
        }
        var superficie = raiz.gameObject.AddComponent<NavMeshSurface>();
        superficie.collectObjects = CollectObjects.Children;
        superficie.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        // Los focos de incendio conservan sus triggers; el horneado se hace aparte.
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        // Permite reiniciar la escena con el codigo original (R). Conserva las demas escenas.
        var lista = EditorBuildSettings.scenes.Where(s=>s.path!=RutaEscena).ToList();
        lista.Insert(0,new EditorBuildSettingsScene(RutaEscena,true));
        EditorBuildSettings.scenes = lista.ToArray();
        Selection.activeGameObject = raiz.gameObject;
        if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.FrameSelected();
        Debug.Log("FICCT: escena creada. Revisa el edificio, guarda y usa el menu FICCT/2 para hornear NavMesh.");
    }

    [MenuItem("FICCT/2 - Hornear NavMesh y verificar rutas")]
    public static void Hornear()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Aviso("Deten Play."); return; }
        GameObject raiz=GameObject.Find(Nombre);
        if (raiz==null || SceneManager.GetActiveScene().path!=RutaEscena) { Aviso("Abre Escenario_FICCT."); return; }
        var s=raiz.GetComponent<NavMeshSurface>();
        if (s==null) { Aviso("No se encontro NavMeshSurface."); return; }
        s.BuildNavMesh();
        if (s.navMeshData==null) { Aviso("No se pudo generar NavMesh."); return; }
        // Persistir el resultado en un asset, incluso al cerrar Unity.
        if (!AssetDatabase.Contains(s.navMeshData))
            AssetDatabase.CreateAsset(s.navMeshData,AssetDatabase.GenerateUniqueAssetPath(RutaNav));
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(raiz.scene);
        EditorSceneManager.SaveScene(raiz.scene);
        int ok=0;
        NavMeshHit destino;
        bool hayDestino=NavMesh.SamplePosition(new Vector3(18,0,-8),out destino,1.5f,NavMesh.AllAreas);
        for(int n=0;n<5;n++)
        {
            NavMeshHit inicio;
            var ruta=new NavMeshPath();
            bool completa=hayDestino && NavMesh.SamplePosition(new Vector3(18,n*H,8),out inicio,1.5f,NavMesh.AllAreas)
                && NavMesh.CalculatePath(inicio.position,destino.position,NavMesh.AllAreas,ruta) && ruta.status==NavMeshPathStatus.PathComplete;
            if(completa) { ok++; Debug.Log("NavMesh: nivel "+n+" tiene ruta hasta el patio."); }
            else Debug.LogWarning("NavMesh: nivel "+n+" sin ruta completa. Revisar conexiones de escaleras.");
        }
        Aviso("Rutas completas al patio: "+ok+" de 5 niveles. Revisa Console. Todavia faltan los NPC y sus comportamientos.");
    }

    static void Nivel(Transform raiz,int n)
    {
        float y=n*H;
        Transform p=Grupo(n==0?"Planta_Baja":"Piso_"+n,raiz);
        Transform estructura=Grupo("Estructura",p);
        Losa(estructura,"Losa_Principal",4,32,0,16,y);
        foreach(float x in new[]{0f,32f})
        {
            if(n==0) Losa(estructura,"Base_Escalera",x,x+4,0,16,y);
            else { Losa(estructura,"Descanso_Sur",x,x+4,0,2,y); Losa(estructura,"Descanso_Norte",x,x+4,14,16,y); }
        }
        // Pasillo central (z 6..10) y corredores laterales (x 4..6 y 30..32).
        MuroZ(estructura,"Caja_Escalera_Oeste",4,2,14,y);
        MuroZ(estructura,"Caja_Escalera_Este",32,2,14,y);
        MuroZ(estructura,"Exterior_Oeste",0,0,16,y);
        if(n==0) Puerta(estructura,"Salida_Emergencia",false,36,0,16,y,1.05f,1.9f);
        else MuroZ(estructura,"Exterior_Este",36,0,16,y);
        // Fachada posterior con ventanas; frente inferior abierto sobre columnas.
        Fachada(estructura,y,16,false,false);
        if(n>0) Fachada(estructura,y,0,true,n==1);
        for(int j=0;j<=6;j++)
        {
            float x=j*6;
            Cubo(estructura,"Columna_Frontal",x,y+1.7f,0,.45f,3.4f,.55f,blanco);
            Cubo(estructura,"Columna_Posterior",x,y+1.7f,16,.45f,3.4f,.55f,blanco);
        }
        Cubo(estructura,"Franja_Fachada",18,y+3.46f,-.17f,36,.30f,.46f,n==4?salmon:blanco);
        Cubo(estructura,"Franja_Posterior",18,y+3.46f,16.17f,36,.30f,.46f,n==4?salmon:blanco);
        foreach(float x in new[]{0f,36f}) Cubo(estructura,"Marco_Salmon",x,y+1.8f,-.37f,.65f,H,.26f,salmon);
        Transform aulas=Grupo("Aulas",p);
        for(int j=0;j<4;j++)
        {
            float a=6+j*6,b=a+6,c=a+3;
            // Norte: el segundo modulo se reserva para el hall del ascensor.
            if(j==1) Ascensor(p,y,a,b);
            else
            {
                Transform aula=Grupo((n==4?"Laboratorio_":"Aula_Norte_")+(j+1),aulas);
                Puerta(aula,"Acceso",true,10,a,b,y,c,1.65f);
                MuroZ(aula,"Lateral_Izquierdo",a,10,16,y);
                if(j==3) MuroZ(aula,"Lateral_Derecho",b,10,16,y);
                Equipar(aula,c,y,13.2f,n==4);
                Rotulo(aula,n==4?"LAB "+(j+1):"AULA "+n+"0"+(j+1),c,y+2.65f,9.84f,0,azul);
                Marca(aula,"Punto_NPC",c,y,11.0f);
            }
            if(n>0)
            {
                Transform aula=Grupo((n==4?"Laboratorio_Sur_":"Aula_Sur_")+(j+1),aulas);
                Puerta(aula,"Acceso",true,6,a,b,y,c,1.65f);
                MuroZ(aula,"Lateral_Izquierdo",a,0,6,y);
                if(j==3) MuroZ(aula,"Lateral_Derecho",b,0,6,y);
                Equipar(aula,c,y,3.0f,n==4);
                Rotulo(aula,n==4?"LAB "+(j+5):"AULA "+n+"0"+(j+5),c,y+2.65f,6.16f,180,azul);
                Marca(aula,"Punto_NPC",c,y,5.0f);
            }
        }
        if(n==0)
        {
            Transform hall=Grupo("Hall_Abierto_y_Bancas",p);
            foreach(float x in new[]{7.5f,12.5f,23.5f,28.5f}) Banca(hall,x,y,2.5f);
            Rotulo(hall,"FICCT",18,y+2.85f,-.39f,0,azul,3.6f);
            Rotulo(hall,"SALIDA PRINCIPAL",15,y+2.6f,1.0f,180,verde,3.0f);
            Rotulo(hall,"SALIDA EMERGENCIA",35.75f,y+2.65f,1.05f,90,verde,2.4f);
        }
        if(n==1) Terraza(p,y);
        // Escaleras en ambos extremos; dos rutas hasta planta baja.
        foreach(float x in new[]{2f,34f})
        {
            if(n<4) Escalera(p,x,y,n%2==0,n);
            // La llegada y partida comparten descanso. Proteger el extremo sin conexion.
            bool sur=n%2==0;
            if(n>0) BarandaX(p,x-1.95f,x+1.95f,sur?14:2,y);
            else BarandaX(p,x-1.95f,x+1.95f,14,y);
        }
        Transform m=Grupo("Marcadores_NavMesh",p);
        for(int i=0;i<4;i++) Marca(m,"Spawn_NPC_"+(n*4+i+1),8+i*6.5f,y,8);
        Marca(m,"Pasillo",18,y,8);
        Transform luces=Grupo("Luces_Normales",p);
        for(int i=0;i<2;i++)
        {
            Transform l=Grupo("Luz_Pasillo",luces); l.localPosition=new Vector3(10+i*16,y+3.0f,8);
            Light luz=l.gameObject.AddComponent<Light>(); luz.type=LightType.Point; luz.range=10; luz.intensity=1.15f; luz.shadows=LightShadows.None;
        }
        Rotulo(p,n==0?"PLANTA BAJA":"PISO "+n,5.4f,y+2.7f,2.0f,0,azul);
    }

    static void Fachada(Transform p,float y,float z,bool frente,bool terraza)
    {
        for(int j=0;j<6;j++)
        {
            float a=j*6,b=a+6;
            // Cerrar los extremos de las cajas de escalera, dejando vistas por ventanas.
            float centro=(a+b)/2;
            if(terraza && j>=1 && j<=4)
            {
                float l=centro-.85f,r=centro+.85f;
                Segmento(p,"Antepecho_Terraza",true,z,a,l,y,1f,blanco);
                Segmento(p,"Antepecho_Terraza",true,z,r,b,y,1f,blanco);
                Segmento(p,"Dintel_Terraza",true,z,a,b,y+2.4f,1f,blanco);
                foreach(float xx in new[]{(a+l)/2,(r+b)/2})
                {
                    Cubo(p,"Ventana_Terraza",xx,y+1.7f,z,2.15f,1.4f,.12f,vidrio);
                    Cubo(p,"Cortina_Azul",xx+.77f,y+1.7f,z+.16f,.35f,1.4f,.15f,azul,false);
                }
                continue;
            }
            Segmento(p,"Antepecho",true,z,a,b,y,1.0f,blanco);
            Segmento(p,"Dintel",true,z,a,b,y+2.75f,.65f,blanco);
            Cubo(p,"Vidrio_Ventana",centro,y+1.875f,z,5.52f,1.75f,.12f,vidrio);
            for(int k=1;k<4;k++) Cubo(p,"Montante_Ventana",a+k*1.5f,y+1.875f,z,.09f,1.75f,.17f,blanco,false);
            // Cortinas plegadas a ambos extremos de las ventanas de aulas.
            if(j>=1&&j<=4) foreach(int lado in new[]{-1,1})
            {
                for(int k=0;k<3;k++) Cubo(p,"Cortina_Azul",centro+lado*(2.05f+k*.14f),y+1.87f,z+(frente?.16f:-.16f),.16f,1.76f,.13f,azul,false);
            }
        }
    }

    static void Equipar(Transform p,float x,float y,float z,bool pc)
    {
        // Cuatro puestos, pasillo libre por el centro y junto a las puertas.
        foreach(float dx in new[]{-1.55f,1.55f})
        foreach(float dz in new[]{-.85f,1.05f})
        {
            float xx=x+dx,zz=z+dz;
            Transform mesa=Grupo(pc?"Puesto_Computadora":"Mesa_Blanca",p);
            Cubo(mesa,"Tablero",xx,y+.79f,zz,1.2f,.10f,.65f,blanco);
            foreach(float a in new[]{-.48f,.48f}) foreach(float b in new[]{-.23f,.23f})
                Cubo(mesa,"Pata",xx+a,y+.37f,zz+b,.07f,.74f,.07f,metal,false);
            Silla(p,xx,y,zz-.65f);
            if(pc)
            {
                Cubo(mesa,"Monitor",xx,y+1.13f,zz+.14f,.49f,.31f,.075f,negro,false);
                Cubo(mesa,"Pantalla",xx,y+1.13f,zz+.095f,.43f,.25f,.018f,pantalla,false);
                Cubo(mesa,"Soporte",xx,y+.91f,zz+.15f,.09f,.16f,.10f,negro,false);
                Cubo(mesa,"Teclado",xx,y+.86f,zz-.13f,.34f,.03f,.13f,gris,false);
                Cubo(mesa,"Torre",xx+.42f,y+.99f,zz+.15f,.17f,.30f,.30f,negro,false);
                Cubo(mesa,"Mouse",xx+.31f,y+.86f,zz-.19f,.075f,.035f,.10f,negro,false);
            }
        }
        Cubo(p,"Pizarra",x,y+1.75f,z+2.45f,2.6f,1.0f,.08f,blanco,false);
    }
    static void Silla(Transform p,float x,float y,float z)
    {
        Transform s=Grupo("Silla_Azul",p);
        Cubo(s,"Asiento",x,y+.46f,z,.47f,.09f,.45f,azul);
        Cubo(s,"Respaldo",x,y+.74f,z-.19f,.47f,.47f,.08f,azul,false);
        foreach(float a in new[]{-.18f,.18f}) foreach(float b in new[]{-.16f,.16f}) Cubo(s,"Pata",x+a,y+.21f,z+b,.045f,.42f,.045f,metal,false);
    }
    static void Banca(Transform p,float x,float y,float z)
    {
        Cubo(p,"Banca_Asiento",x,y+.47f,z,2.25f,.12f,.55f,madera);
        Cubo(p,"Banca_Respaldo",x,y+.79f,z+.24f,2.25f,.50f,.09f,madera);
        foreach(float dx in new[]{-.88f,.88f}) Cubo(p,"Banca_Soporte",x+dx,y+.23f,z,.13f,.46f,.46f,metal,false);
    }
    static void Ascensor(Transform p,float y,float a,float b)
    {
        Transform e=Grupo("Ascensor_Decorativo",p);
        float c=(a+b)/2;
        MuroZ(e,"Lateral",a,10,16,y);
        MuroZ(e,"Lateral",b,10,16,y);
        Cubo(e,"Caja",c,y+1.55f,14.5f,2.6f,3.1f,2.8f,blanco);
        Cubo(e,"Puerta_Izquierda",c-.52f,y+1.16f,13.03f,1.01f,2.32f,.12f,metal);
        Cubo(e,"Puerta_Derecha",c+.52f,y+1.16f,13.03f,1.01f,2.32f,.12f,metal);
        Cubo(e,"Boton",c+1.27f,y+1.2f,13.0f,.15f,.26f,.10f,gris,false);
        Rotulo(e,"ASCENSOR",c,y+2.65f,12.97f,0,gris);
        Rotulo(e,"NO USAR EN INCENDIO",c,y+2.35f,12.95f,0,salmon,2.2f);
    }
    static void Terraza(Transform p,float y)
    {
        Transform t=Grupo("Terraza_Primer_Piso",p);
        Losa(t,"Losa_Terraza",6,30,-4,0,y);
        BarandaX(t,6,30,-4,y);
        BarandaZ(t,6,-4,0,y); BarandaZ(t,30,-4,0,y);
        Banca(t,9,y,-2.9f); Banca(t,27,y,-2.9f);
        Marca(t,"Punto_Terraza",18,y,-2);
    }
    static void Escalera(Transform p,float x,float y,bool norte,int n)
    {
        Transform e=Grupo("Escalera_a_Piso_"+(n+1),p);
        // Carriles alternos: impiden que los tramos consecutivos se solapen
        // sobre la cabeza del jugador en el descanso de cambio de sentido.
        x += norte ? -.90f : .90f;
        const int pasos=20;
        const float recorrido=12f;
        float dz=recorrido/pasos,dy=H/pasos;
        for(int i=0;i<pasos;i++)
        {
            float z=norte?2+(i+.5f)*dz:14-(i+.5f)*dz;
            Cubo(e,"Peldano_"+(i+1),x,y+(i+1)*dy-.10f,z,1.70f,.20f,dz+.015f,piso,false);
        }
        float ang=Mathf.Atan2(H,recorrido)*Mathf.Rad2Deg;
        Quaternion rot=Quaternion.Euler(norte?-ang:ang,0,0);
        Vector3 normal=rot*Vector3.up;
        GameObject r=Cubo(e,"Rampa_Colision_NavMesh",x,y+H/2,8,1.70f,.18f,Mathf.Sqrt(recorrido*recorrido+H*H),piso);
        r.transform.localRotation=rot; r.transform.localPosition-=normal*.09f; r.GetComponent<Renderer>().enabled=false;
        // La geometria visible son peldanos; la colision es una superficie continua.
        foreach(int lado in new[]{-1,1})
        {
            GameObject bar=Cubo(e,"Proteccion_Lateral",x+lado*.86f,y+H/2+.53f,8,.10f,1.05f,Mathf.Sqrt(recorrido*recorrido+H*H),metal);
            bar.transform.localRotation=rot;
        }
    }
    static void Exterior(Transform p)
    {
        Transform e=Grupo("Patio_y_Exterior",p);
        Losa(e,"Patio_Ladrillo",-5,41,-12,0,0,ladrillo);
        Losa(e,"Paso_Este",36,41,0,20,0);
        Losa(e,"Paso_Oeste",-5,0,0,20,0);
        Losa(e,"Paso_Posterior",0,36,16,20,0);
        Cubo(e,"Punto_Encuentro",18,.018f,-8,8,.035f,4,verde,false);
        Rotulo(e,"PUNTO DE ENCUENTRO",18,1.7f,-10.5f,180,verde,4.4f);
        Cubo(e,"Poste",18,.75f,-10.5f,.13f,1.5f,.13f,metal);
        // Franja de acceso verde, a nivel, inspirada en la fotografia.
        GameObject acceso=Cubo(e,"Rampa_Acceso_Verde",15,.04f,-2,5,.08f,4,verde);
        acceso.transform.localRotation=Quaternion.Euler(-1f,0,0);
        foreach(float x in new[]{-2.5f,38.5f})
        {
            Cubo(e,"Jardinera",x,.24f,-6,3,.48f,5,gris);
            Cubo(e,"Cesped",x,.51f,-6,2.75f,.08f,4.75f,verde,false);
            Cubo(e,"Tronco",x,1.7f,-6,.35f,2.6f,.35f,madera);
            GameObject copa=GameObject.CreatePrimitive(PrimitiveType.Sphere); copa.name="Copa_Arbol"; copa.transform.SetParent(e,false);
            copa.transform.localPosition=new Vector3(x,3.5f,-6); copa.transform.localScale=new Vector3(2.8f,2.5f,2.8f);
            copa.GetComponent<Renderer>().sharedMaterial=verde; UnityEngine.Object.DestroyImmediate(copa.GetComponent<Collider>());
        }
        BarandaX(e,-5,41,-12,0); BarandaX(e,-5,41,20,0);
        BarandaZ(e,-5,-12,20,0); BarandaZ(e,41,-12,20,0);
    }
    static void Materiales()
    {
        if(!AssetDatabase.IsValidFolder("Assets/Materiales")) AssetDatabase.CreateFolder("Assets","Materiales");
        if(!AssetDatabase.IsValidFolder(RutaMateriales)) AssetDatabase.CreateFolder("Assets/Materiales","FICCT_Generados");
        blanco=Mat("Blanco",new Color(.91f,.91f,.88f)); piso=Mat("Piso_Claro",new Color(.71f,.73f,.72f));
        azul=Mat("Azul_Institucional",new Color(.035f,.19f,.60f)); salmon=Mat("Salmon_Fachada",new Color(.78f,.40f,.34f));
        vidrio=Mat("Vidrio_AzulGris_Opaco",new Color(.42f,.58f,.63f)); gris=Mat("Gris",new Color(.30f,.33f,.35f));
        metal=Mat("Metal",new Color(.40f,.43f,.45f)); negro=Mat("Negro_PC",new Color(.06f,.07f,.09f));
        madera=Mat("Madera_Bancas",new Color(.40f,.23f,.13f)); ladrillo=Mat("Patio_Ladrillo",new Color(.65f,.36f,.26f));
        verde=Mat("Verde_Senal",new Color(.10f,.43f,.23f)); pantalla=Mat("Pantalla_PC",new Color(.13f,.26f,.39f));
        AssetDatabase.SaveAssets();
    }
    static Material Mat(string n,Color c)
    {
        string ruta=RutaMateriales+"/"+n+".mat";
        Material m=AssetDatabase.LoadAssetAtPath<Material>(ruta); if(m!=null) return m;
        Shader sh=Shader.Find("Universal Render Pipeline/Lit"); if(sh==null) sh=Shader.Find("Standard");
        m=new Material(sh); m.color=c; if(m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness",.15f); AssetDatabase.CreateAsset(m,ruta); return m;
    }
    static Transform Grupo(string n,Transform p)
    { GameObject g=new GameObject(n); if(p!=null) g.transform.SetParent(p,false); return g.transform; }
    static void Marca(Transform p,string n,float x,float y,float z) { Grupo(n,p).localPosition=new Vector3(x,y,z); }
    static GameObject Cubo(Transform p,string n,float x,float y,float z,float sx,float sy,float sz,Material m,bool col=true)
    {
        GameObject g=GameObject.CreatePrimitive(PrimitiveType.Cube); g.name=n; g.transform.SetParent(p,false);
        g.transform.localPosition=new Vector3(x,y,z); g.transform.localScale=new Vector3(sx,sy,sz);
        Renderer r=g.GetComponent<Renderer>(); r.sharedMaterial=m; if(!col) { UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>()); r.shadowCastingMode=ShadowCastingMode.Off; }
        return g;
    }
    static void Losa(Transform p,string n,float a,float b,float c,float d,float y,Material m=null)
    { Cubo(p,n,(a+b)/2,y-.10f,(c+d)/2,b-a,.20f,d-c,m==null?piso:m); }
    static void Segmento(Transform p,string n,bool ejeX,float fijo,float a,float b,float y,float h,Material m)
    { if(b-a<.01f || h<=0) return; if(ejeX) Cubo(p,n,(a+b)/2,y+h/2,fijo,b-a,h,.20f,m); else Cubo(p,n,fijo,y+h/2,(a+b)/2,.20f,h,b-a,m); }
    static void MuroZ(Transform p,string n,float x,float a,float b,float y) { Segmento(p,n,false,x,a,b,y,3.4f,blanco); }
    static void Puerta(Transform p,string n,bool ejeX,float fijo,float a,float b,float y,float c,float ancho)
    { float l=c-ancho/2,r=c+ancho/2; Segmento(p,n+"_A",ejeX,fijo,a,l,y,3.4f,blanco); Segmento(p,n+"_B",ejeX,fijo,r,b,y,3.4f,blanco); Segmento(p,n+"_Dintel",ejeX,fijo,l,r,y+2.4f,1f,blanco); }
    static void BarandaX(Transform p,float a,float b,float z,float y) { Cubo(p,"Baranda",(a+b)/2,y+.55f,z,b-a,1.10f,.12f,metal); }
    static void BarandaZ(Transform p,float x,float a,float b,float y) { Cubo(p,"Baranda",x,y+.55f,(a+b)/2,.12f,1.10f,b-a,metal); }
    static void Rotulo(Transform p,string texto,float x,float y,float z,float giro,Material m,float ancho=1.7f)
    {
        Transform g=Grupo("Rotulo_"+texto,p); g.localPosition=new Vector3(x,y,z); g.localRotation=Quaternion.Euler(0,giro,0);
        Cubo(g,"Placa",0,0,0,ancho,.30f,.045f,m,false);
        Transform t=Grupo("Texto",g); t.localPosition=new Vector3(0,0,-.035f);
        TextMesh tm=t.gameObject.AddComponent<TextMesh>(); tm.text=texto; tm.anchor=TextAnchor.MiddleCenter; tm.alignment=TextAlignment.Center;
        Font fuente=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if(fuente!=null) { tm.font=fuente; t.GetComponent<MeshRenderer>().sharedMaterial=fuente.material; }
        tm.fontSize=50; tm.characterSize=Mathf.Min(.065f,ancho/(Mathf.Max(1,texto.Length)*2.1f)); tm.color=Color.white;
    }
    static void Aviso(string mensaje) { EditorUtility.DisplayDialog("FICCT",mensaje,"Aceptar"); }
}
