using Uchet.Api.Data;
using Uchet.Api.Models;

namespace Uchet.Api.Services;

public class DemoData
{
    private readonly AppDbContext _db;
    public DemoData(AppDbContext db) => _db = db;

    public void Load()
    {
        _db.Requests.RemoveRange(_db.Requests);
        _db.Devices.RemoveRange(_db.Devices);
        _db.Devices.AddRange(
            new Device { Inv = "ПР-001", Type = "Принтер", Model = "HP LaserJet Pro M404dn", Place = "Каб. 12", Ip = "192.168.10.21", Status = "В работе", LastService = "2026-12-16" },
            new Device { Inv = "ПР-002", Type = "Принтер", Model = "Canon i-SENSYS LBP223dw", Place = "Каб. 7", Ip = "192.168.10.22", Status = "В работе" },
            new Device { Inv = "МФУ-001", Type = "МФУ", Model = "Kyocera ECOSYS M2040dn", Place = "Каб. 5", Ip = "192.168.10.30", Status = "В работе", LastService = "2026-12-19" },
            new Device { Inv = "МФУ-002", Type = "МФУ", Model = "Pantum M6500W", Place = "Каб. 9", Ip = "192.168.10.31", Status = "В ремонте" },
            new Device { Inv = "МОН-001", Type = "Монитор", Model = "Dell P2422H", Place = "Каб. 3", Ip = "", Status = "В работе" },
            new Device { Inv = "СЕТ-001", Type = "Сетевое оборудование", Model = "Коммутатор D-Link DGS-108", Place = "Серверная", Ip = "192.168.10.1", Status = "В работе" });
        _db.Requests.AddRange(
            new Request { Number = "З-0001", Date = "2026-12-15", Inv = "ПР-001", Kind = "Неисправность", Priority = "Высокий", Text = "Замятие бумаги, не печатает", Author = "Иванова", Status = "Выполнена", Closed = "2026-12-16" },
            new Request { Number = "З-0002", Date = "2026-12-16", Inv = "МФУ-002", Kind = "Неисправность", Priority = "Высокий", Text = "Не сканирует в сетевую папку", Author = "Петров", Status = "В работе" },
            new Request { Number = "З-0003", Date = "2026-12-17", Inv = "МОН-001", Kind = "Обслуживание", Priority = "Низкий", Text = "Плановая чистка и проверка кабелей", Author = "Сидорова", Status = "Новая" },
            new Request { Number = "З-0004", Date = "2026-12-18", Inv = "ПР-002", Kind = "Установка ПО", Priority = "Средний", Text = "Установить драйвер печати на новый ПК", Author = "Кузнецов", Status = "Новая" },
            new Request { Number = "З-0005", Date = "2026-12-19", Inv = "МФУ-001", Kind = "Обслуживание", Priority = "Средний", Text = "Замена тонера и профилактика", Author = "Иванова", Status = "Выполнена", Closed = "2026-12-19" });
        _db.SaveChanges();
    }

    public void Reset()
    {
        _db.Requests.RemoveRange(_db.Requests);
        _db.Devices.RemoveRange(_db.Devices);
        _db.SaveChanges();
    }
}