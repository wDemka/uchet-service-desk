-- schema.sql — структура базы данных SQLite (создаётся автоматически через EF Core).
-- Таблицы и индексы соответствуют модели Uchet.Api.Models.

CREATE TABLE Devices (
    Id          INTEGER NOT NULL CONSTRAINT PK_Devices PRIMARY KEY AUTOINCREMENT,
    Inv         TEXT    NOT NULL,   -- инвентарный номер, уникален
    Type        TEXT    NOT NULL,   -- Принтер / МФУ / Системный блок / Монитор / Сетевое оборудование
    Model       TEXT    NOT NULL,
    Place       TEXT    NOT NULL,   -- кабинет, отдел
    Ip          TEXT    NOT NULL,   -- IPv4 или пустая строка
    Status      TEXT    NOT NULL,   -- В работе / В ремонте / Списано
    LastService TEXT    NOT NULL    -- дата последнего обслуживания, YYYY-MM-DD
);
CREATE UNIQUE INDEX IX_Devices_Inv ON Devices (Inv);

CREATE TABLE Requests (
    Id       INTEGER NOT NULL CONSTRAINT PK_Requests PRIMARY KEY AUTOINCREMENT,
    Number   TEXT    NOT NULL,      -- З-0001, З-0002, ...
    Date     TEXT    NOT NULL,      -- дата регистрации
    Inv      TEXT    NOT NULL,      -- инвентарный номер устройства
    Kind     TEXT    NOT NULL,      -- Неисправность / Обслуживание / Установка ПО
    Priority TEXT    NOT NULL,      -- Низкий / Средний / Высокий
    Text     TEXT    NOT NULL,      -- описание проблемы, не менее 5 символов
    Author   TEXT    NOT NULL,
    Status   TEXT    NOT NULL,      -- Новая / В работе / Выполнена
    Closed   TEXT    NOT NULL       -- дата закрытия
);
CREATE UNIQUE INDEX IX_Requests_Number ON Requests (Number);

CREATE TABLE Users (
    Id           INTEGER NOT NULL CONSTRAINT PK_Users PRIMARY KEY AUTOINCREMENT,
    Login        TEXT    NOT NULL,  -- учётная запись оператора
    PasswordHash TEXT    NOT NULL   -- хеш пароля BCrypt
);
CREATE UNIQUE INDEX IX_Users_Login ON Users (Login);