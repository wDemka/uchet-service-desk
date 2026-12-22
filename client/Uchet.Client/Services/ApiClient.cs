using System.Net.Http.Json;
using System.Text.Json;

namespace Uchet.Client.Services;

public class DeviceRow
{
    public int Id { get; set; }
    public string Inv { get; set; } = "";
    public string Type { get; set; } = "";
    public string Model { get; set; } = "";
    public string Place { get; set; } = "";
    public string Ip { get; set; } = "";
    public string Status { get; set; } = "";
    public string LastService { get; set; } = "";
}

public class RequestRow
{
    public int Id { get; set; }
    public string Number { get; set; } = "";
    public string Date { get; set; } = "";
    public string Inv { get; set; } = "";
    public string Kind { get; set; } = "";
    public string Priority { get; set; } = "";
    public string Text { get; set; } = "";
    public string Author { get; set; } = "";
    public string Status { get; set; } = "";
    public string Closed { get; set; } = "";
}

public class StatsRow
{
    public int Devices { get; set; }
    public int Working { get; set; }
    public int Repair { get; set; }
    public int Written { get; set; }
    public int Requests { get; set; }
    public int Open { get; set; }
    public int Done { get; set; }
    public int HighOpen { get; set; }
    public int DoneShare { get; set; }
}

public class ApiClient
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly HttpClient _http;
    public ApiClient(HttpClient http) => _http = http;

    public static string[] Types = { "Принтер", "МФУ", "Системный блок", "Монитор", "Сетевое оборудование" };
    public static string[] DeviceStatuses = { "В работе", "В ремонте", "Списано" };
    public static string[] Kinds = { "Неисправность", "Обслуживание", "Установка ПО" };
    public static string[] Priorities = { "Низкий", "Средний", "Высокий" };
    public static string[] RequestStatuses = { "Новая", "В работе", "Выполнена" };

    public async Task<(string? Token, List<string> Errors)> LoginAsync(string login, string password)
    {
        var resp = await _http.PostAsJsonAsync("api/auth/login", new { login, password });
        if (!resp.IsSuccessStatusCode) return (null, await ErrorsAsync(resp));
        var doc = await resp.Content.ReadFromJsonAsync<JsonElement>(Json);
        return (doc.GetProperty("token").GetString(), new List<string>());
    }

    public Task<List<DeviceRow>> DevicesAsync(string? q = null, string? type = null, string? status = null) =>
        _http.GetFromJsonAsync<List<DeviceRow>>($"api/devices?q={Uri.EscapeDataString(q ?? "")}&type={Uri.EscapeDataString(type ?? "")}&status={Uri.EscapeDataString(status ?? "")}", Json)!;

    public Task<List<RequestRow>> RequestsAsync(string? q = null, string? status = null, string? priority = null) =>
        _http.GetFromJsonAsync<List<RequestRow>>($"api/requests?q={Uri.EscapeDataString(q ?? "")}&status={Uri.EscapeDataString(status ?? "")}&priority={Uri.EscapeDataString(priority ?? "")}", Json)!;

    public Task<StatsRow> StatsAsync() => _http.GetFromJsonAsync<StatsRow>("api/stats", Json)!;

    public async Task<List<string>> AddDeviceAsync(object input)
    {
        var resp = await _http.PostAsJsonAsync("api/devices", input);
        return resp.IsSuccessStatusCode ? new List<string>() : await ErrorsAsync(resp);
    }

    public async Task<List<string>> RemoveDeviceAsync(string inv)
    {
        var resp = await _http.DeleteAsync("api/devices/" + Uri.EscapeDataString(inv));
        return resp.IsSuccessStatusCode ? new List<string>() : await ErrorsAsync(resp);
    }

    public async Task<List<string>> AddRequestAsync(object input)
    {
        var resp = await _http.PostAsJsonAsync("api/requests", input);
        return resp.IsSuccessStatusCode ? new List<string>() : await ErrorsAsync(resp);
    }

    public async Task<List<string>> AdvanceAsync(string number)
    {
        var resp = await _http.PostAsync("api/requests/" + Uri.EscapeDataString(number) + "/advance", null);
        return resp.IsSuccessStatusCode ? new List<string>() : await ErrorsAsync(resp);
    }

    public Task<byte[]> DevicesCsvAsync() => _http.GetByteArrayAsync("api/devices/csv");
    public Task<byte[]> RequestsCsvAsync() => _http.GetByteArrayAsync("api/requests/csv");

    public async Task DemoAsync() => await _http.PostAsync("api/admin/demo", null);
    public async Task ResetAsync() => await _http.PostAsync("api/admin/reset", null);

    private static async Task<List<string>> ErrorsAsync(HttpResponseMessage resp)
    {
        try
        {
            var doc = await resp.Content.ReadFromJsonAsync<JsonElement>(Json);
            if (doc.TryGetProperty("errors", out var arr))
                return arr.EnumerateArray().Select(e => e.GetString() ?? "").ToList();
        }
        catch (Exception) { }
        return new List<string> { "Ошибка обращения к серверу (" + (int)resp.StatusCode + ")" };
    }
}