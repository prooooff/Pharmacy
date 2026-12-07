# Pharmacy

Навчальний REST API для ведення каталогу лікарських засобів, категорій і фотографій. API працює на ASP.NET Core .NET 10 і зберігає дані в PostgreSQL через EF Core.

## Модель даних

| Роль у ТЗ | Модель | Зберігання |
| --- | --- | --- |
| Main | `Medicine`, лікарський засіб | `medicines`: UUID, унікальна назва, опис, час створення й час останнього оновлення |
| Group | `Category`, категорія | `categories`: UUID, унікальна назва й час створення |
| Link | `MedicineCategory` | `medicine_categories`: складений ключ `(medicine_id, category_id)` |
| Attachment | `Attachment`, фотографія засобу | `attachments`: UUID, початкова назва файлу, UUID лікарського засобу |
| Attributes | `MedicineAttributes` | `medicines.attributes` типу `jsonb`. Форма випуску, дозування та виробник можуть дорівнювати `null` |

Час записується в UTC. Видалення лікарського засобу каскадно видаляє зв’язки й записи фотографій. Категорію зі зв’язками захищає обмеження зовнішнього ключа.

## Локальний запуск

Потрібні .NET 10 SDK, Docker із Linux-контейнерами та Docker Compose. Виконайте з кореня репозиторію у PowerShell:

```powershell
docker compose up -d --wait
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet run --project src/Api --urls http://localhost:5080
```

У Bash встановіть середовище командою `export ASPNETCORE_ENVIRONMENT=Development` перед запуском `dotnet run`.

На старті застосунок автоматично застосовує міграції. Після запуску відкрийте [Swagger UI](http://localhost:5080/swagger) або [документ OpenAPI](http://localhost:5080/swagger/v1/swagger.json).

Локальні налаштування в `src/Api/appsettings.json` відповідають `compose.yaml`. Підключення змінюється через `ConnectionStrings__Pharmacy`, дозволені CORS-джерела через `Api__AllowedOrigins__0`, а каталог завантажень через `FileStorage__RootPath`. Фотографії зберігаються за відносним шляхом `{medicineId}/{attachmentId}{extension}` у каталозі `src/Api/App_Data/images` за замовчуванням. Сповіщення про створення лікарського засобу записується в журнал застосунку.

## Маршрути

| Метод і шлях | Дія | Успішний статус |
| --- | --- | --- |
| `POST /categories` | Створити категорію з полем `name` | 201 |
| `GET /categories/{id}` | Отримати категорію | 200 |
| `GET /medicines` | Отримати список лікарських засобів із категоріями | 200 |
| `POST /medicines` | Створити засіб | 201 |
| `PUT /medicines` | Оновити засіб за `id` у тілі та замінити його набір категорій у транзакції | 200 |
| `DELETE /medicines/{id}` | Видалити засіб | 204 |
| `POST /medicines/{id}/images` | Завантажити файл до 10 МіБ у полі `file` форми `multipart/form-data` | 201 |

Після створення категорії передайте її `id` у `categoryIds` для створення лікарського засобу. Атрибути можна опустити.

```json
{
  "title": "Парацетамол",
  "description": "Таблетки для симптоматичного полегшення болю",
  "categoryIds": ["11111111-1111-1111-1111-111111111111"],
  "attributes": {
    "releaseForm": "Таблетки",
    "dosage": "500 мг",
    "manufacturer": null
  }
}
```

Некоректні дані повертають 400 з `ValidationProblemDetails`, відсутні сутності повертають 404, а зайнята назва повертає 409. Якщо бракує категорій, відповідь 404 містить масив `missingCategoryIds`.

## Збірка і тести

```sh
dotnet build
dotnet test
```

`dotnet test` запускає власні PostgreSQL-контейнери через Testcontainers. Для тестів залиште Docker запущеним. Окремий запуск PostgreSQL через Compose не потрібен.

Щоб перевірити, чи модель відповідає закоміченим міграціям:

```sh
dotnet tool restore
dotnet ef migrations has-pending-model-changes --project src/Infrastructure --startup-project src/Api
```
