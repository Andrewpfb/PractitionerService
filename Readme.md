# PractitionerService

Backend-сервис для управления справочником врачей. Реализован на ASP.NET Core. Поддерживает FHIR API, импорт данных через Kafka, кэширование в Redis и поиск в PostgreSQL.

## Стек и инфраструктура

* ASP.NET Core Web API (.NET 11)
* PostgreSQL (`postgres:18-alpine`)
* Apache Kafka (`apache/kafka-native:4.4.0`, режим `broker,controller`)
* Redis (`redis:8-alpine`)
* Swagger / OpenAPI
* Docker / Docker Compose

## Архитектурные решения и выбор стека

* **Apache Kafka (`apache/kafka-native:4.4.0`, KRaft):** выбрана для асинхронного импорта как событийный брокер с буферизацией нагрузки и возможностью повторного чтения по offset. Режим KRaft (`broker,controller`) позволяет обойтись 
    без отдельного ZooKeeper а `native`-сборка быстрее стартует и требует меньше ресурсов в Docker Compose. Битые сообщения изолируются в DLQ (`practitioners-import-dlq`), а дубликаты отсекаются по `SourceEventId`.
* **PostgreSQL (`postgres:18-alpine`):** используется как основное хранилище с поддержкой оптимистичной блокировки (`Version` / `ETag`), уникальных ограничений для идемпотентности и встроенного полнотекстового поиска (`tsvector`) 
    без поднятия отдельного поискового движка.
* **Redis (`redis:8-alpine`):** подключён как кэш для снижения нагрузки на БД при повторных `GET`-запросах по идентификатору с инвалидацией при обновлении и удалении записи.
* **Alpine-образы:** выбраны для уменьшения размера образов и ускорения развёртывания тестового окружения.


## Запуск проекта

### Через Docker Compose

1. Запустите контейнеры из корня репозитория:
   ```bash
   docker compose up --build
   ```
2. Сервисы поднимутся со следующими настройками по умолчанию:
   * API: `http://localhost:5000` (внутри контейнера порт `8080`, `ASPNETCORE_ENVIRONMENT=Production`)
   * PostgreSQL: `localhost:5432`, база `practitioner_database`, пользователь `user_admin`, пароль `secret_password`
   * Kafka: `localhost:9092` (внутри сети Docker — `practitioner-kafka:29092`), топики `practitioners-import` и `practitioners-import-dlq`, группа `practitioner-service-group`
   * Redis: `localhost:6379`

При запуске приложения автоматически выполняются миграции EF Core и наполнение базы тестовыми данными (`DbSeeder.SeedAsync`).

### Локальный запуск

1. Поднимите зависимости (PostgreSQL, Kafka, Redis).
2. Проверьте строки подключения и настройки в `PractitionerService.Api/appsettings.json`.
3. Запустите проект:
   ```bash
   dotnet run --project PractitionerService.Api
   ```

## Swagger

Swagger UI доступен по адресу `/swagger` после запуска приложения (при запуске через Docker Compose — `http://localhost:5000/swagger`).

## Работа Consumer и публикация событий в Kafka

Consumer (`KafkaPractitionerConsumer`) зарегистрирован как `BackgroundService` внутри приложения, подписывается на настроенный топик (`Kafka:Topic`, в Docker Compose — `practitioners-import`) с `GroupId` (`practitioner-service-group`) и обрабатывает входящие сообщения из Kafka. Невалидные сообщения направляются в DLQ-топик (`practitioners-import-dlq`).

Для тестовой отправки события импорта в Kafka предусмотрен контроллер `KafkaTestController` (`POST /api/kafka`).

## Примеры запросов к API

### Создание врача (`POST /fhir/Practitioner`)

```http
POST http://localhost:5000/fhir/Practitioner
Content-Type: application/json
Idempotency-Key: 11111111-1111-1111-1111-111111111111

{
  "firstName": "Иван",
  "lastName": "Иванов",
  "phone": "+375291234567",
  "speciality": "Терапевт",
  "placeOfWork": "Городская больница №1",
  "email": "ivan.ivanov@example.com",
  "isActive": true
}
```

### Получение врача по идентификатору (`GET /fhir/Practitioner/{id}`)

```http
GET http://localhost:5000/fhir/Practitioner/{id}
Accept: application/fhir+json
```

### Поиск врачей (`GET /fhir/Practitioner`)

```http
GET http://localhost:5000/fhir/Practitioner?name=Иванов&speciality=Терапевт&placeOfWork=Больница&isActive=true&page=1&pageSize=10
Accept: application/fhir+json
```

### Обновление врача (`PUT /fhir/Practitioner/{id}`)

```http
PUT http://localhost:5000/fhir/Practitioner/{id}
Content-Type: application/json
If-Match: W/"1"

{
  "firstName": "Иван",
  "lastName": "Иванов",
  "phone": "+375291234567",
  "speciality": "Кардиолог",
  "placeOfWork": "Городская больница №1",
  "email": "ivan.ivanov@example.com",
  "isActive": true
}
```

### Удаление врача (`DELETE /fhir/Practitioner/{id}`)

```http
DELETE http://localhost:5000/fhir/Practitioner/{id}
```

### Тестовая публикация события в Kafka (`POST /api/kafka`)

```http
POST http://localhost:5000/api/kafka
Content-Type: application/json

{
  "sourceEventId": "evt-1001",
  "firstName": "Анна",
  "lastName": "Смирнова",
  "phone": "+375297654321",
  "speciality": "Хирург",
  "placeOfWork": "Медицинский центр \"Рассвет\"",
  "email": "anna.smirnova@example.com",
  "isActive": true
}
```