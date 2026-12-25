using StockManagement.Desktop.Models;

namespace StockManagement.Desktop.Services;

public static class SessionManager
{
    public static string BaseUrl { get; set; } = "http://localhost:5185";
    public static string? AccessToken { get; set; }
    public static string? RefreshToken { get; set; }
    public static UserDto? CurrentUser { get; set; }

    public static void SetAuth(AuthResponse auth)
    {
        AccessToken = auth.AccessToken;
        RefreshToken = auth.RefreshToken;
        CurrentUser = auth.User;
    }

    public static void Clear()
    {
        AccessToken = null;
        RefreshToken = null;
        CurrentUser = null;
    }
}
