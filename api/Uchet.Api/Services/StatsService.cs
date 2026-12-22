using Uchet.Api.Data;
using Uchet.Api.Models;

namespace Uchet.Api.Services;

public class StatsService
{
    private readonly AppDbContext _db;
    public StatsService(AppDbContext db) => _db = db;

    public StatsDto Get()
    {
        var s = new StatsDto();
        foreach (var d in _db.Devices.ToList())
        {
            s.Devices++;
            if (d.Status == "В работе") s.Working++;
            else if (d.Status == "В ремонте") s.Repair++;
            else s.Written++;
        }
        foreach (var r in _db.Requests.ToList())
        {
            s.Requests++;
            if (r.Status == "Выполнена") s.Done++;
            else
            {
                s.Open++;
                if (r.Priority == "Высокий") s.HighOpen++;
            }
        }
        s.DoneShare = s.Requests > 0 ? (int)Math.Round(s.Done * 100.0 / s.Requests) : 0;
        return s;
    }
}