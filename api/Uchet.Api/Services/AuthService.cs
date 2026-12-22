using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using Uchet.Api.Data;
using Uchet.Api.Models;

namespace Uchet.Api.Services;

public class AuthService
{
    public const string Issuer = "Uchet.Api";
    public const string Audience = "Uchet.Client";
    public const string DevKey = "UchetServiceDesk-LocalPractice-2026-Key-0123456789";

    private readonly AppDbContext _db;
    public AuthService(AppDbContext db) => _db = db;

    public static SymmetricSecurityKey Key() =>
        new(Encoding.UTF8.GetBytes(DevKey));

    public void SeedOperator()
    {
        if (_db.Users.Any()) return;
        _db.Users.Add(new User
        {
            Login = "operator",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Ufanet2026")
        });
        _db.SaveChanges();
    }

    public Result<string> Login(LoginInput input)
    {
        var login = (input.Login ?? "").Trim();
        var user = _db.Users.FirstOrDefault(u => u.Login == login);
        if (user == null || !BCrypt.Net.BCrypt.Verify(input.Password ?? "", user.PasswordHash))
            return Result<string>.Fail("Неверный логин или пароль");
        var token = new JwtSecurityToken(
            issuer: Issuer,
            audience: Audience,
            claims: new[] { new Claim(ClaimTypes.Name, user.Login) },
            expires: DateTime.UtcNow.AddHours(8),
            signingCredentials: new SigningCredentials(Key(), SecurityAlgorithms.HmacSha256));
        return Result<string>.Success(new JwtSecurityTokenHandler().WriteToken(token));
    }
}