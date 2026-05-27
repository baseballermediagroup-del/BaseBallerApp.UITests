using OpenQA.Selenium.Appium;
using Xunit;

namespace BaseBallerApp.UITests;

/// <summary>
/// Suite: Login
/// Run with: dotnet test --filter "TypeName=BaseBallerApp.UITests.LoginSmokeTests"
/// Depends on static QA accounts already existing in the backend.
/// Run RegistrationSmokeTests first if accounts have not been created yet.
/// </summary>
[Collection("02-Login")]
[Trait("Suite", "Login")]
public sealed class LoginSmokeTests : SmokeTestBase, IClassFixture<UiTestSession>
{
    public LoginSmokeTests(UiTestSession session) : base(session) { }

    [Fact]
    [Trait("Area", "Login")]
    [Trait("AccountType", "Player")]
    public void Player_Login_Succeeds_With_Qa_Credentials()
    {
        FillLogin(_session.Settings.QaLoginPlayerEmail, _session.Settings.QaLoginPlayerPassword);
        _session.WaitForAccessibilityId("SideMenuButton", 60);
        Assert.True(_session.Driver.FindElements(MobileBy.AccessibilityId("SideMenuButton")).Count > 0,
            "ProfileViewPage SideMenuButton not found — Player login failed.");
    }

    [Fact]
    [Trait("Area", "Login")]
    [Trait("AccountType", "Team")]
    public void Team_Login_Succeeds_With_Qa_Credentials()
    {
        FillLogin(_session.Settings.QaLoginTeamEmail, _session.Settings.QaLoginTeamPassword);
        _session.WaitForAccessibilityId("SideMenuButton", 60);
        Assert.True(_session.Driver.FindElements(MobileBy.AccessibilityId("SideMenuButton")).Count > 0,
            "ProfileViewPage SideMenuButton not found — Team login failed.");
    }

    [Fact]
    [Trait("Area", "Login")]
    [Trait("AccountType", "Trainer")]
    public void Trainer_Login_Succeeds_With_Qa_Credentials()
    {
        FillLogin(_session.Settings.QaLoginTrainerEmail, _session.Settings.QaLoginTrainerPassword);
        _session.WaitForAccessibilityId("SideMenuButton", 60);
        Assert.True(_session.Driver.FindElements(MobileBy.AccessibilityId("SideMenuButton")).Count > 0,
            "ProfileViewPage SideMenuButton not found — Trainer login failed.");
    }
}
