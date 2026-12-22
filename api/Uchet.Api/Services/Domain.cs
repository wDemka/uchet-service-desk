using System.Text;
using System.Text.RegularExpressions;

namespace Uchet.Api.Services;

public static class Domain
{
    public static readonly string[] Types = { "Принтер", "МФУ", "Системный блок", "Монитор", "Сетевое оборудование" };
    public static readonly string[] DeviceStatuses = { "В работе", "В ремонте", "Списано" };
    public static readonly string[] RequestKinds = { "Неисправность", "Обслуживание", "Установка ПО" };
    public static readonly string[] Priorities = { "Низкий", "Средний", "Высокий" };
    public static readonly string[] RequestStatuses = { "Новая", "В работе", "Выполнена" };

    public static string Today() => DateTime.Now.ToString("yyyy-MM-dd");

    public static bool IsIPv4(string? s)
    {
        var m = Regex.Match(s ?? "", @"^(\d{1,3})\.(\d{1,3})\.(\d{1,3})\.(\d{1,3})$");
        if (!m.Success) return false;
        for (var i = 1; i <= 4; i++)
            if (int.Parse(m.Groups[i].Value) > 255) return false;
        return true;
    }

    public static string NextRequestNumber(IEnumerable<string> numbers)
    {
        var max = 0;
        foreach (var n in numbers)
        {
            var digits = Regex.Replace(n, @"\D", "");
            if (int.TryParse(digits, out var v) && v > max) max = v;
        }
        return "З-" + (max + 1).ToString("D4");
    }

    public static bool Has(string? hay, string q) =>
        (hay ?? "").ToLowerInvariant().Contains(q);

    public static string ToCsv(IEnumerable<string[]> rows, string[] titles)
    {
        string Cell(string? v)
        {
            v ??= "";
            return Regex.IsMatch(v, "[\";\n]") ? "\"" + v.Replace("\"", "\"\"") + "\"" : v;
        }
        var sb = new StringBuilder();
        sb.Append('﻿');
        sb.Append(string.Join(";", titles.Select(Cell)));
        foreach (var r in rows)
        {
            sb.Append("\r\n");
            sb.Append(string.Join(";", r.Select(Cell)));
        }
        return sb.ToString();
    }
}