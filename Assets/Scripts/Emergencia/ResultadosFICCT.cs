using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Pantalla final del simulacro; las cifras proceden de los sistemas de juego.
public class ResultadosFICCT : MonoBehaviour
{
    public PersonasFICCT personas;
    public SaludJugador salud;
    public ControladorPrimeraPersona controlador;
    public IncendioFICCT incendio;
    float inicio, duracion, tiempoAlarma;
    float escalaAnterior = 1f;
    bool audioAnterior, finalizado, exito, recargando;
    int rescates, guiados, evacuados, total, misiones, apagados;
    bool manual;
    float vida;
    GUIStyle titulo, subtitulo, dato, nota, boton;
    Texture2D fondo, panel, botonVerde, botonGris;
    const float W = 640f, H = 460f;
    static readonly Rect Reiniciar = new Rect(30,365,280,52);
    static readonly Rect Salir = new Rect(330,365,280,52);

    void Start()
    {
        inicio = Time.time;
        if (!personas || !salud || !controlador || !incendio || !personas.puntoEncuentro)
        { Debug.LogError("FICCT resultados: faltan referencias."); enabled = false; }
    }
    bool EnPatio()
    {
        Vector3 d = controlador.transform.position - personas.puntoEncuentro.position;
        return Mathf.Abs(d.y) < 1.2f && Mathf.Abs(d.x) < 4.5f && Mathf.Abs(d.z) < 2.3f;
    }
    void LateUpdate()
    {
        if (finalizado)
        {
            var k = Keyboard.current;
            if (k != null && k.rKey.wasPressedThisFrame) { ReiniciarPartida(); return; }
            if (k != null && k.qKey.wasPressedThisFrame) { SalirJuego(); return; }
            // Soporta proyectos configurados exclusivamente con el nuevo Input System.
            var m = Mouse.current;
            if (m != null && m.leftButton.wasPressedThisFrame)
            {
                float s = Escala(); Vector2 o = Origen(s); Vector2 p = m.position.ReadValue();
                p.y = Screen.height - p.y; p = (p - o) / s;
                if (Reiniciar.Contains(p)) ReiniciarPartida();
                else if (Salir.Contains(p)) SalirJuego();
            }
            return;
        }
        if (salud.Derrotado) { Terminar(false); return; }
        if (personas.EmergenciaActiva && EnPatio() && Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
            Terminar(personas.Rescatados >= 3);
    }
    void Terminar(bool correcto)
    {
        if (finalizado) return;
        finalizado = true; exito = correcto;
        duracion = Mathf.Max(0, Time.time - inicio);
        tiempoAlarma = personas.EmergenciaActiva ? Mathf.Max(0,Time.time-personas.InicioEmergencia) : 0;
        rescates=personas.Rescatados; guiados=personas.Guiados; evacuados=personas.Evacuados; total=personas.TotalPersonas;
        manual=personas.AlarmaManual; apagados=incendio.FuegosApagados;
        misiones=Mathf.Min(3,rescates)+Mathf.Min(1,guiados)+(manual?1:0);
        vida=Mathf.Clamp01(salud.Vida/Mathf.Max(1f,salud.VidaMaxima))*100f;
        salud.OcultarMensajeFinal(); salud.enabled=false;
        controlador.enabled=false;
        Cursor.lockState=CursorLockMode.None; Cursor.visible=true;
        escalaAnterior=Time.timeScale; audioAnterior=AudioListener.pause;
        Time.timeScale=0f; AudioListener.pause=true;
        Debug.Log("FICCT resultado: "+(exito?"EXITO":"FRACASO")+" | rescates "+rescates+"/3 | misiones "+misiones+"/5");
    }
    void Restaurar()
    { Time.timeScale=escalaAnterior; AudioListener.pause=audioAnterior; }
    public void ReiniciarPartida()
    {
        if (!finalizado || recargando) return;
        var escena=SceneManager.GetActiveScene();
        if (escena.buildIndex < 0) { Debug.LogError("FICCT: agrega Escenario_FICCT a Scene List de Build Profiles para reiniciar."); return; }
        recargando=true; Restaurar(); SceneManager.LoadScene(escena.buildIndex);
    }
    public void SalirJuego()
    {
        if (recargando) return;
        recargando=true; Restaurar();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying=false;
#else
        Application.Quit();
#endif
    }
    void OnDestroy()
    {
        if(finalizado && !recargando) Restaurar();
        foreach(var t in new[]{fondo,panel,botonVerde,botonGris}) if(t) Destroy(t);
    }
    static Texture2D ColorPlano(Color c)
    {
        var t=new Texture2D(1,1); t.SetPixel(0,0,c); t.Apply(); return t;
    }
    static GUIStyle Estilo(int tam, Color c, TextAnchor a, bool negrita=false)
    {
        var e=new GUIStyle(GUI.skin.label){fontSize=tam,alignment=a,fontStyle=negrita?FontStyle.Bold:FontStyle.Normal,wordWrap=true};
        e.normal.textColor=c; return e;
    }
    void PrepararGUI()
    {
        if(titulo!=null) return;
        fondo=ColorPlano(new Color(.035f,.055f,.085f,.97f)); panel=ColorPlano(new Color(.08f,.12f,.18f,1));
        botonVerde=ColorPlano(new Color(.10f,.43f,.30f)); botonGris=ColorPlano(new Color(.22f,.27f,.34f));
        titulo=Estilo(30,Color.white,TextAnchor.MiddleCenter,true);
        subtitulo=Estilo(17,new Color(.70f,.79f,.88f),TextAnchor.MiddleCenter,true);
        dato=Estilo(19,Color.white,TextAnchor.MiddleLeft);
        nota=Estilo(15,new Color(.78f,.83f,.88f),TextAnchor.MiddleCenter);
        boton=Estilo(19,Color.white,TextAnchor.MiddleCenter,true);
    }
    float Escala() => Mathf.Min(Screen.width/(W+28f), Screen.height/(H+28f));
    Vector2 Origen(float s) => new Vector2((Screen.width-W*s)/2f,(Screen.height-H*s)/2f);
    static string Reloj(float t) { int n=Mathf.FloorToInt(t); return (n/60).ToString("00")+":"+(n%60).ToString("00"); }
    void OnGUI()
    {
        if(!personas || !controlador || !salud) return;
        PrepararGUI(); int profundidad=GUI.depth; GUI.depth=-1000;
        if(!finalizado)
        {
            if(personas.EmergenciaActiva && EnPatio())
            {
                GUI.Box(new Rect(Screen.width*.5f-180,Screen.height-84,360,64),"");
                GUI.Label(new Rect(Screen.width*.5f-175,Screen.height-82,350,60),
                    personas.Rescatados<3 ? "Espera a los rescatados en el patio.\nF - Finalizar (rescates incompletos)" : "Punto de encuentro seguro.\nF - Finalizar evacuación",nota);
            }
            GUI.depth=profundidad; return;
        }
        GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),fondo);
        Matrix4x4 anterior=GUI.matrix; float s=Escala(); Vector2 o=Origen(s);
        GUI.matrix=Matrix4x4.TRS(new Vector3(o.x,o.y,0),Quaternion.identity,new Vector3(s,s,1));
        GUI.DrawTexture(new Rect(0,0,W,H),panel);
        GUI.Label(new Rect(20,15,600,30),"SIMULACRO DE INCENDIO - FICCT",subtitulo);
        titulo.normal.textColor=exito?new Color(.30f,.92f,.61f):new Color(1f,.38f,.36f);
        GUI.Label(new Rect(10,49,620,48),exito?"EVACUACIÓN EXITOSA":"EVACUACIÓN NO COMPLETADA",titulo);
        GUI.Label(new Rect(20,101,600,35),exito?"Jugador a salvo y tres rescates completados.":vida<=0?"El jugador perdió toda su vida.":"Se finalizó sin completar los tres rescates.",nota);
        GUI.Label(new Rect(35,148,570,32),"Tiempo total:  "+Reloj(duracion)+"     |     Emergencia:  "+Reloj(tiempoAlarma),dato);
        GUI.Label(new Rect(35,183,570,32),"Personas rescatadas:  "+rescates+" / 3      |      Guiadas:  "+guiados+" / 1",dato);
        GUI.Label(new Rect(35,218,570,32),"Evacuados:  "+evacuados+" / "+total+"      |      Vida:  "+vida.ToString("0")+"%",dato);
        GUI.Label(new Rect(35,253,570,32),"Misiones completadas:  "+misiones+" / 5",dato);
        GUI.Label(new Rect(35,288,570,30),"Alarma manual:  "+(manual?"Sí":"No")+"      |      Fuegos apagados:  "+apagados,dato);
        GUI.Label(new Rect(22,322,596,30),"Misiones: 3 rescates + guiar a 1 persona + activar alarma manual.",nota);
        GUI.DrawTexture(Reiniciar,botonVerde); GUI.Label(Reiniciar,"REINICIAR PARTIDA [R]",boton);
        GUI.DrawTexture(Salir,botonGris); GUI.Label(Salir,"SALIR DEL JUEGO [Q]",boton);
        GUI.Label(new Rect(20,426,600,22),"Puedes usar los botones con el mouse o las teclas indicadas.",nota);
        GUI.matrix=anterior; GUI.depth=profundidad;
    }
}
