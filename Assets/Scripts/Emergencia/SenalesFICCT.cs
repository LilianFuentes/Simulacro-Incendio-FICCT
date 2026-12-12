using UnityEngine;

// El Shader Graph Unlit recibe el color de cada senal por separado.
public class SenalesFICCT : MonoBehaviour
{
    public PersonasFICCT personas;
    public RutasFICCT rutas;
    public Renderer principal, alternativa;
    public TextMesh textoPrincipal, textoAlternativa;
    static readonly int ColorId = Shader.PropertyToID("_ColorFICCT");
    MaterialPropertyBlock bloque;
    void Awake() { bloque = new MaterialPropertyBlock(); }
    void Update()
    {
        if (!personas || !rutas || !principal || !alternativa) return;
        bool alarma = personas.EmergenciaActiva;
        bool cerrada = rutas.Bloqueada;
        float pulso = Mathf.Lerp(.36f, 1f, .5f + .5f * Mathf.Sin(Time.time * 2f * Mathf.PI * 1.4f));
        Color verde = new Color(.04f,.60f,.15f,1f);
        Color ambar = new Color(1f,.60f,.04f,1f);
        Color rojo = new Color(.94f,.035f,.025f,1f);
        Aplicar(principal, cerrada ? rojo : alarma ? Atenuar(ambar,pulso) : verde);
        Aplicar(alternativa, alarma ? Atenuar(ambar,pulso) : verde);
        if(textoPrincipal) textoPrincipal.text = cerrada ? "NO PASAR" : alarma ? "EVACUAR" : "SALIDA PRINCIPAL";
        if(textoAlternativa) textoAlternativa.text = alarma ? "EVACUAR ESTE" : "SALIDA EMERGENCIA";
    }
    static Color Atenuar(Color c,float f) { return new Color(c.r*f,c.g*f,c.b*f,1f); }
    void Aplicar(Renderer r,Color c)
    {
        r.GetPropertyBlock(bloque); bloque.SetColor(ColorId,c); r.SetPropertyBlock(bloque);
    }
}
