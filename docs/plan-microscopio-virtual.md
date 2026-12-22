# Plan: Microscopio Virtual

**Objetivo:** que el panel de administración deje de ser un CRUD aislado y alimente un producto real.
Ese producto es un **microscopio virtual** donde cualquier estudiante, desde el navegador, explora
las láminas de la colección como si estuviera frente al microscopio: cambia de objetivo, enfoca,
mide estructuras y sigue la clase del profesor en vivo.

El sitio desplegado cuenta la historia completa:

```
microscopio.tudominio.com      → el microscopio virtual (lo que usa el estudiante)
microscopio.tudominio.com/admin → el panel (lo que usa el laboratorio para alimentarlo)
```

Así, quien visite el portafolio ve el **impacto**: lo que se carga en el panel aparece en el
microscopio. Además, el panel muestra qué láminas se están usando.

---

## 1. Por qué es un buen escaparate de .NET

Cada fase usa una pieza de .NET que se pide en ofertas de trabajo, aplicada a un problema real:

| Pieza de .NET | Para qué se usa aquí |
|---|---|
| ASP.NET Core Minimal APIs + Output Caching | API pública de solo lectura, rápida y cacheable |
| `BackgroundService` + `System.Threading.Channels` | Cola de procesamiento de imágenes sin bloquear la subida |
| NetVips (libvips) | Generar pirámides de *tiles* Deep Zoom a partir de fotos grandes |
| AWS S3 SDK contra Cloudflare R2 | Guardar *tiles* e imágenes fuera del contenedor, servidas por CDN |
| Blazor Web App (.NET 9, SSR + WebAssembly interactivo) | Sitio público con carga rápida y un visor interactivo |
| JS interop (OpenSeadragon) | Zoom y desplazamiento fluidos sobre imágenes gigapíxel |
| SignalR | "Clase en vivo": el profesor mueve la lámina y los estudiantes lo siguen |
| .NET Aspire | Orquestar API, worker, visor y Postgres en local con un solo comando |
| OpenTelemetry | Trazas y métricas de punta a punta (subida → procesamiento → visualización) |
| Testcontainers (ya existe) | Tests de integración de los nuevos endpoints y del pipeline |

---

## 2. Arquitectura propuesta

```
                    ┌──────────────────────────────┐
  Estudiante ─────▶ │ Microscope.Web (Blazor Web App)│── visor OpenSeadragon ──┐
                    └──────────────┬───────────────┘                         │ tiles
                                   │ /api/public/* (anónimo, cacheado)       ▼
  Laboratorio ──▶ Panel (/admin) ─▶ Backend.Api ──────────────────────▶ Cloudflare R2 (+CDN)
                                   │   │  ▲ SignalR /hubs/class               ▲
                                   │   │  └─────── profesor / estudiantes    │
                                   ▼   ▼ Channel<ImageJob>                    │
                              PostgreSQL  ImageProcessing.Worker ─────────────┘
                                          (NetVips: DZI + miniaturas)
```

- **Un solo backend** (el actual), con dos superficies: `/api/*` (panel, con roles) y
  `/api/public/*` (microscopio, anónimo y solo lectura, únicamente láminas publicadas).
- **Worker de imágenes.** Empieza dentro del mismo proceso (`BackgroundService`), así se despliega
  igual que hoy. Si crece, se separa en su propio servicio sin cambiar el dominio.
- **Almacenamiento.** `IFileStorageService` ya está detrás de una interfaz. Se agrega una
  implementación `R2FileStorageService`, y eso resuelve que en Render (gratis) las imágenes se
  pierdan en cada redeploy. Como tu dominio ya está en Cloudflare, los *tiles* se sirven desde
  `cdn.tudominio.com` sin costo de salida.
  *Implementado así en la Fase 2:* el bucket es privado y la API sirve los archivos en `/media/{id}/...`,
  para que los borradores no sean accesibles por URL. Las respuestas públicas se pueden cachear, así
  que el proxy de Cloudflare delante de la app cumple el papel de CDN sin un subdominio aparte.
- **Visor.** Un proyecto nuevo, `Microscope.Web`: Blazor Web App con páginas de catálogo
  renderizadas en servidor (rápidas y buenas para SEO) y el visor como componente WebAssembly
  interactivo.

---

## 3. Fases

Cada fase termina en algo desplegado y demostrable, con su PR, tests y CI en verde.

### Fase 0: Base (½ semana)
- Mergear #2 (auth) y #3 (tests de integración); desplegar en Render + Neon con el dominio.
- Quitar los paquetes Kiota que no se usan; uno tiene una vulnerabilidad conocida (NU1903).
- Agregar el aviso "Proyecto académico; no es un sitio oficial de la UCR", y confirmar con la
  Escuela de Biología si se pueden usar su nombre, su logo y fotos reales de la colección. Si no,
  usar imágenes de dominio público (Wikimedia Commons) con atribución.

### Fase 1: El modelo entiende de microscopía (1 semana)
Hoy cada lámina tiene hasta 6 imágenes con un "orden" que no dice nada. Se cambia a:
- `Image.Objective`: el objetivo con que se tomó (4x, 10x, 40x, 100x).
- `Image.MicronsPerPixel`: la calibración, necesaria para medir y para la barra de escala.
- `Slide.IsPublished` y `Slide.Stain` (tinción), para que el laboratorio decida qué se publica.
- `/api/public/collection`, `/api/public/slides/{id}` con **Output Caching** e invalidación por
  etiqueta al editar desde el panel.
- En el panel: elegir el objetivo al subir, y un interruptor de "publicada".
- Tests: unitarios de los value objects nuevos e integración de la API pública. Una lámina sin
  publicar no debe ser visible de forma anónima.

### Fase 2: Pipeline de imágenes (1–1,5 semanas)
- Al subir una imagen se guarda el original, queda en cola y se responde de inmediato con
  `Status = Processing`. La cola es la propia base de datos (un `Channel` solo despierta al worker),
  para no perder trabajos si el servicio se reinicia.
- El worker usa NetVips para generar la pirámide **Deep Zoom (DZI)** y una miniatura, las sube a
  R2 y marca `Ready` (o `Failed`, con el error y reintento).
- El panel muestra el estado de cada imagen.
- Al borrar una lámina o un grupo en cascada se borran también sus archivos en R2. Se
  registran en la misma transacción (patrón outbox) y el worker los elimina.
- Tests: integración del pipeline completo con un contenedor S3 local (MinIO vía Testcontainers).

### Fase 3: El microscopio virtual (2 semanas), la pieza estrella
- **Catálogo.** Grupos → cajas → láminas, con búsqueda y filtro por tinción, en páginas SSR.
- **Visor** (OpenSeadragon por JS interop):
  - *Revólver de objetivos.* Cambiar 4x/10x/40x/100x salta a la imagen de ese aumento,
    centrada en el mismo punto.
  - *Enfoque macro y micro.* Ruedas que simulan el desenfoque, para practicar el enfoque.
  - *Iluminación y diafragma.* Brillo y contraste.
  - *Barra de escala y regla.* Medir en µm usando la calibración de la Fase 1.
  - Pantalla completa, gestos táctiles en el celular y un enlace compartible a una vista exacta
    (lámina + objetivo + posición).
- Ficha de la lámina con descripción, observaciones y tinción, tal como se cargaron en el panel.

*Implementado así en la Fase 3:* el microscopio y el panel los sirve el mismo `Backend.Api` (`/` y
`/admin`), así que hay un solo servicio y no hace falta CORS. Las láminas de ejemplo usan imágenes
sintéticas dibujadas a escala, señaladas como tales, mientras no haya fotos con permiso.

### Fase 4: Herramientas de docencia (1–1,5 semanas)
- **Anotaciones.** Desde el panel, el profesor marca estructuras sobre la imagen (por ejemplo
  "heterocisto") con un texto. En el visor aparecen como capa activable.
- **Recorrido guiado.** Una secuencia de anotaciones que el estudiante sigue paso a paso.
- **Modo práctica.** "Señale el heterocisto": se acierta si el clic cae dentro de la anotación.

*Implementado así en la Fase 4:* cada anotación es un círculo relativo al tamaño de la imagen. Varias con
el mismo nombre son ejemplos de la misma estructura: el recorrido se detiene una vez en ella y la
práctica acepta cualquiera. Conviene señalar todos los ejemplos visibles, porque lo que no esté marcado
cuenta como error.

### Fase 5: Clase en vivo con SignalR (1 semana)
- El profesor abre una sesión y recibe un código. Los estudiantes entran con ese código y su
  visor sigue al del profesor (lámina, objetivo, posición, anotación resaltada).
- Grupos de SignalR por sesión; el profesor necesita rol `Admin` o uno nuevo, `Teacher`.
- Tests: integración del hub con `WebApplicationFactory`.

*Implementado así en la Fase 5:* cualquiera con sesión en el panel puede iniciar una clase, también el
visitante, porque solo muestra láminas públicas y no cambia la colección; así la demo se puede probar
completa. Quien la inicia recibe una llave aparte del código. Las clases viven en memoria: se pierden si
la aplicación se reinicia, y duran 30 minutos sin quien las guía.

### Fase 6: Plataforma y cierre del ciclo (1 semana)
- **.NET Aspire AppHost.** `dotnet run` levanta Postgres, MinIO, API, worker y visor, con el
  dashboard de Aspire.
- **OpenTelemetry.** Trazas de "subida → procesamiento → primera visualización".
- **Métricas de uso en el panel.** Láminas más vistas y objetivos más usados. Esto cierra el
  ciclo: el laboratorio ve el impacto de lo que publica.
- **Landing del portafolio.** Una página que explique el sistema, con un diagrama de
  arquitectura, enlaces al visor, al panel (acceso de visitante) y a Swagger, y un GIF de la
  clase en vivo.

*Implementado así en la Fase 6:* las métricas son totales por día, sin datos de quién entra. La
presentación está en `/acerca`, y la portada sigue siendo la colección. El aviso de la primera carga
lenta quedó en el README: cuando alguien logra ver la página, el servidor ya despertó.

**Total estimado: 8–10 semanas** a medio tiempo. Al terminar la Fase 3 ya hay algo muy
mostrable; las Fases 4–6 lo convierten en un producto.

---

## 4. Despliegue

| Pieza | Dónde | Costo |
|---|---|---|
| Backend.Api (+ worker en proceso, + microscopio en `/`, + panel en `/admin`) | Render (Docker) | Gratis |
| PostgreSQL | Neon | Gratis |
| Imágenes y *tiles* | Cloudflare R2 (bucket privado, servido por la API en `/media`) | Gratis hasta 10 GB |
| DNS y TLS | Cloudflare (lo que ya usás) | Gratis |

En el plan gratuito de Render el servicio se duerme. Para una demo está bien, pero conviene
que la landing avise "la primera carga puede tardar unos segundos".

---

## 5. Riesgos y decisiones abiertas

- **Imágenes reales.** El valor del microscopio depende de tener buenas fotos en 2–4 objetivos
  por lámina. Hay que confirmar con la Escuela si existen y si se pueden publicar.
- **Panel en `/admin` vs. subdominio.** Decidido en la Fase 3: `/admin`, para que todo sea un solo
  producto.
- **Simulación vs. escaneo real.** El "enfoque" es simulado (desenfoque CSS). Un microscopio
  virtual de verdad usa imágenes escaneadas en varios planos focales (*z-stacks*). El modelo de la
  Fase 1 puede crecer a `FocalPlane` si algún día hay escáner.
- **Cuentas de estudiantes.** El plan no requiere que los estudiantes inicien sesión. Si se
  quiere guardar progreso del modo práctica, sería una Fase 7.
