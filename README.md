<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/marca/logo-horizontal.svg">
    <img src="docs/marca/logo-horizontal-claro.svg" alt="CastilFootball" width="420">
  </picture>
</p>

# CastilFootball

[![CI](https://github.com/Pablocstlpz/Castilfootball/actions/workflows/ci.yml/badge.svg)](https://github.com/Pablocstlpz/Castilfootball/actions/workflows/ci.yml)

Aplicación web de **porras sobre los partidos de LaLiga**: cada usuario pronostica el marcador de los partidos de la jornada, el sistema puntúa los pronósticos cuando terminan los partidos y mantiene un ranking general. Incluye clasificación de la liga, fichas de equipo, noticias y comentarios por partido.

Proyecto personal desarrollado durante mis prácticas del CFGS de **Desarrollo de Aplicaciones Web** (2026). Desarrollo individual, frontend y backend.

**Stack:** Angular 21 · ASP.NET Core (.NET 10) · MongoDB · JWT · xUnit · GitHub Actions · Docker

## Demo

**[castilfootball.pablosrv.com](https://castilfootball.pablosrv.com)**

| Cuenta | Contraseña |
|---|---|
| `demo@castilfootball.local` | `Demo2026!` |
| `invitado@castilfootball.local` | `Demo2026!` |

Los datos se reinician cada hora en punto. En la demo no se pueden crear cuentas ni modificar las de prueba; todo lo demás (porras, comentarios, ranking) funciona igual.

---

## Capturas

![Panel del usuario](docs/capturas/dashboard.png)

| | |
|---|---|
| ![Jornada](docs/capturas/jornada.png) | ![Hacer una porra](docs/capturas/porra.png) |
| ![Ranking](docs/capturas/ranking.png) | ![Partido con comentarios](docs/capturas/partido.png) |
| ![Mis porras](docs/capturas/mis-porras.png) | ![Clasificación de LaLiga](docs/capturas/clasificacion.png) |

<p align="center"><img src="docs/capturas/movil.png" alt="Versión móvil" width="260"></p>

Capturas hechas automáticamente con Playwright sobre la demo ([`docs/capturas`](docs/capturas)).

## Funcionalidades

- **Registro con verificación por email**: el alta queda pendiente hasta abrir el enlace (caduca a los 15 minutos), con reenvío del correo.
- **Login con JWT** y rutas protegidas en el frontend (guards) y en la API (`[Authorize]`).
- **Porras**: un pronóstico por usuario y partido, editable hasta que empieza el partido. El servidor comprueba la hora real del partido; el frontend solo oculta el botón.
- **Puntuación automática**: un proceso en segundo plano revisa cada 10 minutos los partidos terminados y puntúa las porras (+3 por el marcador exacto, +1 por acertar el signo 1X2).
- **Ranking** de los 100 mejores por puntos, con desempate por número de aciertos, y posición del usuario en su perfil.
- **Datos reales de LaLiga** desde [football-data.org](https://www.football-data.org/): jornada actual, partidos, clasificación y equipos.
- **Comentarios por partido** para usuarios registrados.
- **Perfil**: cambiar nombre, contraseña y avatar (subido a Cloudinary, con validación de tipo y tamaño) y borrar la cuenta.

## Arquitectura

```mermaid
flowchart LR
  A[Angular 21<br/>SPA] -- REST + JWT --> B[ASP.NET Core<br/>Web API]
  B --> M[(MongoDB)]
  B --> F[football-data.org]
  B --> C[Cloudinary]
  B --> S[SMTP]
  W[ProcesadorResultadosWorker<br/>cada 10 min] --> F
  W --> M
```

| Capa | Tecnología |
|---|---|
| Frontend | Angular 21 (standalone, signals, lazy loading), TypeScript 5.9, RxJS, Angular Material, Bootstrap 5, SweetAlert2 |
| Backend | ASP.NET Core Web API (.NET 10), controladores por dominio, `BackgroundService` |
| Datos | MongoDB (driver oficial 3.7) |
| Seguridad | JWT Bearer, BCrypt, rate limiting por IP, CORS con lista de orígenes |
| Integraciones | football-data.org v4, Cloudinary, SMTP con MailKit |
| Calidad | xUnit + `WebApplicationFactory` + EphemeralMongo, ESLint, Prettier, GitHub Actions |

### Decisiones técnicas

- **La identidad sale del token, nunca del cuerpo ni de la URL.** Pedir la porra o el historial de otro usuario responde **404**, no 403: así no se confirma que el recurso existe.
- **Las reglas de negocio se validan en el servidor.** Crear o editar una porra de un partido ya empezado responde `422 PARTIDO_CERRADO`, aunque la petición se haga a mano.
- **Puntuación idempotente.** Cada porra se marca como procesada con una actualización condicional (`Procesada == false`). Si dos pasadas coinciden, los puntos no se suman dos veces.
- **Límites de la API externa.** El plan gratuito de football-data.org permite 10 peticiones por minuto. Los partidos se guardan 2 minutos en caché, y el procesador pide todos los resultados de la temporada en una sola llamada.
- **Índices únicos en MongoDB** (email de usuario y una porra por usuario y partido), además de la comprobación en el código, para cubrir peticiones simultáneas.
- **Rate limiting**: 5 intentos de login por minuto, y 5 envíos de correo cada 15 minutos (registro y reenvío de verificación).

### Modo demo

Con `Demo:Activo = true` (lo activa `docker-compose.demo.yml`):

- `DemoReinicioWorker` borra los datos y los vuelve a sembrar al arrancar y cada hora en punto. La semilla incluye dos cuentas de prueba, ocho jugadores ficticios y porras ya puntuadas sobre los últimos partidos reales terminados, además de comentarios y noticias. Los ids de usuario son fijos: un token emitido antes del reinicio sigue siendo válido.
- `[BloqueadoEnDemo]` responde 403 en registro, cambio de nombre o contraseña, avatar y borrado de cuenta. Así la demo no envía correos y el siguiente visitante encuentra las cuentas igual.
- El frontend se compila con `--configuration demo`: la API va por `/api` (mismo origen, nginx reenvía al backend), aparece un aviso fijo y el login ofrece las cuentas de prueba.
- Con `Proxy:Activo = true`, la API toma la IP real del visitante de `X-Forwarded-For`. Así el rate limit se aplica a cada visitante y no a la IP del proxy.

```bash
JWT_KEY=... FOOTBALL_API_KEY=... URL_PUBLICA=http://localhost:8080 \
  docker compose -f docker-compose.demo.yml up -d --build
```

## Pruebas y CI

```bash
dotnet test Proyecto-Angular.sln
```

- **Reglas de puntuación** y de apertura del partido (pruebas unitarias).
- **API de porras** de extremo a extremo contra un MongoDB real temporal (EphemeralMongo), con football-data.org simulada: crear, 401 sin token, 422 con el partido empezado, 400 con un partido inexistente y 404 con la porra de otro usuario.
- **Procesador de resultados**: puntos y estadísticas correctos, y que procesar dos veces no duplica los puntos.
- **Modo demo**: la semilla deja cuentas que pueden entrar y estadísticas coherentes con sus porras; el reinicio borra lo que hicieron los visitantes; el bloqueo responde 403 solo con la demo activa.

En cada push, GitHub Actions compila y prueba el backend, pasa ESLint, Prettier y el build de producción del frontend, y construye las imágenes Docker de la demo.

## Ejecutar en local

**Requisitos:** .NET 10 SDK, Node.js 22, pnpm 10, una base de datos MongoDB (local o Atlas) y una API key gratuita de [football-data.org](https://www.football-data.org/client/register).

### 1. Backend

Los secretos van en [user-secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets), nunca en `appsettings.json`:

```bash
cd BackendCSharp
dotnet user-secrets set "ConnectionStrings:MongoDb" "mongodb://localhost:27017"
dotnet user-secrets set "Jwt:Key" "una-clave-larga-de-al-menos-32-caracteres"
dotnet user-secrets set "FootballApi:ApiKey" "tu-api-key"
dotnet run
```

La API queda en `http://localhost:5000`. Para el registro con email y los avatares hacen falta también `EmailSettings:*` (SMTP) y `Cloudinary:*`.

| Clave | Para qué |
|---|---|
| `ConnectionStrings:MongoDb` | Conexión a MongoDB |
| `MongoDbSettings:DatabaseName` | Nombre de la base de datos |
| `Jwt:Key`, `Jwt:ExpiresMinutes` | Firma y duración del token |
| `FootballApi:BaseUrl`, `FootballApi:ApiKey` | API de datos de LaLiga |
| `Cloudinary:CloudName`, `ApiKey`, `ApiSecret` | Subida de avatares |
| `EmailSettings:*` | SMTP para los correos de verificación |
| `AppSettings:BaseUrl`, `AppSettings:FrontendUrl` | URLs del enlace de verificación y de la redirección |
| `Cors:AllowedOrigins` | Orígenes permitidos (por defecto `http://localhost:4200`) |
| `Puntuacion:Activo`, `Puntuacion:IntervaloMinutos` | Proceso de puntuación automática |

### 2. Frontend

```bash
cd Frontend
pnpm install
pnpm start
```

La aplicación queda en `http://localhost:4200`.

## Estructura

```
BackendCSharp/          API ASP.NET Core
  Controllers/          usuarios, porras, mensajes, noticias, jornada, clasificación
  Services/             football-data.org, puntuación, procesador de resultados, demo, email
  Middlewares/          bloqueo de acciones en modo demo
  Models/  Data/        entidades y acceso a MongoDB
BackendCSharp.Tests/    pruebas xUnit (unitarias y de integración)
Frontend/               SPA Angular
  src/app/components/   pantallas por zona
  src/app/services/     un servicio por recurso de la API
  src/app/guards/  interceptors/
.github/workflows/      CI
docker-compose.demo.yml demo: MongoDB + API + nginx
```

## Limitaciones conocidas

- Los comentarios se cargan al abrir el partido; no hay WebSockets ni refresco automático.
- No hay recuperación de contraseña.
- Las noticias son de solo lectura: no hay panel para publicarlas.

## Autor

**Pablo M. Del Castillo López**, Full Stack Developer (Automatización e IA) en Indra Group.

[Portfolio](https://portfolio.pablosrv.com) · [LinkedIn](https://www.linkedin.com/in/pablo-del-castillo-lopez) · [GitHub](https://github.com/Pablocstlpz)
