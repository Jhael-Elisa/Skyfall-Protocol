SKYFALL PROTOCOL

GAME DESIGN DOCUMENT

Edición revisada --- mundo terrestre y cuatro biomas principales

Versión 2.0 \| 2 de diciembre de 2026 Unity 6.5 · URP · Demo objetivo:
ExpoGame

# Control de cambios y criterio de esta revisión

Esta edición sustituye la premisa geográfica de la versión 1.0. Skyfall
Protocol ya no utiliza islas flotantes, archipiélagos aéreos, colonias
suspendidas ni desplazamiento entre masas de tierra voladoras. El mundo
está formado por territorios terrestres conectados, organizados en
biomas con identidad visual, recursos, fauna, peligros y progresión
propios.

Se conservan los pilares que siguen siendo compatibles con la nueva
dirección: supervivencia cooperativa, exploración, construcción,
fabricación, energía Aether, Resonancia, el Velo, La Caída Celestial,
Atlas Prime, criaturas alteradas y misterio narrativo. Las mecánicas que
dependían de islas flotantes o navegación aérea se eliminan o se
reinterpretan como exploración terrestre y anomalías localizadas.

Cuando una decisión no estaba definida en el documento original, se
marca como propuesta de diseño y deberá validarse mediante prototipos.
Esta revisión no afirma que los sistemas estén implementados.

# 1. Resumen ejecutivo

Skyfall Protocol es un videojuego cooperativo de supervivencia,
exploración y construcción ambientado en un planeta transformado por un
desastre cósmico. Tras La Caída Celestial, la superficie quedó marcada
por fracturas geológicas, ruinas, regiones alteradas y ecosistemas
afectados por una energía desconocida: el Aether. Una presencia anómala
conocida como el Velo modifica la fauna, distorsiona ciertas leyes
físicas y contamina territorios.

Los jugadores despiertan en el Valle del Refugio, una región
relativamente segura. Desde allí exploran biomas conectados, reúnen
recursos, fabrican herramientas, levantan una base, investigan ruinas y
se enfrentan a criaturas alteradas. La exposición al Aether puede
otorgar capacidades especiales, pero también aumenta la Resonancia y sus
riesgos.

La identidad del juego se apoya en tres pilares: un mundo terrestre con
biomas diferenciados y zonas de transición; la Resonancia como poder con
coste; y la reconstrucción cooperativa de una comunidad en un entorno
hostil.

Frase de presentación: «Sobrevive, explora y reconstruye en un mundo
transformado por el Aether, donde cada bioma esconde recursos, anomalías
y secretos del Velo».

# 2. Visión, género y experiencia

## 2.1 Fantasía del jugador

El jugador es un superviviente que aprende a interpretar un mundo
alterado, sale de un refugio precario para explorar territorios
desconocidos, reúne recursos y ayuda a reconstruir una comunidad. Puede
especializarse en exploración, construcción, ciencia o combate y decidir
cuánto riesgo acepta al utilizar el poder del Aether.

## 2.2 Sensaciones buscadas

-   Asombro al descubrir paisajes amplios, ruinas y ecosistemas
    visualmente distintos.
-   Tensión al internarse en regiones peligrosas, cuevas, cañones y
    zonas de anomalía.
-   Satisfacción al regresar con recursos y ver mejoras concretas en el
    refugio.
-   Curiosidad por las señales, registros y vestigios de Atlas Prime.
-   Riesgo y tentación cuando la Resonancia aumenta y concede
    capacidades especiales.
-   Cooperación práctica: dividir tareas, apoyarse en combate y
    construir en equipo.

## 2.3 Pilares de diseño

# 3. Universo e historia

## 3.1 La Caída Celestial

En 2147, la estación orbital Atlas Prime experimentó con una fuente de
energía interdimensional llamada Aether-Core. El experimento abrió
fisuras y desencadenó una reacción que alteró la corteza, el clima y los
sistemas naturales del planeta. Regiones enteras quedaron devastadas,
elevaciones colapsaron, valles se fracturaron y ecosistemas completos
cambiaron.

Algo atravesó las fisuras: una inteligencia o fenómeno vivo conocido
como el Velo. El Velo transforma la fauna y la flora, contamina
territorios y distorsiona localmente las leyes físicas. Su origen, la
función real de Atlas Prime y su relación con el Aether-Core se
descubren mediante exploración; no se explican por completo al inicio.

## 3.2 Estructura narrativa

Narración propuesta: combinar hallazgos ambientales, registros
recuperables, conversaciones de facción y eventos del mundo. La demo
presenta el misterio y una pista importante, sin resolver toda la trama.

# 4. Mundo y biomas

## 4.1 Estructura geográfica

El mundo se organiza como una gran región terrestre continua o
semiabierta. Los cuatro biomas principales se conectan mediante zonas de
transición naturales: cambios graduales de vegetación, elevación,
humedad, temperatura, composición del suelo y presencia de Aether. No
existen masas terrestres flotantes ni rutas entre islas.

Para el MVP, se recomienda un mapa compacto con cuatro sectores
conectados. La continuidad puede resolverse con una sola escena grande o
con sectores cargados de forma aditiva, siempre que la experiencia se
perciba como un territorio coherente. Las fronteras no deben ser líneas
rectas: se utilizan ríos, crestas montañosas, cañones, bosques de
transición y cambios de terreno.

## 4.2 Los cuatro biomas principales

## 4.3 Biomas secundarios y territorios de expansión

Los siguientes entornos pueden incorporarse después del MVP como
regiones terrestres. Son reinterpretaciones de zonas mencionadas en la
versión anterior; no son islas ni territorios suspendidos.

## 4.4 Lugares legendarios de endgame

-   El Coloso Dormido: formación montañosa y Titán petrificado; puede
    despertar parcialmente.
-   Complejo Atlas Prime: instalación terrestre de investigación y
    restos tecnológicos conectados con la estación orbital que originó
    el desastre.
-   El Corazón del Velo: región final de geometría alterada, gravedad
    inestable y cristales gigantes; hogar del Rey del Vacío.

## 4.5 Eventos mundiales

-   Lluvia de Meteoros: oportunidad limitada para recuperar materiales
    raros.
-   Tormenta Resonante: aumenta la exposición ambiental al Velo.
-   Eclipse Celestial: altera el comportamiento y la actividad de las
    criaturas.
-   Migración de Titanes: grandes criaturas recorren rutas terrestres
    entre biomas.
-   Brote de Corrupción: una zona se contamina temporalmente y cambia la
    fauna o los recursos. MVP: implementar una tormenta dinámica con
    aviso, fase de peligro y recuperación. Los eventos no deben destruir
    construcciones ni borrar inventarios sin advertencia y reglas
    claras.

# 5. Facciones

Las facciones expresan distintas respuestas al desastre. La afiliación
puede dar acceso a reputación, encargos y ventajas, pero no debe impedir
que los jugadores cooperen.

MVP: presentar las facciones mediante insignias, registros o un PNJ. No
se requiere implementar ramas completas de reputación.

# 6. Jugadores y cooperación

-   Cooperativo para hasta cuatro jugadores como objetivo del MVP.
-   Roles funcionales emergentes: exploración, recolección,
    construcción, ciencia, apoyo y combate.
-   Cada jugador aporta el equipo que lleva y puede colaborar en tareas
    comunes.
-   Los Ecos pueden apoyar al grupo, pero no sustituyen a los jugadores.
    Propuesta de reglas multijugador: autoría clara del mundo,
    reaparición en el refugio, recuperación del equipo caído y permisos
    de construcción configurables por anfitrión. Las reglas de pérdida y
    persistencia deben fijarse antes de implementar el guardado
    compartido.

# 7. Bucle de juego

## 7.1 Bucle principal

1.  Consultar el mapa, el clima, los objetivos y las señales de
    anomalía.
2.  Preparar equipo, consumibles y destino con el grupo.
3.  Desplazarse a pie o mediante movilidad terrestre disponible.
4.  Explorar, combatir, resolver obstáculos y recolectar.
5.  Gestionar salud, recursos y Resonancia durante la expedición.
6.  Regresar al refugio, procesar materiales, fabricar y mejorar la
    base.
7.  Investigar tecnología y desbloquear herramientas, rutas o
    capacidades.
8.  Responder a eventos, descubrir secretos y repetir con mayor alcance.

## 7.2 Bucle de sesión del MVP

Refugio → preparación → expedición terrestre → desafío del bioma → botín
u objetivo → retorno → mejora visible.

Objetivo propuesto: 15--25 minutos para completar la ruta principal de
la demo, con exploración opcional adicional.

# 8. Sistemas de juego

## 8.1 Exploración y navegación terrestre

La exploración se basa en desplazamiento a pie, lectura del relieve,
caminos, hitos visibles, ríos, cuevas, pasos montañosos y señalización
ambiental. El jugador debe poder orientarse por siluetas de montañas,
árboles singulares, ruinas, torres, estructuras y cambios de bioma.

La progresión de movilidad se reorienta hacia herramientas terrestres:

-   MVP: movimiento a pie, salto, escalada o ascenso limitado donde el
    diseño lo requiera, y esquiva.
-   Futuro: vehículos terrestres ligeros, monturas o criaturas de
    transporte, equipo de escalada y herramientas para atravesar zonas
    difíciles.
-   Las alas Aether o planeadores dejan de ser un sistema central. Si se
    conservan como equipo opcional, no deben ser necesarios para
    recorrer el mapa ni reemplazar la navegación terrestre. La Región
    Invertida conserva su identidad mediante anomalías gravitacionales
    localizadas: gravedad reducida, cambios de orientación, objetos
    suspendidos temporalmente o saltos alterados en áreas concretas. No
    se transforma todo el mundo en plataformas aéreas.

## 8.2 Recursos, inventario y crafteo

Recursos base: madera, piedra, fibras vegetales, agua y alimentos.
Recursos regionales: Madera Celeste, Savia Resonante, Polen Energético,
cristales Aether, minerales de gravedad, titanio, obsidiana y materiales
de la Zona Corrupta.

El inventario comunica cantidad, peso o espacio, uso, rareza y
procedencia. El crafteo consume materiales mediante recetas visibles;
las estaciones permiten fabricar objetos avanzados.

Propuesta MVP: inventario por espacios, acumulación de materiales,
recogida contextual, pantalla de receta y estación de fabricación.
Capacidad, cantidades y recetas se calibran con pruebas.

## 8.3 Construcción y colonia

La base principal se ubica en el Valle del Refugio, sobre terreno firme.
Piezas modulares: cimientos, plataformas, paredes, techos, puertas,
ventanas, cercas, puentes y estaciones. La construcción debe adaptarse a
pendientes y superficies terrestres, con comprobación de soporte y
previsualización clara.

La energía puede generarse mediante sistemas solares, eólicos y Núcleos
Aether. En la visión completa, alimenta dispositivos y módulos de
colonia.

MVP: construcción acotada de cimientos, paredes y una estación de
trabajo; sin simulación energética completa. La base muestra progreso
permanente.

## 8.4 Resonancia

Cada jugador tiene un Índice de Resonancia de 0 a 100 % que aumenta por
exposición al Aether, fenómenos del Velo y ciertas zonas. Puede
reducirse mediante descanso, refugios o consumibles estabilizadores
(propuesta).

La Resonancia debe ser una elección estratégica, no una barra de castigo
inevitable. Se muestra en HUD con umbrales, fuente reciente y señales
audiovisuales graduadas.

MVP: tres estados legibles (estable, elevado y crítico), un efecto de
percepción o detección y una habilidad breve. Los umbrales y duraciones
se calibran mediante pruebas.

## 8.5 Combate y daño

Combate en tercera persona con herramientas, armas y habilidades
apropiadas al tono de ciencia-fantasía. Los enemigos deben tener ataques
anunciados, ventanas de respuesta y señales visuales claras.

Propuesta de prototipo: ataque cuerpo a cuerpo, ataque a distancia,
esquiva, salud y recuperación limitada. Daño, cadencia, alcance y
munición son parámetros de balance, no decisiones finales.

## 8.6 Tecnología

La tecnología se desbloquea mediante investigación y recursos
regionales. En el MVP, limitar recetas a recolección, construcción,
movilidad terrestre y combate.

## 8.7 Ecos

Los Ecos son seres creados o alterados por el Velo, con personalidad
propia. Tipos previstos: Eco Constructor, Eco Médico, Eco Explorador y
Eco Guerrero. Se obtienen como compañeros que acompañan al grupo.

MVP: un Eco Explorador o Médico con una acción de apoyo, silueta clara y
comportamiento fiable. Afinidad y evolución quedan para una expansión
futura.

# 9. Enemigos y jefes

## 9.1 Familias de enemigos

-   Alterados: fauna terrestre corrompida; enseña combate básico.
-   Saqueadores: grupos hostiles que ocupan campamentos, carreteras y
    recursos.
-   Fragmentados: seres atrapados entre dimensiones, capaces de
    atravesar obstáculos en zonas de anomalía.
-   Devoradores: fauna agresiva de regiones urbanas o corruptas.
-   Robots dañados: defensas tecnológicas que protegen instalaciones y
    ruinas.
-   Ecos hostiles: criaturas que utilizan capacidades de apoyo de forma
    ofensiva.

## 9.2 Titanes

-   Leviatán de la Falla: criatura colosal que se desplaza por ríos,
    cañones o grandes extensiones terrestres.
-   Colmena Infinita: criatura formada por innumerables insectos.
-   Coloso Etheriano: montaña viviente o Titán de escala geológica.
-   Rey del Vacío: jefe final que controla las fisuras.

## 9.3 Jefe de la demo

La Zona Corrupta culmina en un encuentro compacto contra una criatura o
Titán de esa región. El nombre y diseño final no están fijados. El Rey
del Vacío queda reservado para el endgame.

El encuentro debe tener fases distinguibles, ataques anunciados,
oportunidades de apoyo para cuatro jugadores y una recompensa que
desbloquee una mejora de movilidad, fabricación o historia.

# 10. Dirección de arte y audio

## 10.1 Dirección visual

Estilo objetivo: 3D realista y cinematográfico, ciencia-fantasía y
presentación de alta calidad. Los materiales deben ser PBR, con
superficies creíbles, desgaste, escala ambiental y buena lectura a
distancia. Los personajes y criaturas pueden conservar una estilización
ligera en rostros y proporciones expresivas, pero su anatomía,
materiales y siluetas deben sentirse coherentes con el mundo.

El Aether debe aparecer como acento concentrado en fuentes, equipo,
grietas o señales importantes; no debe iluminar indiscriminadamente
todos los escenarios.

## 10.2 Personajes y criaturas

Las referencias conceptuales incluyen colonos, exploradores, ingenieros,
combatientes, científicos, pilotos, líderes y criaturas como el Jabalí
Celestial y el Lobo Resonante. Las imágenes generadas son referencias de
diseño, no modelos listos para producción.

Presupuesto propuesto para la demo: un personaje jugable modular,
variantes económicas y un enemigo distintivo por encuentro principal.
Priorizar silueta, rig, animaciones y legibilidad antes que variedad
cosmética.

## 10.3 Audio

Cada bioma necesita una identidad sonora: viento y fauna del valle,
ambiente orgánico y tonos resonantes del bosque, ecos y sonidos
espaciales en la Región Invertida, y sonidos distorsionados en la Zona
Corrupta. El audio debe advertir tormentas, anomalías, criaturas y
cambios de Resonancia sin ocultar señales críticas.

# 11. Interfaz y accesibilidad

HUD mínimo: salud, energía o resistencia, Resonancia, recursos
recogidos, herramienta equipada, estado de compañeros, objetivo y
alertas del bioma.

Interfaces: inventario, recetas, construcción, mapa terrestre, registro
de hallazgos, investigación y colonia. La información crítica debe
expresarse con texto, icono o forma además del color.

Requisitos propuestos: reasignación de controles, sensibilidad
configurable, subtítulos, escalado de UI, opciones para reducir
destellos y sacudidas de cámara, alertas visuales para señales sonoras y
controles accesibles.

# 12. Alcance del MVP ExpoGame

## 12.1 Contenido obligatorio

-   Una ruta jugable que conecte los cuatro biomas en un mapa terrestre
    compacto.
-   Valle del Refugio como inicio, retorno, construcción y fabricación.
-   Bosque Luminar para exploración y recolección regional.
-   Región Invertida con una mecánica gravitacional localizada,
    comprensible y superable.
-   Zona Corrupta como desafío y clímax de la demo.
-   Recursos, inventario, crafteo y construcción modular acotada.
-   Movimiento terrestre y navegación por hitos; sin necesidad de
    planeador o transporte aéreo.
-   Resonancia con beneficio y riesgo observables.
-   Dos enemigos comunes y un encuentro de Titán o jefe.
-   Un Eco compañero.
-   Un evento dinámico de tormenta con aviso y recuperación.
-   Cooperativo para cuatro jugadores como objetivo de producto.
-   Una pista narrativa sobre Atlas Prime, el Aether-Core o el Velo.

## 12.2 Fuera de alcance del primer MVP

-   Mundo procedural completo o biomas que cambian de posición.
-   Geografía flotante, islas suspendidas y navegación entre islas.
-   Vehículos voladores, dirigibles y fortalezas voladoras.
-   Las cuatro facciones completamente jugables y sus árboles de
    reputación.
-   Toda la progresión de eras y el endgame.
-   Persistencia masiva, economía de servidor o contenido estacional.
-   Todos los Titanes y la campaña completa hasta el Rey del Vacío.

## 12.3 Criterios de aceptación

1.  El jugador comienza en el Valle del Refugio, se equipa y entiende el
    objetivo.
2.  Puede recorrer la ruta terrestre prevista sin bloqueos o límites
    invisibles confusos.
3.  La Región Invertida demuestra una regla gravitacional distinta y
    comunica cómo navegarla.
4.  La Resonancia cambia una capacidad y presenta claramente un riesgo.
5.  El jugador recoge un recurso regional y lo convierte en una mejora
    visible.
6.  La tormenta se anuncia con tiempo, afecta la expedición y termina
    sin bloquear el progreso.
7.  Hasta cuatro jugadores pueden colaborar en la ruta y el encuentro
    final, si el modo online está habilitado.
8.  La demo puede reiniciarse y completarse consistentemente en el
    equipo objetivo.

# 13. Arquitectura técnica de referencia

La versión 1.0 del GDD registraba Unity 6.5 (6000.5.6f1), URP 17.5.0 e
Input System 1.20.0. Estos datos deben verificarse en el proyecto actual
antes de producción. El documento no afirma que todos los sistemas estén
implementados.

## 13.1 Estructura sugerida de contenidos

Assets/ Skyfall/ Art/ Characters/ Creatures/ Environment/
ValleDelRefugio/ BosqueLuminar/ RegionInvertida/ ZonaCorrupta/
Materials/ VFX/ UI/ Audio/ Music/ SFX/ Ambience/ Data/ Items/ Recipes/
Enemies/ Biomes/ Events/ Prefabs/ Characters/ Building/ Enemies/ World/
Scenes/ Bootstrap/ Demo/ Biomes/ Scripts/ Core/ Player/ World/ Biomes/
Inventory/ Building/ Resonance/ Combat/ UI/ Networking/ Settings/
Documentation/ GDD_Skyfall_Protocol_v2.md

## 13.2 Principios técnicos

-   Mantener datos de objetos, recetas, enemigos, biomas y eventos fuera
    de lógica rígida, por ejemplo con ScriptableObjects.
-   Separar control, estado de jugador, interacción y presentación para
    facilitar iteraciones.
-   Usar el Input System disponible en el proyecto.
-   Mantener escalas, materiales, LOD y presupuesto de render adecuados
    para URP.
-   Diseñar los eventos ambientales como sistemas configurables; no
    introducir generación procedural antes de validar la ruta fija.
-   Validar la solución de red antes de prometer cooperativo online.
    Mantener un modo local reproducible para exhibición.
-   Definir guardado, autoridad de red, reconexión y propiedad de
    construcciones antes de producción multijugador.

# 14. Producción y prioridades

Orden de prioridad: (1) movimiento y lectura del espacio terrestre, (2)
identidad y transición de biomas, (3) supervivencia y recompensa, (4)
Resonancia y anomalías, (5) cooperación, (6) acabado visual. No producir
el conjunto completo de assets antes de validar los pilares.

# 15. Riesgos y respuestas de diseño

# 16. Preguntas abiertas para la siguiente iteración

-   ¿La demo de ExpoGame debe ser online o se acepta una presentación
    local/cooperativo simulado?
-   ¿La cámara y el esquema de control definitivos serán tercera
    persona?
-   ¿La caída elimina recursos, equipo o solo devuelve al jugador al
    refugio?
-   ¿Qué regla conserva materiales y construcciones al cerrar la sesión?
-   ¿Qué tamaño y duración tendrá cada bioma en la ruta de demo?
-   ¿Qué Titán o jefe concreto cerrará la Zona Corrupta?
-   ¿Qué equipo de hardware define el presupuesto de rendimiento?
-   ¿Qué tamaño, duración y responsable tendrá cada tarea de producción?

# 17. Inventario inicial de assets

Esta lista convierte los conceptos visuales en un inventario de
producción. No supone que los archivos ya existan.

## Valle del Refugio

-   Malla base de terreno terrestre: valle, praderas, colinas, riberas y
    acantilados naturales.
-   Árboles, rocas, arbustos, hierbas, fibras y recursos recolectables.
-   Casas dañadas, fogata, puentes, pozo, torre, ruinas y campamento de
    supervivientes.
-   Estación de crafteo y piezas básicas de construcción.

## Bosque Luminar

-   Terreno de bosque húmedo con claros, cuencas y pequeñas elevaciones.
-   Árboles gigantes, hongos azules, flores luminosas, raíces y
    vegetación bioluminiscente.
-   Cristales Aether, insectos de luz y elementos de Savia Resonante.
-   Fauna alterada y puntos de recolección.

## Región Invertida

-   Terreno de cordillera, cañones, terrazas rocosas y fallas
    geológicas.
-   Fragmentos minerales y formaciones rocosas afectadas por gravedad.
-   Ruinas y árboles deformados por anomalías, como assets separados.
-   Cascadas ascendentes o fenómenos gravitacionales localizados como
    VFX separados.

## Zona Corrupta

-   Terreno erosionado, fracturado y contaminado.
-   Vegetación mutada, raíces pulsantes y cristales corruptos.
-   Efectos de fisura, distorsión y tormenta con intensidad
    configurable.
-   Enemigo común y jefe con ataques legibles.

## Assets compartidos

-   Personaje superviviente modular, herramientas, armas y animaciones
    de movimiento e interacción.
-   Criaturas, incluyendo Jabalí Celestial y Lobo Resonante, con
    anatomía creíble y estilización ligera.
-   Un Eco compañero.
-   UI de recursos, inventario, Resonancia, fabricación, mapa y alertas.
-   Audio ambiente diferenciado por bioma y señales de peligro. Criterio
    de producción: priorizar silueta, lectura de escala, compatibilidad
    con URP, colisiones, LOD y rendimiento. Los conceptos visuales no
    sustituyen mallas optimizadas, materiales, rigging, animaciones ni
    verificación de licencias.

# 18. Sistema de progresión del jugador

Skyfall Protocol evita que el crecimiento dependa exclusivamente de
niveles. La progresión combina experiencia personal, dominio de la
Resonancia y desarrollo tecnológico de la colonia. Dos jugadores con el
mismo tiempo de juego pueden evolucionar de forma diferente según sus
decisiones.

## 18.1 Fuentes de experiencia

-   Descubrir nuevas regiones y subzonas.
-   Investigar ruinas y anomalías.
-   Completar expediciones y misiones.
-   Eliminar criaturas.
-   Construir y mejorar estructuras.
-   Participar en eventos mundiales.
-   Derrotar Titanes.

## 18.2 Niveles y especializaciones

Cada nivel puede otorgar puntos de talento, acceso a recetas y
bonificaciones menores. La progresión principal continúa vinculada a la
Resonancia y a las decisiones del jugador. No existen clases bloqueadas.

-   Exploración: movilidad terrestre, orientación, rastreo y
    descubrimiento.
-   Construcción: menor coste, reparaciones y eficiencia de
    infraestructura.
-   Ciencia: análisis de anomalías, artefactos e investigación Aether.
-   Combate: daño, defensa, manejo de armas y supervivencia hostil.

# 19. Sistema de talentos

Las especializaciones pueden modificarse mediante laboratorios
avanzados, según el sistema de progresión que se valide.

# 20. Sistema de misiones

## 20.1 Misiones principales

Relacionadas con Atlas Prime, el Velo, los Titanes, la Resonancia y la
investigación de los cuatro biomas. Su función es revelar gradualmente
la historia principal.

## 20.2 Misiones secundarias

Pueden proceder de colonos, comerciantes, científicos y facciones.
Objetivos típicos: transporte terrestre, recolección, rescate,
investigación, defensa de asentamientos y eliminación de amenazas.

## 20.3 Contratos dinámicos

-   Caravana desaparecida.
-   Fisura detectada en una región.
-   Campamento atacado por saqueadores.
-   Actividad de un Titán.
-   Brote de corrupción o contaminación de recursos.

# 21. Sistema de reputación

Cada facción posee reputación independiente. Rangos propuestos: Neutral
→ Conocido → Aliado → Veterano → Campeón.

Recompensas posibles: equipamiento exclusivo, planos, herramientas
especializadas y acceso a misiones. Las ventajas no deben impedir la
cooperación entre jugadores.

# 22. Sistema de investigación

# 23. Sistema de clima

El clima modifica visibilidad, navegación, comportamiento de criaturas y
exposición al Aether.

# 24. Agricultura y domesticación

## 24.1 Cultivos

Cultivos propuestos: Flor Luminar, Fruto Nebular y Hongo de Nube. Su
disponibilidad depende del bioma y de las condiciones ambientales.

## 24.2 Domesticación

Criaturas domesticables propuestas: Ciervo Celestial, Ave Nebular y
bestias terrestres de transporte. La domesticación permite producción
estable, compañía o movilidad y reduce la dependencia de expediciones.

Los nombres son conceptos de diseño pendientes de validar en prototipo.

# 25. Sistema energético

Las colonias utilizan energía para alimentar estaciones, iluminación,
defensas y dispositivos.

-   Solar: producción estable durante condiciones favorables.
-   Eólica: producción variable según clima y región.
-   Aether: producción avanzada, mayor eficiencia y riesgo de Resonancia
    o corrupción. El sistema energético completo es una meta de visión;
    el MVP puede limitarse a una estación funcional y una fuente de
    energía simplificada.

# 26. Sistema de daño y armaduras

# 27. Sistema de botín

Los enemigos y puntos de interés pueden otorgar recursos, componentes,
planos y tecnología. Rarezas propuestas: Común → Poco común → Raro →
Épico → Legendario. La rareza debe comunicar utilidad y no depender
únicamente del color.

# 28. Eventos de colonia

-   Ataque de saqueadores: defensa del asentamiento.
-   Invasión corrupta: criaturas del Velo atacan una zona habitada.
-   Tormenta Resonante: afecta la producción y exige proteger
    dispositivos.
-   Fallo energético: interrumpe sistemas y requiere reparación.

# 29. Sistema de logros

Categorías: exploración, construcción, historia, combate, cooperación,
investigación y supervivencia.

# 30. Endgame

El objetivo final deja de ser construir una Fortaleza Voladora. La
progresión culmina en el desarrollo de una colonia avanzada y en la
expedición al Corazón del Velo.

Requisitos propuestos: Corazones de Titán, tecnología Atlas y control
avanzado de Resonancia. El Corazón del Velo contiene la verdad sobre
Atlas Prime, tecnología legendaria y el enfrentamiento con el Rey del
Vacío.

# 31. Finales

-   Purificación: el Aether desaparece y el mundo pierde sus capacidades
    anómalas.
-   Simbiosis: la humanidad acepta evolucionar junto al Aether.
-   Dominio: los supervivientes logran controlar al Velo y sus fisuras.
    Los finales son posibilidades narrativas de la visión completa; no
    forman parte del MVP.

# 32. Diseño de interfaz

HUD: salud, energía/resistencia, Resonancia, objetivos, recursos
rápidos, estado de compañeros y alertas del bioma.

Menús: inventario, construcción, investigación, mapa terrestre, registro
de descubrimientos y gestión de colonia.

# 33. Métricas de evaluación

Los KPI de la versión anterior se conservan como objetivos tentativos,
no como resultados ni compromisos garantizados.

# 34. Roadmap

1.  Fase 1: Prototipo jugable.
2.  Fase 2: Vertical Slice de los cuatro biomas.
3.  Fase 3: MVP ExpoGame.
4.  Fase 4: Alpha.
5.  Fase 5: Beta.
6.  Fase 6: Early Access.
7.  Fase 7: Versión 1.0.

# 35. Visión futura

Expansiones previstas: nuevos continentes y biomas terrestres, colonias
avanzadas, Titanes adicionales, afinidades nuevas, sistemas PvPvE y
regiones dimensionales. Cualquier contenido futuro deberá respetar la
premisa geográfica terrestre; no se reintroducen islas flotantes salvo
que la dirección creativa cambie explícitamente.

# Conclusión

Skyfall Protocol combina supervivencia, exploración, construcción y
cooperación en un mundo terrestre transformado por La Caída Celestial.
Sus cuatro biomas principales ---Valle del Refugio, Bosque Luminar,
Región Invertida y Zona Corrupta--- ofrecen una progresión clara de
descubrimiento, recursos y peligro.

La Resonancia, la energía Aether y el Velo mantienen la identidad de
ciencia-fantasía del proyecto. La geografía, en cambio, cambia por
completo: ya no hay islas flotantes ni colonización aérea. El objetivo
es que el jugador sienta que reconstruye una civilización mientras
recorre territorios conectados, comprende las anomalías del mundo y
descubre qué ocurrió realmente con Atlas Prime.

  -----------------------------------------------------------------------
  Dato                                Definición revisada
  ----------------------------------- -----------------------------------
  Género                              Supervivencia, exploración,
                                      construcción, acción y cooperación.

  Mundo                               Mundo terrestre continuo o
                                      semiabierto, dividido en biomas
                                      conectados.

  Biomas principales                  Valle del Refugio, Bosque Luminar,
                                      Región Invertida y Zona Corrupta.

  Estilo visual                       3D realista y cinematográfico,
                                      ciencia-fantasía; criaturas y
                                      personajes pueden tener una
                                      estilización ligera sin perder
                                      anatomía creíble.

  Motor                               Unity 6.5 (6000.5.6f1), Universal
                                      Render Pipeline, según la
                                      información del GDD original.

  Objetivo inicial                    Demo vertical para ExpoGame;
                                      alcance acotado y validable.
  -----------------------------------------------------------------------

  -----------------------------------------------------------------------
  Pilar                   Regla de diseño         Prueba de éxito
  ----------------------- ----------------------- -----------------------
  Mundo terrestre vivo    Los biomas se           El jugador reconoce una
                          distinguen por relieve, región y anticipa sus
                          clima, vegetación,      riesgos.
                          fauna, sonido y         
                          peligros.               

  Riesgo con recompensa   Los recursos raros y    El jugador entiende qué
                          poderes exigen          puede ganar y qué
                          preparación y           arriesga.
                          exposición.             

  Construir para          La base cubre           Cada mejora facilita
  sobrevivir              necesidades y habilita  una acción o desbloquea
                          expediciones más        una opción.
                          ambiciosas.             

  Cooperación emergente   Exploración, apoyo,     Un grupo reparte tareas
                          construcción y combate  sin clases
                          se complementan.        obligatorias.

  Anomalías con intención El Aether y el Velo     Los fenómenos
                          alteran lugares         sorprenden sin volver
                          concretos y generan     injusta la navegación.
                          decisiones legibles.    
  -----------------------------------------------------------------------

  -----------------------------------------------------------------------
  Etapa                               Contenido
  ----------------------------------- -----------------------------------
  Inicio                              El jugador despierta en el Valle
                                      del Refugio, aprende a sobrevivir y
                                      encuentra señales de otros colonos.

  Desarrollo                          Explora el Bosque Luminar,
                                      investiga anomalías de la Región
                                      Invertida y reúne pistas sobre el
                                      Velo.

  Revelación                          Los registros y ruinas conectan los
                                      sucesos de los biomas con Atlas
                                      Prime y el Aether-Core.

  Endgame                             El jugador accede a territorios
                                      extremos, descubre el Corazón del
                                      Velo y se enfrenta al Rey del
                                      Vacío.
  -----------------------------------------------------------------------

  ------------------------------------------------------------------------
  Bioma             Apariencia y       Recursos y        Riesgos y función
                    topografía         oportunidades     
  ----------------- ------------------ ----------------- -----------------
  Valle del Refugio Praderas, colinas  Madera, piedra,   Zona inicial de
                    suaves, bosques    fibras, agua,     peligro bajo.
                    comunes, ríos,     alimentos         Tutorial, primer
                    lagunas, cuevas    básicos, semillas refugio,
                    pequeñas, ruinas y y materiales de   fabricación y
                    restos de          construcción.     construcción.
                    asentamientos.                       

  Bosque Luminar    Bosque antiguo y   Savia Resonante,  Fauna alterada,
                    denso; árboles     Madera Celeste,   visibilidad
                    gigantes, hongos y Polen Energético, variable y
                    flora              hongos            aumento de
                    bioluminiscente,   especiales,       Resonancia. Zona
                    claros húmedos,    cristales Aether  de exploración y
                    lagunas y          y plantas         recursos
                    cascadas.          medicinales.      especiales.

  Región Invertida  Cordilleras        Minerales raros,  Alteraciones
                    fracturadas,       fragmentos de     gravitacionales
                    cañones,           gravedad,         en áreas
                    formaciones        artefactos y      delimitadas,
                    rocosas            materiales de     rutas verticales
                    imposibles,        ruinas antiguas.  y desafíos de
                    terrazas                             navegación
                    desplazadas y                        terrestre.
                    anomalías                            
                    gravitacionales                      
                    localizadas.                         

  Zona Corrupta     Terreno devastado, Materiales        Alta hostilidad,
                    roca oscura,       corruptos,        distorsiones,
                    grietas rojizas,   componentes de    criaturas mutadas
                    vegetación mutada, endgame, muestras y encuentro
                    suelo contaminado  del Velo y        principal de la
                    y estructuras      recursos de alto  demo.
                    orgánicas.         valor.            
  ------------------------------------------------------------------------

  -----------------------------------------------------------------------
  Región futura                       Reinterpretación terrestre
  ----------------------------------- -----------------------------------
  Altiplano Cristalino                Cordillera mineral con geodas,
                                      cristales, lagos reflectantes y
                                      puzles de luz.

  Desierto Conductivo                 Desierto de dunas, obeliscos,
                                      restos de satélites y tormentas de
                                      arena.

  Cuenca Volcánica                    Región geotérmica con lava,
                                      géiseres, roca negra y minerales
                                      ígneos.

  Jardines Aether                     Reserva ecológica terrestre con
                                      lagos, vegetación abundante y fauna
                                      luminosa.

  Mar de Nubes                        Se elimina como mar de islotes;
                                      puede reinterpretarse como una
                                      meseta de niebla, humedales
                                      elevados o una región de nubes
                                      bajas, si resulta útil.

  Ciudad Abandonada                   Metrópolis terrestre parcialmente
                                      colapsada, con rascacielos dañados,
                                      vías, vehículos y tecnología.

  Fisura Dimensional                  Zona o instalación terrestre donde
                                      el espacio y el tiempo presentan
                                      anomalías.

  El Vacío                            Dimensión o región final accesible
                                      mediante una fisura; no requiere
                                      geografía flotante.
  -----------------------------------------------------------------------

  -----------------------------------------------------------------------
  Facción                 Ideal                   Ventajas futuras
  ----------------------- ----------------------- -----------------------
  Los Restauradores       Reconstruir la          Construcción avanzada,
                          civilización.           producción y bases
                                                  resistentes.

  Los Nómadas             Explorar y vivir en     Movilidad terrestre,
                          movimiento por el       exploración y
                          territorio.             supervivencia fuera de
                                                  la base.

  Los Vigilantes          Eliminar la influencia  Ventajas contra
                          del Velo.               criaturas y equipo
                                                  especializado.

  Los Simbiontes          Fusionarse con el       Poderes especiales con
                          Aether.                 corrupción progresiva
                                                  como coste.
  -----------------------------------------------------------------------

  -----------------------------------------------------------------------
  Banda                               Efectos
  ----------------------------------- -----------------------------------
  Baja                                Salud estable y resistencia normal.

  Media                               Percepción mejorada y detección de
                                      recursos raros.

  Alta                                Poderes especiales, con
                                      alucinaciones, eventos aleatorios y
                                      atracción de criaturas.

  Crítica                             Mutación temporal, pérdida parcial
                                      de control o transformación en
                                      amenaza para otros jugadores;
                                      requiere reglas de accesibilidad y
                                      consentimiento.
  -----------------------------------------------------------------------

  -----------------------------------------------------------------------
  Era                                 Tecnología
  ----------------------------------- -----------------------------------
  Supervivencia                       Hachas, fogatas, arcos,
                                      herramientas manuales y refugios.

  Industrial                          Generadores, comunicaciones,
                                      estaciones y armas de fabricación.

  Aether                              Exotrajes, escudos, drones y
                                      dispositivos de Resonancia.

  Anómala                             Manipulación gravitacional
                                      localizada, teletransporte y
                                      tecnología del Velo.
  -----------------------------------------------------------------------

  -----------------------------------------------------------------------
  Bioma                               Lenguaje visual
  ----------------------------------- -----------------------------------
  Valle del Refugio                   Verdes naturales, tierra, roca,
                                      madera envejecida, metal
                                      reutilizado y ruinas cubiertas
                                      parcialmente.

  Bosque Luminar                      Verdes profundos, azules y cian
                                      bioluminiscentes; luz más intensa
                                      de noche, humedad y vegetación
                                      antigua.

  Región Invertida                    Rocas frías, tonos violetas
                                      discretos, fracturas, planos
                                      imposibles y señales visuales de
                                      gravedad alterada.

  Zona Corrupta                       Roca oscura, tierras cenicientas,
                                      grietas rojas, materia orgánica
                                      mutada y contraste controlado.
  -----------------------------------------------------------------------

  -----------------------------------------------------------------------
  Fase                                Objetivo
  ----------------------------------- -----------------------------------
  1\. Prototipo de experiencia        Movimiento terrestre, cámara,
                                      colisiones, una zona greybox y
                                      límites del mundo.

  2\. Pilares distintivos             Prototipar gravedad localizada y
                                      Resonancia; validar comprensión y
                                      equilibrio.

  3\. Bucle de supervivencia          Añadir recolección, inventario,
                                      recetas, construcción y retorno con
                                      mejora visible.

  4\. Encuentro y mundo reactivo      Implementar enemigos, jefe, Eco y
                                      tormenta dinámica.

  5\. Integración cooperativa         Definir autoridad, sincronización
                                      de combate, construcción,
                                      inventario y condiciones de sesión.

  6\. Arte, audio y presentación      Reemplazar greybox prioritario,
                                      optimizar, integrar UI y preparar
                                      la demo.
  -----------------------------------------------------------------------

  -----------------------------------------------------------------------
  Riesgo                              Respuesta
  ----------------------------------- -----------------------------------
  Alcance excesivo para una demo      Proteger una ruta vertical breve de
                                      cuatro biomas y posponer sistemas
                                      de endgame.

  Los biomas se sienten como mapas    Usar transiciones naturales,
  separados                           continuidad de relieve y rutas
                                      terrestres legibles.

  Región Invertida resulta confusa    Limitar la gravedad alterada a
                                      áreas concretas y comunicar sus
                                      reglas con señales redundantes.

  Resonancia se siente como           Mostrar beneficio y coste, permitir
  penalización                        decisiones informadas y ofrecer
                                      recuperación.

  Multijugador retrasa el prototipo   Validar primero el núcleo local y
                                      seleccionar arquitectura de red
                                      antes de prometer online.

  Arte costoso antes de validar       Usar greybox funcional y producir
  mecánicas                           arte final solo para la ruta de
                                      demo.

  Efectos visuales afectan            Permitir reducir destellos,
  accesibilidad                       distorsión y sacudidas; duplicar
                                      alertas con señales claras.
  -----------------------------------------------------------------------

  -----------------------------------------------------------------------
  Especialización         Rama                    Ejemplos de talentos
  ----------------------- ----------------------- -----------------------
  Explorador              Navegación              Menor consumo de
                                                  resistencia,
                                                  desplazamiento más
                                                  eficiente y mejor
                                                  escalada.

  Explorador              Cartografía             Detección de recursos
                                                  raros, rastros y rutas
                                                  ocultas.

  Ingeniero               Constructor             Menor coste de
                                                  construcción y
                                                  reparaciones
                                                  aceleradas.

  Ingeniero               Energía                 Mejor eficiencia de
                                                  generadores y
                                                  dispositivos.

  Científico              Análisis                Más información sobre
                                                  anomalías y artefactos.

  Científico              Resonancia              Investigación acelerada
                                                  y mayor control del
                                                  Aether.

  Combatiente             Asalto                  Daño aumentado y mejor
                                                  manejo de armas.

  Combatiente             Defensa                 Más resistencia y
                                                  protección.
  -----------------------------------------------------------------------

  -----------------------------------------------------------------------
  Línea                               Áreas de investigación
  ----------------------------------- -----------------------------------
  Básica                              Herramientas, construcción,
                                      agricultura y supervivencia.

  Industrial                          Energía, comunicaciones, estaciones
                                      y vehículos terrestres.

  Aether                              Drones, escudos, Resonancia y
                                      dispositivos energéticos.

  Anómala                             Manipulación gravitacional
                                      localizada, fisuras y tecnología
                                      del Velo.
  -----------------------------------------------------------------------

  -----------------------------------------------------------------------
  Fenómeno                            Efecto
  ----------------------------------- -----------------------------------
  Tormenta Resonante                  Incrementa Resonancia y puede
                                      mejorar la aparición de recursos
                                      raros.

  Niebla Aether                       Reduce visibilidad y puede ocultar
                                      criaturas o señales.

  Lluvia Electrostática               Afecta dispositivos e interfiere
                                      con sistemas tecnológicos.

  Eclipse Celestial                   Potencia enemigos e incrementa la
                                      actividad del Velo.

  Anomalía gravitacional              Altera temporalmente el peso, los
                                      saltos o la orientación en sectores
                                      delimitados.
  -----------------------------------------------------------------------

  Tipo de daño   Ejemplo de fuente
  -------------- -----------------------------------------
  Físico         Golpes, mordidas, proyectiles y caídas.
  Energético     Armas y dispositivos Aether.
  Resonante      Fenómenos del Aether y del Velo.
  Térmico        Fuego, lava y entornos geotérmicos.
  Corrupto       Criaturas y superficies contaminadas.

  Armadura   Perfil
  ---------- ------------------------------------------------
  Ligera     Mayor movilidad y menor protección.
  Media      Equilibrio entre movilidad y defensa.
  Pesada     Protección alta con penalización de movilidad.

  -----------------------------------------------------------------------
  Métrica                             Objetivo tentativo
  ----------------------------------- -----------------------------------
  Retención de la demo                80 % o superior.

  Uso del sistema de Resonancia       85 % o superior.

  Uso de construcción                 80 % o superior.

  Diversión declarada                 4/5 o superior.

  Interés / wishlist en Steam         60 % o superior, sujeto a definir
                                      la base de medición.
  -----------------------------------------------------------------------
