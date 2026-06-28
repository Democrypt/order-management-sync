# Order Management — Document Sync Service

Сервис синхронизации финансовых документов между внутренней системой управления заказами и внешним источником документов.

**Стек:** .NET 8 · EF Core · SQLite · xUnit · Clean Architecture · React (Vite)

---

## 1. Как запустить проект

### Требования

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8)
- [Node.js 18+](https://nodejs.org/) (для фронтенда)

### Backend (API)

```bash
cd src/OrderManagement.Api
dotnet run
```

API поднимается на `http://localhost:5125`.

При первом запуске автоматически:
- создаётся SQLite база данных `order-management.db`;
- применяются EF Core миграции;
- добавляются три тестовых заказа: `ORD-001`, `ORD-002`, `ORD-003`.

Swagger UI доступен по адресу: `http://localhost:5125/swagger`

### Frontend (React)

```bash
cd frontend
npm install
npm run dev
```

Фронтенд запускается на `http://localhost:5173` и проксирует все запросы `/api/*` на backend.

---

## 2. Как запустить тесты

```bash
dotnet test
```

Запускается из корня репозитория. Все 7 тестов работают на SQLite in-memory базе — внешних зависимостей не требуется.

Покрытые сценарии:

| # | Сценарий |
|---|----------|
| 1 | Повторный синк с теми же данными не создаёт дубли |
| 2 | Новый документ из внешнего источника создаётся в базе |
| 3 | Изменение статуса во внешней системе обновляет документ |
| 4 | Документ с несуществующим заказом пропускается |
| 5 | Ошибка внешнего источника создаёт SyncLog со статусом Failed |
| 6 | Успешный синк вызывает IGoogleSheetLogger |
| 7 | Ошибка Google Sheets не откатывает сохранённые документы |

---

## 3. База данных

Используется **SQLite**. Файл базы `order-management.db` создаётся в директории `src/OrderManagement.Api/` при первом запуске.

Выбор обоснован удобством проверки: не требует установки сервера, база — один файл, можно открыть любым SQLite-клиентом (например, DB Browser for SQLite).

Миграции применяются автоматически при старте через `db.Database.MigrateAsync()` в `DbSeeder`.

Для production следует заменить на **PostgreSQL** — изменение только строки подключения и пакета провайдера в `Program.cs`.

### Структура таблиц

```
Orders               — заказы (справочник)
ExternalDocuments    — синхронизированные финансовые документы
SyncLogs             — история запусков синхронизации
```

---

## 4. Как устроена синхронизация

Синхронизация запускается вызовом `POST /api/sync/documents`.

**Полный алгоритм:**

```
1. Запомнить время начала синка.
2. Вызвать внешний источник (вне транзакции БД).
   └─ Если недоступен → записать SyncLog(Failed), вернуть ошибку.
3. Открыть транзакцию БД.
4. Одним запросом загрузить все ExternalDocument по ExternalId из входящего списка.
5. Одним запросом загрузить все Order по OrderNumber из входящего списка.
6. Для каждого входящего документа:
   ├─ Невалидный (пустые поля) → skipped++, hasPartialFailure = true
   ├─ Неизвестный OrderNumber  → skipped++
   ├─ Неизвестный DocumentType или Status → skipped++, hasPartialFailure = true
   ├─ ExternalId существует, данные изменились → update, updated++
   ├─ ExternalId существует, данные не изменились → skipped++
   └─ ExternalId новый → создать документ, created++
7. Создать SyncLog с итоговыми счётчиками.
8. SaveChanges + Commit транзакции.
9. Отправить SyncLog в Google Sheets (вне транзакции).
   └─ Если ошибка → записать GoogleSheetStatus = "Failed", документы не откатывать.
10. Обновить SyncLog.GoogleSheetStatus, SaveChanges.
11. Вернуть результат.
```

**Почему внешний вызов вне транзакции?**
Транзакция держит блокировки на таблицы. Если вызов внешнего API занял 10 секунд, база была бы заблокирована всё это время. Вынося вызов до открытия транзакции, мы держим её открытой минимально необходимое время.

**Защита от параллельных запусков:**
```csharp
private static readonly SemaphoreSlim SyncLock = new(1, 1);
```
Статический `SemaphoreSlim` гарантирует, что в рамках одного процесса только один синк выполняется одновременно.

### Пример ответа

```json
{
  "status": "Success",
  "documentsReceived": 6,
  "documentsCreated": 5,
  "documentsUpdated": 0,
  "documentsSkipped": 1,
  "googleSheetStatus": "Sent"
}
```

Возможные значения `status`: `Success`, `PartialSuccess`, `Failed`.  
`PartialSuccess` — хотя бы один документ был пропущен из-за невалидных данных.

---

## 5. Как решена проблема дублей

Защита реализована на **двух уровнях**:

**Уровень приложения:**
Перед обработкой одним запросом загружаем все существующие документы по `ExternalId`:
```csharp
var existingDocuments = await _db.ExternalDocuments
    .Where(x => externalIds.Contains(x.ExternalId))
    .ToDictionaryAsync(x => x.ExternalId, cancellationToken);
```
Если `ExternalId` уже есть в словаре — создание не происходит, выполняется проверка на обновление.

**Уровень базы данных:**
```sql
-- уникальный индекс, созданный через EF Core
CREATE UNIQUE INDEX IX_ExternalDocuments_ExternalId ON ExternalDocuments (ExternalId);
```
Даже если два параллельных запроса одновременно пройдут проверку в коде — база данных отклонит вторую вставку с ошибкой нарушения уникального индекса.

Дополнительно на таблице стоят CHECK-ограничения на допустимые значения `Status` и `DocumentType`.

---

## 6. Как реализован Google Sheets interface

Интерфейс описан в Application слое:
```csharp
public interface IGoogleSheetLogger
{
    Task SendSyncLogAsync(SyncLogDto syncLog, CancellationToken cancellationToken);
}
```

В текущей реализации используется **mock** (`MockGoogleSheetLogger`), который записывает результат каждого синка в файл `google-sheet-log.jsonl` в формате JSON Lines (одна строка — один запуск):

```json
{"id":"8f5d1cc9-...","startedAt":"2026-06-25T10:00:00Z","status":"Success","documentsCreated":3,...}
{"id":"afc7e220-...","startedAt":"2026-06-25T11:00:00Z","status":"Failed","errorMessage":"..."}
```

Файл создаётся автоматически, его можно проверить после запуска синка.

**Как заменить mock на реальную интеграцию:**

Вариант 1 — Google Sheets API (Service Account):
1. Создать Service Account в Google Cloud Console.
2. Дать ему доступ к нужной таблице.
3. Реализовать `IGoogleSheetLogger` через `Google.Apis.Sheets.v4`.
4. Зарегистрировать в `Program.cs` вместо `MockGoogleSheetLogger`.
5. Хранить ключи в переменных среды или секретах (не в репозитории).

Вариант 2 — Google Apps Script Web App:
1. Опубликовать Apps Script как Web App с доступом `Anyone`.
2. Реализовать `IGoogleSheetLogger` через `HttpClient` (POST JSON на endpoint скрипта).

**Важно:** ключи сервисного аккаунта, токены и URL endpoint'а не коммитить в репозиторий.

---

## 7. Документы по несуществующим заказам

Документы, в которых `OrderNumber` не совпадает ни с одним заказом в базе, **пропускаются**.

Поведение:
- документ не создаётся;
- заказ не создаётся автоматически;
- счётчик `DocumentsSkipped` увеличивается;
- в лог пишется предупреждение: `Skipping document ExternalId=...: unknown OrderNumber=...`
- статус синка остаётся `Success` (неизвестный заказ — не техническая ошибка).

**Почему не создаём заказ автоматически?**  
Создание «пустого» заказа ради документа привело бы к мусорным данным в базе. Финансовый документ без реального заказа — это нарушение целостности данных. Правильное решение: заказ должен появиться через штатный процесс, после чего следующий синк подхватит документ.

---

## 8. Текущие ограничения

- **Нет аутентификации.** Все endpoints открыты без авторизации.
- **Нет пагинации.** `GET /api/sync/logs` возвращает последние 50 записей, документы — без ограничений.
- **Внешний источник — JSON-файл.** Нет реального HTTP-клиента к внешнему API.
- **Google Sheets — mock.** Реальная интеграция не реализована.
- **Нет retry-политики.** Один сбой сети при вызове внешнего источника — сразу `Failed`.
- **Нет health checks.** Невозможно проверить состояние сервиса через `/health`.
- **Блокировка на уровне процесса.** `SemaphoreSlim` не работает при горизонтальном масштабировании (несколько экземпляров приложения).
- **Нет детализации ошибок по документам.** В `SyncLog` хранится только общий счётчик пропущенных, а не список конкретных `ExternalId` с причинами.
- **Нет фоновой синхронизации.** Синк запускается только вручную через API.

---

## 9. Улучшения перед production-релизом

**Надёжность:**
- Retry-политика (Polly) для вызовов внешнего источника и Google Sheets.
- Outbox pattern для гарантированной доставки логов в Google Sheets — даже если сервис упал сразу после коммита.
- Фоновый планировщик (Hangfire / Quartz.NET) для периодического запуска синка по расписанию.
- Distributed lock (Redis / advisory lock в PostgreSQL) для безопасного запуска в нескольких экземплярах.

**Безопасность:**
- Аутентификация и авторизация (API Key или OAuth2 / JWT).
- Хранение секретов через переменные окружения или Vault, не в конфигурационных файлах.

**Масштабируемость и наблюдаемость:**
- Замена SQLite на PostgreSQL для production.
- Health checks: `/health/live` и `/health/ready`.
- Метрики (Prometheus/OpenTelemetry): количество синков, latency, счётчики Created/Updated/Skipped.
- Distributed tracing (OpenTelemetry + Jaeger/Tempo).
- Docker Compose с PostgreSQL и сервисом для локальной разработки.

**Качество данных:**
- Хранение детальных ошибок по каждому пропущенному документу (таблица `SyncLogDetails`).
- Пагинация и фильтрация для `GET /api/sync/logs` и `GET /api/orders/{orderNumber}/documents`.
- Валидация входящих данных с детальными сообщениями об ошибках.

**Тестирование:**
- Интеграционные тесты через `WebApplicationFactory` с реальной базой.
- Contract-тесты для `IExternalDocumentsClient` при переходе на реальный HTTP-клиент.
- Нагрузочное тестирование сценария одновременных синков.

---

## API Endpoints

| Метод | Путь | Описание |
|-------|------|----------|
| `POST` | `/api/sync/documents` | Запустить синхронизацию |
| `GET` | `/api/orders` | Получить список всех заказов |
| `GET` | `/api/orders/{orderNumber}/documents` | Получить документы заказа |
| `GET` | `/api/sync/logs` | Получить последние 50 логов синка |
| `POST` | `/api/sync/logs/latest/send-to-google` | Повторно отправить последний лог в Google Sheets |

Полная документация доступна через Swagger UI: `http://localhost:5125/swagger`
