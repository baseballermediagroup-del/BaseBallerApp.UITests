namespace BaseBallerApp.UITests;

internal sealed class UiTestSettings
{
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

    public static UiTestSettings FromEnvironment()
    {
        return new UiTestSettings
        {
            AppiumServerUri = new Uri(Get("APPIUM_SERVER_URL", "http://192.168.4.122:4723")),
            PlatformName = Get("IOS_PLATFORM_NAME", "iOS"),
            AutomationName = Get("IOS_AUTOMATION_NAME", "XCUITest"),
            DeviceName = Get("IOS_DEVICE_NAME", "iPhone 17"),
            PlatformVersion = Get("IOS_PLATFORM_VERSION", "26.1"),
            Udid = GetOptional("IOS_UDID"),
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
            QaUnsubscribedTrainerPassword = Get("QA_UNSUBSCRIBED_TRAINER_PASSWORD", Get("QA_LOGIN_TRAINER_PASSWORD", "Test1234!"))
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
}
