# Учёт оргтехники и заявок Service Desk

<p align="center">
  <img src="скриншоты/ris3_devices.png" alt="Интерфейс программы" width="100%">
</p>

<p align="center">
  <img src="https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white" alt=".NET 10">
  <img src="https://img.shields.io/badge/C%23-239120?logo=csharp&logoColor=white" alt="C#">
  <img src="https://img.shields.io/badge/Blazor-WebAssembly-512BD4?logo=blazor&logoColor=white" alt="Blazor WebAssembly">
  <img src="https://img.shields.io/badge/SQLite-003B57?logo=sqlite&logoColor=white" alt="SQLite">
  <img src="https://img.shields.io/badge/xUnit-25%20tests-success" alt="25 тестов xUnit">
  <img src="https://img.shields.io/badge/Playwright-13%20tests-success" alt="13 тестов Playwright">
</p>

Клиент-серверная программа для отдела ЛВС АО «Уфанет»: учёт принтеров, МФУ,
мониторов и сетевого оборудования, регистрация заявок Service Desk, контроль их
выполнения и выгрузка данных в CSV.

Разработана в рамках производственной практики ПП.04.01 по модулю ПМ.04
«Сопровождение и обслуживание программного обеспечения компьютерных систем».

## Возможности

- **Устройства:** инвентарный номер, тип, модель, размещение, IP-адрес,
  состояние и дата последнего обслуживания.
- **Заявки:** автоматическая нумерация `З-0001`, `З-0002`, …; вид, приоритет,
  автор и описание проблемы.
- **Жизненный цикл:** `Новая → В работе → Выполнена`; неисправность переводит
  устройство в `В ремонте`, закрытие заявки возвращает его в `В работе` и
  записывает дату ТО.
- **Поиск и фильтры:** по номеру, модели, кабинету, IP-адресу, типу, состоянию,
  статусу и приоритету.
- **Статистика:** устройства по состояниям, открытые и выполненные заявки,
  доля выполненных и количество высокоприоритетных обращений.
- **CSV:** выгрузка устройств и заявок с корректным экранированием и UTF-8 BOM.
- **Безопасность:** вход оператора по JWT-токену, пароли хранятся как хеши BCrypt.
- **Сохранение:** база SQLite на сервере, данные не теряются между запусками.

## Стек

| Компонент | Технология |
|---|---|
| Язык | C# / .NET 10 |
| Сервер | ASP.NET Core Web API, REST, JSON |
| ORM | Entity Framework Core |
| База данных | SQLite (`uchet.db`) |
| Клиент | Blazor WebAssembly, C#-компоненты в браузере |
| Аутентификация | JWT Bearer, BCrypt |
| Тесты логики | xUnit (25 проверок) |
| Тесты интерфейса | Python + Playwright / Chromium (13 проверок) |

## Архитектура

<p align="center">
  <img src="design/modulnaya_shema.png" alt="Модульная схема программы" width="100%">
</p>

Клиент обращается к серверу только по REST и JWT-токену. Вся работа с базой и
бизнес-правила находятся на сервере, поэтому логику можно тестировать без браузера.

```text
Browser / Blazor WASM
        │  REST + JSON + JWT
        ▼
ASP.NET Core Web API
Controllers → Services → EF Core → SQLite
```

## Быстрый старт

Нужен [.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0).

```bash
git clone https://github.com/wDemka/uchet-service-desk.git
cd uchet-service-desk

dotnet build Uchet.sln
dotnet run --project api/Uchet.Api
```

Во втором терминале:

```bash
dotnet run --project client/Uchet.Client
```

Откройте <http://localhost:5081>.

| Логин | Пароль |
|---|---|
| `operator` | `Ufanet2026` |

> Демонстрационные учётные данные предназначены для локального запуска. Перед
> публичным развёртыванием измените пароль и ключ подписи JWT.

## Тестирование

Логику проверяют 25 тестов xUnit, для каждого создаётся отдельная база SQLite в памяти:

```bash
dotnet test tests/Uchet.Tests
```

Интерфейс покрывают 13 тестов Playwright: скрипт сам собирает решение, поднимает сервер и
клиент, проверяет формы, фильтры, статусы, CSV и сохранение данных:

```bash
pip install playwright
python -m playwright install chromium
python tests/ui_test.py
```

Обновление снимков для отчёта:

```bash
python tests/make_shots.py
```

## Структура

```text
uchet-service-desk/
├── api/
│   └── Uchet.Api/
│       ├── Controllers/       REST-эндпоинты
│       ├── Services/          бизнес-логика, JWT, BCrypt, демо-данные
│       ├── Data/              EF Core DbContext
│       ├── Models.cs          сущности и DTO
│       └── Program.cs         конфигурация приложения
├── client/
│   └── Uchet.Client/
│       ├── Pages/             вход, устройства, заявки, статистика
│       ├── Layout/            навигация и шаблон интерфейса
│       ├── Services/          HTTP-клиент и хранение токена
│       └── wwwroot/           стили и Bootstrap Blazor
├── db/schema.sql              схема таблиц SQLite
├── design/                    модульная схема
├── tests/
│   ├── Uchet.Tests/           тесты логики (xUnit)
│   ├── ui_test.py             тесты интерфейса (Playwright)
│   └── make_shots.py          создание скриншотов
├── скриншоты/                 изображения интерфейса
└── Uchet.sln
```

## REST API

| Метод | Маршрут | Назначение |
|---|---|---|
| `POST` | `/api/auth/login` | получение JWT-токена |
| `GET` | `/api/devices` | список устройств с поиском и фильтрами |
| `POST` | `/api/devices` | добавление устройства |
| `DELETE` | `/api/devices/{inv}` | удаление устройства |
| `GET` | `/api/devices/csv` | экспорт устройств |
| `GET` | `/api/requests` | список заявок с поиском и фильтрами |
| `POST` | `/api/requests` | создание заявки |
| `POST` | `/api/requests/{number}/advance` | следующий статус заявки |
| `GET` | `/api/requests/csv` | экспорт заявок |
| `GET` | `/api/stats` | показатели статистики |
| `POST` | `/api/admin/demo` | загрузка демонстрационных данных |
| `POST` | `/api/admin/reset` | очистка устройств и заявок |

## Документация практики

Отчёты, дневник, аттестационный лист и задание находятся в репозитории
[pm](https://github.com/wDemka/pm).

## Автор

[wDemka](https://github.com/wDemka) · Уфимский колледж статистики, информатики и
вычислительной техники · 2026
