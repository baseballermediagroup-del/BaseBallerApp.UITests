using Xunit;

namespace BaseBallerApp.UITests;

[Collection("09z-AppScreenShots")]
[Trait("Suite", "AppScreenShots")]
public sealed class AppScreenshotCaptureTests : SmokeTestBase, IClassFixture<UiTestSession>
{
    private static readonly string ScreenshotRoot =
        Environment.GetEnvironmentVariable("APP_SCREENSHOTS_DIR")
        ?? @"C:\baseballer\BaseBallerApp\BaseBallerApp\AppScreenShots";

    public AppScreenshotCaptureTests(UiTestSession session) : base(session) { }

    [Fact]
    public void Capture_iOS_App_Screens_For_Manual()
    {
        ResetPlatformFolder();
        CapturePublicScreens();

        CaptureAccountScreens("Player", _session.Settings.QaLoginPlayerEmail, _session.Settings.QaLoginPlayerPassword, new[]
        {
            ManualPage.Profile("01_Profile", "ProfilePlayerProfileContainer"),
            ManualPage.Menu("02_SideMenu"),
            ManualPage.MenuItem("03_EditProfile", "ProfileMenu_Player_EditProfile", "ProfileSetupBirthdayPicker"),
            ManualPage.MenuItem("04_AccountSettings", "ProfileMenu_Player_AccountSettings", "AccountFirstNameEntry"),
            ManualPage.ProfileButton("05_Messages", "ProfilePlayerMessagesButton", "PlayerMessagesPage"),
            ManualPage.MenuItem("06_SearchPlayers", "ProfileMenu_Player_SearchPlayers", "PlayerSearch_SearchBar"),
            ManualPage.MenuItem("07_FindTrainer", "ProfileMenu_Player_FindTrainer", "TrainerResultsCollection", "TrainerSearchPage"),
            ManualPage.MenuItem("08_Tournament", "ProfileMenu_Player_Tournament", "Tournament_PlayerList"),
            ManualPage.MenuItem("09_Tryouts", "ProfileMenu_Player_Tryouts", "TryOut_PlayerList"),
            ManualPage.ProfileButton("10_Cooperstown", "ProfilePlayerCooperstownButton", "CooperTownPage")
        });

        CaptureAccountScreens("Team", _session.Settings.QaLoginTeamEmail, _session.Settings.QaLoginTeamPassword, new[]
        {
            ManualPage.Profile("01_Profile", "ProfileTeamProfileContainer"),
            ManualPage.Menu("02_SideMenu"),
            ManualPage.MenuItem("03_EditProfile", "ProfileMenu_Team_EditProfile", "ProfileSetupTeamNameEntry"),
            ManualPage.MenuItem("04_AccountSettings", "ProfileMenu_Team_AccountSettings", "AccountFirstNameEntry"),
            ManualPage.ProfileButton("05_Messages", "TeamProfileMessagesButton", "TeamsMessagesPage"),
            ManualPage.MenuItem("06_SearchPlayers", "ProfileMenu_Team_SearchPlayers", "PlayerSearch_SearchBar"),
            ManualPage.MenuItem("07_Tournament", "ProfileMenu_Team_Tournament", "Tournament_TitleEntry"),
            ManualPage.MenuItem("08_Tryouts", "ProfileMenu_Team_Tryouts", "TryOut_TeamView"),
            ManualPage.MenuItem("09_FindTrainer", "ProfileMenu_Team_FindTrainer", "TrainerResultsCollection", "TrainerSearchPage")
        });

        CaptureAccountScreens("Trainer", _session.Settings.QaLoginTrainerEmail, _session.Settings.QaLoginTrainerPassword, new[]
        {
            ManualPage.Profile("01_Profile", "ProfileTrainerProfileContainer"),
            ManualPage.Menu("02_SideMenu"),
            ManualPage.MenuItem("03_EditProfile", "ProfileMenu_Trainer_EditProfile", "ProfileSetupTrainerBirthdayPicker"),
            ManualPage.MenuItem("04_AccountSettings", "ProfileMenu_Trainer_AccountSettings", "AccountFirstNameEntry"),
            ManualPage.ProfileButton("05_Messages", "TrainerProfileMessagesButton", "TrainerMessagesPage"),
            ManualPage.ProfileButton("06_Cooperstown", "ProfileTrainerCooperstownButton", "CooperTownPage")
        });
    }

    private void CapturePublicScreens()
    {
        _session.RestartApp();
        _session.WaitForAccessibilityId("WelcomeLabel", 60);
        Save("00_Public_01_Welcome");

        _session.WaitForAccessibilityId("LoginButton", 20).Click();
        _session.WaitForAccessibilityId("LoginLabel", 30);
        Save("00_Public_02_Login");

        _session.RestartApp();
        NavigateToRegistration();
        _session.WaitForAccessibilityId("RegistrationLabel", 30);
        Save("00_Public_03_Registration");
    }

    private void CaptureAccountScreens(string accountType, string email, string password, IReadOnlyList<ManualPage> pages)
    {
        foreach (var page in pages)
        {
            LoginAs(accountType, email, password);
            Navigate(page);
            WaitForAny(page.ExpectedIds, 30, $"{accountType}_{page.Name}");
            Thread.Sleep(1200);
            Save($"{accountType}_{page.Name}");
        }
    }

    private void LoginAs(string accountType, string email, string password)
    {
        FillLogin(email, password);
        WaitForLoginSuccess(accountType);
    }

    private void Navigate(ManualPage page)
    {
        switch (page.Kind)
        {
            case ManualPageKind.Profile:
                return;
            case ManualPageKind.Menu:
                OpenSideMenu();
                return;
            case ManualPageKind.MenuItem:
                OpenSideMenuAndTap(page.ActionId);
                return;
            case ManualPageKind.ProfileButton:
                TapProfileButton(page.ActionId);
                return;
            default:
                throw new InvalidOperationException($"Unknown screenshot page kind '{page.Kind}'.");
        }
    }

    private void OpenSideMenu()
    {
        _session.WaitForAccessibilityId("SideMenuButton", 30).Click();
        _session.WaitForAccessibilityId("SideMenuScrollView", 15);
        Thread.Sleep(700);
    }

    private void OpenSideMenuAndTap(string menuItemId)
    {
        OpenSideMenu();
        if (!_session.IsAccessibilityIdVisible(menuItemId))
        {
            _session.TryScrollToAccessibilityId(menuItemId, 8);
        }

        _session.WaitForAccessibilityId(menuItemId, 20).Click();
    }

    private void TapProfileButton(string buttonId)
    {
        Assert.True(_session.TryScrollToAccessibilityId(buttonId, 10),
            $"Could not scroll to profile button '{buttonId}'.\n{_session.DumpVisibleElements()}");
        _session.WaitForAccessibilityId(buttonId, 20).Click();
    }

    private void WaitForAny(IReadOnlyList<string> accessibilityIds, int seconds, string pageName)
    {
        var end = DateTime.UtcNow.AddSeconds(seconds);
        while (DateTime.UtcNow < end)
        {
            foreach (var id in accessibilityIds)
            {
                if (_session.IsAccessibilityIdVisible(id) || _session.IsAccessibilityIdPresent(id))
                {
                    return;
                }
            }

            Thread.Sleep(500);
        }

        Assert.Fail($"Expected page '{pageName}' did not load. Expected one of: {string.Join(", ", accessibilityIds)}.\n{_session.DumpVisibleElements()}");
    }

    private void ResetPlatformFolder()
    {
        var directory = PlatformDirectory();
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }

        Directory.CreateDirectory(directory);
    }

    private void Save(string name)
    {
        var path = Path.Combine(PlatformDirectory(), $"{Sanitize(name)}.png");
        _session.Driver.GetScreenshot().SaveAsFile(path);
    }

    private static string PlatformDirectory() => Path.Combine(ScreenshotRoot, "iOS");

    private static string Sanitize(string name)
    {
        foreach (var invalid in Path.GetInvalidFileNameChars())
        {
            name = name.Replace(invalid, '_');
        }

        return name;
    }

    private sealed record ManualPage(
        string Name,
        ManualPageKind Kind,
        string ActionId,
        IReadOnlyList<string> ExpectedIds)
    {
        public static ManualPage Profile(string name, params string[] expectedIds) =>
            new(name, ManualPageKind.Profile, string.Empty, expectedIds);

        public static ManualPage Menu(string name) =>
            new(name, ManualPageKind.Menu, string.Empty, new[] { "SideMenuScrollView" });

        public static ManualPage MenuItem(string name, string actionId, params string[] expectedIds) =>
            new(name, ManualPageKind.MenuItem, actionId, expectedIds);

        public static ManualPage ProfileButton(string name, string actionId, params string[] expectedIds) =>
            new(name, ManualPageKind.ProfileButton, actionId, expectedIds);
    }

    private enum ManualPageKind
    {
        Profile,
        Menu,
        MenuItem,
        ProfileButton
    }
}
