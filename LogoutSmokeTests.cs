using OpenQA.Selenium.Appium;
using Xunit;

namespace BaseBallerApp.UITests;

/// <summary>
/// Suite: Logout
/// Run with: dotnet test --filter "TypeName=BaseBallerApp.UITests.LogoutSmokeTests"
/// </summary>
[Collection("09zz-Logout")]
[Trait("Suite", "Logout")]
public sealed class LogoutSmokeTests : SmokeTestBase, IClassFixture<UiTestSession>
{
    public LogoutSmokeTests(UiTestSession session) : base(session) { }

    private void LoginAndOpenSideMenu(string email, string password)
    {
        FillLogin(email, password);
        WaitForLoginSuccess("Logout");
        Thread.Sleep(800);

        _session.WaitForAccessibilityId("SideMenuButton").Click();
        Thread.Sleep(1000);

        Assert.True(_session.Driver.FindElements(MobileBy.AccessibilityId("SideMenuScrollView")).Count > 0,
            $"Side menu did not open.\n{_session.DumpVisibleElements()}");
    }

    private void TapSideMenuItem(string automationId)
    {
        for (var attempt = 0; attempt < 8; attempt++)
        {
            var items = _session.Driver.FindElements(MobileBy.AccessibilityId(automationId));
            var visibleItem = items.FirstOrDefault(e => { try { return e.Displayed; } catch { return false; } }) ?? items.FirstOrDefault();
            if (visibleItem != null)
            {
                visibleItem.Click();
                return;
            }

            var scrollViews = _session.Driver.FindElements(MobileBy.AccessibilityId("SideMenuScrollView"));
            if (scrollViews.Count > 0)
            {
                _session.Driver.ExecuteScript("mobile: scroll", new Dictionary<string, object>
                {
                    ["element"] = ((AppiumElement)scrollViews[0]).Id,
                    ["direction"] = "down"
                });
                Thread.Sleep(500);
            }
        }

        Assert.Fail($"Side menu item '{automationId}' not found.\n{_session.DumpVisibleElements()}");
    }

    private void TapLogoutMenuItem(string email, string password, string logoutMenuItemId)
    {
        LoginAndOpenSideMenu(email, password);
        TapSideMenuItem(logoutMenuItemId);
        AssertReturnedToLoginPage();
    }

    private bool IsLoginPageVisible()
    {
        return _session.IsAccessibilityIdVisible("WelcomeLabel")
            || _session.IsAccessibilityIdVisible("LoginLabel")
            || _session.IsAccessibilityIdVisible("RegisterButton")
            || _session.IsAccessibilityIdVisible("LoginButton");
    }

    private void AssertReturnedToLoginPage()
    {
        for (int i = 0; i < 60; i++)
        {
            if (IsLoginPageVisible())
            {
                return;
            }

            Thread.Sleep(1000);
        }

        var src = _session.Driver.PageSource ?? "(null)";
        var snippet = src.Length > 3000 ? src.Substring(0, 3000) : src;
        Assert.Fail($"Login page did not appear after logout. Page source snippet:\n{snippet}");
    }

    [Fact]
    [Trait("Area", "Logout")]
    [Trait("AccountType", "Player")]
    public void Player_Logout_NavigatesTo_LoginPage()
    {
        TapLogoutMenuItem(
            _session.Settings.QaLoginPlayerEmail,
            _session.Settings.QaLoginPlayerPassword,
            "ProfileMenu_Player_Logout");
        AssertReturnedToLoginPage();
    }

    [Fact]
    [Trait("Area", "Logout")]
    [Trait("AccountType", "Team")]
    public void Team_Logout_NavigatesTo_LoginPage()
    {
        TapLogoutMenuItem(
            _session.Settings.QaLoginTeamEmail,
            _session.Settings.QaLoginTeamPassword,
            "ProfileMenu_Team_Logout");
        AssertReturnedToLoginPage();
    }

    [Fact]
    [Trait("Area", "Logout")]
    [Trait("AccountType", "Trainer")]
    public void Trainer_Logout_NavigatesTo_LoginPage()
    {
        TapLogoutMenuItem(
            _session.Settings.QaLoginTrainerEmail,
            _session.Settings.QaLoginTrainerPassword,
            "ProfileMenu_Trainer_Logout");
        AssertReturnedToLoginPage();
    }
}
