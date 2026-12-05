namespace RestfulBooker.Tests.Common;

/// <summary>
/// Everything environment-specific, read from environment variables with public defaults,
/// so the same tests run locally, in CI and against a self-hosted copy of the apps.
/// </summary>
public static class TestSettings
{
    public static Uri ApiBaseUrl { get; } = Url("RESTFUL_BOOKER_API_URL", "https://restful-booker.herokuapp.com/");

    public static Uri UiBaseUrl { get; } = Url("RESTFUL_BOOKER_UI_URL", "https://automationintesting.online/");

    // Public demo credentials, documented by the apps themselves; not secrets.
    public static string ApiUsername { get; } = Env("RESTFUL_BOOKER_API_USERNAME", "admin");

    public static string ApiPassword { get; } = Env("RESTFUL_BOOKER_API_PASSWORD", "password123");

    public static string UiAdminUsername { get; } = Env("RESTFUL_BOOKER_UI_USERNAME", "admin");

    public static string UiAdminPassword { get; } = Env("RESTFUL_BOOKER_UI_PASSWORD", "password");

    private static string Env(string name, string fallback) =>
        Environment.GetEnvironmentVariable(name) is { Length: > 0 } value ? value : fallback;

    private static Uri Url(string name, string fallback)
    {
        var value = Env(name, fallback);
        return new Uri(value.EndsWith('/') ? value : value + "/");
    }
}
