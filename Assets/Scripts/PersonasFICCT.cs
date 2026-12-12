using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

// Control de personas del simulacro. Se instala desde el menu FICCT/3.
public class PersonasFICCT : MonoBehaviour
{
    public Transform edificio, jugador, puntoEncuentro, pulsador, salidaPrincipal, salidaEmergencia;
    public GestorEmergencia gestor;
    public bool EmergenciaActiva { get; private set; }
    public bool AlarmaManual { get; private set; }
    public int Rescatados { get; private set; }
    public int Evacuados { get; private set; }
    public int Guiados { get; private set; }
    public float InicioEmergencia { get; private set; }
    public int TotalPersonas => personas.Count;
    public int RutasRecalculadas { get; private set; }
    public RutasFICCT bloqueo;

    enum Estado { Paseando, Esperando, Siguiendo, Evacuando, ASalvo }
    class Persona
    {
        public NavMeshAgent agente;
        public Transform cuerpo, piernaA, piernaB, brazoA, brazoB;
        public Estado estado;
        public bool atrapado, desorientado, guiado, pasoSalida, revisionBloqueo;
        public Vector3[] rutas;
        public Vector3 patio, salida;
        public float siguiente;
        public int destino;
    }
    readonly List<Persona> personas = new List<Persona>();
    readonly List<Material> materiales = new List<Material>();
    Camera camara;
    Transform grupo;
    GUIStyle estilo;
    bool listo;

    void Start()
    {
        if (!edificio || !jugador || !puntoEncuentro || !gestor || !salidaPrincipal || !salidaEmergencia || !pulsador)
        { Debug.LogError("FICCT: faltan referencias del sistema de personas."); enabled = false; return; }
        camara = jugador.GetComponentInChildren<Camera>();
        grupo = new GameObject("Personas_FICCT_EnPartida").transform;
        grupo.SetParent(transform, false);
        for (int piso = 0; piso < 5; piso++)
        {
            Transform nivel = edificio.Find(piso == 0 ? "Planta_Baja" : "Piso_" + piso);
            if (!nivel) { Debug.LogError("FICCT: falta nivel " + piso); continue; }
            var marcas = nivel.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("Spawn_NPC_")).OrderBy(t => t.position.x).ToArray();
            var aulas = nivel.GetComponentsInChildren<Transform>().Where(t => t.name == "Punto_NPC").OrderBy(t => t.position.x).ToArray();
            var puntos = marcas.Concat(aulas).Select(t => t.position).ToArray();
            for (int i = 0; i < 4; i++)
            {
                if (i >= marcas.Length) break;
                Vector3 origen = i % 2 == 0 && aulas.Length > i ? aulas[i].position : marcas[i].position;
                CrearPersona(origen, puntos, false, piso == 2 && i == 3);
            }
            if (piso == 1 || piso == 3 || piso == 4)
            {
                Vector3 origen = aulas.Length > 0 ? aulas[aulas.Length - 1].position : new Vector3(27, piso * 3.6f, 8);
                CrearPersona(origen, puntos, true, false);
            }
        }
        listo = true;
        Debug.Log("FICCT: " + personas.Count + " personas creadas (objetivo 23).");
        if (personas.Count != 23) Debug.LogWarning("FICCT: revisar puntos de aparicion que no tienen ruta.");
        if (EmergenciaActiva) foreach (var p in personas) IniciarEvacuacion(p);
    }

    bool Punto(Vector3 origen, out Vector3 posicion, float radio = 1.25f)
    {
        posicion = origen;
        if (!NavMesh.SamplePosition(origen, out NavMeshHit hit, radio, NavMesh.AllAreas)) return false;
        if (Mathf.Abs(hit.position.y - origen.y) > .65f) return false;
        posicion = hit.position; return true;
    }
    bool Ruta(Vector3 a, Vector3 b)
    {
        var path = new NavMeshPath();
        return NavMesh.CalculatePath(a, b, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
    }
    void CrearPersona(Vector3 origen, Vector3[] puntos, bool atrapado, bool desorientado)
    {
        int id = personas.Count;
        Vector3 objetivo = puntoEncuentro.position + new Vector3((id % 6 - 2.5f) * 1.02f, 0, (id / 6 - 1.5f) * .85f);
        if (!Punto(objetivo, out Vector3 patio) && !Punto(puntoEncuentro.position, out patio)) return;
        Vector3 inicio = origen;
        bool valido = false;
        // Evita compartir posicion y comprueba que cada persona tenga ruta real.
        for (int i = 0; i < 18; i++)
        {
            float ang = i * 2.4f;
            Vector3 intento = origen + new Vector3(Mathf.Cos(ang),0,Mathf.Sin(ang)) * (i == 0 ? 0 : .45f + i * .10f);
            if (!Punto(intento,out inicio) || personas.Any(p => Vector3.Distance(p.agente.transform.position,inicio)<.65f) || !Ruta(inicio,patio)) continue;
            valido = true; break;
        }
        if (!valido) { Debug.LogWarning("FICCT: no se pudo ubicar una persona en " + origen); return; }
        GameObject obj = new GameObject(atrapado ? "Atrapado_" + (id+1) : desorientado ? "Desorientado_" + (id+1) : "Persona_" + (id+1));
        obj.transform.SetParent(grupo,false); obj.transform.position = inicio;
        var agente = obj.AddComponent<NavMeshAgent>();
        agente.radius = .27f; agente.height = 1.75f; agente.speed = 1.35f + (id % 5)*.16f;
        agente.acceleration=5; agente.angularSpeed=360; agente.stoppingDistance=.35f; agente.autoRepath=true;
        agente.avoidancePriority=25+id%50;
        if (!agente.Warp(inicio)) { Destroy(obj); return; }
        var p = new Persona { agente=agente, atrapado=atrapado, desorientado=desorientado, estado=atrapado?Estado.Esperando:Estado.Paseando, patio=patio };
        var rutas=new List<Vector3>();
        foreach (Vector3 v in puntos) if(Punto(v,out Vector3 pos) && Ruta(inicio,pos)) rutas.Add(pos);
        p.rutas=rutas.ToArray(); p.destino=id; p.siguiente=Time.time+Random.Range(.1f,1.8f);
        Transform salida = id%2==0?salidaPrincipal:salidaEmergencia;
        p.salida = Punto(salida.position,out Vector3 s) && Ruta(inicio,s) && Ruta(s,patio)?s:patio;
        CrearCuerpo(p,id);
        personas.Add(p);
    }
    Material Mat(Color c)
    {
        Shader sh=Shader.Find("Universal Render Pipeline/Lit"); if(!sh) sh=Shader.Find("Standard");
        var m=new Material(sh); m.color=c; materiales.Add(m); return m;
    }
    Transform Parte(Transform padre,string nombre,PrimitiveType tipo,Vector3 pos,Vector3 escala,Material m)
    {
        var g=GameObject.CreatePrimitive(tipo); g.name=nombre; g.transform.SetParent(padre,false); g.transform.localPosition=pos; g.transform.localScale=escala;
        var col=g.GetComponent<Collider>(); if(col){col.enabled=false; Destroy(col);}
        var rend=g.GetComponent<Renderer>(); rend.sharedMaterial=m; rend.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        return g.transform;
    }
    Transform Articulacion(Transform padre,string nombre,Vector3 pos)
    { var t=new GameObject(nombre).transform; t.SetParent(padre,false); t.localPosition=pos; return t; }
    void CrearCuerpo(Persona p,int id)
    {
        var colores=new[]{new Color(.12f,.29f,.60f),new Color(.18f,.50f,.34f),new Color(.60f,.24f,.18f),new Color(.52f,.32f,.66f),new Color(.28f,.42f,.52f)};
        Material camiseta=Mat(p.atrapado?new Color(.95f,.48f,.12f):p.desorientado?new Color(.95f,.78f,.12f):colores[id%colores.Length]);
        Material pantalon=Mat(new Color(.13f,.16f,.22f)); Material piel=Mat(new Color(.76f,.53f,.35f));
        p.cuerpo=Articulacion(p.agente.transform,"Cuerpo",Vector3.zero);
        Parte(p.cuerpo,"Torso",PrimitiveType.Capsule,new Vector3(0,1.10f,0),new Vector3(.46f,.33f,.30f),camiseta);
        Parte(p.cuerpo,"Cabeza",PrimitiveType.Sphere,new Vector3(0,1.58f,0),Vector3.one*.30f,piel);
        p.piernaA=Articulacion(p.cuerpo,"Pierna_I",new Vector3(-.12f,.78f,0));
        p.piernaB=Articulacion(p.cuerpo,"Pierna_D",new Vector3(.12f,.78f,0));
        p.brazoA=Articulacion(p.cuerpo,"Brazo_I",new Vector3(-.28f,1.35f,0));
        p.brazoB=Articulacion(p.cuerpo,"Brazo_D",new Vector3(.28f,1.35f,0));
        foreach(var t in new[]{p.piernaA,p.piernaB}) Parte(t,"Pierna",PrimitiveType.Capsule,new Vector3(0,-.35f,0),new Vector3(.17f,.36f,.17f),pantalon);
        foreach(var t in new[]{p.brazoA,p.brazoB}) Parte(t,"Brazo",PrimitiveType.Capsule,new Vector3(0,-.24f,0),new Vector3(.13f,.25f,.13f),camiseta);
    }
    // Se conecta al UnityEvent original: conserva fuego, humo y alarma del docente.
    public void ActivarEmergencia()
    {
        if(EmergenciaActiva) return;
        EmergenciaActiva=true; InicioEmergencia=Time.time;
        if(listo) foreach(var p in personas) IniciarEvacuacion(p);
    }
    void IniciarEvacuacion(Persona p)
    {
        if(p.atrapado || p.desorientado) { p.estado=Estado.Esperando; if(p.agente.isOnNavMesh) p.agente.ResetPath(); return; }
        p.estado=Estado.Evacuando; p.agente.speed+=.65f; p.siguiente=0; p.pasoSalida=false;
    }
    void Ir(Persona p, Vector3 destino)
    {
        if(p.agente.isOnNavMesh) { p.agente.isStopped=false; p.agente.SetDestination(destino); }
    }
    bool Cerca(Vector3 a,Vector3 b,float radio) => Mathf.Abs(a.y-b.y)<1.2f && Vector3.Distance(a,b)<radio;
    bool EnPatio(Vector3 pos) => Cerca(pos,puntoEncuentro.position,5.1f) && Mathf.Abs(pos.z-puntoEncuentro.position.z)<2.3f;
    void Llegar(Persona p)
    {
        if(p.estado==Estado.ASalvo) return;
        p.estado=Estado.ASalvo; p.agente.ResetPath(); p.agente.isStopped=true; Evacuados++;
        if(p.atrapado && p.guiado) Rescatados++;
        if(p.desorientado && p.guiado) Guiados++;
        Debug.Log("FICCT: evacuados " + Evacuados + ", rescatados " + Rescatados);
    }
    void Update()
    {
        if(!listo) return;
        foreach(var p in personas)
        {
            if(!p.agente.isOnNavMesh) continue;
            if(p.estado==Estado.Paseando && Time.time>=p.siguiente && (p.agente.remainingDistance<.65f || !p.agente.hasPath) && !p.agente.pathPending)
            {
                if(p.rutas.Length>0) { p.destino=(p.destino+1)%p.rutas.Length; Ir(p,p.rutas[p.destino]); }
                p.siguiente=Time.time+Random.Range(1.0f,3.0f);
            }
            if(p.estado==Estado.Evacuando)
            {
                if(Cerca(p.agente.transform.position,p.patio,.65f)) Llegar(p);
                else if(Time.time>=p.siguiente)
                {
                    // Tras el carve, descarta el objetivo anterior y selecciona una salida valida.
                    if(bloqueo && bloqueo.Bloqueada && !p.revisionBloqueo)
                    {
                        p.revisionBloqueo=true;
                        Vector3 actual=p.agente.transform.position;
                        // Los que ya estan fuera no deben regresar al edificio.
                        if(actual.y<1f && (actual.z< -1.6f || actual.x>36.4f || actual.x<-.4f || actual.z>16.4f))
                            p.pasoSalida=true;
                        else
                        {
                            p.agente.ResetPath();
                            if(Punto(salidaEmergencia.position,out Vector3 alternativa) && Ruta(actual,alternativa) && Ruta(alternativa,p.patio))
                            { p.salida=alternativa; p.pasoSalida=false; RutasRecalculadas++; }
                            else { p.pasoSalida=true; Debug.LogWarning("FICCT: ruta alternativa no disponible para "+p.agente.name+"; se intenta el patio."); }
                        }
                    }
                    if(!p.pasoSalida && (Cerca(p.agente.transform.position,p.salida,1.25f) || !Ruta(p.agente.transform.position,p.salida))) p.pasoSalida=true;
                    Vector3 destino=p.pasoSalida?p.patio:p.salida;
                    Ir(p,destino); p.siguiente=Time.time+1.2f;
                }
            }
            if(p.estado==Estado.Siguiendo && Time.time>=p.siguiente)
            {
                if(EnPatio(jugador.position)) { p.estado=Estado.Evacuando; p.pasoSalida=true; p.agente.stoppingDistance=.35f; }
                else if(Punto(jugador.position,out Vector3 seguir,1.4f)) Ir(p,seguir);
                p.siguiente=Time.time+.4f;
            }
            float marcha=p.agente.velocity.magnitude>.1f?Mathf.Sin(Time.time*10f)*28f:0f;
            p.piernaA.localRotation=Quaternion.Euler(marcha,0,0); p.piernaB.localRotation=Quaternion.Euler(-marcha,0,0);
            p.brazoA.localRotation=Quaternion.Euler(-marcha,0,0); p.brazoB.localRotation=Quaternion.Euler(marcha,0,0);
        }
        if(Keyboard.current!=null && Keyboard.current.eKey.wasPressedThisFrame && JugadorActivo())
        {
            if(!EmergenciaActiva && Visible(pulsador.position,3f))
            { AlarmaManual=true; gestor.CancelInvoke("IniciarEmergencia"); gestor.IniciarEmergencia(); return; }
            Persona p=PersonaCercana();
            if(p!=null) { p.guiado=true; p.estado=Estado.Siguiendo; p.agente.stoppingDistance=1.25f; p.siguiente=0; }
        }
    }
    bool JugadorActivo() { var c=jugador.GetComponent<ControladorPrimeraPersona>(); return c && c.enabled; }
    bool Visible(Vector3 posicion,float distancia)
    {
        if(!camara) return false;
        Vector3 delta=posicion-camara.transform.position;
        if(delta.magnitude>distancia || Vector3.Angle(camara.transform.forward,delta)>42f) return false;
        return !Physics.Raycast(camara.transform.position,delta.normalized,delta.magnitude-.10f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
    }
    Persona PersonaCercana()
    {
        if(!EmergenciaActiva) return null;
        return personas.Where(p=>p.estado==Estado.Esperando && Visible(p.agente.transform.position+Vector3.up*1.25f,3f)).OrderBy(p=>Vector3.Distance(p.agente.transform.position,jugador.position)).FirstOrDefault();
    }
    void OnGUI()
    {
        if(!listo || !JugadorActivo()) return;
        if(estilo==null) { estilo=new GUIStyle(GUI.skin.label){fontSize=16,fontStyle=FontStyle.Bold,wordWrap=true,normal={textColor=Color.white}}; }
        GUI.Box(new Rect(12,42,310,108),"");
        GUI.Label(new Rect(20,46,294,102),(EmergenciaActiva?"EMERGENCIA ACTIVA":"Actividad normal")+"\nEvacuados: "+Evacuados+" / "+TotalPersonas+"\nRescates: "+Rescatados+" / 3 | Guiados: "+Guiados+" / 1\nPulsador: "+(AlarmaManual?"activado":"pendiente"),estilo);
        string ayuda=null;
        if(!EmergenciaActiva && Visible(pulsador.position,3f)) ayuda="E - Activar alarma";
        else if(PersonaCercana()!=null) ayuda="E - Ayudar a la persona";
        if(ayuda!=null) { GUI.Box(new Rect(Screen.width/2-130,Screen.height-80,260,45),""); GUI.Label(new Rect(Screen.width/2-122,Screen.height-72,250,32),ayuda,estilo); }
    }
    void OnDestroy() { foreach(var m in materiales) if(m) Destroy(m); }
}
