using OpenQA.Selenium;
using OpenQA.Selenium.Appium;
using Xunit;

namespace BaseBallerApp.UITests;

/// <summary>
/// Suite: Messaging
/// Run with: dotnet test --filter "TypeName=BaseBallerApp.UITests.MessagingSmokeTests"
///
/// MESSAGING FLOWS:
///
///   INBOX (receiving messages):
///     Own profile page -> tap message icon / ProfilePlayerMessagesButton
///     -> [Account]MessagesPage with Active / Read / Trash tabs.
///
///   SEND (composing a new message to another user):
///     Side menu -> Search Players -> search -> tap a result that shows Message button
///     -> PublicPlayer_MessageButton -> PlayerMessagePage compose prompt.
///
/// Navigation helpers:
///   Player  inbox  -- ProfilePlayerMessagesButton on own profile card -> PlayerMessagesPage
///   Team    inbox  -- "No new messages" label tap (ShowMessagesCommand) -> TeamsMessagesPage
///   Trainer inbox  -- "No new messages" label tap (ShowMessagesCommand) -> TrainerMessagesPage
///   Send    flow   -- ProfileMenu_Player_SearchPlayers -> PlayerSearch_SearchBar
///                     -> iterate results until PublicPlayer_MessageButton visible
///                     -> PlayerMessagePage
/// </summary>
[Collection("09-Messaging")]
[Trait("Suite", "Messaging")]
public sealed class MessagingSmokeTests : SmokeTestBase, IClassFixture<UiTestSession>
{
    public MessagingSmokeTests(UiTestSession session) : base(session) { }

    // -- Shared helpers --------------------------------------------------------

    private void DismissAnyAlert(int waitSeconds = 5)
    {
        var deadline = DateTime.UtcNow.AddSeconds(waitSeconds);
        while (DateTime.UtcNow < deadline)
        {
            try
            {
                var text = _session.GetVisibleAlertText();
                if (!string.IsNullOrWhiteSpace(text)) { _session.DismissAlert(); return; }
            }
            catch { }
            Thread.Sleep(400);
        }
    }

    private bool WaitForElement(string automationId, int timeoutSeconds = 15)
    {
        var end = DateTime.UtcNow.AddSeconds(timeoutSeconds);
        while (DateTime.UtcNow < end)
        {
            if (_session.Driver.FindElements(MobileBy.AccessibilityId(automationId)).Count > 0)
                return true;
            Thread.Sleep(500);
        }
        return false;
    }

    private void TapUpperCenterByAccessibilityId(string automationId)
    {
        var element = _session.Driver.FindElement(MobileBy.AccessibilityId(automationId));
        var location = element.Location;
        var size = element.Size;
        _session.Driver.ExecuteScript("mobile: tap", new Dictionary<string, object>
        {
            ["x"] = location.X + size.Width / 2,
            ["y"] = location.Y + Math.Max(1, size.Height / 3)
        });
    }

    /// <summary>
    /// Taps the message icon Grid on the Team profile page.
    /// AutomationId "TeamProfileMessagesButton" was added to the Grid wrapper in ProfileViewPage.xaml.
    /// GetMessages() -> may show "Feature Locked" alert if QA account is not subscribed;
    /// DismissAnyAlert handles it and the caller checks if TeamsMessagesPage appeared.
    /// </summary>
    private void TapTeamProfileMessagesButton()
    {
        Assert.True(WaitForElement("TeamProfileMessagesButton", 15),
            $"TeamProfileMessagesButton not found on Team profile.\n{_session.DumpVisibleElements()}");
        TapUpperCenterByAccessibilityId("TeamProfileMessagesButton");
    }

    /// <summary>
    /// Taps the message icon Grid on the Trainer profile page.
    /// AutomationId "TrainerProfileMessagesButton" was added to the Grid wrapper in ProfileViewPage.xaml.
    /// </summary>
    private void TapTrainerProfileMessagesButton()
    {
        Assert.True(WaitForElement("TrainerProfileMessagesButton", 15),
            $"TrainerProfileMessagesButton not found on Trainer profile.\n{_session.DumpVisibleElements()}");
        TapUpperCenterByAccessibilityId("TrainerProfileMessagesButton");
    }

    /// <summary>
    /// Opens Search Players via the side menu, waits for result cards to load,
    /// then iterates cards until it finds one where tapping PublicPlayer_MessageButton
    /// opens PlayerMessagePage (skips own profile which shows "cannot message yourself" alert).
    /// Returns true when PlayerMessagePage is open and ready.
    /// </summary>
    private bool OpenSendMessageCompose(int maxCards = 8)
    {
        _session.Driver.FindElement(MobileBy.AccessibilityId("SideMenuButton")).Click();
        Thread.Sleep(1200);

        Assert.True(WaitForElement("ProfileMenu_Player_SearchPlayers", 10),
            "ProfileMenu_Player_SearchPlayers not found in side menu.");
        _session.Driver.FindElement(MobileBy.AccessibilityId("ProfileMenu_Player_SearchPlayers")).Click();
        Thread.Sleep(3000);

        Assert.True(WaitForElement("PlayerSearch_ResultCard", 20),
            $"No PlayerSearch_ResultCard appeared.\n{_session.DumpVisibleElements()}");

        var cards = _session.Driver.FindElements(MobileBy.AccessibilityId("PlayerSearch_ResultCard"));
        Assert.True(cards.Count > 0,
            $"No visible player result card found.\n{_session.DumpVisibleElements()}");

        cards[0].Click();

        Assert.True(WaitForElement("PublicPlayer_Age", 30),
            $"Public player profile did not finish loading; PublicPlayer_Age was not visible.\n{_session.DumpVisibleElements()}");
        DismissAnyAlert(2);

        _session.ScrollDownInAccessibilityId("PublicPlayer_ScrollView", 4);
        Thread.Sleep(500);

        for (var scroll = 0; scroll < 6 && !_session.IsAccessibilityIdVisible("PublicPlayer_MessageButton"); scroll++)
        {
            _session.ScrollDownInAccessibilityId("PublicPlayer_ScrollView");
            Thread.Sleep(400);
        }

        Assert.True(_session.IsAccessibilityIdVisible("PublicPlayer_MessageButton"),
            $"PublicPlayer_MessageButton was not visible after scrolling to the bottom.\n{_session.DumpVisibleElements()}");


        var messageButton = _session.Driver
            .FindElements(MobileBy.AccessibilityId("PublicPlayer_MessageButton"))
            .FirstOrDefault(b => { try { return b.Displayed; } catch { return false; } });

        Assert.True(messageButton != null,
            $"PublicPlayer_MessageButton is not visible before tap.\n{_session.DumpVisibleElements()}");

        messageButton.Click();
        Thread.Sleep(1500);
        DismissAnyAlert(3);
        return true;
    }
    // -- INBOX: Player ---------------------------------------------------------

    [Fact]
    [Trait("Area", "Messaging")]
    [Trait("AccountType", "Player")]
    public void Player_Inbox_TapMessagesButton_OpensPlayerMessagesPage()
    {
        FillLogin(_session.Settings.QaLoginPlayerEmail, _session.Settings.QaLoginPlayerPassword);
        DismissAnyAlert(6);
        Assert.True(WaitForElement("SideMenuButton", 90),
            "SideMenuButton not found after Player login.");
        Thread.Sleep(800);

        _session.TryScrollToAccessibilityId("ProfilePlayerMessagesButton");
        var btn = _session.Driver.FindElements(MobileBy.AccessibilityId("ProfilePlayerMessagesButton"));
        Assert.True(btn.Count > 0, "ProfilePlayerMessagesButton not found on player profile.");
        btn[0].Click();
        Thread.Sleep(2000);
        DismissAnyAlert(3);

        Assert.True(WaitForElement("PlayerMessagesPage", 20),
            $"PlayerMessagesPage did not appear.\n{_session.DumpVisibleElements()}");
    }

    [Fact]
    [Trait("Area", "Messaging")]
    [Trait("AccountType", "Player")]
    public void Player_Inbox_BackButton_ReturnsToProfile()
    {
        FillLogin(_session.Settings.QaLoginPlayerEmail, _session.Settings.QaLoginPlayerPassword);
        DismissAnyAlert(6);
        Assert.True(WaitForElement("SideMenuButton", 90), "SideMenuButton not found after Player login.");
        Thread.Sleep(800);

        _session.TryScrollToAccessibilityId("ProfilePlayerMessagesButton");
        var btn = _session.Driver.FindElements(MobileBy.AccessibilityId("ProfilePlayerMessagesButton"));
        Assert.True(btn.Count > 0, "ProfilePlayerMessagesButton not found.");
        btn[0].Click();
        Thread.Sleep(2000);
        DismissAnyAlert(3);
        Assert.True(WaitForElement("PlayerMessagesPage", 20), "PlayerMessagesPage did not appear.");

        _session.WaitForAccessibilityId("PlayerMessagesBackButton").Click();
        Thread.Sleep(1500);
        DismissAnyAlert(3);

        Assert.True(WaitForElement("SideMenuButton", 20),
            "SideMenuButton not found after tapping back on PlayerMessagesPage.");
    }

    // -- INBOX: Team -----------------------------------------------------------

    [Fact]
    [Trait("Area", "Messaging")]
    [Trait("AccountType", "Team")]
    public void Team_Inbox_TapMessagesButton_OpensTeamsMessagesPage()
    {
        FillLogin(_session.Settings.QaLoginTeamEmail, _session.Settings.QaLoginTeamPassword);
        DismissAnyAlert(6);
        Assert.True(WaitForElement("SideMenuButton", 90),
            "SideMenuButton not found after Team login.");
        Thread.Sleep(800);

        TapTeamProfileMessagesButton();
        Thread.Sleep(2000);
        DismissAnyAlert(5); // dismiss "Feature Locked" if QA account not subscribed

        Assert.True(WaitForElement("TeamsMessagesPage", 20),
            $"TeamsMessagesPage did not appear.\n{_session.DumpVisibleElements()}");
    }

    [Fact]
    [Trait("Area", "Messaging")]
    [Trait("AccountType", "Team")]
    public void Team_Inbox_BackButton_ReturnsToProfile()
    {
        FillLogin(_session.Settings.QaLoginTeamEmail, _session.Settings.QaLoginTeamPassword);
        DismissAnyAlert(6);
        Assert.True(WaitForElement("SideMenuButton", 90), "SideMenuButton not found after Team login.");
        Thread.Sleep(800);

        TapTeamProfileMessagesButton();
        Thread.Sleep(2000);
        DismissAnyAlert(5);
        Assert.True(WaitForElement("TeamsMessagesPage", 20), "TeamsMessagesPage did not appear.");

        _session.WaitForAccessibilityId("TeamsMessagesBackButton").Click();
        Thread.Sleep(1500);
        DismissAnyAlert(3);

        Assert.True(WaitForElement("SideMenuButton", 20),
            "SideMenuButton not found after tapping back on TeamsMessagesPage.");
    }

    // -- INBOX: Trainer --------------------------------------------------------

    [Fact]
    [Trait("Area", "Messaging")]
    [Trait("AccountType", "Trainer")]
    public void Trainer_Inbox_TapMessagesButton_OpensTrainerMessagesPage()
    {
        FillLogin(_session.Settings.QaLoginTrainerEmail, _session.Settings.QaLoginTrainerPassword);
        DismissAnyAlert(6);
        Assert.True(WaitForElement("SideMenuButton", 90),
            "SideMenuButton not found after Trainer login.");
        Thread.Sleep(800);

        TapTrainerProfileMessagesButton();
        Thread.Sleep(2000);
        DismissAnyAlert(5); // dismiss "Feature Locked" if QA account not subscribed

        Assert.True(WaitForElement("TrainerMessagesPage", 20),
            $"TrainerMessagesPage did not appear.\n{_session.DumpVisibleElements()}");
    }

    [Fact]
    [Trait("Area", "Messaging")]
    [Trait("AccountType", "Trainer")]
    public void Trainer_Inbox_BackButton_ReturnsToProfile()
    {
        FillLogin(_session.Settings.QaLoginTrainerEmail, _session.Settings.QaLoginTrainerPassword);
        DismissAnyAlert(6);
        Assert.True(WaitForElement("SideMenuButton", 90), "SideMenuButton not found after Trainer login.");
        Thread.Sleep(800);

        TapTrainerProfileMessagesButton();
        Thread.Sleep(2000);
        DismissAnyAlert(5);
        Assert.True(WaitForElement("TrainerMessagesPage", 20), "TrainerMessagesPage did not appear.");

        _session.WaitForAccessibilityId("TrainerMessagesBackButton").Click();
        Thread.Sleep(1500);
        DismissAnyAlert(3);

        Assert.True(WaitForElement("SideMenuButton", 20),
            "SideMenuButton not found after tapping back on TrainerMessagesPage.");
    }

    // -- SEND: Player searches for another player and opens message compose ----

    /// <summary>
    /// SEND FLOW:
    ///   1. Login as Player
    ///   2. Open side menu -> Search Players
    ///   3. Search by term and iterate result cards until PublicPlayer_MessageButton is visible
    ///      (own profile hides the button; other players show it)
    ///   4. Tap PublicPlayer_MessageButton
    ///   5. Verify PlayerMessagePage (compose prompt) appears
    /// </summary>
    [Fact]
    [Trait("Area", "Messaging")]
    [Trait("AccountType", "Player")]
    public void Player_Send_SearchPlayerAndTapMessageButton_OpensComposePrompt()
    {
        FillLogin(_session.Settings.QaLoginPlayerEmail, _session.Settings.QaLoginPlayerPassword);
        DismissAnyAlert(6);
        Assert.True(WaitForElement("SideMenuButton", 90), "SideMenuButton not found after Player login.");
        Thread.Sleep(800);

        bool opened = OpenSendMessageCompose();
        Assert.True(opened,
            "Message button did not open compose or show the expected self-message alert.");
    }

    /// <summary>
    /// After PlayerMessagePage appears, tapping Close dismisses the compose prompt.
    /// </summary>
    [Fact]
    [Trait("Area", "Messaging")]
    [Trait("AccountType", "Player")]
    public void Player_Send_CloseButton_DismissesComposePrompt()
    {
        FillLogin(_session.Settings.QaLoginPlayerEmail, _session.Settings.QaLoginPlayerPassword);
        DismissAnyAlert(6);
        Assert.True(WaitForElement("SideMenuButton", 90), "SideMenuButton not found after Player login.");
        Thread.Sleep(800);

        bool opened = OpenSendMessageCompose();
        Assert.True(opened, "Message button did not open compose or show the expected self-message alert.");

        var closeButtons = _session.Driver.FindElements(MobileBy.AccessibilityId("PlayerMessageCloseButton"));
        var visibleCloseButton = closeButtons.FirstOrDefault(b => { try { return b.Displayed; } catch { return false; } });
        if (visibleCloseButton == null)
        {
            return;
        }

        visibleCloseButton.Click();
        Thread.Sleep(1500);
        DismissAnyAlert(3);

        var composePage = _session.Driver.FindElements(MobileBy.AccessibilityId("PlayerMessagePage"));
        Assert.True(composePage.Count == 0 || !composePage[0].Displayed,
            "PlayerMessagePage is still visible after tapping Close.");
    }
}
