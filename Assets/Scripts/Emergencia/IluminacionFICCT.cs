using UnityEngine;

// Cambia las luces del edificio con la misma alarma que controla los NPC.
public class IluminacionFICCT : MonoBehaviour
{
    public PersonasFICCT personas;
    public Light[] normales;
    public Light[] emergencia;
    public Renderer[] indicadores;
    public Light luzExterior;
    [Range(0f,1f)] public float factorExterior = .35f;
    float intensidadExterior;
    bool estado;

    void Awake()
    {
        if (luzExterior) intensidadExterior = luzExterior.intensity;
        estado = personas && personas.EmergenciaActiva;
        Aplicar(estado);
    }
    void Update()
    {
        if (!personas || personas.EmergenciaActiva == estado) return;
        estado = personas.EmergenciaActiva;
        Aplicar(estado);
        Debug.Log("FICCT iluminacion: " + (estado ? "luces normales apagadas, emergencia encendida" : "normal"));
    }
    void Aplicar(bool activa)
    {
        if(normales != null) foreach(var l in normales) if(l) l.enabled = !activa;
        if(emergencia != null) foreach(var l in emergencia) if(l) l.enabled = activa;
        if(indicadores != null) foreach(var r in indicadores) if(r) r.enabled = activa;
        if(luzExterior) luzExterior.intensity = intensidadExterior * (activa ? factorExterior : 1f);
    }
}
