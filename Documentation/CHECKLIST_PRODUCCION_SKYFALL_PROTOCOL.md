# SKYFALL PROTOCOL — Checklist de producción

**Fecha:** 1 de diciembre de 2026  
**Base:** GDD del proyecto y estado actual del repositorio Unity  
**Estado global:** Prototipo jugable en el Valle del Refugio (movimiento, cámara, fauna y bucle de supervivencia); cooperativo, combate y construcción pendientes.

## Cómo leer el estado

- **[x] Definido:** aparece en el GDD o en la configuración comprobada del proyecto; no significa que ya esté implementado.
- **[ ] Pendiente:** falta decidir, producir, integrar o verificar.
- **[~] Parcial:** hay una base o definición incompleta, pero todavía no es una entrega jugable.

> Este checklist separa el estado del diseño del estado del proyecto. El repositorio ya contiene una escena jugable (Valle del Refugio) con movimiento, cámara, animaciones, fauna y un primer bucle de supervivencia con inventario, HUD y guardado. Sigue sin haber combate, construcción, cooperativo ni build verificada fuera del editor.

## 1. Dirección del proyecto y preproducción

- [x] Nombre: **Skyfall Protocol**.
- [x] Género: supervivencia, exploración, construcción y acción cooperativa.
- [x] Fantasía: colonizar y explorar un mundo de islas flotantes alterado por el Velo.
- [x] Diferenciador: geografía aérea viva, gravedad alterada y Resonancia.
- [x] Alcance MVP: Isla Refugio, Bosque Luminar, Región Invertida y Zona Corrupta.
- [ ] Definir plataforma de exhibición y especificación mínima de hardware.
- [ ] Definir si la demo será en línea, LAN o local para la ExpoGame.
- [ ] Definir resolución, rendimiento objetivo y duración de la demo.
- [ ] Crear plan de hitos, responsables y criterios de entrega del equipo.
- [ ] Confirmar permisos y licencias de assets externos, música, fuentes y plugins.

## 2. Jugabilidad principal

### Movimiento y cámara

- [~] Cámara y perspectiva definitivas (tercera persona con cambio a primera persona con V).
- [x] Caminar, correr, saltar, caer, aterrizar y deslizarse.
- [ ] Movimiento aéreo y lectura de distancia/altura.
- [ ] Planeador: despliegue, planeo, dirección, aterrizaje y recuperación.
- [x] Interacción contextual con recursos, estaciones, puertas y objetos.
- [x] Controles de teclado/mouse (reasignación pendiente).
- [ ] Acciones de grupo y señales rápidas.
- [x] Respawn, rescate y recuperación después de una caída (sin caída al vacío todavía).

### Loop de juego

- [x] Loop definido: preparar → viajar → explorar/recoger → gestionar peligro → regresar → fabricar/construir → ampliar alcance.
- [ ] Tutorial jugable en Isla Refugio.
- [x] Objetivo principal visible durante la demo (recolectar madera y piedra, sobrevivir).
- [ ] Rutas y recompensas que conecten las cuatro zonas.
- [ ] Puntos de interés, hallazgos y objetivos secundarios.
- [x] Cierre claro de la demo y opción de reiniciar la partida (pausa → menú y nueva expedición).

## 3. Combate, armas y equipo

El GDD establece el combate cooperativo y las familias de enemigos, pero **no fija un arsenal final**. Definir primero un conjunto pequeño para el MVP.

- [ ] Elegir armas iniciales del MVP y función de cada una.
- [ ] Herramienta de recolección (por ejemplo, hacha o pico).
- [ ] Arma de corto alcance (tipo, alcance, velocidad y animación).
- [ ] Arma a distancia (tipo, munición/energía, recarga y alcance).
- [ ] Ataque cargado o habilidad especial, si cabe en el prototipo.
- [ ] Esquiva, bloqueo o defensa; decidir cuál aporta más al juego.
- [ ] Daño, salud, estados de impacto e invulnerabilidad temporal.
- [ ] Recursos de munición/carga y su fabricación.
- [ ] Inventario y ranuras de equipo.
- [ ] Indicadores de apuntado, daño, impacto y peligro.
- [ ] Balance del combate para uno y cuatro jugadores.
- [ ] Efectos visuales y sonido de cada arma.
- [ ] Animaciones de ataque, impacto, recarga y uso de herramientas.

## 4. Supervivencia, recursos e inventario

- [x] Recursos base definidos: madera, piedra, fibras vegetales y agua.
- [x] Recursos regionales definidos: Madera Celeste, Savia Resonante, Polen Energético, Prismas, fragmentos cuánticos, minerales de Resonancia, titanio, obsidiana y materiales corruptos.
- [x] Colocar nodos de recursos en las islas del MVP (60 nodos en el Valle del Refugio).
- [x] Definir cantidad, respawn y herramienta requerida por recurso (madera, piedra, manzana, seta y baya; 80-170 s de reaparición).
- [x] Recoger, soltar, apilar y transferir objetos (recoger y apilar; soltar/transferir pendientes).
- [x] Inventario con capacidad y categorías (20 ranuras, 5 en barra rápida).
- [x] Mostrar icono, nombre, cantidad, rareza y descripción (nombre, color y cantidad; iconos e info ampliada pendientes).
- [ ] Estaciones y recetas de crafteo.
- [x] Consumibles de curación y estabilización de Resonancia (alimentos básicos; Resonancia pendiente).
- [ ] Decidir reglas de pérdida/recuperación de objetos al morir (hoy se conserva todo).
- [x] Mostrar en HUD recursos recogidos y estado del inventario.

## 5. Construcción y base

- [x] Construcción modular definida: plataformas, paredes, techos, puertas, ventanas, puentes y muelles.
- [x] Construcción vertical definida: torres, ascensores, plataformas y bases colgantes.
- [x] Energía de visión completa: solar, eólica y Núcleos Aether.
- [ ] Modo de colocación con previsualización, rotación y ajuste.
- [ ] Validar colisión, soporte, límites y coste antes de colocar.
- [ ] Construcciones funcionales del MVP (plataforma, pared y estación de trabajo).
- [ ] Reparar y desmontar piezas; decidir devolución de materiales.
- [ ] Refugio seguro y punto de retorno.
- [ ] Permisos de construcción para cooperativo.
- [ ] Persistencia de la base al cerrar y volver a abrir la partida.
- [ ] Sistema de energía (fuera del MVP si amenaza el alcance).

## 6. Resonancia y poderes

- [x] Índice de Resonancia de 0 a 100 % definido.
- [x] Bandas de riesgo/beneficio: baja, media, alta y crítica.
- [ ] Incremento por fuente de exposición y velocidad de acumulación.
- [ ] HUD con nivel, umbrales, fuente y aviso anticipado.
- [ ] Efectos de nivel medio (visión o detección de recursos).
- [ ] Habilidad temporal de Resonancia alta.
- [ ] Efecto adverso claro y justo para niveles altos.
- [ ] Método de recuperación y sus costes.
- [ ] Efectos de audio/visual configurables para accesibilidad.
- [ ] Probar Resonancia en solitario y con grupo.
- [ ] Decidir si la mutación/jugador mini-jefe queda fuera de la primera demo.

## 7. Mundo, ambiente y niveles

### Zonas MVP

- [ ] **Isla Refugio:** terreno, puntos de aparición, recursos, ruinas y lugar de construcción. (El Valle del Refugio ya tiene terreno, inicio, recursos y fauna; falta el lugar de construcción.)
- [ ] **Bosque Luminar:** árboles/hongos luminosos, Savia Resonante y fauna.
- [ ] **Región Invertida:** rutas caminables, superficies invertidas y cascadas ascendentes.
- [ ] **Zona Corrupta:** lenguaje visual del Velo, peligros, recursos y arena del jefe.
- [ ] Conectar zonas con distancias, rutas y puntos de aterrizaje justos.
- [ ] Añadir límites de mundo y prevenir caídas fuera del mapa.
- [ ] Greybox y probar la ruta completa antes del arte final.

### Entorno y atmósfera

- [ ] Ciclo día/noche y exposición de las luces.
- [ ] Cielo, nubes, niebla y profundidad de distancia.
- [ ] Viento/corrientes que apoyen o dificulten el planeo.
- [ ] Tormenta dinámica con aviso, etapa peligrosa y fin.
- [ ] Partículas para Aether, fisuras y Resonancia.
- [ ] Música y ambiente diferenciados por zona.
- [ ] Señales visuales y sonoras de peligros fuera de cámara.
- [ ] Optimización de iluminación, efectos y distancia de dibujado.

### Visión futura, fuera del primer MVP

- [ ] Archipiélago Cristalino y puzles de luz.
- [ ] Desierto Suspendido y tormentas de arena.
- [ ] Isla Volcánica y temperatura extrema.
- [ ] Jardines Suspendidos y cultivos.
- [ ] Mar de Nubes, ciudad abandonada, fisuras y El Vacío.
- [ ] Migración y colisión de islas.
- [ ] Coloso Dormido, Atlas Prime y Corazón del Velo.

## 8. Enemigos, jefe y eventos

- [ ] Alterado común para el Bosque Luminar.
- [ ] Segundo enemigo para la ruta de demo (tipo por decidir).
- [ ] Comportamiento, percepción, patrulla, persecución y ataque.
- [ ] Telegráficos de ataque, reacción al impacto y muerte.
- [ ] Balance y escala de salud según cantidad de jugadores.
- [ ] Encuentro de jefe en Zona Corrupta (identidad/nombre por decidir).
- [ ] Fases, ataques anunciados, arena, recompensa y condición de victoria.
- [x] Tormenta Resonante como evento adecuado para el MVP.
- [ ] Implementar notificación, duración, cambios de peligro y recuperación.
- [ ] Eventos futuros: meteoros, eclipse, migración de Titanes y colisión.

## 9. Cooperativo

- [x] Objetivo de hasta cuatro jugadores definido para el MVP.
- [ ] Elegir tecnología/red y topología (servidor/anfitrión).
- [ ] Flujo de crear/unirse a partida y volver a conectar.
- [ ] Sincronizar movimiento, combate, inventario, construcción y eventos.
- [ ] Reglas de aparición, revivir y separación del grupo.
- [ ] Indicadores de compañeros y comunicación no verbal.
- [ ] Prueba con cuatro clientes y conexiones inestables.
- [ ] Guardado y propiedad de progreso compartido.
- [ ] Modo de exhibición reproducible si no hay conexión disponible.

## 10. Personajes y compañeros

- [ ] Modelo jugable base con rig y animaciones.
- [ ] Animaciones de movimiento, caída, planeo, recoger, construir y combate.
- [ ] Variantes de equipo: explorador/superviviente, ingeniero y combatiente (si entran).
- [ ] Eco compañero del MVP: escoger Explorador o Médico.
- [ ] Seguir al grupo, detectar/curar y no bloquear caminos.
- [ ] Animación, sonido, icono y feedback de la habilidad del Eco.
- [ ] Ecos Constructor y Guerrero como expansión futura.

## 11. Interfaz, UX y accesibilidad

- [x] Menú inicial, pausa, opciones y salida.
- [x] HUD: salud, hambre, sed, recursos, barra rápida y objetivo.
- [~] Inventario, crafteo, construcción, mapa y registro de hallazgos (mochila sí; el resto pendiente).
- [x] Indicadores de objetivo, interacción y recogida.
- [ ] Avisos comprensibles de tormenta, caída y estado crítico (hay aviso de muerte y viñeta de salud baja).
- [x] Subtítulos y escalado de UI.
- [~] Usar iconos/formas además del color para información importante (color + etiquetas de texto).
- [x] Opciones para reducir destellos y sacudida de cámara.
- [x] Sensibilidad, inversión de eje y volumen separado.
- [ ] Prueba de onboarding con alguien que no conozca el proyecto.

## 12. Arte y contenido

- [x] Objetivo de arte: realista cinematográfico, ciencia-fantasía.
- [ ] Definir paleta y guía visual final por bioma.
- [ ] Modelos y materiales de terreno flotante para las cuatro zonas.
- [ ] Vegetación, rocas, ruinas y props de escala.
- [ ] Personaje, planeador, armas, Eco y enemigos.
- [ ] Piezas modulares de construcción.
- [ ] UI y VFX legibles en las cuatro zonas.
- [ ] Colisiones, materiales físicos y LOD.
- [ ] Verificar escala, pivotes, nomenclatura y configuración URP.
- [ ] Confirmar licencia y atribución de assets descargados.
- [ ] Sustituir todas las geometrías temporales antes de entrega.

## 13. Audio

- [ ] Ambiente de viento/cielo para desplazamiento.
- [ ] Ambientes propios de Refugio, Luminar, Invertida y Corrupta.
- [ ] Sonidos de planeador, aterrizaje, recolección y construcción.
- [ ] Sonidos de armas, impactos y enemigos.
- [ ] Señales de Resonancia y advertencia de tormenta.
- [ ] Música de exploración y jefe.
- [ ] Mezcla y niveles de volumen ajustables.
- [ ] Indicadores visuales alternativos para señales importantes.

## 14. Técnico, calidad y entrega

- [x] Proyecto Unity 6.5 con URP e Input System instalados.
- [x] Crear escenas reales de menú, demo e islas (MainMenu y Valle del Refugio en Build Settings).
- [x] Sustituir o retirar la escena de muestra cuando exista una escena de inicio propia (el menú carga Valle del Refugio).
- [x] Crear estructura de carpetas Skyfall en Assets.
- [x] Definir convenciones para scripts, prefabs, escenas y datos.
- [x] Configurar control de versiones y evitar guardar Library/Temp.
- [x] Definir guardado/carga y recuperación de errores (JSON en persistentDataPath, autoguardado cada 30 s).
- [x] Resolver avisos y errores de compilación.
- [ ] Probar en una compilación ejecutable, no solo dentro del Editor.
- [ ] Medir rendimiento en hardware objetivo.
- [~] Probar inicio limpio, reinicio y partida completa (probado en Play; falta partida completa).
- [ ] Lista de verificación de la cabina de ExpoGame: mandos, audio, reinicio y modo sin red.

## 15. Prioridad recomendada

### Bloqueante: antes de producir el juego

- [ ] Acordar modalidad de cooperativo para exhibición.
- [ ] Definir cámara, controles y hardware de destino.
- [ ] Construir greybox de una travesía y probar movimiento/planeo.

### Prototipo vertical

- [ ] Movimiento + planeador.
- [ ] Isla Refugio y transición a una isla de riesgo.
- [ ] Recurso → inventario → receta → mejora de base.
- [ ] Resonancia con beneficio y advertencia.
- [ ] Región Invertida con gravedad legible.

### Completar la demo

- [ ] Cuatro zonas conectadas.
- [ ] Dos enemigos, jefe y Eco.
- [ ] Tormenta, UI, audio y cooperativo acordado.
- [ ] Arte final prioritario, optimización y aceptación de demo.

## 16. Estado comprobado al iniciar este checklist

- [x] Proyecto Unity creado y abre con una escena de muestra.
- [x] URP e Input System están en dependencias del proyecto.
- [x] GDD consolidado en `Documentation/GDD_Skyfall_Protocol.md`.
- [x] Scripts propios de jugabilidad en `Assets/01_Scripts` (movimiento, cámara, animación, interacción, fauna, supervivencia y UI).
- [x] Escena jugable `Valle del Refugio` con menú principal y carga desde Build Settings.
- [x] Fauna propia con IA de paseo, manadas/familias y activación por visión/distancia.
- [x] Inventario, salud/hambre/sed, HUD, recursos con respawn, muerte y guardado en JSON.
- [ ] No hay combate, construcción, planeador, Resonancia ni cooperativo implementados.
- [ ] No hay una build jugable verificada fuera del editor.

## 17. Siguiente paso recomendado

Cerrar el vertical slice en local: probar el bucle actual en una **build de Windows**, añadir una fogata/refugio que cure y sirva de punto de guardado, y conectar el crafteo básico (madera + piedra) antes de empezar el planeador y la Resonancia.
