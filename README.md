# 🚀 FinNovaTech

Proyecto de **microservicios en .NET 8** para gestionar usuarios, cuentas y transacciones, con **Kafka**, **Ocelot API Gateway**, **Entity Framework Core**, **SQL Server**, **JWT** y hashing de contraseñas con **Argon2**.

> ⚠️ Proyecto en desarrollo. Los endpoints todavía no exigen autenticación: no lo expongas fuera de tu equipo.

## 🏛 Servicios

| Servicio    | URL (HTTPS)              | Descripción                                  |
|-------------|--------------------------|----------------------------------------------|
| API Gateway | `https://localhost:7111` | Puerta de entrada                            |
| Auth        | `https://localhost:7001` | Registro y login con JWT                     |
| User        | `https://localhost:7019` | Usuarios, roles y registro de actividad      |
| Transaction | `https://localhost:7102` | Depósitos, retiros y saldo                   |
| Account     | `https://localhost:7192` | Cuentas                                      |

Cada servicio se divide en proyectos `Domain`, `Application`, `Infrastructure` y `Api` (en `src/Presentation`), con CQRS mediante MediatR.

## 🛠 Puesta en marcha

Necesitas el SDK de .NET 8 (o uno posterior junto con el runtime de ASP.NET Core 8) y Docker. Todos los comandos se ejecutan desde la raíz del repositorio.

### 1. Clonar y preparar

```powershell
git clone https://github.com/SoyGustavoFernandez/FinnovaTech.git
```

```powershell
cd FinnovaTech
```

```powershell
dotnet tool restore
```

```powershell
dotnet dev-certs https --trust
```

### 2. Levantar la infraestructura

```powershell
Copy-Item .env.example .env
```

Abre `.env`, define `MSSQL_SA_PASSWORD` y levanta los contenedores:

```powershell
docker compose up -d sqlserver zookeeper kafka kafka-init
```

`kafka-init` crea los tópicos y termina. El `docker-compose.yml` también define Redis, Elasticsearch y Kibana, que el código todavía no usa.

### 3. Configurar los secretos

Cada API lee su cadena de conexión desde `user-secrets`. Reemplaza `<SA_PASSWORD>` por el valor de `MSSQL_SA_PASSWORD` que definiste en `.env`. SQL Server guarda esa contraseña al crear el volumen `sql_data`: cambiar `.env` después no la modifica.

```powershell
foreach ($s in 'User','Account','Auth','Transaction') {
  dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost,14333;Database=FinNova_${s}DB;User Id=sa;Password=<SA_PASSWORD>;TrustServerCertificate=True" --project "src/Presentation/FinNovaTech.$s.Api"
}
```

Auth necesita además una clave para firmar los JWT (32 caracteres como mínimo):

```powershell
dotnet user-secrets set "JwtSettings:SecretKey" "<CLAVE_DE_32_CARACTERES_O_MAS>" --project src/Presentation/FinNovaTech.Auth.Api
```

### 4. Crear las bases de datos

```powershell
foreach ($s in 'User','Account','Auth','Transaction') {
  dotnet ef database update --project "src/Infrastructure/FinNovaTech.$s.Infrastructure" --startup-project "src/Presentation/FinNovaTech.$s.Api"
}
```

### 5. Ejecutar

Abre una terminal por servicio:

```powershell
dotnet run --launch-profile https --project src/Presentation/FinNovaTech.User.Api
```

```powershell
dotnet run --launch-profile https --project src/Presentation/FinNovaTech.Auth.Api
```

```powershell
dotnet run --launch-profile https --project src/Presentation/FinNovaTech.Account.Api
```

```powershell
dotnet run --launch-profile https --project src/Presentation/FinNovaTech.Transaction.Api
```

```powershell
dotnet run --launch-profile https --project src/Gateway/FinNovaTech.Gateway
```

Swagger está disponible en `/swagger` de cada API (no en el Gateway).

## 🔀 Rutas del Gateway

Base: `https://localhost:7111`

| Método               | Ruta                          |
|----------------------|-------------------------------|
| GET, POST            | `/api/roles`                  |
| GET, PUT, DELETE     | `/api/roles/{id}`             |
| GET, POST            | `/api/users`                  |
| GET, PUT, PATCH, DELETE | `/api/users/{id}`          |
| GET                  | `/api/user-logs/{userId}`     |
| POST                 | `/api/auth/register`, `/api/auth/login`, `/api/auth/refresh` |
| GET, POST, PUT       | `/api/accounts`               |
| GET                  | `/api/accounts/{id}`          |
| POST                 | `/api/transactions/deposit`, `/api/transactions/withdraw` |
| GET                  | `/api/transactions/balance/{accountId}` |

## 🧪 Ejemplo

En una base nueva, crea primero un rol (será el `1`):

```http
POST https://localhost:7111/api/roles
Content-Type: application/json

{ "name": "User" }
```

```http
POST https://localhost:7111/api/users
Content-Type: application/json

{ "name": "demo", "email": "demo@example.com", "password": "<contraseña>", "role": 1 }
```

```http
POST https://localhost:7111/api/accounts
Content-Type: application/json

{ "userId": 1, "accountType": 0 }
```

Para iniciar sesión, por ahora registra las credenciales en Auth:

```http
POST https://localhost:7111/api/auth/register
Content-Type: application/json

{ "email": "login@example.com", "password": "<contraseña>" }
```

```http
POST https://localhost:7111/api/auth/login
Content-Type: application/json

{ "email": "login@example.com", "password": "<contraseña>" }
```

La respuesta incluye el `token`.

## 🔄 Mensajería con Kafka

| Tópico                     | Publica | Consume |
|----------------------------|---------|---------|
| `user-created`             | User    | Auth    |
| `user-validation-request`  | Account | User    |
| `user-validation-response` | User    | Account |

```powershell
docker exec -it kafka kafka-topics --list --bootstrap-server localhost:9092
```

## ⚠️ Limitaciones conocidas

- Un usuario creado en User no llega a Auth: el mensaje viaja sin rol y falla al guardarse.
- El login todavía no entrega refresh token y `/api/auth/refresh` no funciona.
- Depósitos y retiros no comprueban en Account que la cuenta exista, y no actualizan su saldo: el saldo real es el de `/api/transactions/balance`.
- Actualizar una cuenta, cambiar la contraseña y editar o eliminar usuarios tienen errores pendientes.

## 🚀 Próximos pasos

- Autenticación y autorización en los endpoints y el Gateway
- Más pruebas unitarias y pruebas de integración
- Actualizar a .NET 10
- Rate limiting, resiliencia y monitoreo

📌 **Autor:** [Gustavo Fernández](https://github.com/soygustavofernandez)
