using Microsoft.JSInterop;

namespace Uchet.Client.Services;

public class AuthState
{
    private readonly IJSRuntime _js;
    public string? Token { get; private set; }
    public string? Login { get; private set; }
    public bool LoggedIn => Token != null;
    public event Action? OnChange;

    public AuthState(IJSRuntime js) => _js = js;

    public async Task InitAsync()
    {
        Token = await _js.InvokeAsync<string?>("localStorage.getItem", "uchet_token");
        Login = await _js.InvokeAsync<string?>("localStorage.getItem", "uchet_login");
        OnChange?.Invoke();
    }

    public async Task SetAsync(string token, string login)
    {
        Token = token;
        Login = login;
        await _js.InvokeVoidAsync("localStorage.setItem", "uchet_token", token);
        await _js.InvokeVoidAsync("localStorage.setItem", "uchet_login", login);
        OnChange?.Invoke();
    }

    public async Task ClearAsync()
    {
        Token = null;
        Login = null;
        await _js.InvokeVoidAsync("localStorage.removeItem", "uchet_token");
        await _js.InvokeVoidAsync("localStorage.removeItem", "uchet_login");
        OnChange?.Invoke();
    }
}

public class AuthHandler : DelegatingHandler
{
    private readonly AuthState _auth;
    public AuthHandler(AuthState auth) => _auth = auth;

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        if (_auth.Token != null)
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _auth.Token);
        return base.SendAsync(request, ct);
    }
}