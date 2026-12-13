# CrossApp

Наскрізний проєкт з крос-платформного програмування.

Предметна область: **Замовлення**.
Сутності: `Customer` (клієнт), `Product` (товар), `Order` (замовлення), `OrderLine` (рядок замовлення).
Призначення: оформлення замовлень клієнтів і підрахунок сум.

## Структура solution

```
CrossApp/
  CrossApp.sln
  README.md
  .gitignore
  data/
    sample.csv / sample.json / mixed.csv     # тестові дані імпорту (лаба 3)
  src/
    Core/
      Core.csproj                  # class library, multi-target: net8.0;net10.0
      EnvironmentInfo.cs           # лаби 1-2
      SampleData.cs                # лаба 5: 15 демонстраційних замовлень
      Dto/                         # ФОРМАТ даних (records без правил)
      Import/                      # лаба 3: CSV/JSON-імпортери
      Domain/                      # лаба 4: Order, OrderLine, OrderStatus (інваріанти)
      Abstractions/
        IOrderStore.cs             # лаба 5: контракт сховища
      Storage/
        InMemoryOrderStore.cs      # лаба 5: реалізація в пам'яті
        FileOrderStore.cs          # лаба 5: реалізація у файлі (JSON, кеш, запис після змін)
      Services/
        OrderService.cs            # лаба 5: бізнес-операції, залежить лише від IOrderStore
    Cli/
      Cli.csproj                   # ProjectReference -> Core
      Program.cs                   # composition root (єдине місце з new ...Store)
      LegacyModes.cs               # режими лаб 1-4
```

Залежності: `Cli → Core`; у `Core` сервіс залежить від інтерфейсу `IOrderStore`, а не від класів сховищ.
`Core` не містить `Console.` і не посилається на `Microsoft.Extensions.DependencyInjection`.

## Сховище (лабораторна 5)

| Реалізація | Де зберігає | Як працює |
|---|---|---|
| `InMemoryOrderStore` | пам'ять | дані з `SampleData`, після виходу зникають |
| `FileOrderStore` | `data/catalog.json` поруч із застосунком | кеш у пам'яті, дозавантаження при першому зверненні, запис після кожної зміни |

Файл зберігає DTO (`OrderDto`), а не сутності. Відновлення через `Order.FromDto`, тож перевірки діють і під час читання з файлу.

## Запуск

```
dotnet build
dotnet run --project src/Cli -f net10.0                 # лаба 5: InMemoryOrderStore
dotnet run --project src/Cli -f net10.0 -- --file       # лаба 5: FileOrderStore (накопичує дані між запусками)
dotnet run --project src/Cli -f net10.0 -- --domain     # лаба 4: сценарії інваріантів
dotnet run --project src/Cli -f net10.0 -- --import     # лаба 3: імпорт data/sample.csv
dotnet run --project src/Cli -f net10.0 -- --mixed      # лаба 3: data/mixed.csv
dotnet run --project src/Cli -f net10.0 -- --env        # лаби 1-2: середовище
```

`-f net10.0` потрібен, бо `Cli` збирається під два фреймворки (`net8.0;net10.0`).

Файл `catalog.json` створюється в `src\Cli\bin\Debug\net10.0\data\` (каталог застосунку, `AppContext.BaseDirectory`).

## Інваріанти доменної моделі (лаба 4)

| # | Правило | Виняток | Де перевіряється |
|---|---------|---------|------------------|
| 1 | Номер замовлення і Id клієнта не порожні | `ArgumentException` | `Order.Create` |
| 2 | У рядку: Id товару і назва не порожні | `ArgumentException` | `OrderLine.Create` |
| 3 | Ціна в рядку не від'ємна | `ArgumentOutOfRangeException` | `OrderLine.Create` |
| 4 | Кількість у рядку більша за нуль | `ArgumentOutOfRangeException` | `OrderLine.Create` |
| 5 | Рядки додаються лише до замовлення у статусі Draft | `InvalidOperationException` | `Order.AddLine` |
| 6 | Не можна підтвердити порожнє замовлення | `InvalidOperationException` | `Order.Confirm` |
| 7 | Допустимі лише переходи Draft→Confirmed, Draft→Cancelled, Confirmed→Cancelled | `InvalidOperationException` | `Order.CanMove` |
| 8 | `FromDto` проходить ті самі перевірки і відхиляє невідомий статус | `ArgumentException` / `InvalidOperationException` | `Order.FromDto` |

## Формат файлу data/sample.csv

Роздільник `;`, колонки `id;name;price`, перший рядок — заголовок (необов'язковий),
кодування UTF-8, ціна парситься через `CultureInfo.InvariantCulture` (крапка).

## Публікація

| RID       | Режим               | Розмір publish | Потрібен встановлений runtime |
|-----------|---------------------|-----------------|--------------------------------|
| win-x64   | self-contained      | 76,86 МБ        | ні                              |
| win-x64   | framework-dependent | 0,19 МБ         | так (.NET 10)                   |

## Середовище

.NET SDK 10.0, `<ваша ОС і архітектура>`

## Події (лабораторна 6)

| Подія | Коли піднімається |
|---|---|
| `OrderService.Changed` (`EventHandler<OrderChangedEventArgs>`) | після успішного `CreateOrder`, `AddLine`, `Confirm` |

Підписники: `EventsMode.OnOrderChanged` (через `INotificationSink`: `ConsoleSink`, `FileSink`) і лямбда-лічильник.
Лог-файл: `src\Cli\bin\Debug\net10.0\logs\app.log`.

```
dotnet run --project src/Cli -f net10.0 -- --events
```

Делегати: `Func` — `OrderService.Search(predicate)`; `Action<string>` — `ProductCsvImporter.Load(path, onSkipped)`.

## Звіти LINQ (лабораторна 7)

Усі запити — у `src/Core/Reports/ReportService.cs`, приймають `IEnumerable<Order>`, повертають DTO.

| Команда | Метод | Питання, на яке відповідає |
|---|---|---|
| `report-top` | `TopCustomers` | які клієнти принесли найбільше виручки (без скасованих) |
| `report-big` | `Expensive` | які замовлення дорожчі за 1000 |
| `report-groups` | `ByStatus` | як розподілені замовлення за статусами |
| `report-groups-q` | `ByStatusQuery` | те саме в синтаксисі запитів, з перевіркою збігу |
| `report-sum` | `Totals` | підсумки: кількість, виручка, середній чек, максимум |
| `report-customers` | `CustomerRevenue` | GroupJoin клієнтів із замовленнями |
| `report-deferred` | `DeferredDemo` | демо відкладеного виконання |
| `report-bench` | `ReportBenchmark.Run` | порівняння часу на 100 000 записах |

```
dotnet run --project src/Cli -f net10.0 -- report-top
dotnet run --project src/Cli -f net10.0 -- report-groups
dotnet run --project src/Cli -f net10.0 -- report-sum
```

**Коли виконується запит.** Оператори `Where`, `Select`, `OrderBy`, `GroupBy` лише описують запит. Код виконується під час перебирання (`foreach`) або завершального оператора (`ToList`, `Count`, `Sum`). Тому в `DeferredDemo` два виклики `Count()` дають різні числа: запит перевиконується на поточному стані джерела, а не на тому, що було під час його побудови. Знімок `ToList()` зафіксовано і не змінюється після очищення джерела.

**Власний метод-розширення.** `LinqExtensions.TopBy` (додаткове завдання 2) використовується в `TopCustomers`.

## Асинхронність, скасування, тести (лабораторна 8)

Доменні винятки: `DomainException` (порушення бізнес-правила, наприклад «замовлення вже підтверджено»).
`ArgumentException` — некоректний аргумент. `OperationCanceledException` — скасування, окремо від помилок.

Асинхронний імпорт замовлень:
```
dotnet run --project src/Cli -f net10.0 -- --import-async                       # data/orders.json: 6 замовлень
dotnet run --project src/Cli -f net10.0 -- --import-async data/orders-broken.json  # Дані відхилено: Запис 2 ...
dotnet run --project src/Cli -f net10.0 -- --import-async --timeout 0           # Імпорт скасовано.
```
Ctrl+C під час імпорту також дає «Імпорт скасовано.». Файли `catalog.json` і логи лежать у `bin\Debug\net10.0\`.

Тести (xUnit, без диска й без `Cli`):
```
dotnet test
```
Тести: `tests/Core.Tests/`. Сховище в тестах — `InMemoryOrderStore`; один тест працює з тимчасовим файлом і видаляє його у `finally`.

## HTTP API (лабораторна 10)

Проєкт `src/Api` (Minimal API) використовує той самий `Core`, що й `Cli`. Порт зафіксовано: **http://localhost:5080** (`Properties/launchSettings.json`).

Запуск:
```
dotnet run --project src/Api -f net10.0 --urls http://localhost:5080
```
Документація (лише Development):
- OpenAPI: http://localhost:5080/openapi/v1.json
- Scalar UI: http://localhost:5080/scalar/v1

| Метод | Шлях | Тіло | Коди відповідей |
|---|---|---|---|
| GET | `/api/orders?page=1&pageSize=20` | — | 200, 400 (некоректна пагінація) |
| GET | `/api/orders/{id}` | — | 200, 404 |
| POST | `/api/orders` | `SaveOrderRequest` | 201 (Location), 400 (поля) |
| PUT | `/api/orders/{id}` | `SaveOrderRequest` | 200, 400, 404, 409 (замовлення підтверджене) |
| DELETE | `/api/orders/{id}` | — | 204, 404 |
| GET | `/health` | — | 200 |

Приклади curl (Windows: використовуйте `curl.exe`):
```
curl -i -X POST http://localhost:5080/api/orders -H "Content-Type: application/json" -d "{\"customerId\":\"CU-100\",\"lines\":[{\"productId\":\"P-001\",\"name\":\"Цемент\",\"price\":185.5,\"quantity\":4}]}"
curl -i http://localhost:5080/api/orders/ORD-XXXXXXXX
curl -i -X DELETE http://localhost:5080/api/orders/ORD-XXXXXXXX
curl -i -X POST http://localhost:5080/api/orders -H "Content-Type: application/json" -d "{\"customerId\":\"\",\"lines\":[]}"
```
Повний цикл ручно — `src/Api/Api.http` (розширення REST Client у VS Code або Rider).

Тести: `dotnet test tests/Api.Tests` (інтеграційні, через WebApplicationFactory).

## Постійне сховище: EF Core + SQLite (лабораторна 11)

Проєкти: `Core` (без EF Core) ← `Infrastructure` (EF Core, SQLite, `EfOrderStore`) ← `Api` (реєстрація в DI).

Рядок підключення: `ConnectionStrings:AppDb` у `src/Api/appsettings.json` (`Data Source=data/app.db`).
Файл бази відносно `src/Api`: `src\Api\data\app.db`. Файл у `.gitignore`, міграції — у Git (`src/Infrastructure/Migrations`).

Команди міграцій (з кореня `CrossApp`):
```
dotnet tool install --global dotnet-ef --version "10.*"    # або: dotnet tool update --global dotnet-ef --version "10.*"
dotnet ef --version
dotnet ef migrations add InitialCreate --project src/Infrastructure --startup-project src/Api
dotnet ef database update --project src/Infrastructure --startup-project src/Api
dotnet ef migrations list --project src/Infrastructure --startup-project src/Api
```
Перегляд таблиць: `sqlite3 src/Api/data/app.db ".tables"` (або DB Browser for SQLite).

Скинути БД: видалити `src\Api\data\app.db` і виконати `dotnet ef database update ...` знову.
У Development при старті API застосовує міграції і заповнює порожню БД демонстраційними замовленнями.

## Blazor-клієнт Web (лабораторна 12)

Проєкти: `Web` (Blazor Web App, InteractiveServer) і `Contracts` (спільні DTO). `Web` НЕ посилається на `Infrastructure` і не містить рядка підключення до БД.
Потрібні два процеси:

```
dotnet run --project src/Api -f net10.0 --urls http://localhost:5080    # Термінал 1: Api
dotnet run --project src/Web -f net10.0 --urls http://localhost:5090    # Термінал 2: Web
```
- Список: http://localhost:5090/orders
- Нове замовлення: http://localhost:5090/orders/new
- Api/Scalar: http://localhost:5080/scalar/v1

Ключі конфігурації:
| Ключ | Проєкт | Значення | Призначення |
|---|---|---|---|
| `Api:BaseUrl` | Web (`appsettings.json`) | `http://localhost:5080` | базова адреса Api |
| `Cors:WebOrigin` | Api (`appsettings.json`) | `http://localhost:5090` | origin для CORS (для WebAssembly) |

Пошук і сортування виконує Api: `GET /api/orders?search=...&sort=id|total&desc=true|false`.

## Архітектура (лабораторна 13)

Напрямок залежностей — лише всередину до `Core`:

```
Core            ← нічого з наших проєктів не використовує (без EF Core, ASP.NET, Blazor)
Infrastructure  → Core            (EF Core, SQLite, EfOrderStore, міграції, AddAppDb)
Contracts       ← нічого          (спільні DTO контракту HTTP)
Api             → Core, Infrastructure, Contracts
Cli             → Core, Infrastructure (імпорт у БД)
Web             → Contracts       (лише HTTP-контракт Api, без Infrastructure і Core)
Core.Tests      → Core
Api.Tests       → Api
Infrastructure.Tests → Infrastructure
```

Перевірка фактичних посилань:
```
dotnet list src/Core/Core.csproj reference
dotnet list src/Core/Core.csproj package
dotnet list src/Web/Web.csproj reference
```
У `Core` немає пакетів `Microsoft.EntityFrameworkCore*`, `Microsoft.AspNetCore*`, `Scalar.AspNetCore`. Це також перевіряє тест `ArchitectureTests` у `Core.Tests`.

Інверсія залежностей: `IOrderStore` і `IOrderStoreAsync` оголошено в `Core/Abstractions`, реалізації (`EfOrderStore`, `EfOrderStoreAsync`) — в `Infrastructure`. Склеює їх `AddAppDb` (`Infrastructure/PersistenceServiceExtensions.cs`) у точці входу `Api`.

Формат помилок (ProblemDetails, RFC 9457): 400 — з полем `errors`, 404 — з `detail`, 409 — з `detail` від доменного винятку. Стиль JSON — camelCase.

Стиль коду: `.editorconfig` у корені, спільні налаштування збірки в `Directory.Build.props`.
Форматування і перевірка: `dotnet format --verify-no-changes` (код повернення не 0 — є порушення; виправити: `dotnet format`).
