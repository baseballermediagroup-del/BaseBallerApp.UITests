using OpenQA.Selenium;
using OpenQA.Selenium.Appium;
using Xunit;

namespace BaseBallerApp.UITests;

[Collection("08-TeamFeatures")]
[Trait("Suite", "SubscriptionGate")]
public sealed class SubscriptionGateSmokeTests : SmokeTestBase, IClassFixture<UiTestSession>
{
    public SubscriptionGateSmokeTests(UiTestSession session) : base(session) { }

    [SubscriptionCheckFact]
    [Trait("Area", "Subscription")]
    [Trait("Feature", "TeamAds")]
    public void UnsubscribedTeam_Login_ShowsAdAndSubscribeMenuItem()
    {
        SkipIfSubscriptionChecksDisabled();

        LoginAsUnsubscribedTeam();

        Assert.True(WaitForElement("AdCloseButton", 20) || WaitForElement("AdCaptionLabel", 2),
            $"Unsubscribed team did not show the ad popup.\n{_session.DumpVisibleElements()}");

        CloseAdIfVisible();
        OpenSideMenu();

        Assert.True(WaitForMenuItem("ProfileMenu_Team_Subscribe"),
            "Unsubscribed team should see the Subscribe menu item.");
        Assert.False(_session.IsAccessibilityIdPresent("ProfileMenu_Team_CancelSubscription"),
            "Unsubscribed team should not see Cancel Subscription.");
    }

    [SubscriptionCheckFact]
    [Trait("Area", "Subscription")]
    [Trait("Feature", "TeamFeatureLock")]
    public void UnsubscribedTeam_SearchPlayers_ShowsFeatureLockedAlert()
    {
        SkipIfSubscriptionChecksDisabled();

        LoginAsUnsubscribedTeam();
        CloseAdIfVisible();

        TapMenuItem("ProfileMenu_Team_SearchPlayers");

        Assert.True(WaitForAlertContaining("Feature Locked", 20),
            $"Search Players should be locked for an unsubscribed team.\n{_session.DumpVisibleElements()}");
        _session.DismissAlert();
    }

    [SubscriptionCheckFact]
    [Trait("Area", "Subscription")]
    [Trait("Feature", "TrainerAds")]
    public void UnsubscribedTrainer_Login_ShowsAdAndSubscribeMenuItem()
    {
        SkipIfSubscriptionChecksDisabled();

        LoginAsUnsubscribedTrainer();

        Assert.True(WaitForElement("AdCloseButton", 20) || WaitForElement("AdCaptionLabel", 2),
            $"Unsubscribed trainer did not show the ad popup.\n{_session.DumpVisibleElements()}");

        CloseAdIfVisible();
        OpenSideMenu();

        Assert.True(WaitForMenuItem("ProfileMenu_Trainer_Subscribe"),
            "Unsubscribed trainer should see the Subscribe menu item.");
        Assert.False(_session.IsAccessibilityIdPresent("ProfileMenu_Trainer_CancelSubscription"),
            "Unsubscribed trainer should not see Cancel Subscription.");
    }

    [SubscriptionCheckFact]
    [Trait("Area", "Subscription")]
    [Trait("Feature", "TrainerFeatureLock")]
    public void UnsubscribedTrainer_Messages_ShowsFeatureLockedAlert()
    {
        SkipIfSubscriptionChecksDisabled();

        LoginAsUnsubscribedTrainer();
        CloseAdIfVisible();

        _session.TryScrollToAccessibilityId("TrainerProfileMessagesButton", 4);
        _session.WaitForAccessibilityId("TrainerProfileMessagesButton", 15).Click();

        Assert.True(WaitForAlertContaining("Feature Locked", 20),
            $"Trainer messages should be locked for an unsubscribed trainer.\n{_session.DumpVisibleElements()}");
        _session.DismissAlert();
    }

    private void LoginAsUnsubscribedTeam()
    {
        FillLogin(_session.Settings.QaUnsubscribedTeamEmail, _session.Settings.QaUnsubscribedTeamPassword);
        WaitForLoginSuccess("Unsubscribed Team");
    }

    private void LoginAsUnsubscribedTrainer()
    {
        FillLogin(_session.Settings.QaUnsubscribedTrainerEmail, _session.Settings.QaUnsubscribedTrainerPassword);
        WaitForLoginSuccess("Unsubscribed Trainer");
    }

    private bool WaitForElement(string automationId, int timeoutSeconds)
    {
        var deadline = DateTime.UtcNow.AddSeconds(timeoutSeconds);
        while (DateTime.UtcNow < deadline)
        {
            if (_session.IsAccessibilityIdVisible(automationId) || _session.IsAccessibilityIdPresent(automationId))
            {
                return true;
            }

            Thread.Sleep(500);
        }

        return false;
    }

    private void CloseAdIfVisible()
    {
        if (!WaitForElement("AdCloseButton", 8))
        {
            return;
        }

        _session.WaitForAccessibilityId("AdCloseButton", 10).Click();
        Thread.Sleep(800);
    }

    private void OpenSideMenu()
    {
        _session.WaitForAccessibilityId("SideMenuButton", 20).Click();
        _session.WaitForAccessibilityId("SideMenuScrollView", 15);
    }

    private bool WaitForMenuItem(string automationId)
    {
        if (_session.IsAccessibilityIdPresent(automationId))
        {
            return true;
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

        return _session.IsAccessibilityIdPresent(automationId);
    }

    private void TapMenuItem(string automationId)
    {
        OpenSideMenu();
        Assert.True(WaitForMenuItem(automationId), $"Menu item '{automationId}' was not found.");
        _session.WaitForAccessibilityId(automationId, 10).Click();
    }

    private bool WaitForAlertContaining(string text, int timeoutSeconds)
    {
        var deadline = DateTime.UtcNow.AddSeconds(timeoutSeconds);
        while (DateTime.UtcNow < deadline)
        {
            var alert = _session.GetVisibleAlertText();
            if (!string.IsNullOrWhiteSpace(alert) &&
                alert.Contains(text, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            Thread.Sleep(500);
        }

        return false;
    }
}
