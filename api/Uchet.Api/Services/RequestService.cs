using Uchet.Api.Data;
using Uchet.Api.Models;

namespace Uchet.Api.Services;

public class RequestService
{
    private readonly AppDbContext _db;
    public RequestService(AppDbContext db) => _db = db;

    public List<string> Validate(RequestInput r)
    {
        var errors = new List<string>();
        var dev = _db.Devices.FirstOrDefault(d => d.Inv == r.Inv);
        if (dev == null) errors.Add("Выберите устройство из списка");
        else if (dev.Status == "Списано") errors.Add("Устройство списано, заявку создать нельзя");
        if (!Domain.RequestKinds.Contains(r.Kind)) errors.Add("Выберите вид заявки");
        if (!Domain.Priorities.Contains(r.Priority)) errors.Add("Выберите приоритет");
        if ((r.Text ?? "").Trim().Length < 5) errors.Add("Опишите проблему (не менее 5 символов)");
        return errors;
    }

    public Result<Request> Add(RequestInput r)
    {
        var errors = Validate(r);
        if (errors.Count > 0) return Result<Request>.Fail(errors.ToArray());
        var item = new Request
        {
            Number = Domain.NextRequestNumber(_db.Requests.Select(x => x.Number).ToList()),
            Date = string.IsNullOrEmpty(r.Date) ? Domain.Today() : r.Date!,
            Inv = r.Inv!,
            Kind = r.Kind!,
            Priority = r.Priority!,
            Text = r.Text!.Trim(),
            Author = (r.Author ?? "").Trim(),
            Status = "Новая"
        };
        _db.Requests.Add(item);
        _db.SaveChanges();
        return Result<Request>.Success(item);
    }

    /* Новая -> В работе -> Выполнена. Назад переходить нельзя. */
    public Result<Request> Advance(string number, string? date = null)
    {
        var r = _db.Requests.FirstOrDefault(x => x.Number == number);
        if (r == null) return Result<Request>.Fail("Заявка не найдена");
        var dev = _db.Devices.FirstOrDefault(d => d.Inv == r.Inv);
        if (r.Status == "Новая")
        {
            r.Status = "В работе";
            if (r.Kind == "Неисправность" && dev != null && dev.Status == "В работе")
                dev.Status = "В ремонте";
        }
        else if (r.Status == "В работе")
        {
            r.Status = "Выполнена";
            r.Closed = string.IsNullOrEmpty(date) ? Domain.Today() : date!;
            if (dev != null)
            {
                dev.LastService = r.Closed;
                var stillBroken = _db.Requests.Any(x =>
                    x.Inv == r.Inv && x.Number != r.Number &&
                    x.Kind == "Неисправность" && x.Status == "В работе");
                if (dev.Status == "В ремонте" && !stillBroken) dev.Status = "В работе";
            }
        }
        else
        {
            return Result<Request>.Fail("Заявка уже выполнена");
        }
        _db.SaveChanges();
        return Result<Request>.Success(r);
    }

    public List<Request> Filter(string? q, string? status, string? priority)
    {
        var query = (q ?? "").Trim().ToLowerInvariant();
        return _db.Requests.ToList().Where(r =>
        {
            if (!string.IsNullOrEmpty(status) && r.Status != status) return false;
            if (!string.IsNullOrEmpty(priority) && r.Priority != priority) return false;
            if (query.Length == 0) return true;
            return Domain.Has(r.Number, query) || Domain.Has(r.Inv, query)
                || Domain.Has(r.Text, query) || Domain.Has(r.Author, query);
        }).OrderByDescending(r => r.Id).ToList();
    }

    public string Csv()
    {
        var rows = _db.Requests.OrderBy(r => r.Id).Select(r => new[]
        {
            r.Number, r.Date, r.Inv, r.Kind, r.Priority, r.Text, r.Author, r.Status, r.Closed
        });
        return Domain.ToCsv(rows, new[]
        {
            "№", "Дата", "Устройство", "Вид", "Приоритет", "Описание", "Автор", "Статус", "Закрыта"
        });
    }
}