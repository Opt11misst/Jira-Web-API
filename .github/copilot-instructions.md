# Інструкції для GitHub Copilot

## Проєкт
- ASP.NET Core Web API (.NET 10) для бронювання аудиторій. Рішення: `Code/JiraWebApi.slnx`.
- `Code/Api`: контролери (`Controllers/`), моделі (`Models/`), `AppDbContext` (EF Core + PostgreSQL / Npgsql).
- `Code/Tests`: xUnit-тести. Контролер створюється так: `new XController(TestDb.Create())` (EF Core InMemory, окрема база на кожен тест).
- Запуск через Docker Compose (`Code/docker-compose.yaml`): api + postgres + pgadmin.

## Правила роботи
- Розробка за TDD: спочатку тест у `Code/Tests`, потім реалізація. Кожна нова поведінка має бути покрита тестом.
- Перед комітом: `dotnet build Code/JiraWebApi.slnx` і `dotnet test Code/JiraWebApi.slnx` мають проходити.
- Не змінювати `Dockerfile`, `docker-compose.yaml` і `.github/workflows/` без прямої вимоги в задачі.
- Не комітити `.env` та будь-які паролі / токени.

## Jira та Git
- Задачі в Jira мають ключ вигляду `TT-123` (проєкт TT).
- Гілка: `feature/TT-123-short-description`.
- Повідомлення коміту і назва PR починаються з ключа: `TT-123: ...`.
- В описі PR: посилання на задачу `https://team02ta42.atlassian.net/browse/TT-123`, що зроблено, як перевірено, які критерії приймання виконані.

## Code review
- Перевіряти: відповідність критеріям приймання з Jira, наявність тестів, async/await з EF Core, коректні HTTP-статуси, відсутність секретів у коді.
- Коментарі писати українською.
