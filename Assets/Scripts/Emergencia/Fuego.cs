using UnityEngine;
 
// Un foco de fuego. Está apagado hasta que empieza la emergencia.
// Encendido, quema al jugador que entra en su zona.
public class Fuego : MonoBehaviour
{
    [Header("Partes del fuego")]
    [SerializeField] ParticleSystem llamas;
    [SerializeField] ParticleSystem humo;
    [SerializeField] Light luz;
    [SerializeField] AudioSource sonido;
 
    [Header("Luz")]
    [SerializeField] float intensidadLuz = 3f;
    [SerializeField] float velocidadParpadeo = 8f;
 
    bool encendido;
    bool progresivo, apagado;
    float edad, agua;
    Vector3 escalaInicial;
    public bool Encendido => encendido;
    public bool Grande => progresivo && edad >= 38f;
    public float RadioHumo => Mathf.Lerp(2.0f, 4.4f, Mathf.Clamp01(edad/38f));
    public void Preparar(bool grande = false)
    {
        progresivo = true; edad = grande ? 38f : 0f; agua = 0f;
        apagado = false; encendido = false; jugadorDentro = null;
        escalaInicial = transform.localScale;
        llamas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        humo.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        luz.enabled = false; sonido.Stop();
    }
    public bool Rociar(float segundos)
    {
        if (!encendido || Grande) return false;
        agua += segundos;
        if (agua >= 1.25f)
        {
            apagado = true; encendido = false;
            llamas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            humo.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            sonido.Stop(); luz.enabled = false;
            return true;
        }
        return false;
    }

    SaludJugador jugadorDentro;   // el jugador, mientras esté dentro de la zona del fuego
 
    void Awake()
    {
        luz.enabled = false;
    }
 
    // La llama el evento "Al Iniciar Emergencia" del GestorEmergencia.
    public void Encender()
    {
        if (apagado || encendido) return;
        encendido = true;
        llamas.Play();
        humo.Play();
        luz.enabled = true;
        sonido.Play();
    }
 
    void Update()
    {
        if (!encendido)
        {
            return;
        }
 
        if (progresivo)
        {
            edad += Time.deltaTime;
            transform.localScale = escalaInicial * Mathf.Lerp(.70f,1.35f,Mathf.Clamp01(edad/38f));
        }
        // PerlinNoise da números entre 0 y 1 que cambian suave: la luz titila como una llama.
        float ruido = Mathf.PerlinNoise(Time.time * velocidadParpadeo, 0f);
        luz.intensity = intensidadLuz * (0.6f + 0.4f * ruido);
 
        // Mientras el jugador siga dentro, lo mantiene en llamas.
        if (jugadorDentro != null)
        {
            jugadorDentro.Prender();
        }
    }
 
    // Unity llama a estas dos funciones cuando algo entra o sale del Box Collider con Is Trigger.
    void OnTriggerEnter(Collider otro)
    {
        SaludJugador salud = otro.GetComponent<SaludJugador>();
        if (salud != null)
        {
            jugadorDentro = salud;
        }
    }
 
    void OnTriggerExit(Collider otro)
    {
        if (otro.GetComponent<SaludJugador>() != null)
        {
            jugadorDentro = null;
        }
    }
}
