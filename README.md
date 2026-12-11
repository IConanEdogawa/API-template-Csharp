# Engen API

Шаблон ASP.NET Core 8 Web API (`dotnet new engen-api`) на Clean Architecture. MediatR 12, FluentValidation, Mapster, JWT, Serilog, PostgreSQL, опционально Redis и RabbitMQ (MassTransit 8, транзакционный outbox).

Автор шаблона: IConanEdogawa. Идентификатор: `IConanEdogawa.EngenApi`. Короткое имя: `engen-api`.

## Структура

```
App.sln
App.Api/                  точка входа, контроллеры, Swagger, JWT, Serilog, rate limiting
App.Application/          команды и запросы MediatR, валидаторы, Mapster, абстракции
App.Domain/               UserModel, ResponseModel, событие UserRegistered
App.Infrastructure/       EF Core, миграции, BCrypt, кэш, MassTransit, health checks
tests/App.UnitTests/      xUnit, NSubstitute, Shouldly
tests/App.IntegrationTests/ WebApplicationFactory и Testcontainers
Dockerfile
docker-compose.yml
.env.example
.github/workflows/ci.yml
templatepack.csproj       упаковка шаблона
```

После `dotnet new engen-api -n MyService` префикс `App` в именах проектов заменяется на `MyService`.

## Установка и создание проекта

Собрать пакет из этого репозитория и установить его:

```bash
dotnet pack templatepack.csproj -c Release -o ./artifacts
dotnet new install ./artifacts/*.nupkg --force
```

Создать сервис (оба флага по умолчанию включены):

```bash
dotnet new engen-api -n MyService --allow-scripts Yes
```

Без RabbitMQ и Redis (кэш — in-memory `IDistributedCache`, без MassTransit и проверки брокера):

```bash
dotnet new engen-api -n MyService --rabbitmq false --redis false --allow-scripts Yes
```

`--allow-scripts Yes` нужен, чтобы отработал пост-шаг восстановления идентификаторов. Исходное имя шаблона — `App`, и без этого шага генератор задевает слова вроде `WebApplication`. Имя проекта должно быть обычным идентификатором C#, например `MyService`.

Флаги:

| Флаг | По умолчанию | Что отключает |
|---|---|---|
| `--rabbitmq` | `true` | MassTransit 8, потребитель `UserRegistered`, EF outbox, сервис RabbitMQ в compose, health check брокера |
| `--redis` | `true` | `StackExchange.Redis`, сервис Redis в compose, health check Redis. Остаётся `AddDistributedMemoryCache` |

## Запуск через Docker Compose

```bash
cp .env.example .env
# в .env замените change-me на свои локальные значения
docker compose up --build
```

Сервисы: `api` (порт 8080), `postgres`, `redis`, `rabbitmq` (5672 и management 15672). Проверка готовности: `http://localhost:8080/health` — JSON со статусом `Healthy` для Postgres, Redis и RabbitMQ (если они включены).

Пароли и ключ JWT берутся только из `.env` (файл в git не коммитится). В репозитории лежит `.env.example` с плейсхолдерами.

## Конфигурация и секреты

В `appsettings.json` нет реальных паролей и ключей: строки подключения и `Jwt:SigningKey` пустые. Приложение не стартует, пока не заданы:

- `ConnectionStrings:DefaultConnection` (или `ConnectionStrings__DefaultConnection`)
- `Jwt:SigningKey` — не короче 32 байт (`Jwt__SigningKey`)
- при включённом RabbitMQ: `RabbitMq:Username` и `RabbitMq:Password`

Локально через user-secrets:

```bash
cd App.Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Username=postgres;Password=<password>;Database=servicedb"
dotnet user-secrets set "Jwt:SigningKey" "<at-least-32-bytes>"
dotnet user-secrets set "RabbitMq:Username" "<rabbit-user>"
dotnet user-secrets set "RabbitMq:Password" "<rabbit-password>"
dotnet user-secrets set "ConnectionStrings:Redis" "localhost:6379"
```

Формат без секретов — в `App.Api/appsettings.example.json`.

Если Redis выключен флагом шаблона или `Redis:Enabled` равен `false` / строка подключения пустая, используется in-memory distributed cache.

Миграции применяются при старте. Первая миграция по-прежнему записана в истории как `20240522174241_test` (файл переименован в `InitialCreate`, идентификатор не менялся). Уникальные индексы `UserName` и `Email` — отдельная миграция. Таблицы outbox MassTransit — ещё одна, её нет в проекте с `--rabbitmq false`.

Ручное применение:

```bash
dotnet ef database update --project App.Infrastructure --startup-project App.Api
```

Swagger в Development: `/swagger`, схема Bearer. `GET /api/users` требует заголовок `Authorization: Bearer {token}`. Логин возвращает `accessToken`.

Ограничение: 5 запросов в минуту с одного IP (fixed window), `/health` не лимитируется. Параметры: `RateLimiting:PermitLimit` и `RateLimiting:WindowSeconds`.

## Тесты

```bash
dotnet test App.sln -c Release
```

- `tests/App.UnitTests` — обработчики, валидаторы FluentValidation, маппинг Mapster, BCrypt. Docker не нужен.
- `tests/App.IntegrationTests` — регистрация, логин, авторизованный список пользователей и `/health`. Нужен Docker: Testcontainers поднимает PostgreSQL, Redis и RabbitMQ.

## CI

`.github/workflows/ci.yml` на `ubuntu-latest`:

1. `restore`, `build`, unit-тесты и integration-тесты.
2. `dotnet pack` шаблона, `dotnet new install`, генерация с флагами по умолчанию и с `--rabbitmq false --redis false`, сборка обоих проектов.
