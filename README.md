# CastilFootball - Proyecto Full Stack (Angular + ASP.NET Core + MongoDB)

> Aplicación web full stack para gestión de usuarios, autenticación, jornada de fútbol, porras, ranking, noticias y chat por partido.

## Demo y contexto

Este proyecto se ha desarrollado como parte de mi formación en DAW para consolidar conocimientos de frontend, backend, seguridad, APIs externas y modelado de datos.

- Estado: funcional en entorno local
- Enfoque: aprendizaje práctico y mejora progresiva de calidad
- Objetivo: mostrar capacidad de desarrollo full stack de extremo a extremo

## Tecnologías utilizadas

### Frontend

- Angular 21 (standalone components)
- TypeScript + RxJS
- Angular Router (guards y rutas protegidas)
- Angular Material + Bootstrap + Font Awesome
- SweetAlert2
- ESLint + Prettier
- Gestor de paquetes: pnpm

### Backend

- ASP.NET Core Web API (.NET 10)
- MongoDB.Driver
- JWT Bearer Authentication
- BCrypt para hashing de contraseñas
- Rate Limiting (protección anti fuerza bruta)
- Integración con API externa de fútbol
- Cloudinary (gestión de avatar)

### Base de datos

- MongoDB
- Colecciones principales: usuarios, porras, mensajes, noticias

## Arquitectura y conceptos que aplico

- Separación frontend/backend por carpetas y responsabilidades
- API REST con controladores por dominio
- DTOs y validación de entrada
- Autorización basada en token JWT
- Ownership checks para evitar acceso a recursos de otros usuarios
- Manejo centralizado de errores HTTP en servicios frontend
- Sesión cliente en sessionStorage con verificación de token activo
- Prevención de N+1 en consultas de mensajes (carga en bloque)
- Ordenación por DateTime real en backend
- Configuración con appsettings + user secrets

## Funcionalidades implementadas

- Registro y login de usuarios
- Gestión de perfil (nombre, avatar, contraseña)
- Ranking de jugadores
- Consulta de jornada y partidos
- Creación/actualización de porras por usuario
- Historial de porras
- Chat/comentarios por partido
- Módulo de noticias

## Seguridad y robustez (puntos clave)

- Contraseñas hasheadas con BCrypt
- Política de contraseña reforzada:
  - mínimo 8 caracteres
  - al menos 1 mayúscula
  - al menos 1 carácter especial
- Endpoints protegidos con [Authorize]
- Validación de ownership en recursos sensibles (porras/perfil)
- JWT con validación de expiración
- AuthGuard validando sesión activa real (no solo presencia en storage)
- Rate limiting en login
- Validaciones backend para evitar entradas inconsistentes

## Estructura del repositorio

- BackendCSharp/: API ASP.NET Core
- Frontend/mi-ot-app/: cliente Angular
- Proyecto-Angular.sln: solución del proyecto

## Cómo ejecutar en local

### 1) Backend

```bash
dotnet restore BackendCSharp/Backend-CSharp.csproj
dotnet run --project BackendCSharp/Backend-CSharp.csproj
```

API por defecto:

- http://localhost:5000

### 2) Frontend

```bash
pnpm --dir Frontend/mi-ot-app install
pnpm --dir Frontend/mi-ot-app start
```

Cliente por defecto:

- http://localhost:4200

## Variables y configuración

Configurar en backend (appsettings o user secrets):

- ConnectionStrings:MongoDb
- Jwt:Key
- Jwt:ExpiresMinutes
- FootballApi:BaseUrl
- FootballApi:ApiKey
- Cloudinary:CloudName
- Cloudinary:ApiKey
- Cloudinary:ApiSecret

Importante:

- No subir secretos reales al repositorio
- Usar valores de ejemplo en archivos públicos

## Calidad de código y mejoras aplicadas

- Unificación de entorno frontend con pnpm
- Limpieza de métodos frontend sin endpoint backend real
- Corrección de rutas inválidas para evitar 404
- Eliminación de dependencia duplicada por CDN en index
- Conversión de fechas de mensajes a DateTime en backend
- Validación adicional de mensajes tras trim

## Capturas (añadir)

Sugerencia de secciones visuales para portfolio:

- Login y registro
- Dashboard
- Jornada y porras
- Chat de partido
- Perfil de usuario

## Lo que demuestra este proyecto

- Capacidad para diseñar y mantener un sistema full stack
- Integración de autenticación/autorización real
- Manejo de estado de sesión y flujo de usuario
- Consumo e integración de API externa
- Identificación y corrección de problemas de seguridad y rendimiento
- Trabajo iterativo con refactor y hardening del código

## Próximas mejoras (si se quisiera llevar a producción)

- Endurecer política CORS para orígenes concretos
- Cache y resiliencia avanzada en llamadas a API externa de jornada
- Validación server-side de hora de partido antes de aceptar porras
- Telemetría y logging estructurado
- Tests automatizados e integración continua

## Autor

- Nombre: Pablo Manuel Del Castillo López
- GitHub: [Tu GitHub]
- LinkedIn: [Tu LinkedIn]

---

Si quieres, te preparo también una versión "README corto" (1 pantalla) para recruiters y otra "README técnico" más largo para desarrolladores.
