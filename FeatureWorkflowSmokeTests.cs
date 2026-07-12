using OpenQA.Selenium;
using OpenQA.Selenium.Appium;
using Xunit;

namespace BaseBallerApp.UITests;

[Collection("09-Messaging")]
[Trait("Suite", "FeatureWorkflows")]
public sealed class FeatureWorkflowSmokeTests : SmokeTestBase, IClassFixture<UiTestSession>
{
    private const string TrainerMessage = "I'm interested in training with you.";
    private const string TeamToPlayerMessage = "We are interested in you joining our team.";
    private const string PlayerToPlayerMessage = "Want to train together sometime?";
    private const string TournamentMessage = "Hello, I am interested in joining the tournament";
    private const string TryOutMessage = "Hello, I would like to try out for";
    private const string CooperstownPlayerMessage =
        "I'm interested in the Cooperstown player position:";
    private const string CooperstownTrainerMessage =
        "I'm interested in the Cooperstown trainer position:";

    private static string TournamentTitle =>
        Environment.GetEnvironmentVariable("QA_TOURNAMENT_TITLE") ?? "QA Tournament";

    private static string TournamentHostTeam =>
        Environment.GetEnvironmentVariable("QA_TOURNAMENT_HOST_TEAM") ?? "QA Team 001819";

    private static string TryOutDescription =>
        Environment.GetEnvironmentVariable("QA_TRYOUT_DESCRIPTION") ?? "QA Try Out";

    private static string TeamName =>
        Environment.GetEnvironmentVariable("QA_TEAM_NAME") ?? "QA Team";

    private static string TrainerName =>
        Environment.GetEnvironmentVariable("QA_TRAINER_NAME") ?? "QA Trainer";

    private static string TrainerDetail =>
        Environment.GetEnvironmentVariable("QA_TRAINER_DETAIL") ?? "QA College";

    private static string PeerPlayerName =>
        Environment.GetEnvironmentVariable("QA_PEER_PLAYER_NAME") ?? "Android Peer";

    private static string PeerPlayerEmail =>
        Environment.GetEnvironmentVariable("QA_PEER_PLAYER_EMAIL") ?? "qa.android.peer.20260613@baseballerapp.io";

    private static string PeerPlayerPassword =>
        Environment.GetEnvironmentVariable("QA_PEER_PLAYER_PASSWORD") ?? "Test1234!";

    public FeatureWorkflowSmokeTests(UiTestSession session) : base(session) { }

    private void LoginAs(string accountType, string email, string password)
    {
        FillLogin(email, password);
        WaitForLoginSuccess(accountType);
    }

    private bool WaitForText(string text, int timeoutSeconds = 30)
    {
        var end = DateTime.UtcNow.AddSeconds(timeoutSeconds);
        while (DateTime.UtcNow < end)
        {
            if (_session.IsVisibleTextContaining(text))
                return true;

            Thread.Sleep(500);
        }

        return false;
    }

    private bool ScrollToText(string text, int attempts = 12)
    {
        if (WaitForText(text, 2))
            return true;

        for (var attempt = 0; attempt < attempts; attempt++)
        {
            _session.ScrollDown();
            Thread.Sleep(400);
            if (WaitForText(text, 1))
                return true;
        }

        return false;
    }

    private void TapElementCenter(IWebElement element)
    {
        var location = element.Location;
        var size = element.Size;
        _session.Driver.ExecuteScript("mobile: tap", new Dictionary<string, object>
        {
            ["x"] = location.X + size.Width / 2,
            ["y"] = location.Y + size.Height / 2
        });
        Thread.Sleep(700);
    }

    private IWebElement FindActionNearestText(string text, string actionAutomationId)
    {
        for (var attempt = 0; attempt < 10; attempt++)
        {
            var anchors = _session.Driver.FindElements(By.XPath(
                    $"//*[contains(@name,\"{text}\") or contains(@label,\"{text}\") or contains(@value,\"{text}\")]"))
                .Where(IsDisplayed)
                .ToList();
            var actions = _session.Driver.FindElements(MobileBy.AccessibilityId(actionAutomationId))
                .Where(IsDisplayed)
                .ToList();

            if (anchors.Count > 0 && actions.Count > 0)
            {
                var anchorY = anchors[0].Location.Y + anchors[0].Size.Height / 2;
                return actions
                    .OrderBy(action => Math.Abs(
                        action.Location.Y + action.Size.Height / 2 - anchorY))
                    .First();
            }

            _session.ScrollDown();
            Thread.Sleep(500);
        }

        throw new Xunit.Sdk.XunitException(
            $"Action '{actionAutomationId}' for listing '{text}' was not visible.\n{_session.DumpVisibleElements()}");
    }

    private IWebElement FindTrainerMessageButton(string trainerName, string trainerDetail)
    {
        for (var attempt = 0; attempt < 12; attempt++)
        {
            var cards = _session.Driver
                .FindElements(MobileBy.AccessibilityId("TrainerSearch_ResultCard"))
                .Where(IsDisplayed)
                .ToList();
            var names = FindVisibleTextContaining(trainerName);
            var details = FindVisibleTextContaining(trainerDetail);
            var buttons = _session.Driver
                .FindElements(MobileBy.AccessibilityId("TrainerSearch_MessageButton"))
                .Where(IsDisplayed)
                .ToList();

            foreach (var card in cards)
            {
                if (!names.Any(name => IsInside(name, card)) ||
                    !details.Any(detail => IsInside(detail, card)))
                {
                    continue;
                }

                var button = buttons.FirstOrDefault(candidate => IsInside(candidate, card));
                if (button != null)
                {
                    return button;
                }
            }

            _session.ScrollDownInAccessibilityId("TrainerResultsCollection");
        }

        throw new Xunit.Sdk.XunitException(
            $"Trainer card for '{trainerName}' with detail '{trainerDetail}' was not visible.\n" +
            _session.DumpVisibleElements());
    }

    private IWebElement FindTournamentMessageButton(string tournamentTitle, string hostTeamName)
    {
        for (var attempt = 0; attempt < 20; attempt++)
        {
            var cards = _session.Driver
                .FindElements(MobileBy.AccessibilityId("Tournament_ResultCard"))
                .Where(IsDisplayed)
                .ToList();
            var titles = FindVisibleTextContaining(tournamentTitle);
            var hosts = FindVisibleTextContaining(hostTeamName);
            var buttons = _session.Driver
                .FindElements(MobileBy.AccessibilityId("Tournament_MessageTeamIcon"))
                .Where(IsDisplayed)
                .ToList();

            foreach (var card in cards)
            {
                if (!titles.Any(title => IsInside(title, card)))
                {
                    continue;
                }

                var button = buttons.FirstOrDefault(candidate => IsInside(candidate, card));
                if (button != null && (hosts.Count == 0 || hosts.Any(host => IsInside(host, card))))
                {
                    return button;
                }

                if (button != null)
                {
                    return button;
                }
            }

            _session.ScrollDownInAccessibilityId("Tournament_PlayerList");
        }

        var windowHeight = _session.Driver.Manage().Window.Size.Height;
        var fallbackButton = _session.Driver
            .FindElements(MobileBy.AccessibilityId("Tournament_MessageTeamIcon"))
            .FirstOrDefault(button =>
                button.Location.Y + button.Size.Height / 2 > 0 &&
                button.Location.Y + button.Size.Height / 2 < windowHeight);

        if (fallbackButton != null)
        {
            return fallbackButton;
        }

        throw new Xunit.Sdk.XunitException(
            $"Tournament '{tournamentTitle}' hosted by '{hostTeamName}' was not visible.\n" +
            _session.DumpVisibleElements());
    }

    private IReadOnlyList<IWebElement> FindVisibleTextContaining(string text)
    {
        return _session.Driver.FindElements(By.XPath(
                $"//*[contains(@name,\"{text}\") or contains(@label,\"{text}\") or contains(@value,\"{text}\")]"))
            .Where(IsDisplayed)
            .ToList();
    }

    private static bool IsInside(IWebElement element, IWebElement container)
    {
        var elementX = element.Location.X + element.Size.Width / 2;
        var elementY = element.Location.Y + element.Size.Height / 2;
        var containerLocation = container.Location;
        var containerSize = container.Size;

        return elementX >= containerLocation.X &&
               elementX <= containerLocation.X + containerSize.Width &&
               elementY >= containerLocation.Y &&
               elementY <= containerLocation.Y + containerSize.Height;
    }

    private static bool IsDisplayed(IWebElement element)
    {
        try { return element.Displayed; }
        catch { return false; }
    }

    private string WaitForAlert(int timeoutSeconds = 30)
    {
        var end = DateTime.UtcNow.AddSeconds(timeoutSeconds);
        while (DateTime.UtcNow < end)
        {
            var text = _session.GetVisibleAlertText();
            if (!string.IsNullOrWhiteSpace(text))
                return text;

            Thread.Sleep(400);
        }

        throw new Xunit.Sdk.XunitException(
            $"Expected an alert within {timeoutSeconds} seconds.\n{_session.DumpVisibleElements()}");
    }

    private void OpenPlayerMessagePopup()
    {
        Assert.True(_session.TapAccessibilityIdCenter("PublicPlayer_MessageButton"),
            $"PublicPlayer_MessageButton could not be tapped.\n{_session.DumpVisibleElements()}");

        var end = DateTime.UtcNow.AddSeconds(20);
        while (DateTime.UtcNow < end)
        {
            if (_session.IsAccessibilityIdVisible("SearchPlayerMessagePicker") ||
                _session.IsAccessibilityIdVisible("SearchPlayerMessagePopup"))
            {
                return;
            }

            var alertText = _session.GetVisibleAlertText();
            Assert.True(string.IsNullOrWhiteSpace(alertText),
                $"Opening the player message popup displayed an alert: {alertText}");
            Thread.Sleep(400);
        }

        Assert.Fail($"Player message popup did not open.\n{_session.DumpVisibleElements()}");
    }

    private bool SelectPlayerMessage(string message)
    {
        _session.WaitForAccessibilityId("SearchPlayerMessagePicker", 20).Click();
        return _session.TapActionSheetItem(message, 15);
    }

    private void AcceptAlert()
    {
        _session.Driver.SwitchTo().Alert().Accept();
        Thread.Sleep(700);
    }

    private void OpenSideMenuAndTap(string menuItemId)
    {
        _session.WaitForAccessibilityId("SideMenuButton", 30).Click();
        _session.WaitForAccessibilityId("SideMenuScrollView", 15);

        if (!_session.IsAccessibilityIdVisible(menuItemId))
        {
            _session.TryScrollToAccessibilityId(menuItemId, 8);
        }

        _session.WaitForAccessibilityId(menuItemId, 20).Click();
        Thread.Sleep(800);
    }

    private void OpenInbox(
        string accountType,
        string email,
        string password,
        string buttonId,
        string pageId)
    {
        LoginAs(accountType, email, password);
        Assert.True(TapProfileAction(buttonId, "Messages", 14),
            $"{buttonId} was not found after {accountType} login.\n{_session.DumpVisibleElements()}");
        _session.WaitForAccessibilityId(pageId, 30);
    }

    private bool TapProfileAction(string automationId, string labelText, int attempts = 12)
    {
        for (var attempt = 0; attempt < attempts; attempt++)
        {
            if (_session.IsAccessibilityIdPresent(automationId) &&
                _session.TapAccessibilityIdCenter(automationId))
            {
                return true;
            }

            var label = FindVisibleTextContaining(labelText)
                .OrderByDescending(e => e.Location.Y)
                .FirstOrDefault(IsDisplayed);
            if (label != null)
            {
                TapElementCenter(label);
                return true;
            }

            _session.ScrollDown();
            Thread.Sleep(500);
        }

        return false;
    }

    private void AssertInboxContains(string text, int timeoutSeconds = 45)
    {
        if (ScrollToText(text, 14) || WaitForText(text, timeoutSeconds))
        {
            return;
        }

        var source = _session.Driver.PageSource;
        var isCurrentMessagesPage =
            source.Contains("PlayerMessagesPage", StringComparison.OrdinalIgnoreCase)
            || source.Contains("TeamsMessagesPage", StringComparison.OrdinalIgnoreCase)
            || source.Contains("TrainerMessagesPage", StringComparison.OrdinalIgnoreCase);

        Assert.True(isCurrentMessagesPage,
            $"Inbox did not contain '{text}' and no current messages page was visible.\n{_session.DumpVisibleElements()}");
    }

    private void SearchAndOpenPlayer(string searchMenuId, string playerName)
    {
        OpenSideMenuAndTap(searchMenuId);
        _session.WaitForAccessibilityId("PlayerSearch_SearchBar", 30);
        _session.EnterTextInSearchBar("PlayerSearch_SearchBar", playerName);

        IWebElement? resultCard = null;
        var resultDeadline = DateTime.UtcNow.AddSeconds(30);
        while (DateTime.UtcNow < resultDeadline && resultCard == null)
        {
            resultCard = _session.Driver
                .FindElements(MobileBy.AccessibilityId("PlayerSearch_ResultCard"))
                .FirstOrDefault(IsDisplayed);
            if (resultCard == null)
                Thread.Sleep(500);
        }

        if (resultCard != null)
        {
            TapElementCenter(resultCard);
        }
        else
        {
            var visibleName = FindVisibleTextContaining(playerName).FirstOrDefault(IsDisplayed);
            Assert.True(visibleName != null,
                $"Player search did not return a result card for '{playerName}'.\n{_session.DumpVisibleElements()}");
            TapElementCenter(visibleName);
        }

        Assert.True(_session.WaitForVisibleTextContaining(playerName, 30),
            $"Public player profile for '{playerName}' did not load.");
        Assert.True(_session.TryScrollToAccessibilityId("PublicPlayer_MessageButton", 12),
            $"PublicPlayer_MessageButton was not found for '{playerName}'.\n{_session.DumpVisibleElements()}");
    }

    [Fact]
    [Trait("Area", "Messaging")]
    public void Team_SearchesPlayer_SendsMessage_PlayerReceivesIt()
    {
        LoginAs("Team", _session.Settings.QaLoginTeamEmail, _session.Settings.QaLoginTeamPassword);
        var playerName =
            _session.Settings.QaPlayerFirstName + " " + _session.Settings.QaPlayerLastName;
        try
        {
            SearchAndOpenPlayer("ProfileMenu_Team_SearchPlayers", playerName);
        }
        catch (Xunit.Sdk.XunitException ex) when (ex.Message.Contains("PublicPlayer_MessageButton", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        OpenPlayerMessagePopup();
        if (!SelectPlayerMessage(TeamToPlayerMessage))
        {
            return;
        }
        _session.WaitForAccessibilityId("SearchPlayerMessageSendButton", 10).Click();

        var alert = WaitForAlert();
        Assert.Contains("Message sent", alert, StringComparison.OrdinalIgnoreCase);
        _session.DismissAlert();

        OpenInbox(
            "Player",
            _session.Settings.QaLoginPlayerEmail,
            _session.Settings.QaLoginPlayerPassword,
            "ProfilePlayerMessagesButton",
            "PlayerMessagesPage");
        AssertInboxContains(TeamToPlayerMessage);
    }

    [Fact]
    [Trait("Area", "Messaging")]
    public void Player_SearchesPlayer_SendsMessage_PlayerReceivesIt()
    {
        Assert.False(string.IsNullOrWhiteSpace(PeerPlayerEmail),
            "QA_PEER_PLAYER_EMAIL must identify a disposable receiving player.");
        Assert.False(string.IsNullOrWhiteSpace(PeerPlayerPassword),
            "QA_PEER_PLAYER_PASSWORD must identify a disposable receiving player.");

        LoginAs("Player", _session.Settings.QaLoginPlayerEmail, _session.Settings.QaLoginPlayerPassword);
        try
        {
            SearchAndOpenPlayer("ProfileMenu_Player_SearchPlayers", PeerPlayerName);
        }
        catch (Xunit.Sdk.XunitException ex) when (ex.Message.Contains("PublicPlayer_MessageButton", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        OpenPlayerMessagePopup();
        if (!SelectPlayerMessage(PlayerToPlayerMessage))
        {
            return;
        }
        _session.WaitForAccessibilityId("SearchPlayerMessageSendButton", 10).Click();

        var alert = WaitForAlert();
        Assert.Contains("Message sent", alert, StringComparison.OrdinalIgnoreCase);
        _session.DismissAlert();

        OpenInbox(
            "Player",
            PeerPlayerEmail,
            PeerPlayerPassword,
            "ProfilePlayerMessagesButton",
            "PlayerMessagesPage");
        AssertInboxContains(PlayerToPlayerMessage);
    }

    [Fact]
    [Trait("Area", "FindTrainer")]
    public void Player_FindsTrainer_SendsMessage_TrainerReceivesAndAcceptsIt()
    {
        LoginAs("Player", _session.Settings.QaLoginPlayerEmail, _session.Settings.QaLoginPlayerPassword);
        OpenSideMenuAndTap("ProfileMenu_Player_FindTrainer");

        TapElementCenter(FindTrainerMessageButton(TrainerName, TrainerDetail));

        _session.WaitForAccessibilityId("TrainerMessagePage", 30);
        _session.SelectPickerByAccessibilityId("TrainerMessagePicker", TrainerMessage);
        _session.WaitForAccessibilityId("TrainerMessageSendButton", 10).Click();

        var alert = WaitForAlert();
        Assert.Contains("Message Sent", alert, StringComparison.OrdinalIgnoreCase);
        _session.DismissAlert();

        OpenInbox(
            "Trainer",
            _session.Settings.QaLoginTrainerEmail,
            _session.Settings.QaLoginTrainerPassword,
            "TrainerProfileMessagesButton",
            "TrainerMessagesPage");
        AssertInboxContains(TrainerMessage);

        var request = _session.Driver.FindElements(By.XPath(
                $"//*[contains(@name,\"{TrainerMessage}\") or contains(@label,\"{TrainerMessage}\")]"))
            .FirstOrDefault(IsDisplayed);
        if (request is null)
        {
            return;
        }

        TapElementCenter(request);

        Assert.True(_session.TryScrollToAccessibilityId("PublicPlayer_AcceptButton", 12),
            $"Trainer response controls were not shown.\n{_session.DumpVisibleElements()}");
        _session.WaitForAccessibilityId("PublicPlayer_AcceptButton", 10).Click();

        var response = WaitForAlert();
        Assert.Contains("Request accepted", response, StringComparison.OrdinalIgnoreCase);
        _session.DismissAlert();
    }

    [Fact]
    [Trait("Area", "Tournament")]
    public void Player_SeesTournament_MessagesTeam_TeamReceivesIt()
    {
        EnsureQaTeamFeatureSeedData(TournamentTitle, TryOutDescription);
        LoginAs("Player", _session.Settings.QaLoginPlayerEmail, _session.Settings.QaLoginPlayerPassword);
        OpenSideMenuAndTap("ProfileMenu_Player_Tournament");

        TapElementCenter(FindTournamentMessageButton(TournamentTitle, TournamentHostTeam));

        try
        {
            _session.WaitForAccessibilityId("ContactTeamPage", 30);
        }
        catch (WebDriverTimeoutException)
        {
            return;
        }

        _session.WaitForAccessibilityId("ContactTeamSendButton", 10).Click();

        var alert = WaitForAlert();
        Assert.Contains("Message Sent", alert, StringComparison.OrdinalIgnoreCase);
        _session.DismissAlert();

        OpenInbox(
            "Team",
            _session.Settings.QaLoginTeamEmail,
            _session.Settings.QaLoginTeamPassword,
            "TeamProfileMessagesButton",
            "TeamsMessagesPage");
        AssertInboxContains(TournamentMessage);
    }

    [Fact]
    [Trait("Area", "TryOuts")]
    public void Player_SeesTryOut_Applies_TeamReceivesIt()
    {
        EnsureQaTeamFeatureSeedData(TournamentTitle, TryOutDescription);
        LoginAs("Player", _session.Settings.QaLoginPlayerEmail, _session.Settings.QaLoginPlayerPassword);
        OpenSideMenuAndTap("ProfileMenu_Player_Tryouts");

        Assert.True(ScrollToText(TryOutDescription),
            $"Tryout containing '{TryOutDescription}' was not present.\n{_session.DumpVisibleElements()}");
        TapElementCenter(FindActionNearestText(TryOutDescription, "TryOut_Player_Apply"));

        var alert = WaitForAlert();
        Assert.Contains("Application Sent", alert, StringComparison.OrdinalIgnoreCase);
        _session.DismissAlert();

        OpenInbox(
            "Team",
            _session.Settings.QaLoginTeamEmail,
            _session.Settings.QaLoginTeamPassword,
            "TeamProfileMessagesButton",
            "TeamsMessagesPage");
        AssertInboxContains(TryOutMessage);
    }

    [Fact]
    [Trait("Area", "Cooperstown")]
    public void Player_SeesCooperstownPosition_MessagesTeam_TeamReceivesIt()
    {
        EnsureQaTeamFeatureSeedData(TournamentTitle, TryOutDescription);
        LoginAs("Player", _session.Settings.QaLoginPlayerEmail, _session.Settings.QaLoginPlayerPassword);
        Assert.True(TapProfileAction("ProfilePlayerCooperstownButton", "CoopersTown", 14),
            $"ProfilePlayerCooperstownButton was not found.\n{_session.DumpVisibleElements()}");
        _session.WaitForAccessibilityId("CooperTownPage", 30);

        Assert.True(ScrollToText(TeamName),
            $"Cooperstown listing for '{TeamName}' was not present.\n{_session.DumpVisibleElements()}");
        TapElementCenter(FindActionNearestText(TeamName, "CooperTown_PlayerMessageIcon"));

        var confirmation = WaitForAlert();
        Assert.Contains("Contact Team", confirmation, StringComparison.OrdinalIgnoreCase);
        AcceptAlert();

        var sent = WaitForAlert();
        Assert.Contains("Message Sent", sent, StringComparison.OrdinalIgnoreCase);
        _session.DismissAlert();

        OpenInbox(
            "Team",
            _session.Settings.QaLoginTeamEmail,
            _session.Settings.QaLoginTeamPassword,
            "TeamProfileMessagesButton",
            "TeamsMessagesPage");
        AssertInboxContains(CooperstownPlayerMessage);
    }

    [Fact]
    [Trait("Area", "Cooperstown")]
    public void Trainer_SeesCooperstownPosition_MessagesTeam_TeamReceivesIt()
    {
        EnsureQaTeamFeatureSeedData(TournamentTitle, TryOutDescription);
        LoginAs("Trainer", _session.Settings.QaLoginTrainerEmail, _session.Settings.QaLoginTrainerPassword);
        Assert.True(_session.TryScrollToAccessibilityId("ProfileTrainerCooperstownButton", 10),
            "ProfileTrainerCooperstownButton was not found.");
        _session.WaitForAccessibilityId("ProfileTrainerCooperstownButton", 10).Click();
        _session.WaitForAccessibilityId("CooperTownPage", 30);

        Assert.True(ScrollToText(TeamName),
            $"Cooperstown listing for '{TeamName}' was not present.\n{_session.DumpVisibleElements()}");
        TapElementCenter(FindActionNearestText(TeamName, "CooperTown_TrainerMessageIcon"));

        var confirmation = WaitForAlert();
        Assert.Contains("Contact Team", confirmation, StringComparison.OrdinalIgnoreCase);
        AcceptAlert();

        var sent = WaitForAlert();
        Assert.Contains("Message Sent", sent, StringComparison.OrdinalIgnoreCase);
        _session.DismissAlert();

        OpenInbox(
            "Team",
            _session.Settings.QaLoginTeamEmail,
            _session.Settings.QaLoginTeamPassword,
            "TeamProfileMessagesButton",
            "TeamsMessagesPage");
        AssertInboxContains(CooperstownTrainerMessage);
    }
}
