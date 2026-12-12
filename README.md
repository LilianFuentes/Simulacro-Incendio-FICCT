# Simulacro de incendio – FICCT

**Estudiante:** Lilian Fuentes Caquegua  
**Evaluación:** Segundo parcial – 12 de diciembre de 2026  
**Motor:** Unity 6.4 (6000.4.9f1) · Universal Render Pipeline (URP)  
**Plataforma de entrega:** Windows (64 bits)

## Descripción

Simulador educativo de evacuación en primera persona, desarrollado a partir del proyecto de evacuaciones realizado en clase. El escenario representa de manera simplificada el edificio de la FICCT, con planta baja y cuatro pisos superiores, aulas, laboratorios, escaleras, dos salidas y un patio de encuentro. El jugador debe ayudar a otras personas y ponerse a salvo mientras evoluciona la emergencia.

## Cómo ejecutar

### Desde Unity

1. Clonar o descargar el [repositorio del proyecto](https://github.com/LilianFuentes/Simulacro-Incendio-FICCT).
2. Abrir la carpeta raíz (la que contiene `Assets`, `Packages` y `ProjectSettings`) con Unity Hub y el editor 6000.4.9f1.
3. Permitir que Unity importe los recursos y resuelva las dependencias del proyecto (URP, Input System y AI Navigation).
4. Abrir `Assets/Scenes/Escenario_FICCT.unity` y presionar Play.

La escena ya contiene los sistemas instalados. No es necesario volver a ejecutar los instaladores del menú FICCT ni hornear NavMesh para jugar.

### Ejecutable para Windows

Una vez generado el build, extraer su carpeta completa y abrir el archivo `.exe`. Mantener junto al ejecutable la carpeta `_Data` y los demás archivos producidos por Unity. No se necesita instalar Unity para jugar con el build.

Para generar el build desde el editor: abrir **File > Build Profiles**, seleccionar Windows, comprobar que `Escenario_FICCT` esté habilitada y sea la primera escena de la lista, seleccionar **Build** y elegir una carpeta de salida fuera de `Assets`.

## Controles

| Control | Acción |
|---|---|
| W, A, S, D | Desplazamiento |
| Mouse | Mirar y orientar al jugador |
| Shift | Correr |
| Ctrl o C (mantener) | Agacharse y reducir el daño por humo |
| E | Recoger extintor, activar pulsador de alarma, rescatar o guiar personas cercanas |
| Clic izquierdo (mantener) | Rociar el extintor, una vez recogido |
| F | Finalizar la evacuación en el patio verde, durante la emergencia |
| R o botón Reiniciar | Reiniciar desde la pantalla final |
| Q o botón Salir | Salir desde la pantalla final |

## Misiones y funcionamiento de la partida

La simulación comienza con personas realizando recorridos normales. La alarma puede activarse manualmente mediante el pulsador; si no se activa, está prevista una activación automática después de 45 segundos.

Hay 23 personas: 19 que evacúan de forma autónoma, una desorientada y tres atrapadas. Las tres personas atrapadas esperan ayuda; tras interactuar con E, deben seguir al jugador hasta el punto de encuentro para que se contabilice el rescate.

| Misión | Ubicación / acción |
|---|---|
| Rescate 1 | Primer piso: localizar a la persona atrapada (naranja), interactuar con E y guiarla al patio. |
| Rescate 2 | Tercer piso: repetir el procedimiento. |
| Rescate 3 | Cuarto piso: repetir el procedimiento. |
| Guiar a una persona | Segundo piso: ayudar a la persona desorientada (amarilla) y acompañarla al patio. |
| Alarma manual | Planta baja: acercarse al pulsador e interactuar con E antes de la alarma automática. |

El extintor rojo está cerca de la posición inicial, a la derecha del jugador. El fuego pequeño inicial está en el aula izquierda de planta baja; el fuego grande está en el cuarto piso. Los fuegos pequeños pueden apagarse si se apunta correctamente dentro del alcance del extintor. Los grandes no pueden apagarse. El fuego crece y aparecen nuevos focos con el tiempo. El humo causa daño, menor cuando el jugador se agacha.

Ocho segundos después de activarse la emergencia, un derrumbe bloquea el acceso central de la salida principal. Los agentes recalculan su recorrido y utilizan la salida de emergencia del lado este. Los carteles pasan de verde a ámbar parpadeante; la salida bloqueada se indica en rojo. Las luces normales interiores se apagan y se encienden las luces rojas de emergencia, manteniendo una luz exterior atenuada para la visibilidad del escenario.

### Resultado de la partida

- **Éxito:** llegar vivo al patio verde con los tres rescates contabilizados y presionar F durante la emergencia.
- **Fracaso:** perder toda la vida o finalizar con F en el patio sin los tres rescates.
- Las cinco misiones se contabilizan por separado (tres rescates, una persona guiada y la alarma manual). El éxito exige los tres rescates; las otras dos misiones permiten completar el total de 5/5.
- La pantalla final muestra tiempo total y de emergencia, rescates, guiados, evacuados, misiones, alarma manual, fuegos apagados y vida restante. Permite reiniciar o salir.

## Ubicación de los requerimientos del examen

La escena principal para revisar todos los componentes es `Assets/Scenes/Escenario_FICCT.unity`.

| Requerimiento | Implementación y ubicación |
|---|---|
| Edificio de al menos cuatro pisos, aulas, laboratorio, escalera y patio | `Edificio_FICCT` en la escena, con `Planta_Baja` y `Piso_1` a `Piso_4`. Construcción mediante `Assets/Editor/ConstruirFICCT.cs`. |
| Dos salidas y punto de encuentro | Marcadores `Salida_Principal`, `Salida_Emergencia` y `PuntoEncuentro_FICCT` dentro del edificio. |
| Colisiones y límites | Colliders de la geometría del edificio, `CharacterController` del jugador y `Assets/Scripts/LimiteEscenario.cs`. |
| Navegación NavMesh | `NavMeshSurface` de `Edificio_FICCT`, `Assets/Materiales/FICCT_Generados/NavMesh_FICCT.asset` y opción 2 del menú FICCT. |
| Al menos 20 personas, rutas y velocidades variadas | `Sistema_Personas_FICCT`, `Assets/Scripts/PersonasFICCT.cs`; 23 agentes creados durante la partida con `NavMeshAgent`. |
| Persona desorientada y rescate de tres atrapados con E | `Assets/Scripts/PersonasFICCT.cs`, que gestiona estados, interacción, seguimiento y llegada al patio. |
| Misión extra: pulsador de alarma | `Pulsador_Alarma_E`, `PersonasFICCT.cs` y `Assets/Scripts/Emergencia/GestorEmergencia.cs`. |
| Extintor con raycast y partículas; fuegos pequeños y grandes | `Sistema_Incendio_FICCT`, `Assets/Scripts/Emergencia/IncendioFICCT.cs` y `Fuego.cs` en esa misma carpeta. |
| Crecimiento y propagación del fuego y humo | `Assets/Scripts/Emergencia/IncendioFICCT.cs`, `Fuego.cs` y `HumoAmbiente.cs`. El humo local es una aproximación mediante zonas, obstáculos y efectos visuales. |
| Daño por humo diferenciado de pie y agachado | `Assets/Scripts/Emergencia/SaludJugador.cs` y `Assets/Scripts/ControladorPrimeraPersona.cs`. |
| Derrumbe dinámico, NavMeshObstacle con Carve y recálculo | `Sistema_Rutas_FICCT`, `Assets/Scripts/Emergencia/RutasFICCT.cs` y `Assets/Scripts/PersonasFICCT.cs`. El bloqueo afecta al acceso central, no a toda la fachada abierta. |
| Señalización con Shader Graph | `Assets/SenalFICCT.shadergraph` (URP Unlit, propiedad `_ColorFICCT` conectada a Fragment / Base Color), `Assets/Materiales/FICCT_Generados/SenalFICCT.mat` y `Assets/Scripts/Emergencia/SenalesFICCT.cs`. |
| Luces normales y de emergencia | `Assets/Scripts/Emergencia/IluminacionFICCT.cs` e `Assets/Editor/InstalarIluminacionFICCT.cs`. Diez luces normales y 27 de emergencia. |
| Resultados de éxito o fracaso y reinicio | `Sistema_Resultados_FICCT`, `Assets/Scripts/Emergencia/ResultadosFICCT.cs` y `SaludJugador.cs`. |

## Organización del proyecto

- `Assets/Scenes/`: escena de clase y escena ampliada `Escenario_FICCT`.
- `Assets/Scripts/`: control del jugador, límites y comportamiento de personas.
- `Assets/Scripts/Emergencia/`: alarma, incendios, humo, salud, rutas, señalización, iluminación y resultados.
- `Assets/Editor/`: herramientas de construcción e instalación de las etapas FICCT.
- `Assets/Materiales/FICCT_Generados/`: materiales y datos de navegación del edificio.
- `Packages/` y `ProjectSettings/`: dependencias y configuración de Unity.

## Historial de desarrollo

| Commit | Avance |
|---|---|
| `b76ccce` | Proyecto base, edificio FICCT, NavMesh y sistema de rescates |
| `0b93cad` | Extintor, fuego y humo |
| `8a45d90` | Bloqueo dinámico de rutas y recálculo de evacuación |
| `ccbd307` | Shader Graph y señalización de emergencia |
| `d2a6d4c` | Iluminación automática de emergencia |
| `7256a3e` | Pantalla de resultados y reinicio de partida |

## Validación y entrega

Se realizaron pruebas en el editor de navegación, interacción con personas, extintor, propagación del incendio, bloqueo de rutas, señalización, iluminación, pantalla de fracaso y reinicio. La prueba final de éxito con los tres rescates en una misma partida, la comprobación del ejecutable fuera de Unity y el video de demostración de 2 a 3 minutos quedan pendientes de verificación al redactar este README.

Este proyecto es una simulación académica simplificada; no sustituye instrucciones profesionales ni protocolos reales de evacuación.
