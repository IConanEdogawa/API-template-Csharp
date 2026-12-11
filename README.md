# App API template

Шаблон ASP.NET Core 8 Web API на Clean Architecture и MediatR 12, база PostgreSQL через EF Core.

## Структура

- `App.Api` — точка входа (`Program.cs`), контроллеры, Swagger, rate limiting.
- `App.Application` — use cases (MediatR команды и запросы), DTO, абстракции (`IAppDbContext`, `IPasswordHasher`), кэш.
- `App.Domain` — сущности (`UserModel`, `ResponseModel`).
- `App.Infrastructure` — `AppDbContext`, миграции, BCrypt-хешер паролей.

## Запуск

1. Задать строку подключения (секреты не хранятся в репозитории):

   ```bash
   cd App.Api
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Username=postgres;Password=<password>;Database=AppDb"
   ```

   Либо через переменную окружения `ConnectionStrings__DefaultConnection`. Пример формата — в `App.Api/appsettings.example.json`.

2. Применить миграции:

   ```bash
   dotnet ef database update --project App.Infrastructure --startup-project App.Api
   ```

3. Запустить:

   ```bash
   dotnet run --project App.Api
   ```

   Swagger в режиме Development: `/swagger`.

## Эндпоинты

| Метод | Путь | Описание |
|---|---|---|
| POST | `/api/users/register` | Регистрация. Пароль сохраняется как BCrypt-хеш. 201 / 400 (валидация) / 409 (занято) |
| POST | `/api/users/login` | Проверка логина и пароля. 200 / 401 |
| GET | `/api/users` | Список пользователей без паролей, кэш 5 минут |

Ограничение запросов: 5 запросов в минуту с одного IP (fixed window), дальше 429.

Примеры запросов — в `App.Api/App.Api.http`.
