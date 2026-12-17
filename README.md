# Library Management API

[![CI](https://github.com/PNU-Server-Web-2026/team-03-library/actions/workflows/ci.yml/badge.svg)](https://github.com/PNU-Server-Web-2026/team-03-library/actions/workflows/ci.yml)

> **Технічне завдання проєкту:** [docs/TZ.md](docs/TZ.md) — що має бути реалізовано, бізнес-правила, етапи і критерії приймання.

Командний навчальний проєкт з дисципліни **«Серверне вебпрограмування»**.

> Перед початком роботи обов'язково прочитайте [CONTRIBUTING.md](CONTRIBUTING.md)
> та загальні правила курсу в репозиторії
> [server-web-common](../../../server-web-common).

## Стек

- **ASP.NET Core 10** (Web API, контролери)
- **Entity Framework Core 10** + **PostgreSQL** (Npgsql)
- **SignalR** (real-time, з'явиться в задачах)
- **xUnit** + `WebApplicationFactory` (інтеграційні тести)
- **Docker** / Docker Compose (локальна БД)
- **GitHub Actions** (CI: build + test на кожен PR)

## Що потрібно встановити

- [.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0) (`dotnet --version` → `10.0.x`)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (або Docker Engine + Compose v2)
- IDE: Visual Studio 2022/2026, JetBrains Rider або VS Code з C# Dev Kit
- Git

## Швидкий старт

```bash
# 1. (Необов'язково) власні налаштування БД
cp .env.example .env

# 2. Запустити PostgreSQL у Docker
docker compose up -d db

# 3. Відновити локальні інструменти (dotnet-ef)
dotnet tool restore

# 4. Запустити API
dotnet run --project src/LibraryManagement.Api

# 5. Запустити тести
dotnet test
```

Після запуску перевірте:

- http://localhost:5080/api/ping → `{"message":"pong","utc":"..."}`
- http://localhost:5080/openapi/v1.json → OpenAPI-документ (лише в середовищі Development)

### Міграції EF Core

```bash
# створити міграцію
dotnet ef migrations add <НазваМіграції> --project src/LibraryManagement.Api

# застосувати міграції до БД
dotnet ef database update --project src/LibraryManagement.Api
```

Правила роботи з міграціями в команді — у [CONTRIBUTING.md](CONTRIBUTING.md#міграції-ef-core).

### Рядок підключення

За замовчуванням (`appsettings.json`):

```
Host=localhost;Port=5432;Database=library;Username=postgres;Password=postgres
```

Якщо у вас інші параметри — не змінюйте `appsettings.json`, а використайте user-secrets:

```bash
dotnet user-secrets set "ConnectionStrings:Default" "Host=...;..." --project src/LibraryManagement.Api
```

### Тести

Інтеграційні тести працюють на справжньому PostgreSQL, який [Testcontainers](https://dotnet.testcontainers.org/modules/postgres/) піднімає в Docker. Тому **для запуску тестів потрібен запущений Docker** (Docker Desktop або Docker Engine). Окремо запускати `docker compose up -d db` не потрібно: тести не використовують локальну БД.

```bash
dotnet test
```

Як це влаштовано:

- `ApiFactory` один раз на весь прогін стартує контейнер `postgres:17-alpine`, застосовує міграції (`Database.MigrateAsync`) і підміняє `ConnectionStrings:Default` на адресу контейнера;
- усі тестові класи ділять один контейнер через колекцію `ApiCollection` (`ICollectionFixture<ApiFactory>`);
- перед кожним тестом `IntegrationTestBase` очищає всі таблиці (Respawn), тому тести не залежать від порядку виконання.

Новий тестовий клас:

```csharp
[Collection(ApiCollection.Name)]
public class BooksApiTests(ApiFactory factory) : IntegrationTestBase(factory)
{
    [Fact]
    public async Task GetAll_ReturnsOk()
    {
        var response = await Client.GetAsync("/api/books");
        // ...
    }
}
```

Перший запуск довший, бо Docker завантажує образ PostgreSQL. У CI (GitHub Actions, `ubuntu-latest`) Docker уже є.

### Покриття тестами

У CI тести запускаються зі збором покриття (`coverlet.collector` → `XPlat Code Coverage`), а ReportGenerator публікує звіт у **Summary** кожного рана `build-and-test` (Actions → потрібний run → Summary вгорі сторінки). Папка `Migrations/` виключена зі збору — це згенерований код. Налаштування: `coverlet.runsettings`, інструмент `dotnet-reportgenerator-globaltool` у `.config/dotnet-tools.json`.

## Структура рішення

```
.
├── LibraryManagement.sln
├── Directory.Build.props          # спільні налаштування збірки (net10.0, nullable, warnings as errors)
├── Directory.Packages.props       # версії всіх NuGet-пакетів (Central Package Management)
├── .config/dotnet-tools.json      # локальні інструменти (dotnet-ef)
├── docker-compose.yml             # PostgreSQL для локальної розробки
├── src/
│   └── LibraryManagement.Api/
│       ├── Program.cs             # точка входу, реєстрація сервісів і конвеєр HTTP
│       ├── Data/                  # AppDbContext, міграції
│       ├── Features/              # вертикальні зрізи: одна фіча = одна папка
│       │   └── Ping/              # приклад: GET /api/ping
│       └── Common/                # спільний код для кількох фіч
├── tests/
│   └── LibraryManagement.Api.Tests/     # інтеграційні тести (xUnit + WebApplicationFactory)
└── .github/                       # CI, шаблони PR та issue, CODEOWNERS
```

Детальніше про організацію коду фіч — у [src/LibraryManagement.Api/Features/README.md](src/LibraryManagement.Api/Features/README.md).

## Як працюємо

Коротко: **issue → гілка від `dev` → PR у `dev` → рев'ю → захист → merge**.
Повні правила (іменування гілок, коміти, рев'ю, ліміти WIP, міграції) — у [CONTRIBUTING.md](CONTRIBUTING.md).
