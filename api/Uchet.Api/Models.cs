namespace Uchet.Api.Models;

public class Device
{
    public int Id { get; set; }
    public string Inv { get; set; } = "";
    public string Type { get; set; } = "";
    public string Model { get; set; } = "";
    public string Place { get; set; } = "";
    public string Ip { get; set; } = "";
    public string Status { get; set; } = "В работе";
    public string LastService { get; set; } = "";
}

public class Request
{
    public int Id { get; set; }
    public string Number { get; set; } = "";
    public string Date { get; set; } = "";
    public string Inv { get; set; } = "";
    public string Kind { get; set; } = "";
    public string Priority { get; set; } = "";
    public string Text { get; set; } = "";
    public string Author { get; set; } = "";
    public string Status { get; set; } = "Новая";
    public string Closed { get; set; } = "";
}

public class User
{
    public int Id { get; set; }
    public string Login { get; set; } = "";
    public string PasswordHash { get; set; } = "";
}

public class DeviceInput
{
    public string? Inv { get; set; }
    public string? Type { get; set; }
    public string? Model { get; set; }
    public string? Place { get; set; }
    public string? Ip { get; set; }
}

public class RequestInput
{
    public string? Inv { get; set; }
    public string? Kind { get; set; }
    public string? Priority { get; set; }
    public string? Text { get; set; }
    public string? Author { get; set; }
    public string? Date { get; set; }
}

public class LoginInput
{
    public string? Login { get; set; }
    public string? Password { get; set; }
}

public class StatsDto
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

public class Result<T>
{
    public bool Ok { get; set; }
    public List<string> Errors { get; set; } = new();
    public T? Item { get; set; }

    public static Result<T> Fail(params string[] errors) => new() { Ok = false, Errors = errors.ToList() };
    public static Result<T> Success(T item) => new() { Ok = true, Item = item };
}