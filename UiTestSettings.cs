using System.Text.Json;

namespace BaseBallerApp.UITests;

internal sealed class UiTestSettings
{
    private static readonly Lazy<JsonElement?> AppSettings = new(LoadAppSettings);
    private static readonly JsonDocumentOptions AppSettingsJsonOptions = new()
    {
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    public required Uri AppiumServerUri { get; init; }
    public required string PlatformName { get; init; }
    public required string AutomationName { get; init; }
    public required string DeviceName { get; init; }
    public string? PlatformVersion { get; init; }
    public string? Udid { get; init; }
    public required string BundleId { get; init; }
    public string? AppPath { get; init; }
    public string? XcodeOrgId { get; init; }
    public string? XcodeSigningId { get; init; }
    public string? UpdatedWdaBundleId { get; init; }
    public bool ShowXcodeLog { get; init; }
    public bool UseNewWda { get; init; }
    public TimeSpan NewCommandTimeout { get; init; }
    public required string QaPlayerFirstName { get; init; }
    public required string QaPlayerLastName { get; init; }
    public required string QaPlayerEmail { get; init; }
    public required string QaPlayerPassword { get; init; }
    public required string QaTeamFirstName { get; init; }
    public required string QaTeamLastName { get; init; }
    public required string QaTeamEmail { get; init; }
    public required string QaTeamPassword { get; init; }
    public required string QaTrainerFirstName { get; init; }
    public required string QaTrainerLastName { get; init; }
    public required string QaTrainerEmail { get; init; }
    public required string QaTrainerPassword { get; init; }
    public required string QaLoginPlayerEmail { get; init; }
    public required string QaLoginPlayerPassword { get; init; }
    public required string QaLoginTeamEmail { get; init; }
    public required string QaLoginTeamPassword { get; init; }
    public required string QaLoginTrainerEmail { get; init; }
    public required string QaLoginTrainerPassword { get; init; }
    public required string QaUnsubscribedTeamEmail { get; init; }
    public required string QaUnsubscribedTeamPassword { get; init; }
    public required string QaUnsubscribedTrainerEmail { get; init; }
    public required string QaUnsubscribedTrainerPassword { get; init; }
    public bool DisableSubscriptionChecks { get; init; }
    public bool DisableUnder18Checks { get; init; }
    public required string ApiProductionUrl { get; init; }
    public required string UploadContainer { get; init; }
    public int ApiTimeoutSeconds { get; init; }

    public static UiTestSettings FromEnvironment()
    {
        var apiTimeout = Get("API_TIMEOUT_SECONDS", GetAppSetting("ApiSettings:TimeoutSeconds", "30"));

        return new UiTestSettings
        {
            AppiumServerUri = new Uri(Get("APPIUM_SERVER_URL", "http://192.168.4.122:4723")),
            PlatformName = Get("IOS_PLATFORM_NAME", "iOS"),
            AutomationName = Get("IOS_AUTOMATION_NAME", "XCUITest"),
            DeviceName = Get("IOS_DEVICE_NAME", "dustin's iphone"),
            PlatformVersion = Get("IOS_PLATFORM_VERSION", "26.5.2"),
            Udid = GetOptional("IOS_UDID")
                ?? "00008110-000119D21EF2201E",
            BundleId = Get("IOS_BUNDLE_ID", "com.baseballer.media"),
            AppPath = GetOptional("IOS_APP_PATH"),
            XcodeOrgId = GetOptional("IOS_XCODE_ORG_ID"),
            XcodeSigningId = Get("IOS_XCODE_SIGNING_ID", "Apple Development"),
            UpdatedWdaBundleId = Get("IOS_UPDATED_WDA_BUNDLE_ID", "com.baseballer.webdriveragent"),
            ShowXcodeLog = bool.Parse(Get("IOS_SHOW_XCODE_LOG", "true")),
            UseNewWda = bool.Parse(Get("IOS_USE_NEW_WDA", "false")),
            NewCommandTimeout = TimeSpan.FromSeconds(int.Parse(Get("APPIUM_NEW_COMMAND_TIMEOUT_SECONDS", "180"))),
            QaPlayerFirstName = Get("QA_PLAYER_FIRST_NAME", "QA"),
            QaPlayerLastName = Get("QA_PLAYER_LAST_NAME", "Player"),
            QaPlayerEmail = Get("QA_PLAYER_EMAIL", "ios.player@email.com"),
            QaPlayerPassword = Get("QA_PLAYER_PASSWORD", "Test1234!"),
            QaTeamFirstName = Get("QA_TEAM_FIRST_NAME", "QA"),
            QaTeamLastName = Get("QA_TEAM_LAST_NAME", "Team"),
            QaTeamEmail = Get("QA_TEAM_EMAIL", "ios.team@email.com"),
            QaTeamPassword = Get("QA_TEAM_PASSWORD", "Test1234!"),
            QaTrainerFirstName = Get("QA_TRAINER_FIRST_NAME", "QA"),
            QaTrainerLastName = Get("QA_TRAINER_LAST_NAME", "Trainer"),
            QaTrainerEmail = Get("QA_TRAINER_EMAIL", "ios.trainer@email.com"),
            QaTrainerPassword = Get("QA_TRAINER_PASSWORD", "Test1234!"),
            QaLoginPlayerEmail = Get("QA_LOGIN_PLAYER_EMAIL", "ios.player@email.com"),
            QaLoginPlayerPassword = Get("QA_LOGIN_PLAYER_PASSWORD", "Test1234!"),
            QaLoginTeamEmail = Get("QA_LOGIN_TEAM_EMAIL", "ios.team@email.com"),
            QaLoginTeamPassword = Get("QA_LOGIN_TEAM_PASSWORD", "Test1234!"),
            QaLoginTrainerEmail = Get("QA_LOGIN_TRAINER_EMAIL", "ios.trainer@email.com"),
            QaLoginTrainerPassword = Get("QA_LOGIN_TRAINER_PASSWORD", "Test1234!"),
            QaUnsubscribedTeamEmail = Get("QA_UNSUBSCRIBED_TEAM_EMAIL", Get("QA_LOGIN_TEAM_EMAIL", "ios.team@email.com")),
            QaUnsubscribedTeamPassword = Get("QA_UNSUBSCRIBED_TEAM_PASSWORD", Get("QA_LOGIN_TEAM_PASSWORD", "Test1234!")),
            QaUnsubscribedTrainerEmail = Get("QA_UNSUBSCRIBED_TRAINER_EMAIL", Get("QA_LOGIN_TRAINER_EMAIL", "ios.trainer@email.com")),
            QaUnsubscribedTrainerPassword = Get("QA_UNSUBSCRIBED_TRAINER_PASSWORD", Get("QA_LOGIN_TRAINER_PASSWORD", "Test1234!")),
            DisableSubscriptionChecks = GetBool("TEST_SUBSCRIPTION_DISABLE_CHECKS", "SUBSCRIPTION_DISABLE_CHECKS", "Subscription__DisableChecks"),
            DisableUnder18Checks = GetBool("TEST_UNDER18_DISABLE_CHECKS", "UNDER18_DISABLE_CHECKS", "Under18__DisableChecks"),
            ApiProductionUrl = Get("API_PRODUCTION_URL", GetAppSetting("ApiSettings:ProductionUrl", "https://baseballermedia.com/")),
            UploadContainer = Get("API_UPLOAD_CONTAINER", GetAppSetting("ApiSettings:UploadContainer", "https://baseballeruploads.blob.core.windows.net")),
            ApiTimeoutSeconds = int.TryParse(apiTimeout, out var parsedTimeout) ? parsedTimeout : 30
        };
    }

    private static string Get(string key, string fallback)
    {
        var value = Environment.GetEnvironmentVariable(key);
        return string.IsNullOrWhiteSpace(value) ? fallback : value;
    }

    private static string? GetOptional(string key)
    {
        var value = Environment.GetEnvironmentVariable(key);
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    internal static bool GetBool(params string[] keys)
    {
        foreach (var key in keys)
        {
            var value = Environment.GetEnvironmentVariable(key);
            if (string.IsNullOrWhiteSpace(value))
            {
                continue;
            }

            return bool.TryParse(value, out var parsed) && parsed;
        }

        foreach (var key in keys)
        {
            var value = GetAppSetting(key.Replace("__", ":"), null);
            if (!string.IsNullOrWhiteSpace(value))
            {
                return bool.TryParse(value, out var parsed) && parsed;
            }
        }

        return false;
    }

    private static string GetAppSetting(string key, string? fallback)
    {
        var root = AppSettings.Value;
        if (root is null)
        {
            return fallback ?? string.Empty;
        }

        var current = root.Value;
        foreach (var segment in key.Split(':', StringSplitOptions.RemoveEmptyEntries))
        {
            if (current.ValueKind != JsonValueKind.Object || !current.TryGetProperty(segment, out current))
            {
                return fallback ?? string.Empty;
            }
        }

        return current.ValueKind switch
        {
            JsonValueKind.String => current.GetString() ?? fallback ?? string.Empty,
            JsonValueKind.True => bool.TrueString,
            JsonValueKind.False => bool.FalseString,
            JsonValueKind.Number => current.GetRawText(),
            _ => fallback ?? string.Empty
        };
    }

    private static JsonElement? LoadAppSettings()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var appSettingsPath = Path.Combine(directory.FullName, "appsettings.json");
            if (File.Exists(appSettingsPath))
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(appSettingsPath), AppSettingsJsonOptions);
                return doc.RootElement.Clone();
            }

            var siblingAppSettingsPath = Path.Combine(directory.FullName, "..", "appsettings.json");
            if (File.Exists(siblingAppSettingsPath))
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(siblingAppSettingsPath), AppSettingsJsonOptions);
                return doc.RootElement.Clone();
            }

            directory = directory.Parent;
        }

        return null;
    }
}
