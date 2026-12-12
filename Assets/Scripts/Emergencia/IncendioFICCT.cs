using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

// Sistema adicional de incendio. No sustituye la navegacion ni las misiones.
public class IncendioFICCT : MonoBehaviour
{
    public PersonasFICCT personas;
    public Transform edificio;
    public SaludJugador salud;
    public ControladorPrimeraPersona controlador;
    public Fuego[] originales;
    public Material rojo, gris, particulas;
    public int FuegosApagados => apagados;
    public int FocosPropagados => nuevos;
    Camera cam;
    GameObject extintor, equipo;
    ParticleSystem chorro;
    readonly List<Fuego> focos = new List<Fuego>();
    Fuego plantilla;
    bool recogido, iniciado, enHumo;
    float inicio, siguiente, combustible = 22f;
    int nuevos, apagados;
    string mensaje = "";
    float mensajeHasta;
    // Coordenadas del escenario generado; los focos nuevos quedan fuera de escaleras.
    readonly Vector3[] zonas = {new Vector3(21,3.6f,11.3f),new Vector3(9,7.2f,11.3f),new Vector3(21,10.8f,11.3f),new Vector3(9,14.4f,11.3f)};
    void Start()
    {
        if (!personas || !salud || !controlador || originales == null || originales.Length == 0) { Debug.LogError("FICCT: incendio sin referencias"); enabled=false; return; }
        cam=controlador.GetComponentInChildren<Camera>();
        if(!cam) { enabled=false; return; }
        // Copia apagada para que los nuevos focos conserven las particulas originales.
        var contenedor = new GameObject("Plantilla_incendio_inactiva"); contenedor.SetActive(false); contenedor.transform.SetParent(transform,false);
        plantilla=Instantiate(originales[0],contenedor.transform); plantilla.Preparar();
        for(int i=0;i<originales.Length;i++) if(originales[i]) { originales[i].Preparar(i==1); focos.Add(originales[i]); }
        extintor=Modelo("Extintor_recogible",transform,new Vector3(13.6f,0,7.0f));
        equipo=Modelo("Extintor_en_mano",cam.transform,new Vector3(.43f,-.48f,.85f));
        equipo.transform.localScale=Vector3.one*.65f;
        var emisor=new GameObject("Particulas_extintor"); emisor.transform.SetParent(cam.transform,false); emisor.transform.localPosition=new Vector3(.27f,-.22f,.72f);
        chorro=emisor.AddComponent<ParticleSystem>(); chorro.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=chorro.main; main.playOnAwake=false; main.loop=true; main.startLifetime=.45f; main.startSpeed=9f; main.startSize=.19f; main.startColor=new Color(.88f,.95f,1f,.8f); main.simulationSpace=ParticleSystemSimulationSpace.World; main.maxParticles=150;
        var em=chorro.emission; em.rateOverTime=130; var shape=chorro.shape; shape.shapeType=ParticleSystemShapeType.Cone; shape.angle=8f; shape.radius=.025f;
        var r=chorro.GetComponent<ParticleSystemRenderer>(); if(particulas) r.sharedMaterial=particulas; r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        equipo.SetActive(false);
    }
    GameObject Modelo(string nombre,Transform padre,Vector3 pos)
    {
        var g=new GameObject(nombre); g.transform.SetParent(padre,false); g.transform.localPosition=pos;
        Parte(g.transform,PrimitiveType.Cylinder,new Vector3(0,.32f,0),new Vector3(.23f,.29f,.23f),rojo);
        Parte(g.transform,PrimitiveType.Sphere,new Vector3(0,.61f,0),new Vector3(.23f,.18f,.23f),rojo);
        Parte(g.transform,PrimitiveType.Cube,new Vector3(0,.72f,0),new Vector3(.18f,.06f,.12f),gris);
        Parte(g.transform,PrimitiveType.Cube,new Vector3(.13f,.44f,0),new Vector3(.045f,.43f,.045f),gris);
        return g;
    }
    void Parte(Transform padre,PrimitiveType tipo,Vector3 pos,Vector3 escala,Material mat)
    {
        var p=GameObject.CreatePrimitive(tipo); p.transform.SetParent(padre,false); p.transform.localPosition=pos; p.transform.localScale=escala;
        var col=p.GetComponent<Collider>(); col.enabled=false; Destroy(col); if(mat) p.GetComponent<Renderer>().sharedMaterial=mat;
    }
    void Mostrar(string s) { mensaje=s; mensajeHasta=Time.time+2.5f; }
    bool CercaExtintor()
    {
        if(recogido || !extintor || !cam) return false;
        Vector3 d=extintor.transform.position+Vector3.up*.4f-cam.transform.position;
        return d.magnitude<2.8f && Vector3.Angle(cam.transform.forward,d)<45f && !Physics.Raycast(cam.transform.position,d.normalized,d.magnitude-.1f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
    }
    void Update()
    {
        if(!cam || !chorro) return;
        if(personas.EmergenciaActiva && !iniciado) { iniciado=true; inicio=Time.time; siguiente=inicio+22f; foreach(var f in focos) if(f) f.Encender(); }
        if(iniciado && Time.time>=siguiente && nuevos<zonas.Length)
        {
            var fuente=focos.Find(f=>f && f.Encendido);
            if(fuente)
            {
                var f=Instantiate(plantilla,transform); f.transform.position=zonas[nuevos]; f.transform.rotation=originales[0].transform.rotation;
                f.gameObject.name="Foco_Propagado_"+(nuevos+1); f.gameObject.SetActive(true); f.Preparar(); f.Encender(); focos.Add(f); nuevos++;
                Debug.Log("FICCT: incendio propagado a piso "+nuevos);
            }
            siguiente=Time.time+24f;
        }
        if(!controlador.enabled || salud.Derrotado) { if(chorro.isPlaying) chorro.Stop(); return; }
        var k=Keyboard.current;
        if(k!=null && k.eKey.wasPressedThisFrame && CercaExtintor()) { recogido=true; extintor.SetActive(false); equipo.SetActive(true); Mostrar("Extintor recogido"); }
        bool usar=recogido && combustible>0 && Mouse.current!=null && Mouse.current.leftButton.isPressed;
        if(usar)
        {
            combustible=Mathf.Max(0,combustible-Time.deltaTime); if(!chorro.isPlaying) chorro.Play();
            foreach(var hit in Physics.RaycastAll(cam.transform.position,cam.transform.forward,5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide).OrderBy(h=>h.distance))
            {
                if(hit.collider.transform.IsChildOf(controlador.transform)) continue;
                var f=hit.collider.GetComponentInParent<Fuego>();
                if(f && f.Encendido) { if(f.Grande) Mostrar("Fuego grande: evacua"); else if(f.Rociar(Time.deltaTime)){ apagados++; Mostrar("Fuego pequeno apagado"); } break; }
                if(!hit.collider.isTrigger) break;
            }
        } else if(chorro.isPlaying) chorro.Stop();
        enHumo=false;
        if(iniciado)
        {
            Vector3 pos=controlador.transform.position;
            foreach(var f in focos)
            {
                if(!f || !f.Encendido || Mathf.Abs(pos.y-f.transform.position.y)>1.9f) continue;
                Vector2 d=new Vector2(pos.x-f.transform.position.x,pos.z-f.transform.position.z);
                if(d.magnitude<f.RadioHumo)
                {
                    Vector3 origen=f.transform.position+Vector3.up*1.55f;
                    Vector3 destino=pos+Vector3.up*1.55f;
                    Vector3 tramo=destino-origen;
                    bool muro=Physics.RaycastAll(origen,tramo.normalized,tramo.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Any(h=>!h.collider.transform.IsChildOf(controlador.transform) && !h.collider.transform.IsChildOf(f.transform));
                    if(!muro){enHumo=true;break;}
                }
            }
            if(enHumo) salud.RecibirDanoHumo((controlador.Agachado?1.3f:5.2f)*Time.deltaTime);
        }
    }
    void OnGUI()
    {
        if(!controlador || !controlador.enabled) return;
        GUI.Box(new Rect(12,156,310,96),"");
        GUI.Label(new Rect(20,160,294,90),"Extintor: "+(recogido?Mathf.CeilToInt(combustible/22f*100)+"%":"buscar en planta baja")+"\nFuegos apagados: "+apagados+" | Nuevos: "+nuevos+"\nPostura: "+(controlador.Agachado?"agachado":"de pie")+(enHumo?" | HUMO":"")+"\n"+(CercaExtintor()?"E - Recoger extintor":Time.time<mensajeHasta?mensaje:"Ctrl/C - Agacharse | Clic - Rociar"));
    }
}
