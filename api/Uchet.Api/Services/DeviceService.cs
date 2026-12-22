using Uchet.Api.Data;
using Uchet.Api.Models;

namespace Uchet.Api.Services;

public class DeviceService
{
    private readonly AppDbContext _db;
    public DeviceService(AppDbContext db) => _db = db;

    public List<string> Validate(DeviceInput d)
    {
        var errors = new List<string>();
        var inv = (d.Inv ?? "").Trim();
        if (inv.Length == 0) errors.Add("Укажите инвентарный номер");
        else if (_db.Devices.Select(x => x.Inv).ToList().Any(x => x.ToLowerInvariant() == inv.ToLowerInvariant()))
            errors.Add("Инвентарный номер «" + inv + "» уже есть в базе");
        if (!Domain.Types.Contains(d.Type)) errors.Add("Выберите тип устройства");
        if ((d.Model ?? "").Trim().Length == 0) errors.Add("Укажите модель");
        if ((d.Place ?? "").Trim().Length == 0) errors.Add("Укажите размещение (кабинет, отдел)");
        var ip = (d.Ip ?? "").Trim();
        if (ip.Length > 0 && !Domain.IsIPv4(ip)) errors.Add("IP-адрес указан неверно");
        return errors;
    }

    public Result<Device> Add(DeviceInput d)
    {
        var errors = Validate(d);
        if (errors.Count > 0) return Result<Device>.Fail(errors.ToArray());
        var item = new Device
        {
            Inv = d.Inv!.Trim(),
            Type = d.Type!,
            Model = d.Model!.Trim(),
            Place = d.Place!.Trim(),
            Ip = (d.Ip ?? "").Trim(),
            Status = "В работе"
        };
        _db.Devices.Add(item);
        _db.SaveChanges();
        return Result<Device>.Success(item);
    }

    public Result<bool> Remove(string inv)
    {
        if (_db.Requests.Any(r => r.Inv == inv && r.Status != "Выполнена"))
            return Result<bool>.Fail("Нельзя удалить устройство: есть незакрытые заявки");
        var dev = _db.Devices.FirstOrDefault(d => d.Inv == inv);
        if (dev == null) return Result<bool>.Success(false);
        _db.Devices.Remove(dev);
        _db.SaveChanges();
        return Result<bool>.Success(true);
    }

    public List<Device> Filter(string? q, string? type, string? status)
    {
        var query = (q ?? "").Trim().ToLowerInvariant();
        return _db.Devices.ToList().Where(d =>
        {
            if (!string.IsNullOrEmpty(type) && d.Type != type) return false;
            if (!string.IsNullOrEmpty(status) && d.Status != status) return false;
            if (query.Length == 0) return true;
            return Domain.Has(d.Inv, query) || Domain.Has(d.Model, query)
                || Domain.Has(d.Place, query) || Domain.Has(d.Ip, query);
        }).ToList();
    }

    public string Csv()
    {
        var rows = _db.Devices.OrderBy(d => d.Id).Select(d => new[]
        {
            d.Inv, d.Type, d.Model, d.Place, d.Ip, d.Status, d.LastService
        });
        return Domain.ToCsv(rows, new[]
        {
            "Инв. номер", "Тип", "Модель", "Размещение", "IP-адрес", "Состояние", "Дата ТО"
        });
    }
}