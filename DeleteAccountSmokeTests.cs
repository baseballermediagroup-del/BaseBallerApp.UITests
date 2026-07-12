using OpenQA.Selenium.Appium;
using Xunit;

namespace BaseBallerApp.UITests;

/// <summary>
/// Suite: Delete Account
/// Run with: dotnet test --filter "TypeName=BaseBallerApp.UITests.DeleteAccountSmokeTests"
///
/// DESTRUCTIVE — deletes the QA accounts from the backend.
/// Run RegistrationSmokeTests AFTER this suite to recreate the accounts.
///
/// Order: Player → Team → Trainer (matches registration coverage order).
/// </summary>
[Collection("10-DeleteAccount")]
[Trait("Suite", "DeleteAccount")]
public sealed class DeleteAccountSmokeTests : SmokeTestBase, IClassFixture<UiTestSession>
{
    public DeleteAccountSmokeTests(UiTestSession session) : base(session) { }

    private void TapSideMenuItem(string automationId)
    {
        for (var attempt = 0; attempt < 8; attempt++)
        {
            if (_session.TapAccessibilityIdCenter(automationId))
            {
                return;
            }

            if (automationId == "ProfileMenu_DeleteAccount"
                && (_session.TapButtonByLabel("Delete Account")
                    || _session.TapButtonByLabel("Delete\nAccount")))
            {
                return;
            }

            var scrollViews = _session.Driver.FindElements(MobileBy.AccessibilityId("SideMenuScrollView"));
            if (scrollViews.Count > 0)
            {
                _session.Driver.ExecuteScript("mobile: scroll", new Dictionary<string, object>
                {
                    ["element"] = ((OpenQA.Selenium.Appium.AppiumElement)scrollViews[0]).Id,
                    ["direction"] = "down"
                });
                Thread.Sleep(500);
            }
        }

        Assert.Fail($"Side menu item '{automationId}' not found.\n{_session.DumpVisibleElements()}");
    }

    private void LoginAndOpenSideMenu(string email, string password)
    {
        FillLogin(email, password);
        WaitForLoginSuccess("DeleteAccount");
        Thread.Sleep(800);

        _session.WaitForAccessibilityId("SideMenuButton").Click();
        Thread.Sleep(1000);
        Assert.True(_session.Driver.FindElements(MobileBy.AccessibilityId("SideMenuScrollView")).Count > 0,
            $"Side menu did not open.\n{_session.DumpVisibleElements()}");
    }

    private void TapDeleteMenuItemAndConfirm(string email, string password, string deleteMenuItemId)
    {
        LoginAndOpenSideMenu(email, password);
        TapSideMenuItem(deleteMenuItemId);
        Thread.Sleep(1000);

        var deadline = DateTime.UtcNow.AddSeconds(15);
        while (DateTime.UtcNow < deadline)
        {
            if (IsLoginPageVisible())
            {
                return;
            }

            if (_session.TapButtonByLabel("Delete")
             || _session.TapButtonByLabel("Yes")
             || _session.TapButtonByLabel("OK"))
            {
                Thread.Sleep(1000);
                if (IsLoginPageVisible())
                {
                    return;
                }
            }

            Thread.Sleep(500);
        }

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
        Assert.Fail($"Login page did not appear after account deletion. Page source snippet:\n{snippet}");
    }

    // ── Player ───────────────────────────────────────────────────────────────

    [Fact]
    [Trait("Area", "DeleteAccount")]
    [Trait("AccountType", "Player")]
    public void Player_DeleteAccount_NavigatesTo_LoginPage()
    {
        TapDeleteMenuItemAndConfirm(
            _session.Settings.QaLoginPlayerEmail,
            _session.Settings.QaLoginPlayerPassword,
            "ProfileMenu_DeleteAccount");
        AssertReturnedToLoginPage();
    }

    // ── Team ─────────────────────────────────────────────────────────────────

    [Fact]
    [Trait("Area", "DeleteAccount")]
    [Trait("AccountType", "Team")]
    public void Team_DeleteAccount_NavigatesTo_LoginPage()
    {
        TapDeleteMenuItemAndConfirm(
            _session.Settings.QaLoginTeamEmail,
            _session.Settings.QaLoginTeamPassword,
            "ProfileMenu_DeleteAccount");
        AssertReturnedToLoginPage();
    }

    // ── Trainer ───────────────────────────────────────────────────────────────

    [Fact]
    [Trait("Area", "DeleteAccount")]
    [Trait("AccountType", "Trainer")]
    public void Trainer_DeleteAccount_NavigatesTo_LoginPage()
    {
        TapDeleteMenuItemAndConfirm(
            _session.Settings.QaLoginTrainerEmail,
            _session.Settings.QaLoginTrainerPassword,
            "ProfileMenu_DeleteAccount");
        AssertReturnedToLoginPage();
    }
}
