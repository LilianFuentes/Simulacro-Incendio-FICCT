using UnityEngine;
using UnityEngine.AI;

// Activa el obstaculo durante la emergencia; no vuelve a hornear el NavMesh.
public class RutasFICCT : MonoBehaviour
{
    public PersonasFICCT personas;
    public GameObject derrumbe;
    public float segundosDespuesAlarma=8f;
    public bool Bloqueada { get; private set; }
    public bool CarveVerificado { get; private set; }
    bool activado, verificado, pasoAntes;
    float verificarEn;
    bool TramoBloqueado()
    {
        Vector3 s=personas.salidaPrincipal.position;
        if(!NavMesh.SamplePosition(s+Vector3.forward*2.8f,out NavMeshHit a,.65f,NavMesh.AllAreas) ||
           !NavMesh.SamplePosition(s-Vector3.forward*2.8f,out NavMeshHit b,.65f,NavMesh.AllAreas)) return true;
        return NavMesh.Raycast(a.position,b.position,out NavMeshHit hit,NavMesh.AllAreas);
    }
    void Start()
    {
        if(!personas || !derrumbe) { Debug.LogError("FICCT: faltan referencias de bloqueo"); enabled=false; return; }
        derrumbe.SetActive(false);
    }
    void Update()
    {
        if(!personas.EmergenciaActiva) return;
        if(!activado && Time.time-personas.InicioEmergencia>=segundosDespuesAlarma)
        {
            pasoAntes=!TramoBloqueado();
            derrumbe.SetActive(true); activado=true; verificarEn=Time.time+.5f;
            Debug.Log("FICCT: derrumbe activado en salida principal. NavMeshObstacle carving.");
        }
        if(activado && !verificado && Time.time>=verificarEn)
        {
            verificado=true; Bloqueada=true;
            CarveVerificado=pasoAntes && TramoBloqueado();
            var path=new NavMeshPath();
            bool ruta=NavMesh.SamplePosition(personas.salidaEmergencia.position,out NavMeshHit a,1f,NavMesh.AllAreas) &&
                      NavMesh.SamplePosition(personas.puntoEncuentro.position,out NavMeshHit b,1f,NavMesh.AllAreas) &&
                      NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete;
            Debug.Log("FICCT: carve comprobado="+CarveVerificado+"; salida alternativa al patio="+ruta);
        }
    }
    void OnGUI()
    {
        if(!personas || !personas.EmergenciaActiva) return;
        var estilo=new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold,wordWrap=true};
        estilo.normal.textColor=activado?new Color(1f,.65f,.25f):Color.white;
        GUI.Box(new Rect(12,258,310,68),"");
        GUI.Label(new Rect(20,262,294,60),activado?"SALIDA PRINCIPAL BLOQUEADA\nUsa la salida de emergencia (este)\nRutas recalculadas: "+personas.RutasRecalculadas:"Salida principal disponible",estilo);
    }
}
