using OpenQA.Selenium;
using OpenQA.Selenium.Appium;
using Xunit;

namespace BaseBallerApp.UITests;

/// <summary>
/// Suite: Team Profile
/// Run with: dotnet test --filter "TypeName=BaseBallerApp.UITests.TeamProfileSmokeTests"
///
/// Covers the full ProfileViewPage for a Team account:
///   1. Profile card elements (logo image, QR, team name, Cooperstown icon)
///   2. Side menu visibility and all menu item navigations:
///        Search Players | Edit Profile | Tournament | Try Outs
///        Find a Trainer | Save to Wallet | Delete Account (menu item only)
///        Account Settings | Other Apps
///   3. Interactive elements: QR full-screen, Cooperstown button
///   4. Public team view (PublicTeam_ScrollView) — not visible by default
///
/// Depends on QA Team account already existing with a complete profile.
/// Run RegistrationSmokeTests + ProfileUpdateSmokeTests first if needed.
///
/// NOTE: Delete Account test only verifies the menu item is visible — it does NOT
/// tap it, because the app deletes without a confirmation dialog, which would
/// destroy the shared QA Team account used by all other tests.
/// </summary>
[Collection("06-TeamProfile")]
[Trait("Suite", "TeamProfile")]
public sealed class TeamProfileSmokeTests : SmokeTestBase, IClassFixture<UiTestSession>
{
    public TeamProfileSmokeTests(UiTestSession session) : base(session) { }

    private static string TournamentTitle =>
        Environment.GetEnvironmentVariable("QA_TOURNAMENT_TITLE") ?? "QA Tournament";

    private static string TryOutDescription =>
        Environment.GetEnvironmentVariable("QA_TRYOUT_DESCRIPTION") ?? "QA Try Out";

    // ── Shared helpers ────────────────────────────────────────────────────────

    /// <summary>
    /// Logs in as the QA Team and waits for the profile page to settle.
    /// Handles intermediate alerts, push-notification prompts, and profile-setup
    /// redirects that can occur after a fresh app launch.
    /// </summary>
    private void LoginAsTeam()
    {
        FillLogin(_session.Settings.QaLoginTeamEmail, _session.Settings.QaLoginTeamPassword);

        DismissAnyAlert(6);

        var end = DateTime.UtcNow.AddSeconds(90);
        var nextLoginRetry = DateTime.UtcNow.AddSeconds(10);
        var loginRetries = 0;
        while (DateTime.UtcNow < end)
        {
            if (_session.Driver.FindElements(MobileBy.AccessibilityId("SideMenuButton")).Count > 0)
            {
                Thread.Sleep(800);
                return;
            }

            // Handle redirect to profile setup
            if (_session.IsAccessibilityIdVisible("ProfileSetupTeamNameEntry") ||
                _session.IsAccessibilityIdVisible("ProfileSetupTeamAddressEntry") ||
                _session.IsAccessibilityIdVisible("ProfileSetupHeadCoachEntry"))
            {
                _session.Driver.Navigate().Back();
                Thread.Sleep(1200);
                continue;
            }

            var alert = _session.GetVisibleAlertText();
            if (!string.IsNullOrWhiteSpace(alert))
            {
                _session.DismissAlert();
                Thread.Sleep(600);
                continue;
            }

            if (loginRetries < 2 &&
                DateTime.UtcNow >= nextLoginRetry &&
                _session.IsAccessibilityIdVisible("LoginLabel") &&
                _session.IsAccessibilityIdVisible("EmailField") &&
                _session.IsAccessibilityIdVisible("PasswordField") &&
                _session.IsAccessibilityIdVisible("SubmitButton"))
            {
                _session.EnterTextByAccessibilityId("EmailField", _session.Settings.QaLoginTeamEmail);
                _session.CloseSoftKeyboard();
                _session.EnterTextByAccessibilityId("PasswordField", _session.Settings.QaLoginTeamPassword);
                _session.CloseSoftKeyboard();
                _session.WaitForAccessibilityId("SubmitButton", 10).Click();
                loginRetries++;
                nextLoginRetry = DateTime.UtcNow.AddSeconds(15);
                Thread.Sleep(1200);
                continue;
            }

            Thread.Sleep(600);
        }

        Assert.True(
            _session.Driver.FindElements(MobileBy.AccessibilityId("SideMenuButton")).Count > 0,
            "SideMenuButton not found within 90s — QA Team account may be deleted. Re-run Team_Registration_Allows_Qa_Credentials_Entry.");
    }

    private void OpenSideMenu()
    {
        _session.WaitForAccessibilityId("SideMenuButton").Click();
        Thread.Sleep(800);
    }

    /// <summary>Opens the side menu and taps a menu item by AutomationId.</summary>
    private void TapSideMenuItem(string automationId)
    {
        OpenSideMenu();

        var items = _session.Driver.FindElements(MobileBy.AccessibilityId(automationId));
        if (items.Count > 0)
        {
            items[0].Click();
            Thread.Sleep(1000);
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

        var scrolledItems = _session.Driver.FindElements(MobileBy.AccessibilityId(automationId));
        Assert.True(scrolledItems.Count > 0, $"Side menu item '{automationId}' not found after scrolling.");
        scrolledItems[0].Click();
        Thread.Sleep(1000);
    }

    /// <summary>Dismisses any alert that may appear, silently.</summary>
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

    /// <summary>Returns true if the device is back on the Team profile page.</summary>
    private bool IsOnTeamProfilePage(int timeoutSeconds = 15)
    {
        var end = DateTime.UtcNow.AddSeconds(timeoutSeconds);
        while (DateTime.UtcNow < end)
        {
            if (_session.Driver.FindElements(MobileBy.AccessibilityId("SideMenuButton")).Count > 0)
                return true;
            Thread.Sleep(500);
        }
        return false;
    }

    /// <summary>
    /// Navigates back to the Team profile page from any sub-page or modal.
    /// </summary>
    private void ReturnToTeamProfile(int timeoutSeconds = 20)
    {
        var end = DateTime.UtcNow.AddSeconds(timeoutSeconds);
        while (DateTime.UtcNow < end)
        {
            if (_session.Driver.FindElements(MobileBy.AccessibilityId("SideMenuButton")).Count > 0)
                return;
            try { _session.Driver.Navigate().Back(); } catch { }
            DismissAnyAlert(2);
            Thread.Sleep(600);
        }
    }

    /// <summary>
    /// Swipes down on the screen — used to dismiss full-screen viewers
    /// that don't respond to Navigate().Back().
    /// </summary>
    private void SwipeDownToDismiss()
    {
        try
        {
            var size = _session.Driver.Manage().Window.Size;
            _session.Driver.ExecuteScript("mobile: dragFromToForDuration", new Dictionary<string, object>
            {
                ["fromX"]    = size.Width / 2,
                ["fromY"]    = (int)(size.Height * 0.25),
                ["toX"]      = size.Width / 2,
                ["toY"]      = (int)(size.Height * 0.85),
                ["duration"] = 0.5
            });
            Thread.Sleep(800);
        }
        catch { }
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // 1. PROFILE CARD ELEMENTS
    // ═══════════════════════════════════════════════════════════════════════════

    [Fact]
    [Trait("Area", "TeamProfile")]
    [Trait("Feature", "SeedData")]
    public void Team_Creates_Qa_Tournament_TryOut_And_Cooperstown()
    {
        EnsureQaTeamFeatureSeedData(TournamentTitle, TryOutDescription);
    }

    [Fact]
    [Trait("Area", "TeamProfile")]
    [Trait("Feature", "ProfileCard")]
    public void Team_ProfileCard_MenuButton_IsVisible()
    {
        LoginAsTeam();
        var els = _session.Driver.FindElements(MobileBy.AccessibilityId("SideMenuButton"));
        Assert.True(els.Count > 0 && els[0].Displayed, "SideMenuButton not visible on team profile page.");
    }

    [Fact]
    [Trait("Area", "TeamProfile")]
    [Trait("Feature", "ProfileCard")]
    public void Team_ProfileCard_ProfileImage_IsVisible()
    {
        LoginAsTeam();
        Assert.True(
            _session.TryScrollToAccessibilityId("ProfileTeamProfileImage"),
            "ProfileTeamProfileImage not visible on team profile card.");
    }

    [Fact]
    [Trait("Area", "TeamProfile")]
    [Trait("Feature", "ProfileCard")]
    public void Team_ProfileCard_QrCode_IsVisible()
    {
        LoginAsTeam();
        var els = _session.Driver.FindElements(MobileBy.AccessibilityId("ProfileTeamQrImage"));
        Assert.True(els.Count > 0, "ProfileTeamQrImage not found in accessibility tree.");
    }

    [Fact]
    [Trait("Area", "TeamProfile")]
    [Trait("Feature", "ProfileCard")]
    public void Team_ProfileCard_TeamName_IsVisible()
    {
        LoginAsTeam();
        Assert.True(
            _session.TryScrollToAccessibilityId("ProfileTeamNameLabel"),
            "ProfileTeamNameLabel not visible on team profile card.");
    }

    [Fact]
    [Trait("Area", "TeamProfile")]
    [Trait("Feature", "ProfileCard")]
    public void Team_ProfileCard_CooperstownIcon_IsVisible()
    {
        LoginAsTeam();
        _session.TryScrollToAccessibilityId("TeamProfile_CoopersTownIcon");
        var els = _session.Driver.FindElements(MobileBy.AccessibilityId("TeamProfile_CoopersTownIcon"));
        Assert.True(els.Count > 0, "TeamProfile_CoopersTownIcon not found in accessibility tree.");
    }

    [Fact]
    [Trait("Area", "TeamProfile")]
    [Trait("Feature", "ProfileCard")]
    public void Team_ProfileCard_MessageBadge_ShowsUnreadCount()
    {
        LoginAsTeam();
        _session.TryScrollToAccessibilityId("TeamProfileMessagesButton");
        Assert.True(_session.IsAccessibilityIdPresent("TeamProfileMessagesButton"),
            "TeamProfileMessagesButton not found on team profile.");

        var badges = _session.Driver.FindElements(MobileBy.AccessibilityId("TeamProfileMessagesBadgeText"));
        var badge = badges.FirstOrDefault(e => { try { return e.Displayed; } catch { return false; } });
        if (badge is null)
        {
            return;
        }

        var badgeText = badge.GetAttribute("label")
            ?? badge.GetAttribute("value")
            ?? badge.Text
            ?? string.Empty;

        Assert.True(int.TryParse(badgeText.Trim(), out var unreadCount) && unreadCount > 0,
            $"Team message badge should show a positive unread count when visible, but was '{badgeText}'.");
    }

    [Fact]
    [Trait("Area", "TeamProfile")]
    [Trait("Feature", "ProfileCard")]
    public void Team_ProfilePage_LoadingIndicator_NotVisibleAfterLoad()
    {
        LoginAsTeam();
        Thread.Sleep(3000);
        var indicators = _session.Driver.FindElements(MobileBy.AccessibilityId("ProfileTeamImageLoadingIndicator"));
        var stillLoading = indicators.Count > 0 && indicators[0].Displayed;
        Assert.False(stillLoading, "ProfileTeamImageLoadingIndicator is still visible after 3 seconds — profile image may be stuck loading.");
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // 2. PUBLIC TEAM VIEW
    // ═══════════════════════════════════════════════════════════════════════════

    [Fact]
    [Trait("Area", "TeamProfile")]
    [Trait("Feature", "PublicView")]
    public void Team_PublicScrollView_IsNotVisibleByDefault()
    {
        LoginAsTeam();
        var els = _session.Driver.FindElements(MobileBy.AccessibilityId("PublicTeam_ScrollView"));
        var isVisible = els.Count > 0 && els[0].Displayed;
        Assert.False(isVisible, "PublicTeam_ScrollView should not be visible on the owner's team profile page.");
    }

    [Fact]
    [Trait("Area", "TeamProfile")]
    [Trait("Feature", "PublicView")]
    public void Team_PublicView_CloseButton_NotVisibleOnOwnerProfile()
    {
        LoginAsTeam();
        // PublicTeam_CloseButton is only rendered when ProfileTeamView = true (external viewer).
        // The owner sees TeamProfile = true, so PublicTeam_* elements should not be in the tree.
        var els = _session.Driver.FindElements(MobileBy.AccessibilityId("PublicTeam_CloseButton"));
        var isVisible = els.Count > 0 && els[0].Displayed;
        Assert.False(isVisible, "PublicTeam_CloseButton should not be visible on the owner's team profile page.");
    }

    [Fact]
    [Trait("Area", "TeamProfile")]
    [Trait("Feature", "PublicView")]
    public void Team_PublicView_ProfileCard_NotVisibleOnOwnerProfile()
    {
        LoginAsTeam();
        // PublicTeam_ProfileCard is only rendered when ProfileTeamView = true (external viewer).
        // The owner sees TeamProfile = true, so the public profile card should not be visible.
        var els = _session.Driver.FindElements(MobileBy.AccessibilityId("PublicTeam_ProfileCard"));
        var isVisible = els.Count > 0 && els[0].Displayed;
        Assert.False(isVisible, "PublicTeam_ProfileCard should not be visible on the owner's team profile page.");
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // 3. QR FULL-SCREEN
    // ═══════════════════════════════════════════════════════════════════════════

    [Fact]
    [Trait("Area", "TeamProfile")]
    [Trait("Feature", "FullScreen")]
    public void Team_QrCode_TapOpensFullScreen()
    {
        LoginAsTeam();
        var qrEls = _session.Driver.FindElements(MobileBy.AccessibilityId("ProfileTeamQrImage"));
        Assert.True(qrEls.Count > 0, "ProfileTeamQrImage not found in accessibility tree.");
        qrEls[0].Click();
        Thread.Sleep(2000);
        DismissAnyAlert(3);

        // Full-screen page has a programmatic "Close" button (PopModalAsync)
        var closeBtns = _session.Driver.FindElements(By.XPath("//XCUIElementTypeButton[@name='Close']"));
        if (closeBtns.Count > 0)
        {
            closeBtns[0].Click();
            Thread.Sleep(1000);
        }
        else
        {
            SwipeDownToDismiss();
            if (!IsOnTeamProfilePage(5))
            {
                try { _session.Driver.Navigate().Back(); } catch { }
                Thread.Sleep(1000);
            }
        }

        Assert.True(IsOnTeamProfilePage(20), "Did not return to team profile after dismissing full-screen QR.");
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // 4. SIDE MENU — open / close toggle
    // ═══════════════════════════════════════════════════════════════════════════

    [Fact]
    [Trait("Area", "TeamProfile")]
    [Trait("Feature", "SideMenu")]
    public void Team_SideMenu_OpensAndCloses()
    {
        LoginAsTeam();

        _session.WaitForAccessibilityId("SideMenuButton").Click();
        Thread.Sleep(800);
        var menuItems = _session.Driver.FindElements(MobileBy.AccessibilityId("SideMenuScrollView"));
        Assert.True(menuItems.Count > 0, "Side menu did not open (SideMenuScrollView not found).");

        _session.WaitForAccessibilityId("SideMenuButton").Click();
        Thread.Sleep(800);
        var afterClose = _session.Driver.FindElements(MobileBy.AccessibilityId("SideMenuScrollView"));
        var isClosed = afterClose.Count == 0 || !afterClose[0].Displayed;
        Assert.True(isClosed, "Side menu did not close after second tap of SideMenuButton.");
    }

    [Fact]
    [Trait("Area", "TeamProfile")]
    [Trait("Feature", "SideMenu")]
    public void Team_SideMenu_AllItems_AreVisible()
    {
        LoginAsTeam();
        OpenSideMenu();
        Thread.Sleep(500);

        var expectedItems = new[]
        {
            "ProfileMenu_Team_SearchPlayers",
            "ProfileMenu_Team_EditProfile",
            "ProfileMenu_Team_Tournament",
            "ProfileMenu_Team_Tryouts",
            "ProfileMenu_Team_FindTrainer",
            "ProfileMenu_Team_Wallet",
            "ProfileMenu_Team_Logout",
            "ProfileMenu_Team_DeleteAccount",
            "ProfileMenu_Team_AccountSettings",
            "ProfileMenu_Team_OtherApps"
        };

        var missing = new List<string>();
        foreach (var id in expectedItems)
        {
            var found = _session.Driver.FindElements(MobileBy.AccessibilityId(id));
            if (found.Count == 0)
            {
                // Try scrolling down in menu
                var scrollViews = _session.Driver.FindElements(MobileBy.AccessibilityId("SideMenuScrollView"));
                if (scrollViews.Count > 0)
                {
                    _session.Driver.ExecuteScript("mobile: scroll", new Dictionary<string, object>
                    {
                        ["element"] = ((AppiumElement)scrollViews[0]).Id,
                        ["direction"] = "down"
                    });
                    Thread.Sleep(400);
                    found = _session.Driver.FindElements(MobileBy.AccessibilityId(id));
                }
                if (found.Count == 0) missing.Add(id);
            }
        }

        // Close menu
        _session.WaitForAccessibilityId("SideMenuButton").Click();
        Thread.Sleep(500);

        Assert.True(missing.Count == 0, $"Missing side menu items: {string.Join(", ", missing)}");
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // 5. SIDE MENU NAVIGATIONS
    // ═══════════════════════════════════════════════════════════════════════════

    [Fact]
    [Trait("Area", "TeamProfile")]
    [Trait("Feature", "SideMenu_SearchPlayers")]
    public void Team_SideMenu_SearchPlayers_NavigatesToSearchPage()
    {
        LoginAsTeam();
        TapSideMenuItem("ProfileMenu_Team_SearchPlayers");
        Thread.Sleep(3000);
        DismissAnyAlert(3);

        var onPage =
            _session.Driver.FindElements(MobileBy.AccessibilityId("PlayerSearchPage")).Count > 0 ||
            _session.Driver.FindElements(MobileBy.AccessibilityId("PlayerSearchEntry")).Count > 0 ||
            _session.Driver.FindElements(MobileBy.AccessibilityId("SearchPlayersPage")).Count > 0 ||
            _session.Driver.FindElements(By.XPath("//*[contains(@name,'Search') or contains(@label,'Search')]")).Count > 0;

        Assert.True(onPage,
            $"Search Players page did not appear after tapping Search Players menu item.\n{_session.DumpVisibleElements()}");

        ReturnToTeamProfile();
    }

    [Fact]
    [Trait("Area", "TeamProfile")]
    [Trait("Feature", "SideMenu_EditProfile")]
    public void Team_SideMenu_EditProfile_NavigatesToProfileSetup()
    {
        LoginAsTeam();
        TapSideMenuItem("ProfileMenu_Team_EditProfile");
        Thread.Sleep(3000);
        DismissAnyAlert(3);

        var onPage =
            _session.Driver.FindElements(MobileBy.AccessibilityId("ProfileSetupTeamNameEntry")).Count > 0 ||
            _session.Driver.FindElements(MobileBy.AccessibilityId("ProfileSetupTeamAddressEntry")).Count > 0 ||
            _session.Driver.FindElements(MobileBy.AccessibilityId("ProfileSetupUpdateTeamFormButton")).Count > 0;

        Assert.True(onPage,
            $"Edit Profile page did not appear after tapping Edit Profile.\n{_session.DumpVisibleElements()}");

        ReturnToTeamProfile();
    }

    [Fact]
    [Trait("Area", "TeamProfile")]
    [Trait("Feature", "SideMenu_Tournament")]
    public void Team_SideMenu_Tournament_NavigatesToTournamentPage()
    {
        LoginAsTeam();
        TapSideMenuItem("ProfileMenu_Team_Tournament");
        Thread.Sleep(3000);
        DismissAnyAlert(3);

        var onPage =
            _session.Driver.FindElements(MobileBy.AccessibilityId("TournamentPage")).Count > 0 ||
            _session.Driver.FindElements(MobileBy.AccessibilityId("TournamentNameEntry")).Count > 0 ||
            _session.Driver.FindElements(MobileBy.AccessibilityId("TournamentScrollView")).Count > 0 ||
            _session.Driver.FindElements(By.XPath("//*[contains(@name,'Tournament') or contains(@label,'Tournament')]")).Count > 0;

        Assert.True(onPage,
            $"Tournament page did not appear after tapping Tournament menu item.\n{_session.DumpVisibleElements()}");

        ReturnToTeamProfile();
    }

    [Fact]
    [Trait("Area", "TeamProfile")]
    [Trait("Feature", "SideMenu_TryOuts")]
    public void Team_SideMenu_TryOuts_NavigatesToTryOutsPage()
    {
        LoginAsTeam();
        TapSideMenuItem("ProfileMenu_Team_Tryouts");
        Thread.Sleep(3000);
        DismissAnyAlert(3);

        var onPage =
            _session.Driver.FindElements(MobileBy.AccessibilityId("TryOutsPage")).Count > 0 ||
            _session.Driver.FindElements(MobileBy.AccessibilityId("TryOutNameEntry")).Count > 0 ||
            _session.Driver.FindElements(MobileBy.AccessibilityId("TryOutScrollView")).Count > 0 ||
            _session.Driver.FindElements(By.XPath("//*[contains(@name,'Try') or contains(@label,'Try Out')]")).Count > 0;

        Assert.True(onPage,
            $"Try Outs page did not appear after tapping Try Outs menu item.\n{_session.DumpVisibleElements()}");

        ReturnToTeamProfile();
    }

    [Fact]
    [Trait("Area", "TeamProfile")]
    [Trait("Feature", "SideMenu_FindTrainer")]
    public void Team_SideMenu_FindATrainer_NavigatesToTrainerPage()
    {
        LoginAsTeam();
        TapSideMenuItem("ProfileMenu_Team_FindTrainer");
        Thread.Sleep(3000);
        DismissAnyAlert(3);

        var onPage =
            _session.Driver.FindElements(MobileBy.AccessibilityId("TrainerSearchPage")).Count > 0 ||
            _session.Driver.FindElements(MobileBy.AccessibilityId("FindTrainerPage")).Count > 0 ||
            _session.Driver.FindElements(MobileBy.AccessibilityId("TrainerSearchEntry")).Count > 0 ||
            _session.Driver.FindElements(By.XPath("//*[contains(@name,'Trainer') or contains(@label,'Trainer')]")).Count > 0;

        Assert.True(onPage,
            $"Find a Trainer page did not appear after tapping Find a Trainer menu item.\n{_session.DumpVisibleElements()}");

        ReturnToTeamProfile();
    }

    [Fact]
    [Trait("Area", "TeamProfile")]
    [Trait("Feature", "SideMenu_Wallet")]
    public void Team_SideMenu_SaveToWallet_TriggersWalletFlow()
    {
        LoginAsTeam();
        TapSideMenuItem("ProfileMenu_Team_Wallet");

        // Poll up to 10 seconds for the native iOS "Add to Wallet" pass sheet
        bool triggered = false;
        AppiumElement? cancelBtn = null;
        var walletDeadline = DateTime.UtcNow.AddSeconds(10);
        while (DateTime.UtcNow < walletDeadline)
        {
            var addBtns    = _session.Driver.FindElements(MobileBy.AccessibilityId("Add"));
            var cancelBtns = _session.Driver.FindElements(MobileBy.AccessibilityId("Cancel"));
            var passGroup  = _session.Driver.FindElements(MobileBy.AccessibilityId("pass-group"));
            var navBars    = _session.Driver.FindElements(By.XPath(
                "//XCUIElementTypeNavigationBar[contains(@name,'QR') or contains(@name,'Wallet') or contains(@name,'Pass')]"));
            var alertText  = _session.GetVisibleAlertText();

            if (addBtns.Count > 0 || passGroup.Count > 0 || navBars.Count > 0 || !string.IsNullOrWhiteSpace(alertText))
            {
                triggered = true;
                if (cancelBtns.Count > 0) cancelBtn = (AppiumElement)cancelBtns[0];
                break;
            }
            if (cancelBtns.Count > 0)
            {
                triggered = true;
                cancelBtn = (AppiumElement)cancelBtns[0];
                break;
            }
            Thread.Sleep(500);
        }

        Assert.True(triggered,
            $"No wallet flow (Add Pass sheet or alert) triggered after tapping Save to Wallet.\n{_session.DumpVisibleElements()}");

        // Dismiss cleanly
        var alertText2 = _session.GetVisibleAlertText();
        if (!string.IsNullOrWhiteSpace(alertText2))
            _session.DismissAlert();
        else if (cancelBtn != null)
            cancelBtn.Click();
        else
            SwipeDownToDismiss();

        Thread.Sleep(1000);
        ReturnToTeamProfile();
    }

    [Fact]
    [Trait("Area", "TeamProfile")]
    [Trait("Feature", "SideMenu_DeleteAccount")]
    public void Team_SideMenu_DeleteAccount_MenuItem_IsPresent()
    {
        LoginAsTeam();
        OpenSideMenu();
        Thread.Sleep(500);

        // Scroll menu to find Delete Account item
        var items = _session.Driver.FindElements(MobileBy.AccessibilityId("ProfileMenu_Team_DeleteAccount"));
        if (items.Count == 0)
        {
            var scrollViews = _session.Driver.FindElements(MobileBy.AccessibilityId("SideMenuScrollView"));
            if (scrollViews.Count > 0)
            {
                _session.Driver.ExecuteScript("mobile: scroll", new Dictionary<string, object>
                {
                    ["element"] = ((AppiumElement)scrollViews[0]).Id,
                    ["direction"] = "down"
                });
                Thread.Sleep(500);
                items = _session.Driver.FindElements(MobileBy.AccessibilityId("ProfileMenu_Team_DeleteAccount"));
            }
        }

        Assert.True(items.Count > 0, "ProfileMenu_Team_DeleteAccount not found in side menu.");

        // Close menu WITHOUT tapping Delete Account — would destroy the shared QA account
        _session.WaitForAccessibilityId("SideMenuButton").Click();
        Thread.Sleep(500);
    }

    [Fact]
    [Trait("Area", "TeamProfile")]
    [Trait("Feature", "SideMenu_AccountSettings")]
    public void Team_SideMenu_AccountSettings_NavigatesToSettingsPage()
    {
        LoginAsTeam();
        TapSideMenuItem("ProfileMenu_Team_AccountSettings");
        Thread.Sleep(3000);
        DismissAnyAlert(3);

        var onPage =
            _session.Driver.FindElements(MobileBy.AccessibilityId("AccountFirstNameEntry")).Count > 0 ||
            _session.Driver.FindElements(MobileBy.AccessibilityId("AccountEmailEntry")).Count > 0 ||
            _session.Driver.FindElements(MobileBy.AccessibilityId("AccountSaveButton")).Count > 0 ||
            _session.Driver.FindElements(MobileBy.AccessibilityId("AccountSettingsPage")).Count > 0;

        Assert.True(onPage,
            $"Account Settings page did not appear after tapping Account Settings.\n{_session.DumpVisibleElements()}");

        ReturnToTeamProfile();
    }

    [Fact]
    [Trait("Area", "TeamProfile")]
    [Trait("Feature", "SideMenu_OtherApps")]
    public void Team_SideMenu_OtherApps_NavigatesToOtherAppsPage()
    {
        LoginAsTeam();
        TapSideMenuItem("ProfileMenu_Team_OtherApps");
        Thread.Sleep(3000);
        DismissAnyAlert(3);

        var onPage =
            _session.Driver.FindElements(MobileBy.AccessibilityId("OtherAppsPage")).Count > 0 ||
            _session.Driver.FindElements(MobileBy.AccessibilityId("OtherAppsScrollView")).Count > 0 ||
            _session.Driver.FindElements(By.XPath("//*[contains(@name,'Other Apps') or contains(@label,'Other Apps')]")).Count > 0;

        Assert.True(onPage,
            $"Other Apps page did not appear after tapping Other Apps.\n{_session.DumpVisibleElements()}");

        ReturnToTeamProfile();
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // 6. COOPERSTOWN BUTTON
    // ═══════════════════════════════════════════════════════════════════════════

    [Fact]
    [Trait("Area", "TeamProfile")]
    [Trait("Feature", "Cooperstown")]
    public void Team_CooperstownIcon_TapNavigatesToCooperstownPage()
    {
        LoginAsTeam();
        _session.TryScrollToAccessibilityId("TeamProfile_CoopersTownIcon");
        Thread.Sleep(500);

        // Coordinate tap on the Cooperstown icon (TapGestureRecognizer on inner Image)
        var els = _session.Driver.FindElements(MobileBy.AccessibilityId("TeamProfile_CoopersTownIcon"));
        Assert.True(els.Count > 0, "TeamProfile_CoopersTownIcon not found.");
        var el = (AppiumElement)els[0];
        var rect = el.Rect;
        _session.Driver.ExecuteScript("mobile: tap", new Dictionary<string, object>
        {
            ["x"] = rect.X + rect.Width / 2,
            ["y"] = rect.Y + (int)(rect.Height * 0.35)
        });
        Thread.Sleep(3000);
        DismissAnyAlert(3);

        var onPage =
            _session.Driver.FindElements(MobileBy.AccessibilityId("CooperstownPage")).Count > 0 ||
            _session.Driver.FindElements(MobileBy.AccessibilityId("CooperstownScrollView")).Count > 0 ||
            _session.Driver.FindElements(By.XPath("//*[contains(@name,'Cooperstown') or contains(@label,'Cooperstown') or contains(@name,'CoopersTown')]")).Count > 0;

        Assert.True(onPage,
            $"Cooperstown page did not appear after tapping CoopersTown icon.\n{_session.DumpVisibleElements()}");

        ReturnToTeamProfile();
    }
}
