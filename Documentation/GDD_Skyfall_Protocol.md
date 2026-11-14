# SKYFALL PROTOCOL

## Game Design Document

**Versión:** 1.0 — consolidación del concepto compartido  
**Fecha:** 29 de octubre de 2026  
**Estado:** Documento de diseño; prototipo todavía no implementado  
**Motor:** Unity 6.5 (6000.5.6f1), Universal Render Pipeline  
**Destino del MVP:** Demo para ExpoGame  
**Género:** Supervivencia, exploración, construcción y acción cooperativa  
**Público objetivo:** Jugadores de aventura y supervivencia que disfrutan explorar, recolectar, fabricar y construir en grupo.

> Este GDD organiza las decisiones expresadas en la conversación compartida. Los valores marcados como **Propuesta** completan vacíos de producción y deben ajustarse mediante prototipos. El alcance completo describe la visión; el MVP delimita lo que debe existir primero.

## 1. Resumen ejecutivo

*Skyfall Protocol* es una aventura cooperativa de supervivencia ambientada en un planeta roto en miles de islas flotantes. Los jugadores exploran, recolectan, fabrican equipo, establecen una colonia y viajan entre territorios que cambian de posición, disponibilidad y condiciones. La energía Aether y una fuerza desconocida llamada el Velo alteran el entorno y a quienes permanecen expuestos.

La identidad del juego se apoya en tres pilares:

1. **Geografía aérea viva:** islas que migran, recursos que cambian de lugar, regiones temporales y colisiones que crean nuevas condiciones.
2. **Resonancia con coste:** la exposición al Aether concede capacidades y percepción, pero también trae efectos peligrosos.
3. **Colonización vertical y móvil:** los jugadores transforman islas en refugios y, en la visión completa, construyen vehículos y bases voladoras.

**Frase de presentación:** Un survival cooperativo de colonización aérea en un mundo vivo de islas flotantes, donde la geografía y la gravedad cambian constantemente.

## 2. Visión, género y experiencia

### 2.1 Fantasía del jugador

El jugador es un superviviente que aprende a leer el cielo, se aventura más allá de un refugio precario, construye una comunidad capaz de resistir y decide cuánto poder del Velo está dispuesto a aceptar.

### 2.2 Sensaciones buscadas

- Asombro al descubrir una isla y su silueta a distancia.
- Riesgo al cruzar vacíos, tormentas y zonas de gravedad alterada.
- Satisfacción al traer recursos de vuelta y ver crecer una colonia.
- Curiosidad por las señales, ruinas y cambios de las islas.
- Tensión cuando la Resonancia aumenta o un Titán aparece.
- Cooperación práctica: cada salida es mejor con preparación y roles complementarios.

### 2.3 Pilares de diseño

| Pilar | Regla de diseño | Prueba de éxito |
|---|---|---|
| Mundo aéreo legible | Cada isla se reconoce por silueta, color, audio y patrón de peligro. | El equipo puede identificar la zona desde lejos y anticipar una decisión. |
| Riesgo con recompensa | Recursos y poderes valiosos requieren exposición o viajes peligrosos. | El jugador entiende qué gana, qué arriesga y cómo volver a salvo. |
| Construir para sobrevivir | La base resuelve necesidades y facilita nuevas expediciones. | Cada mejora de base habilita una acción concreta. |
| Cooperación emergente | Exploración, apoyo, construcción y combate se complementan. | Un grupo puede repartir tareas sin imponer clases rígidas. |
| Cambio con intención | Las migraciones y eventos alteran rutas, oportunidades y planes. | Los cambios generan decisiones y no destruyen arbitrariamente el progreso. |

## 3. Universo e historia

### 3.1 La Caída Celestial

En 2147, la estación orbital **Atlas Prime** experimentó con una fuente de energía interdimensional llamada **Aether-Core**. El experimento abrió fisuras espaciales, desestabilizó la gravedad y fragmentó la superficie del planeta. Continentes y ciudades quedaron suspendidos en el cielo.

Algo atravesó las fisuras: una inteligencia o fenómeno vivo conocido como **el Velo**. El Velo transforma la fauna, modifica el terreno, afecta a las personas y distorsiona las leyes físicas. La verdad sobre su origen, la función real de Atlas Prime y la relación entre el Aether-Core y el Velo se descubre mediante exploración; no se explica por completo al inicio.

### 3.2 Estructura narrativa

- **Inicio:** despertar en una isla segura, aprender a sobrevivir y localizar señales de otros colonos.
- **Desarrollo:** seguir rutas de recursos, conocer facciones y estudiar islas que cambian.
- **Revelación:** reunir datos de ruinas y fisuras que conducen a Atlas Prime.
- **Endgame:** acceder a regiones secretas y al Corazón del Velo; enfrentarse al Rey del Vacío.

**Narración propuesta:** combinar hallazgos ambientales, registros recuperables, conversaciones de facción y eventos del mundo. La demo presenta el misterio y una pista, no necesita resolver toda la trama.

## 4. Mundo y geografía

### 4.1 Ecosistema flotante vivo

En la visión completa:

- Las islas migran por rutas aéreas y los recursos cambian de ubicación.
- Algunas islas solo aparecen durante determinadas ventanas o eventos.
- Islas expuestas a cambios extremos pueden desaparecer; las señales previas deben permitir prepararse.
- Algunas islas colisionan, combinando biomas y produciendo recursos nuevos.
- Cada mundo combina una geografía y calendario de eventos propios.

**Límite de diseño:** el cambio del mundo no debe borrar construcciones o inventarios de jugadores sin advertencia y una oportunidad de evacuación. En el MVP, las islas se mantienen fijas; el movimiento se representa con un evento de tormenta y cambios ambientales controlados.

### 4.2 Zonas del juego

| Zona | Función y apariencia | Recursos / oportunidades | Riesgos y mecánicas |
|---|---|---|---|
| **Isla Refugio** | Zona inicial; vegetación, asentamientos y ruinas. | Madera, piedra, fibras, agua; espacio de base y tutorial. | Peligros básicos y rutas aéreas expuestas. |
| **Bosque Luminar** | Bosque Aether bioluminiscente, árboles gigantes, hongos azules, flores flotantes, raíces suspendidas y cristales. Brilla con fuerza por la noche. | Savia Resonante, Madera Celeste, Polen Energético. | Fauna alterada y riesgo de Resonancia. |
| **Archipiélago Cristalino** | Montañas e islas de cristal, geodas y lagos reflectantes. | Prismas Energéticos, Fragmentos Cuánticos, Minerales de Resonancia. | Puzles opcionales de luz: los cristales redirigen rayos solares. |
| **Desierto Suspendido** | Dunas, obeliscos, restos de satélites y grietas gravitacionales. | Titanio, Arena Conductiva, Núcleos Antiguos. | Tormentas de arena y corrientes violentas. |
| **Isla Volcánica** | Terreno geotérmico, lava, géiseres, roca negra y cristales rojos. | Obsidiana, Cristales Ígneos, Carbón Energético. | Temperatura extrema. |
| **Región Invertida** | Montañas, árboles y ruinas orientados en direcciones imposibles; cascadas ascendentes. | Recursos raros de gravedad y ruinas. | Gravedad alterada; atravesar superficies verticales es su reto distintivo. |
| **Jardines Suspendidos** | Reserva ecológica, lagos, vegetación abundante y fauna luminosa. | Alimentos raros, plantas medicinales y semillas. | Oportunidad de colonia; disponibilidad periódica en la visión completa. |
| **Mar de Nubes** | Cientos de islotes, arcos naturales, corrientes y nubes densas. | Rutas de tránsito y recursos dispersos. | Tormentas eléctricas y vórtices gravitacionales; favorece planeadores y persecuciones. |
| **Ciudad Flotante Abandonada** | Metrópolis separada del suelo; rascacielos, vías y vehículos suspendidos. | Tecnología, registros y componentes. | Devoradores, robots dañados y Ecos hostiles. |
| **Zona Corrupta** | Terreno orgánico, plantas mutadas, ojos incrustados y raíces pulsantes. | Materiales de endgame. | Distorsiones, cambios climáticos y combate con el jefe de la demo. |
| **Fisura Dimensional** | Fragmentos de realidad y objetos suspendidos. | Mazmorras temporales y acceso a zonas secretas. | Anomalías espaciales y temporales. |
| **El Vacío** | Cielo oscuro, estrellas visibles, islas fragmentadas y estructuras imposibles. | Materiales legendarios y criaturas únicas. | Zona final de la visión completa. |

### 4.3 Islas legendarias de endgame

- **El Coloso Dormido:** isla formada por un Titán petrificado; puede despertar parcialmente.
- **Isla Atlas Prime:** ruinas de la estación que provocó la Caída; revela la historia.
- **El Corazón del Velo:** región final de geometría viva, gravedad cambiante y cristales gigantes; hogar del Rey del Vacío.

### 4.4 Eventos mundiales

- **Lluvia de Meteoros:** oportunidad limitada de recuperar materiales raros.
- **Tormenta Resonante:** sube la exposición ambiental al Velo.
- **Eclipse Celestial:** altera el comportamiento y evolución de criaturas.
- **Migración de Titanes:** varios jefes recorren rutas aéreas.
- **Colisión de Islas:** dos biomas se fusionan y crean recursos únicos.

El MVP implementa una tormenta dinámica legible, con aviso, fase de peligro y recuperación.

## 5. Facciones

Las facciones expresan distintas respuestas al desastre. La afiliación puede dar acceso a reputación, encargos y ventajas; no debe impedir que un grupo coopere.

| Facción | Ideal | Ventajas de la visión completa |
|---|---|---|
| **Los Restauradores** | Reconstruir la civilización. | Construcción avanzada, producción rápida, bases resistentes. |
| **Los Nómadas Celestes** | Vivir explorando y mantenerse en movimiento. | Vehículos rápidos, movilidad y bonificaciones de exploración. |
| **Los Vigilantes** | Eliminar la influencia del Velo. | Daño aumentado contra criaturas y equipo militar. |
| **Los Simbiontes** | Fusionarse con el Aether. | Poderes y habilidades especiales; corrupción progresiva como coste. |

**MVP:** facciones presentadas mediante insignias, registros o un PNJ; no se requiere implementar ramas completas de reputación.

## 6. Jugadores y cooperación

- Cooperativo para **hasta cuatro jugadores** en el objetivo del MVP.
- Roles funcionales emergentes: exploración, recolección, construcción, apoyo y combate.
- Cada jugador aporta el equipo que lleva y puede ayudar en tareas comunes.
- Los Ecos apoyan al grupo y no sustituyen a los jugadores.

**Propuesta de reglas multijugador:** autoría clara del mundo, reaparición en la isla-refugio, recuperación del equipo caído y permisos de construcción configurables por anfitrión. Las reglas de pérdida y persistencia deben fijarse antes de implementar el guardado compartido.

## 7. Bucle de juego

### 7.1 Bucle principal

1. Leer el mapa, el clima y las señales de migración.
2. Preparar equipo, consumibles y destino con el grupo.
3. Viajar en planeador o transporte disponible.
4. Explorar, combatir y recolectar.
5. Gestionar Resonancia y recursos durante la salida.
6. Regresar, procesar materiales, fabricar y mejorar la base.
7. Investigar tecnología y desbloquear rutas o capacidades.
8. Responder a eventos, descubrir secretos y repetir con mayor alcance.

### 7.2 Bucle de sesión del MVP

**Refugio → preparación → travesía → desafío de zona → botín/objetivo → retorno → mejora visible.**

La demo debe enseñar este ciclo en una sesión corta. **Objetivo propuesto:** 15–25 minutos para completar la ruta principal, con exploración opcional adicional.

## 8. Sistemas de juego

### 8.1 Exploración y navegación aérea

**Progresión de movilidad:**

1. **Planeador:** herramienta inicial para salvar distancias y descender de forma controlada.
2. **Alas Aether:** impulsos verticales y mayor control.
3. **Aeromoto:** vehículo individual rápido.
4. **Dirigible modular:** transporte de equipo, con módulos de taller, laboratorio o almacén.
5. **Fortaleza Voladora:** base móvil de endgame, viaja entre regiones y puede enfrentarse a Titanes.

La lectura de rutas combina hitos visibles, corrientes de viento, balizas y pistas de clima. Evitar que la navegación dependa solo de coordenadas o de un mapa abstracto.

**MVP:** planeador funcional; el grupo alcanza las cuatro zonas previstas en un mapa compacto. Los demás vehículos quedan documentados como progresión futura.

### 8.2 Recursos, inventario y crafteo

Recursos base: madera, piedra, fibras vegetales y agua. Recursos regionales: Madera Celeste, Savia Resonante, Prismas Energéticos, minerales de Resonancia, titanio, obsidiana y materiales de la Zona Corrupta.

El inventario debe comunicar cantidad, peso o espacio, uso, rareza y procedencia. El crafteo consume materiales de recetas visibles; las estaciones permiten recetas más avanzadas.

**Propuesta MVP:** inventario por espacios, pila de materiales, recogida contextual, pantalla de receta y estación de fabricación. Capacidad, cantidades y recetas se calibran con pruebas de juego.

### 8.3 Construcción y colonia

Piezas modulares: cimientos/plataformas, paredes, techos, puertas, ventanas, puentes y muelles. Construcción vertical: torres, ascensores, plataformas suspendidas y bases colgantes.

La energía se genera con sistemas solares, eólicos y Núcleos Aether. En la visión completa, energía sostiene dispositivos y módulos de colonia. Debe haber previsualización de colocación, ajuste a rejilla, comprobación de soporte y señal clara cuando no puede colocarse una pieza.

**MVP:** construcción acotada de plataformas, paredes y una estación de trabajo; sin simulación completa de energía. La Isla Refugio funciona como espacio seguro y muestra progreso permanente.

### 8.4 Resonancia

Cada jugador tiene un **Índice de Resonancia de 0 a 100 %** que aumenta por exposición al Aether, fenómenos del Velo y ciertas zonas. Debe poder reducirse mediante descanso, refugios o consumibles de estabilización (propuesta).

| Banda | Efecto definido en el concepto |
|---|---|
| Baja | Salud estable y resistencia normal. |
| Media | Visión mejorada y detección de recursos raros. |
| Alta | Poderes especiales, con alucinaciones, eventos aleatorios y atracción de criaturas. |
| Crítica | Mutación temporal, pérdida parcial de control o transformación en mini-jefe para otros jugadores. |

La Resonancia debe ser una elección estratégica, no una barra de castigo inevitable. Se muestra en HUD, con umbrales, fuente reciente y señales audiovisuales graduadas.

**MVP:** tres estados legibles (estable, elevado, crítico); efectos de visión/recursos y una habilidad breve; la pérdida de control que afecte a compañeros se reserva para una prueba opt-in y balanceada. Las cifras exactas de umbral y duración quedan por calibrar.

### 8.5 Combate y daño

Combate en tercera persona con armas y habilidades apropiadas al tono de ciencia-fantasía. Enemigos telegráficos, ventanas de respuesta y lectura de peligro priorizan la cooperación.

**Propuesta de prototipo:** ataque cuerpo a cuerpo, ataque a distancia, esquiva, salud y recuperación limitada. Daño, cadencia, alcance, munición y accesibilidad son parámetros de balance, no decisiones finales. Evitar añadir equipo militar pesado al MVP salvo lo necesario para el encuentro final.

### 8.6 Tecnología

1. **Supervivencia:** hachas, fogatas y arcos.
2. **Industrial:** generadores y armas automáticas.
3. **Aether:** exotrajes, escudos y drones.
4. **Tecnología Anómala:** teletransportadores, alas gravitacionales e inteligencia artificial.

En la versión completa, tecnología se desbloquea mediante investigación y recursos regionales. Para el MVP, limitar a recetas que alimenten recolección, construcción, movilidad y combate de la demo.

### 8.7 Ecos

Los **Ecos** son seres creados por el Velo, con personalidad propia:

- **Eco Constructor:** acelera construcción.
- **Eco Médico:** cura aliados.
- **Eco Explorador:** detecta tesoros.
- **Eco Guerrero:** ayuda en combate.

Se ganan como compañeros que acompañan al grupo. La afinidad/evolución se considera expansión futura. **MVP:** un Eco Explorador o Médico con una acción de apoyo, silueta clara y comportamiento fiable.

## 9. Enemigos y jefes

### 9.1 Familias de enemigos

- **Alterados:** fauna corrompida; enseña combate básico.
- **Saqueadores del Cielo:** PNJ hostiles y piratas aéreos; atacan convoyes.
- **Fragmentados:** atrapados entre dimensiones, capaces de atravesar obstáculos.
- **Devoradores:** fauna hostil de zonas urbanas o corruptas.
- **Robots dañados:** defensas tecnológicas que protegen ruinas.
- **Ecos hostiles:** criaturas que usan capacidades de apoyo de forma ofensiva.

### 9.2 Titanes Celestiales

- **Leviatán de Nubes:** enorme serpiente aérea.
- **Colmena Infinita:** criatura formada por innumerables insectos.
- **Coloso Etheriano:** montaña viviente.
- **Rey del Vacío:** jefe final que controla las fisuras.

### 9.3 Jefe de la demo

La Zona Corrupta culmina en un encuentro compacto contra una criatura/Titán de esa región. El nombre y diseño final del jefe del MVP no se fijan en la conversación; se debe seleccionar durante el diseño de encuentro. El **Rey del Vacío** sigue reservado para el endgame narrativo.

El encuentro del MVP debe tener fases distinguibles, ataques anunciados, puntos de apoyo para cuatro jugadores y una recompensa que abra una mejora de movilidad, fabricación o historia.

## 10. Dirección de arte y audio

### 10.1 Dirección visual

**Estilo objetivo expresado:** realista cinematográfico, ciencia-fantasía y presentación de alta calidad. Contraste entre supervivencia práctica y energía Aether luminosa. Las islas deben diferenciarse por silueta, escala, composición y paleta, no solo por color.

**Lenguaje visual propuesto:**

- Isla Refugio: vegetación terrestre, madera, piedra y metal reutilizado.
- Bosque Luminar: verdes profundos con azules/cian luminosos, especialmente de noche.
- Región Invertida: composición vertical invertida, cascadas ascendentes y sombras que ayudan a leer la gravedad.
- Zona Corrupta: formas orgánicas pulsantes, contraste controlado y distorsión limitada para conservar legibilidad.
- Aether: acentos luminosos concentrados en fuentes, equipo y señales importantes.

### 10.2 Personajes

El arte de referencia generado en la conversación explora colonos, exploradores, ingenieros, combatientes, pilotos, líderes y equipo con reactores Aether. Estas imágenes sirven como referencias de concepto, no como modelos 3D listos para producción.

**Presupuesto propuesto para la demo:** un personaje jugable modular, variantes visuales económicas y un enemigo distintivo; priorizar animaciones y siluetas legibles antes que diversidad cosmética.

### 10.3 Audio

**Propuesta:** identidad sonora por isla, señales direccionales de tormenta/fisura, cambios de mezcla según Resonancia y avisos musicales del Titán. Los efectos no deben ocultar avisos de peligro ni sustituir indicadores visuales.

## 11. Interfaz y accesibilidad

HUD mínimo: salud, estado/valor de Resonancia, recursos recogidos, herramienta equipada, estado de compañeros, rumbo/hito de destino y aviso de evento.

Interfaces: inventario, recetas, construcción, mapa/rutas y registro de hallazgos. Información crítica de estado debe expresarse con texto/icono/forma además de color.

**Requisitos propuestos:** reasignación de controles, sensibilidad configurable, subtítulos, escalado de UI, opciones para reducir destellos y sacudidas de cámara, indicador visual para alertas sonoras y controles de movimiento accesibles.

## 12. Alcance del MVP ExpoGame

La conversación presenta dos formulaciones: una isla grande más tres mini-islas y, después, cuatro islas únicas como selección recomendada. Este documento fija la selección posterior y más concreta como zonas de demo: **Isla Refugio, Bosque Luminar, Región Invertida y Zona Corrupta**. Pueden estar unidas dentro de un mapa compacto; no implican cuatro escenas independientes.

### 12.1 Contenido obligatorio

- Una ruta jugable por las cuatro zonas indicadas.
- Isla Refugio como inicio, retorno, construcción y fabricación.
- Bosque Luminar para exploración y recolección regional.
- Región Invertida con una mecánica de gravedad que se pueda entender y superar.
- Zona Corrupta como desafío y clímax de la demo.
- Recursos, inventario, crafteo y construcción modular acotada.
- Planeador y travesía entre islas.
- Resonancia con beneficio y riesgo observables.
- Dos enemigos comunes y un encuentro de Titán/jefe.
- Un Eco compañero.
- Evento dinámico de tormenta con aviso y recuperación.
- Cooperativo para cuatro jugadores como objetivo de producto del MVP.
- Una pista narrativa sobre Atlas Prime, el Aether-Core o el Velo.

### 12.2 Fuera de alcance del primer MVP

- Geografía procedural o migración persistente de islas.
- Desaparición permanente de territorios.
- Las cuatro facciones completamente jugables y sus árboles de reputación.
- Dirigible modular, aeromoto y fortaleza voladora.
- Toda la progresión de cuatro eras y el endgame.
- Persistencia masiva, economía de servidor o contenido estacional.
- Todos los Titanes y la campaña completa hasta el Rey del Vacío.

### 12.3 Criterios de aceptación de la demo

1. Un jugador puede empezar en el refugio, equiparse y entender el objetivo sin explicación externa.
2. El planeador permite realizar la travesía prevista sin caer por errores invisibles de control.
3. La Región Invertida demuestra una regla de gravedad distinta y comunica cómo navegarla.
4. La Resonancia cambia una capacidad y presenta claramente un riesgo.
5. El jugador recolecta un recurso de otra zona y lo convierte en una mejora visible.
6. La tormenta se anuncia con tiempo, afecta la expedición y termina sin bloquear el progreso.
7. Un grupo de hasta cuatro puede colaborar en la ruta y el encuentro final.
8. La demo puede reiniciarse y completarse de forma consistente en el equipo objetivo.

## 13. Arquitectura técnica de referencia

El proyecto actual contiene una escena de muestra URP y paquetes base de Unity; no se encontraron sistemas de juego de Skyfall implementados. La configuración comprobada es Unity 6.5 (6000.5.6f1), URP 17.5.0 e Input System 1.20.0.

### 13.1 Estructura sugerida de contenidos

```text
Assets/
  Skyfall/
    Art/{Characters,Environment,Materials,VFX,UI}
    Audio/{Music,SFX,Ambience}
    Data/{Items,Recipes,Enemies,Events,Islands}
    Prefabs/{Characters,Building,Enemies,World}
    Scenes/{Bootstrap,Demo,Islands}
    Scripts/{Core,Player,World,Inventory,Building,Resonance,Combat,UI,Networking}
    Settings/
Documentation/
  GDD_Skyfall_Protocol.md
```

### 13.2 Principios técnicos

- Mantener datos de objetos, recetas, enemigos y eventos fuera de lógica rígida, por ejemplo con ScriptableObjects.
- Separar control, estado de jugador, interacción y presentación para permitir iteración.
- Usar el Input System ya presente en el proyecto.
- Mantener escala y presupuesto de render realistas para que el estilo cinematográfico no comprometa rendimiento.
- Diseñar migraciones/eventos como sistemas configurables; no introducir generación procedural antes de probar la experiencia de una ruta fija.
- La configuración actual incluye el paquete Multiplayer Center, pero no implica que la red o la cooperación estén implementadas. Elegir y validar una solución de red antes de prometer una demo online; para exhibición, mantener también un modo local de presentación reproducible.
- Guardado, autoridad de red, reconexión y propiedad de construcciones deben especificarse antes de producción multijugador.

## 14. Producción y prioridades

### Fase 1 — Prototipo de experiencia

Movimiento, salto/caída, planeador, una isla greybox y límites de mundo. Validar la diversión y legibilidad de viajar por el aire.

### Fase 2 — Pilares distintivos

Prototipar gravedad invertida y Resonancia en greybox. Validar que ambas se comprenden sin explicación externa y que no castigan injustamente.

### Fase 3 — Bucle de supervivencia

Añadir recolección, inventario, receta, construcción básica y retorno con mejora visible.

### Fase 4 — Encuentro y mundo reactivo

Implementar dos enemigos, un jefe, el Eco compañero y la tormenta dinámica.

### Fase 5 — Integración de cuatro jugadores

Definir transporte, autoridad, sincronización de combate, construcción, inventario y condiciones de victoria; probar con cuatro clientes.

### Fase 6 — Arte, audio y presentación

Reemplazar greybox prioritario, optimizar, integrar UI, pulir onboarding y preparar reinicio de demo.

**Orden de prioridad:** (1) desplazamiento y lectura del espacio, (2) gravedad invertida, (3) supervivencia y recompensa, (4) Resonancia, (5) cooperación, (6) acabado visual. No producir el conjunto completo de assets antes de validar estos pilares.

## 15. Riesgos y respuestas de diseño

| Riesgo | Respuesta |
|---|---|
| Alcance de juego de servicio excesivo para una demo | Mantener la visión amplia en este GDD y proteger una ruta vertical breve de cuatro zonas. |
| Parecerse a otros juegos de supervivencia/corrupción | Hacer que migración, navegación aérea, gravedad y colonia sean protagonistas de la experiencia. |
| Caídas o navegación frustrantes | Añadir señales de ruta, control de planeo, zonas de aterrizaje y recuperación clara. |
| Cambios del mundo destruyen trabajo del jugador | Avisos, periodo de evacuación, refugios y protección del progreso; no borrar bases sin una regla explícita. |
| Resonancia se siente como penalización | Mostrar beneficio y coste, permitir decisiones informadas y ofrecer recuperación. |
| Multijugador retrasa el prototipo | Validar primero el núcleo en local; seleccionar arquitectura de red antes de prometer sesiones online. |
| Arte costoso antes de validar mecánicas | Greybox funcional; producir arte final solo para la ruta y siluetas de la demo. |
| Distorsiones afectan accesibilidad | Efectos configurables y señales redundantes visuales/sonoras/textuales. |

## 16. Preguntas abiertas para la siguiente iteración

- ¿La demo debe ser online en ExpoGame o se acepta cooperativo simulado/local?
- ¿Cuál es la cámara y el esquema de control definitivos?
- ¿La caída elimina recursos, equipo o solo devuelve al refugio?
- ¿Qué regla conserva materiales y construcciones al cerrar la sesión?
- ¿La Isla Refugio se mueve lentamente o permanece segura en el MVP?
- ¿Cuál es el Titán/jefe concreto que cierra la Zona Corrupta?
- ¿Qué modelo de equipo y hardware define el presupuesto de rendimiento?
- ¿Qué tamaño, duración y autoría se asignan a cada tarea del equipo?

## 17. Apéndice: inventario inicial de assets de producción

La conversación pide un pack de modelos 3D para Unity, estilo realista cinematográfico y alcance de cuatro islas. Esta lista convierte las ideas visuales en un primer inventario priorizado; no supone que esos archivos ya existan en el repositorio.

### Isla Refugio

- Terreno flotante, roca inferior y puntos de aterrizaje.
- Árboles, rocas, arbustos, fibras y agua.
- Casas destruidas, fogata, puentes de madera, pozo y torre abandonada.
- Estación de crafteo y piezas básicas de construcción.

### Bosque Luminar

- Árboles luminosos, hongos azules, flores flotantes y raíces suspendidas.
- Cristales Aether, insectos de luz y elementos de Savia Resonante.
- Alterado común y puntos de recolección.

### Región Invertida

- Fragmentos de montaña, árboles y ruinas invertidos.
- Cascadas ascendentes, rocas suspendidas y superficies caminables.
- Señales visuales de orientación y transición de gravedad.

### Zona Corrupta y jefe

- Terreno orgánico, plantas mutadas, raíces pulsantes y cristales corruptos.
- Efectos de fisura, distorsión y tormenta con opciones de intensidad.
- Enemigo común y jefe con al menos tres ataques legibles.

### Compartidos

- Personaje colonizador modular, planeador y animaciones de viaje/interacción.
- Armas/herramientas estrictamente necesarias para el MVP.
- Un Eco compañero.
- UI de recursos, inventario, Resonancia, fabricación y alerta de tormenta.
- Audio ambiente diferenciado por isla y señales de peligro.

**Criterio de producción de assets:** priorizar silueta, lectura de escala, compatibilidad con URP, colisiones y LOD/rendimiento. Las imágenes de personaje generadas durante la conversación son referencias conceptuales; no reemplazan mallas, materiales, rig, animaciones ni licencias de uso verificadas.




18. Sistema de progresión del jugador
Filosofía de progresión
Skyfall Protocol evita la progresión clásica basada únicamente en niveles.

El crecimiento del jugador ocurre mediante tres caminos:

Experiencia personal.
Dominio de la Resonancia.
Desarrollo tecnológico de la colonia.
El objetivo es permitir que dos jugadores con el mismo tiempo de juego puedan evolucionar de forma diferente dependiendo de sus decisiones.

Fuentes de experiencia
Los jugadores obtienen experiencia mediante:

Descubrir nuevas islas.
Investigar ruinas.
Completar expediciones.
Eliminar criaturas.
Construir estructuras.
Participar en eventos mundiales.
Derrotar Titanes.
Niveles
Cada nivel proporciona:

Puntos de talento.
Acceso a nuevas recetas.
Bonificaciones menores.
La progresión principal sigue siendo la Resonancia.

Los niveles funcionan como apoyo.

Especializaciones
No existen clases bloqueadas.

Un jugador puede desarrollar:

Exploración.
Construcción.
Ciencia.
Combate.
La configuración puede modificarse mediante laboratorios avanzados.

19. Sistema de talentos
Explorador
Especialista en movilidad y descubrimiento.

Navegación
Menor consumo de energía.
Mayor velocidad de planeo.
Distancias más largas.
Cartografía
Detección de recursos raros.
Descubrimiento de rutas ocultas.
Ingeniero
Especialista en infraestructura.

Constructor
Menor coste de construcción.
Reparaciones aceleradas.
Energía
Mejor eficiencia energética.
Mayor autonomía de dispositivos.
Científico
Especialista en investigación.

Análisis
Más información sobre anomalías.
Mejor lectura de artefactos.
Resonancia
Investigación acelerada.
Mayor control del Aether.
Combatiente
Especialista en supervivencia hostil.

Asalto
Daño aumentado.
Mejor uso de armas.
Defensa
Más resistencia.
Mayor protección.
20. Sistema de misiones
Misiones principales
Relacionadas con:

Atlas Prime.
El Velo.
Titanes.
Resonancia.
Su función es revelar la historia principal.

Misiones secundarias
Provienen de:

Colonos.
Comerciantes.
Científicos.
Facciones.
Objetivos típicos:

Transporte.
Recolección.
Rescate.
Investigación.
Contratos dinámicos
Eventos temporales generados por el mundo.

Ejemplos:

Dirigible desaparecido.
Fisura recién detectada.
Ataque pirata.
Actividad Titanesca.
21. Sistema de reputación
Cada facción posee reputación independiente.

Rangos
Neutral ↓ Conocido ↓ Aliado ↓ Veterano ↓ Campeón

Recompensas
Equipamiento exclusivo.
Planos únicos.
Vehículos especiales.
Acceso a nuevas misiones.
22. Sistema de investigación
La tecnología se desarrolla mediante investigación.

Investigación básica
Herramientas.
Construcción.
Agricultura.
Investigación industrial
Energía.
Comunicaciones.
Vehículos.
Investigación Aether
Drones.
Escudos.
Resonancia.
Investigación anómala
Teletransporte.
Manipulación gravitacional.
Tecnología del Velo.
23. Sistema de clima
El clima modifica la jugabilidad.

Tormenta Resonante
Incrementa Resonancia.
Mejora recursos raros.
Niebla Aether
Reduce visibilidad.
Oculta criaturas.
Lluvia Electrostática
Afecta dispositivos.
Interfiere sistemas.
Eclipse Celestial
Potencia enemigos.
Incrementa actividad del Velo.
Corrientes gravitacionales
Alteran navegación.
Crean nuevas rutas.
24. Agricultura y domesticación
Cultivos
Flor Luminar.
Fruto Nebular.
Hongo de Nube.
Ganadería
Criaturas domesticables:

Ciervo Celeste.
Ave Nebular.
Bestias de transporte.
Beneficios
Producción estable.
Menor dependencia de exploración.
25. Sistema energético
Toda colonia depende de energía.

Solar
Producción estable.

Eólica
Alta producción en zonas elevadas.

Aether
Producción avanzada.

Más eficiente.

Mayor riesgo.

26. Sistema de daño y armaduras
Tipos de daño
Físico.
Energético.
Resonante.
Térmico.
Corrupto.
Armaduras
Ligera
Mayor movilidad.

Media
Equilibrio.

Pesada
Protección máxima.

27. Sistema de botín
Los enemigos pueden otorgar:

Recursos.
Componentes.
Planos.
Tecnología.
Rarezas
Común ↓ Poco común ↓ Raro ↓ Épico ↓ Legendario

28. Eventos de colonia
Ataque de piratas
Defensa obligatoria.

Invasión corrupta
Criaturas del Velo atacan.

Tormenta Resonante
Impacta producción.

Fallo energético
Interrumpe sistemas.

29. Sistema de logros
Categorías:

Exploración.
Construcción.
Historia.
Combate.
Cooperación.
30. Endgame completo
Objetivo final
Construir una Fortaleza Voladora.

Requisitos
Corazones de Titán.
Tecnología Atlas.
Resonancia avanzada.
Corazón del Velo
Zona final del juego.

Contiene:

Verdad sobre Atlas Prime.
Tecnología legendaria.
Rey del Vacío.
31. Finales
Purificación
El Aether desaparece.

Simbiosis
La humanidad evoluciona.

Dominio
El Velo es controlado.

32. Diseño de interfaz
HUD
Salud.
Energía.
Resonancia.
Objetivos.
Recursos rápidos.
Menús
Inventario.
Construcción.
Investigación.
Mapa.
Colonias.
33. Métricas KPI
Retención
80% o superior.

Uso de Resonancia
85% o superior.

Uso de construcción
80% o superior.

Diversión
4/5 o superior.

Deseados en Steam
60% o superior.

34. Roadmap
Fase 1: Prototipo

Fase 2: Vertical Slice

Fase 3: MVP ExpoGame

Fase 4: Alpha

Fase 5: Beta

Fase 6: Early Access

Fase 7: Versión 1.0

35. Visión futura
Expansiones previstas:

Nuevos continentes flotantes.
Colonias orbitales.
Titanes adicionales.
Afinidades nuevas.
PvPvE avanzado.
Conclusión
Skyfall Protocol busca combinar supervivencia, exploración, construcción y cooperación dentro de un mundo dinámico formado por islas flotantes.

La progresión mediante Resonancia, la colonización aérea y la evolución constante de la geografía constituyen sus principales elementos diferenciadores.

El objetivo final es que el jugador sienta que participa en la reconstrucción de una civilización mientras descubre el origen del Aether y enfrenta la amenaza creciente del Velo.



