/* ServiceTests.cs — автоматические тесты логики программы (xUnit + SQLite в памяти).
   Запуск: dotnet test tests/Uchet.Tests */
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Uchet.Api.Data;
using Uchet.Api.Models;
using Uchet.Api.Services;
using Xunit;

namespace Uchet.Tests;

public class ServiceTests : IDisposable
{
    private readonly SqliteConnection _conn;
    private readonly AppDbContext _db;
    private readonly DeviceService _devices;
    private readonly RequestService _requests;
    private readonly StatsService _stats;

    public ServiceTests()
    {
        _conn = new SqliteConnection("DataSource=:memory:");
        _conn.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_conn).Options;
        _db = new AppDbContext(options);
        _db.Database.EnsureCreated();
        _devices = new DeviceService(_db);
        _requests = new RequestService(_db);
        _stats = new StatsService(_db);
    }

    public void Dispose()
    {
        _db.Dispose();
        _conn.Dispose();
    }

    private static DeviceInput Printer(string inv = "ПР-001") => new()
    {
        Inv = inv,
        Type = "Принтер",
        Model = "HP LaserJet Pro M404dn",
        Place = "Каб. 12",
        Ip = "192.168.10.21"
    };

    [Fact(DisplayName = "Т1  добавление корректного устройства")]
    public void T1()
    {
        var r = _devices.Add(Printer());
        Assert.True(r.Ok);
        Assert.Single(_db.Devices);
    }

    [Fact(DisplayName = "Т2  повторный инвентарный номер отклоняется")]
    public void T2()
    {
        _devices.Add(Printer());
        Assert.False(_devices.Add(Printer()).Ok);
        Assert.Single(_db.Devices);
    }

    [Fact(DisplayName = "Т3  пустой инвентарный номер отклоняется")]
    public void T3() =>
        Assert.False(_devices.Add(new DeviceInput { Inv = "   ", Type = "МФУ", Model = "X", Place = "Каб. 1" }).Ok);

    [Fact(DisplayName = "Т4  неверный IP-адрес 999.1.1.1 отклоняется")]
    public void T4() =>
        Assert.False(_devices.Add(new DeviceInput { Inv = "ПР-002", Type = "МФУ", Model = "X", Place = "Каб. 1", Ip = "999.1.1.1" }).Ok);

    [Fact(DisplayName = "Т5  устройство без IP-адреса допускается")]
    public void T5() =>
        Assert.True(_devices.Add(new DeviceInput { Inv = "МОН-001", Type = "Монитор", Model = "Dell P2422H", Place = "Каб. 3", Ip = "" }).Ok);

    [Fact(DisplayName = "Т6  неизвестный тип устройства отклоняется")]
    public void T6() =>
        Assert.False(_devices.Add(new DeviceInput { Inv = "Х-1", Type = "Сканер-невидимка", Model = "X", Place = "Каб. 1" }).Ok);

    [Fact(DisplayName = "Т7  заявка на несуществующее устройство отклоняется")]
    public void T7() =>
        Assert.False(_requests.Add(new RequestInput { Inv = "НЕТ-ТАКОГО", Kind = "Неисправность", Priority = "Высокий", Text = "Не печатает" }).Ok);

    [Fact(DisplayName = "Т8  описание заявки короче 5 символов отклоняется")]
    public void T8()
    {
        _devices.Add(Printer());
        Assert.False(_requests.Add(new RequestInput { Inv = "ПР-001", Kind = "Неисправность", Priority = "Высокий", Text = "abc" }).Ok);
    }

    [Fact(DisplayName = "Т9  заявка создана: статус «Новая», номер З-0001")]
    public void T9()
    {
        _devices.Add(Printer());
        var r = _requests.Add(new RequestInput { Inv = "ПР-001", Kind = "Неисправность", Priority = "Высокий", Text = "Замятие бумаги, не печатает", Author = "Иванова" });
        Assert.True(r.Ok);
        Assert.Equal("Новая", r.Item!.Status);
        Assert.Equal("З-0001", r.Item.Number);
    }

    [Fact(DisplayName = "Т10 нумерация заявок растёт: З-0002")]
    public void T10()
    {
        _devices.Add(Printer());
        _devices.Add(new DeviceInput { Inv = "МОН-001", Type = "Монитор", Model = "Dell P2422H", Place = "Каб. 3", Ip = "" });
        _requests.Add(new RequestInput { Inv = "ПР-001", Kind = "Неисправность", Priority = "Высокий", Text = "Замятие бумаги, не печатает", Author = "Иванова" });
        var r2 = _requests.Add(new RequestInput { Inv = "МОН-001", Kind = "Обслуживание", Priority = "Низкий", Text = "Плановая чистка" });
        Assert.True(r2.Ok);
        Assert.Equal("З-0002", r2.Item!.Number);
    }

    [Fact(DisplayName = "Т11 удаление устройства с открытой заявкой запрещено")]
    public void T11()
    {
        _devices.Add(Printer());
        _devices.Add(new DeviceInput { Inv = "МОН-001", Type = "Монитор", Model = "Dell P2422H", Place = "Каб. 3", Ip = "" });
        _requests.Add(new RequestInput { Inv = "ПР-001", Kind = "Неисправность", Priority = "Высокий", Text = "Замятие бумаги, не печатает", Author = "Иванова" });
        Assert.False(_devices.Remove("ПР-001").Ok);
        Assert.Equal(2, _db.Devices.Count());
    }

    [Fact(DisplayName = "Т12 неисправность «В работе» переводит устройство в «В ремонте»")]
    public void T12()
    {
        _devices.Add(Printer());
        _requests.Add(new RequestInput { Inv = "ПР-001", Kind = "Неисправность", Priority = "Высокий", Text = "Замятие бумаги, не печатает", Author = "Иванова" });
        _requests.Advance("З-0001", "2026-12-10");
        Assert.Equal("В работе", _db.Requests.First().Status);
        Assert.Equal("В ремонте", _db.Devices.First().Status);
    }

    [Fact(DisplayName = "Т13 закрытие заявки: устройство «В работе», записана дата ТО")]
    public void T13()
    {
        _devices.Add(Printer());
        _requests.Add(new RequestInput { Inv = "ПР-001", Kind = "Неисправность", Priority = "Высокий", Text = "Замятие бумаги, не печатает", Author = "Иванова" });
        _requests.Advance("З-0001", "2026-12-10");
        _requests.Advance("З-0001", "2026-12-11");
        var d = _db.Devices.First();
        Assert.Equal("Выполнена", _db.Requests.First().Status);
        Assert.Equal("В работе", d.Status);
        Assert.Equal("2026-12-11", d.LastService);
    }

    [Fact(DisplayName = "Т14 продвижение уже закрытой заявки отклоняется")]
    public void T14()
    {
        _devices.Add(Printer());
        _requests.Add(new RequestInput { Inv = "ПР-001", Kind = "Неисправность", Priority = "Высокий", Text = "Замятие бумаги, не печатает" });
        _requests.Advance("З-0001");
        _requests.Advance("З-0001");
        Assert.False(_requests.Advance("З-0001").Ok);
    }

    [Fact(DisplayName = "Т15 продвижение несуществующей заявки отклоняется")]
    public void T15() => Assert.False(_requests.Advance("З-9999").Ok);

    [Fact(DisplayName = "Т16 после закрытия заявок устройство удаляется")]
    public void T16()
    {
        _devices.Add(Printer());
        _devices.Add(new DeviceInput { Inv = "МОН-001", Type = "Монитор", Model = "Dell P2422H", Place = "Каб. 3", Ip = "" });
        _requests.Add(new RequestInput { Inv = "ПР-001", Kind = "Неисправность", Priority = "Высокий", Text = "Замятие бумаги, не печатает" });
        _requests.Advance("З-0001");
        _requests.Advance("З-0001");
        Assert.True(_devices.Remove("ПР-001").Ok);
        Assert.Single(_db.Devices);
    }

    private void SeedTwo()
    {
        _devices.Add(Printer());
        _devices.Add(new DeviceInput { Inv = "МФУ-001", Type = "МФУ", Model = "Kyocera ECOSYS M2040dn", Place = "Каб. 5", Ip = "192.168.10.30" });
    }

    [Fact(DisplayName = "Т17 фильтр устройств по типу «МФУ»")]
    public void T17()
    {
        SeedTwo();
        Assert.Single(_devices.Filter(null, "МФУ", null));
    }

    [Fact(DisplayName = "Т18 поиск устройства по IP-адресу")]
    public void T18()
    {
        SeedTwo();
        Assert.Single(_devices.Filter("192.168.10.21", null, null));
    }

    [Fact(DisplayName = "Т19 поиск без учёта регистра («kyocera»)")]
    public void T19()
    {
        SeedTwo();
        Assert.Single(_devices.Filter("kyocera", null, null));
    }

    [Fact(DisplayName = "Т20 пустой фильтр возвращает все устройства")]
    public void T20()
    {
        SeedTwo();
        Assert.Equal(2, _devices.Filter(null, null, null).Count);
    }

    [Fact(DisplayName = "Т21 фильтр заявок по приоритету «Высокий»")]
    public void T21()
    {
        SeedTwo();
        _requests.Add(new RequestInput { Inv = "ПР-001", Kind = "Установка ПО", Priority = "Средний", Text = "Установить драйвер печати" });
        _requests.Add(new RequestInput { Inv = "МФУ-001", Kind = "Неисправность", Priority = "Высокий", Text = "Не сканирует в папку" });
        Assert.Single(_requests.Filter(null, null, "Высокий"));
    }

    [Fact(DisplayName = "Т22 поиск заявок по слову из описания")]
    public void T22()
    {
        SeedTwo();
        _requests.Add(new RequestInput { Inv = "ПР-001", Kind = "Установка ПО", Priority = "Средний", Text = "Установить драйвер печати" });
        _requests.Add(new RequestInput { Inv = "МФУ-001", Kind = "Неисправность", Priority = "Высокий", Text = "Не сканирует в папку" });
        Assert.Single(_requests.Filter("драйвер", null, null));
    }

    [Fact(DisplayName = "Т23 статистика соответствует данным")]
    public void T23()
    {
        SeedTwo();
        _requests.Add(new RequestInput { Inv = "ПР-001", Kind = "Установка ПО", Priority = "Средний", Text = "Установить драйвер печати" });
        _requests.Add(new RequestInput { Inv = "МФУ-001", Kind = "Неисправность", Priority = "Высокий", Text = "Не сканирует в папку" });
        _requests.Advance("З-0001");
        _requests.Advance("З-0001");
        var s = _stats.Get();
        Assert.Equal(2, s.Devices);
        Assert.Equal(2, s.Requests);
        Assert.Equal(1, s.Done);
        Assert.Equal(1, s.Open);
        Assert.Equal(1, s.HighOpen);
        Assert.Equal(50, s.DoneShare);
    }

    [Fact(DisplayName = "Т24 CSV: экранирование «;» и кавычек, BOM для Excel")]
    public void T24()
    {
        var csv = Domain.ToCsv(new[] { new[] { "x;y", "say \"hi\"" } }, new[] { "A", "B" });
        Assert.True(csv.IndexOf("\"x;y\";\"say \"\"hi\"\"\"") > 0);
        Assert.Equal('﻿', csv[0]);
    }

    [Fact(DisplayName = "Т25 проверка формата IPv4")]
    public void T25()
    {
        Assert.True(Domain.IsIPv4("10.0.0.1"));
        Assert.False(Domain.IsIPv4("10.0.0"));
        Assert.False(Domain.IsIPv4("256.1.1.1"));
        Assert.False(Domain.IsIPv4("a.b.c.d"));
    }
}