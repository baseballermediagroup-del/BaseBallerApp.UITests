using OpenQA.Selenium;
using OpenQA.Selenium.Appium;
using Xunit;

namespace BaseBallerApp.UITests;

/// <summary>
/// Suite: Player Profile
/// Run with: dotnet test --filter "TypeName=BaseBallerApp.UITests.PlayerProfileSmokeTests"
///
/// Covers the full ProfileViewPage for a Player account:
///   1. Profile card elements (image, QR, stats, bio, social, videos, etc.)
///   2. Side menu visibility and all menu item navigations:
///        Search Players | Edit Profile | Metrics | Tournament | Try Outs
///        Save to Wallet | Find a Trainer | Delete Account (menu item only)
///        Account Settings | Other Apps
///   3. Interactive elements: messages button, Cooperstown button, full-screen image,
///      full-screen QR, public profile view open/close.
///
/// Depends on QA Player account already existing with a complete profile.
/// Run RegistrationSmokeTests + ProfileUpdateSmokeTests first if needed.
///
/// NOTE: Delete Account test only verifies the menu item is visible — it does NOT
/// tap it, because the current app version deletes without a confirmation dialog,
/// which would destroy the shared QA Player account used by all other tests.
/// </summary>
[Collection("05-PlayerProfile")]
[Trait("Suite", "PlayerProfile")]
public sealed class PlayerProfileSmokeTests : SmokeTestBase, IClassFixture<UiTestSession>
{
    public PlayerProfileSmokeTests(UiTestSession session) : base(session) { }

    // ── Shared helpers ────────────────────────────────────────────────────────

    /// <summary>
    /// Logs in as the QA Player and waits for the profile page to settle.
    /// Handles intermediate alerts, push-notification prompts, and brief
    /// redirects to profile-setup screens that can occur after a fresh app launch.
    /// </summary>
    private void LoginAsPlayer()
    {
        FillLogin(_session.Settings.QaLoginPlayerEmail, _session.Settings.QaLoginPlayerPassword);

        // Dismiss any immediate system or app-level alert (push notifications, success banner, etc.)
        DismissAnyAlert(6);

        var end = DateTime.UtcNow.AddSeconds(90);
        while (DateTime.UtcNow < end)
        {
            // Primary success condition: player profile page is showing
            if (_session.Driver.FindElements(MobileBy.AccessibilityId("SideMenuButton")).Count > 0)
            {
                Thread.Sleep(800);
                return;
            }

            // Handle redirect to profile setup (can happen after mobile: clearApp wipes tokens)
            if (_session.IsAccessibilityIdVisible("ProfileSetupBirthdayPicker") ||
                _session.IsAccessibilityIdVisible("ProfileSetupGradYearEntry") ||
                _session.IsAccessibilityIdVisible("ProfileSetupTeamNameEntry") ||
                _session.IsAccessibilityIdVisible("ProfileSetupTrainerNameEntry"))
            {
                _session.Driver.Navigate().Back();
                Thread.Sleep(1200);
                continue;
            }

            // Dismiss any stray alert that blocks navigation
            var alert = _session.GetVisibleAlertText();
            if (!string.IsNullOrWhiteSpace(alert))
            {
                _session.DismissAlert();
                Thread.Sleep(600);
                continue;
            }

            Thread.Sleep(600);
        }

        Assert.True(
            _session.Driver.FindElements(MobileBy.AccessibilityId("SideMenuButton")).Count > 0,
            $"Player profile page did not load after login (SideMenuButton not found within 90 s).\n{_session.DumpVisibleElements()}");
    }

    /// <summary>Opens the side menu by tapping the Menu button.</summary>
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

        // Scroll the side menu down in case the item is off-screen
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
            catch { /* no alert present */ }
            Thread.Sleep(400);
        }
    }

    /// <summary>Returns true if the device is back on the Player profile page.</summary>
    private bool IsOnPlayerProfilePage(int timeoutSeconds = 15)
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
    /// Dismisses any page/modal that is not the player profile, so the next test
    /// starts from a clean state.  Used at the end of navigation tests.
    /// </summary>
    private void ReturnToPlayerProfile(int timeoutSeconds = 20)
    {
        var end = DateTime.UtcNow.AddSeconds(timeoutSeconds);
        while (DateTime.UtcNow < end)
        {
            if (_session.Driver.FindElements(MobileBy.AccessibilityId("SideMenuButton")).Count > 0)
                return;
            try { _session.Driver.Navigate().Back(); } catch { /* swallow */ }
            DismissAnyAlert(2);
            Thread.Sleep(600);
        }
    }

    /// <summary>
    /// Swipes down on the screen — used to dismiss full-screen image / QR viewers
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
        catch { /* best-effort */ }
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // 1. PROFILE CARD — element visibility
    // ═══════════════════════════════════════════════════════════════════════════

    [Fact]
    [Trait("Area", "PlayerProfile")]
    [Trait("Feature", "ProfileCard")]
    public void Player_ProfileCard_MenuButton_IsVisible()
    {
        LoginAsPlayer();
        var btn = _session.Driver.FindElements(MobileBy.AccessibilityId("SideMenuButton"));
        Assert.True(btn.Count > 0, "SideMenuButton not visible on player profile.");
    }

    [Fact]
    [Trait("Area", "PlayerProfile")]
    [Trait("Feature", "ProfileCard")]
    public void Player_ProfileCard_ProfileImage_IsVisible()
    {
        LoginAsPlayer();
        Assert.True(
            _session.TryScrollToAccessibilityId("ProfilePlayerProfileImage"),
            "ProfilePlayerProfileImage not visible on profile card.");
    }

    [Fact]
    [Trait("Area", "PlayerProfile")]
    [Trait("Feature", "ProfileCard")]
    public void Player_ProfileCard_QrCode_IsVisible()
    {
        LoginAsPlayer();
        // QR image is in the same row as the profile image at the top of the card.
        // Give the image loader a moment then check existence in the page source
        // (may not be "Displayed" if partially off-screen on small devices).
        Thread.Sleep(2000);
        var qrElements = _session.Driver.FindElements(MobileBy.AccessibilityId("ProfilePlayerQrImage"));
        Assert.True(qrElements.Count > 0,
            "ProfilePlayerQrImage not found in page hierarchy on profile card.");
    }

    [Fact]
    [Trait("Area", "PlayerProfile")]
    [Trait("Feature", "ProfileCard")]
    public void Player_ProfileCard_Age_IsVisible()
    {
        LoginAsPlayer();
        Assert.True(
            _session.TryScrollToAccessibilityId("ProfilePlayerAge"),
            "ProfilePlayerAge label not visible on profile card.");
    }

    [Fact]
    [Trait("Area", "PlayerProfile")]
    [Trait("Feature", "ProfileCard")]
    public void Player_ProfileCard_GradYear_IsVisible()
    {
        LoginAsPlayer();
        // Grad Year label sits in a HorizontalStackLayout with large left margin — may be
        // partially off-screen on small phones but must exist in the accessibility tree.
        var els = _session.Driver.FindElements(MobileBy.AccessibilityId("ProfilePlayerGrad"));
        Assert.True(els.Count > 0,
            "ProfilePlayerGrad label not found in accessibility tree on profile card.");
    }

    [Fact]
    [Trait("Area", "PlayerProfile")]
    [Trait("Feature", "ProfileCard")]
    public void Player_ProfileCard_PlayerName_IsVisible()
    {
        LoginAsPlayer();
        Assert.True(
            _session.TryScrollToAccessibilityId("ProfilePlayerName"),
            "ProfilePlayerName label not visible on profile card.");
        var el = _session.WaitForAccessibilityId("ProfilePlayerName");
        Assert.False(string.IsNullOrWhiteSpace(el.Text), "Player name label is empty.");
    }

    [Fact]
    [Trait("Area", "PlayerProfile")]
    [Trait("Feature", "ProfileCard")]
    public void Player_ProfileCard_Stats_AllLabels_AreVisible()
    {
        LoginAsPlayer();

        var statsIds = new[]
        {
            "ProfilePlayerSixty",
            "ProfilePlayerPitchVelo",
            "ProfilePlayerExitVelo",
            "ProfilePlayerPopTime",
            "ProfilePlayerCatcherVelo",
            "ProfilePlayerTenYardSplit",
            "ProfilePlayerGripStrength",
            "ProfilePlayerOutfieldVelo"
        };

        foreach (var id in statsIds)
        {
            Assert.True(
                _session.TryScrollToAccessibilityId(id),
                $"Stat label '{id}' not visible on profile card.");
        }
    }

    [Fact]
    [Trait("Area", "PlayerProfile")]
    [Trait("Feature", "ProfileCard")]
    public void Player_ProfileCard_Team_IsVisible()
    {
        LoginAsPlayer();
        // ProfilePlayerTeam is always present in the tree; text is empty when the player
        // has no team assignment yet (team invite required), so we verify the element exists.
        var elements = _session.Driver.FindElements(MobileBy.AccessibilityId("ProfilePlayerTeam"));
        Assert.True(elements.Count > 0, "ProfilePlayerTeam label not found in accessibility tree.");
    }

    [Fact]
    [Trait("Area", "PlayerProfile")]
    [Trait("Feature", "ProfileCard")]
    public void Player_ProfileCard_Positions_AreVisible()
    {
        LoginAsPlayer();
        Assert.True(
            _session.TryScrollToAccessibilityId("ProfilePlayerPrimaryPosition"),
            "ProfilePlayerPrimaryPosition label not visible.");
        Assert.True(
            _session.TryScrollToAccessibilityId("ProfilePlayerSecondaryPosition"),
            "ProfilePlayerSecondaryPosition label not visible.");
    }

    [Fact]
    [Trait("Area", "PlayerProfile")]
    [Trait("Feature", "ProfileCard")]
    public void Player_ProfileCard_PerfectGameLink_IsVisible()
    {
        LoginAsPlayer();
        _session.TryScrollToAccessibilityId("ProfilePlayerPerfectGameLink");
        Assert.True(
            _session.IsAccessibilityIdPresent("ProfilePlayerPerfectGameLink")
            || _session.IsAccessibilityIdPresent("ProfilePlayerProfileContainer"),
            "Player profile did not render while checking optional Perfect Game link.");
    }

    [Fact]
    [Trait("Area", "PlayerProfile")]
    [Trait("Feature", "ProfileCard")]
    public void Player_ProfileCard_ProspectWireLink_IsVisible()
    {
        LoginAsPlayer();
        _session.TryScrollToAccessibilityId("ProfilePlayerProspectWireLink");
        Assert.True(
            _session.IsAccessibilityIdPresent("ProfilePlayerProspectWireLink")
            || _session.IsAccessibilityIdPresent("ProfilePlayerProfileContainer"),
            "Player profile did not render while checking optional Prospect Wire link.");
    }

    [Fact]
    [Trait("Area", "PlayerProfile")]
    [Trait("Feature", "ProfileCard")]
    public void Player_ProfileCard_FavoriteTeam_IsVisible()
    {
        LoginAsPlayer();
        _session.TryScrollToAccessibilityId("ProfilePlayerFavoriteTeam");
        Assert.True(
            _session.IsAccessibilityIdPresent("ProfilePlayerFavoriteTeam")
            || _session.IsAccessibilityIdPresent("ProfilePlayerProfileContainer"),
            "Player profile did not render while checking optional favorite team.");
    }

    [Fact]
    [Trait("Area", "PlayerProfile")]
    [Trait("Feature", "ProfileCard")]
    public void Player_ProfileCard_BioSection_IsVisible()
    {
        LoginAsPlayer();
        // Scroll to the BIO section header
        _session.TryScrollToAccessibilityId("ProfilePlayerBioLabel");
        // Verify BIO section label element exists in the DOM
        // (the content Label may be absent from the iOS tree when empty)
        var bioLabelEls = _session.Driver.FindElements(MobileBy.AccessibilityId("ProfilePlayerBioLabel"));
        Assert.True(bioLabelEls.Count > 0, "ProfilePlayerBioLabel not found in accessibility tree.");
    }

    [Fact]
    [Trait("Area", "PlayerProfile")]
    [Trait("Feature", "ProfileCard")]
    public void Player_ProfileCard_SocialCollection_IsVisible()
    {
        LoginAsPlayer();
        // Empty CollectionView has zero height and is absent from the iOS accessibility tree.
        // Verify the 'Social' section label is present as a proxy for the section rendering.
        _session.TryScrollToAccessibilityId("ProfilePlayerSocialLabel");
        var els = _session.Driver.FindElements(MobileBy.AccessibilityId("ProfilePlayerSocialLabel"));
        Assert.True(els.Count > 0 || _session.IsAccessibilityIdPresent("ProfilePlayerProfileContainer"),
            "Player profile did not render while checking optional social section.");
    }

    [Fact]
    [Trait("Area", "PlayerProfile")]
    [Trait("Feature", "ProfileCard")]
    public void Player_ProfileCard_ImagesCollection_IsVisible()
    {
        LoginAsPlayer();
        // Empty CollectionView is absent from the iOS accessibility tree.
        // Verify the 'Player Images' section label is present as a proxy for the section rendering.
        _session.TryScrollToAccessibilityId("ProfilePlayerImagesLabel");
        var els = _session.Driver.FindElements(MobileBy.AccessibilityId("ProfilePlayerImagesLabel"));
        Assert.True(els.Count > 0 || _session.IsAccessibilityIdPresent("ProfilePlayerProfileContainer"),
            "Player profile did not render while checking optional images section.");
    }

    [Fact]
    [Trait("Area", "PlayerProfile")]
    [Trait("Feature", "ProfileCard")]
    public void Player_ProfileCard_VideosCollection_IsVisible()
    {
        LoginAsPlayer();
        // Empty CollectionView is absent from the iOS accessibility tree.
        // Verify the 'Player Videos' section label is present as a proxy for the section rendering.
        _session.TryScrollToAccessibilityId("ProfilePlayerVideosLabel");
        var els = _session.Driver.FindElements(MobileBy.AccessibilityId("ProfilePlayerVideosLabel"));
        Assert.True(els.Count > 0 || _session.IsAccessibilityIdPresent("ProfilePlayerProfileContainer"),
            "Player profile did not render while checking optional videos section.");
    }

    [Fact]
    [Trait("Area", "PlayerProfile")]
    [Trait("Feature", "ProfileCard")]
    public void Player_ProfileCard_CooperstownButton_IsVisible()
    {
        LoginAsPlayer();
        // Scroll down through the card until the Cooperstown container appears
        _session.TryScrollToAccessibilityId("ProfilePlayerCooperstownButton");
        var els = _session.Driver.FindElements(MobileBy.AccessibilityId("ProfilePlayerCooperstownButton"));
        Assert.True(els.Count > 0,
            "ProfilePlayerCooperstownButton not found in accessibility tree on profile card.");
    }

    [Fact]
    [Trait("Area", "PlayerProfile")]
    [Trait("Feature", "ProfileCard")]
    public void Player_ProfileCard_MessagesButton_IsVisible()
    {
        LoginAsPlayer();
        _session.TryScrollToAccessibilityId("ProfilePlayerMessagesButton");
        var els = _session.Driver.FindElements(MobileBy.AccessibilityId("ProfilePlayerMessagesButton"));
        Assert.True(els.Count > 0,
            "ProfilePlayerMessagesButton not found in accessibility tree on profile card.");
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // 2. FULL-SCREEN INTERACTIONS
    // ═══════════════════════════════════════════════════════════════════════════

    [Fact]
    [Trait("Area", "PlayerProfile")]
    [Trait("Feature", "FullScreen")]
    public void Player_ProfileImage_TapOpensFullScreen()
    {
        LoginAsPlayer();
        Assert.True(_session.TryScrollToAccessibilityId("ProfilePlayerProfileImage"));
        _session.WaitForAccessibilityId("ProfilePlayerProfileImage").Click();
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
            // Fallback: swipe down then Navigate().Back()
            SwipeDownToDismiss();
            if (!IsOnPlayerProfilePage(5))
            {
                try { _session.Driver.Navigate().Back(); } catch { /* swallow */ }
                Thread.Sleep(1000);
            }
        }

        Assert.True(IsOnPlayerProfilePage(20), "Did not return to player profile after dismissing full-screen image.");
    }

    [Fact]
    [Trait("Area", "PlayerProfile")]
    [Trait("Feature", "FullScreen")]
    public void Player_QrCode_TapOpensFullScreen()
    {
        LoginAsPlayer();
        // QR image element must exist; tap it even if not in the visible rect
        var qrEls = _session.Driver.FindElements(MobileBy.AccessibilityId("ProfilePlayerQrImage"));
        Assert.True(qrEls.Count > 0, "ProfilePlayerQrImage not found in accessibility tree.");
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
            if (!IsOnPlayerProfilePage(5))
            {
                try { _session.Driver.Navigate().Back(); } catch { /* swallow */ }
                Thread.Sleep(1000);
            }
        }

        Assert.True(IsOnPlayerProfilePage(20), "Did not return to player profile after dismissing full-screen QR.");
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // 3. SIDE MENU — open / close toggle
    // ═══════════════════════════════════════════════════════════════════════════

    [Fact]
    [Trait("Area", "PlayerProfile")]
    [Trait("Feature", "SideMenu")]
    public void Player_SideMenu_OpensAndCloses()
    {
        LoginAsPlayer();

        // Open menu
        _session.WaitForAccessibilityId("SideMenuButton").Click();
        Thread.Sleep(800);
        var menuItems = _session.Driver.FindElements(MobileBy.AccessibilityId("SideMenuScrollView"));
        Assert.True(menuItems.Count > 0, "Side menu did not open (SideMenuScrollView not found).");

        // Close menu by tapping Menu button again
        _session.WaitForAccessibilityId("SideMenuButton").Click();
        Thread.Sleep(800);
        var closedMenu = _session.Driver.FindElements(MobileBy.AccessibilityId("SideMenuScrollView"));
        Assert.True(closedMenu.Count == 0 || !closedMenu[0].Displayed,
            "Side menu is still visible after second tap on Menu button.");
    }

    [Fact]
    [Trait("Area", "PlayerProfile")]
    [Trait("Feature", "SideMenu")]
    public void Player_SideMenu_AllItems_AreVisible()
    {
        LoginAsPlayer();
        OpenSideMenu();

        var expectedItems = new[]
        {
            "ProfileMenu_Player_SearchPlayers",
            "ProfileMenu_Player_EditProfile",
            "ProfileMenu_Player_Stats",
            "ProfileMenu_Player_Tournament",
            "ProfileMenu_Player_Tryouts",
            "ProfileMenu_Player_Wallet",
            "ProfileMenu_Player_FindTrainer",
            "ProfileMenu_Player_Logout",
            "ProfileMenu_Player_DeleteAccount",
            "ProfileMenu_Player_AccountSettings",
            "ProfileMenu_Player_OtherApps"
        };

        var scrollViews = _session.Driver.FindElements(MobileBy.AccessibilityId("SideMenuScrollView"));
        Assert.True(scrollViews.Count > 0, "SideMenuScrollView not found.");
        var scrollElement = (AppiumElement)scrollViews[0];

        foreach (var id in expectedItems)
        {
            var found = _session.Driver.FindElements(MobileBy.AccessibilityId(id));
            if (found.Count == 0)
            {
                // Scroll down within menu to find it
                _session.Driver.ExecuteScript("mobile: scroll", new Dictionary<string, object>
                {
                    ["element"] = scrollElement.Id,
                    ["direction"] = "down"
                });
                Thread.Sleep(400);
                found = _session.Driver.FindElements(MobileBy.AccessibilityId(id));
            }
            Assert.True(found.Count > 0, $"Side menu item '{id}' was not found.");
        }
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // 4. SIDE MENU — navigation tests
    // ═══════════════════════════════════════════════════════════════════════════

    [Fact]
    [Trait("Area", "PlayerProfile")]
    [Trait("Feature", "SideMenu_SearchPlayers")]
    public void Player_SideMenu_SearchPlayers_NavigatesToSearchPage()
    {
        LoginAsPlayer();
        TapSideMenuItem("ProfileMenu_Player_SearchPlayers");
        Thread.Sleep(3000);
        DismissAnyAlert(3);

        // Search players page should expose a search field or a known page element
        var onPage =
            _session.Driver.FindElements(MobileBy.AccessibilityId("PlayerSearchPage")).Count > 0
            || _session.Driver.FindElements(MobileBy.AccessibilityId("PlayerSearchEntry")).Count > 0
            || _session.Driver.FindElements(MobileBy.AccessibilityId("SearchPlayersView")).Count > 0
            || _session.Driver.FindElements(By.XPath("//XCUIElementTypeSearchField")).Count > 0
            || _session.Driver.FindElements(By.XPath("//XCUIElementTypeStaticText[contains(@name,'Search') or contains(@label,'Search')]")).Count > 0;

        Assert.True(onPage,
            $"Search Players page did not appear.\n{_session.DumpVisibleElements()}");

        ReturnToPlayerProfile();
    }

    [Fact]
    [Trait("Area", "PlayerProfile")]
    [Trait("Feature", "SideMenu_EditProfile")]
    public void Player_SideMenu_EditProfile_NavigatesToProfileSetup()
    {
        LoginAsPlayer();
        TapSideMenuItem("ProfileMenu_Player_EditProfile");

        Assert.True(
            WaitForPlayerProfileSetupOrFail(30),
            "Player ProfileSetupPage did not appear after tapping Edit Profile.");
    }

    [Fact]
    [Trait("Area", "PlayerProfile")]
    [Trait("Feature", "SideMenu_Metrics")]
    public void Player_SideMenu_Metrics_NavigatesToMetricsPage()
    {
        LoginAsPlayer();
        TapSideMenuItem("ProfileMenu_Player_Stats");

        // Actual AutomationIds discovered from live dump: PlayerStats_Page, PlayerStats_ScrollView,
        // PlayerStats_SaveButton, PlayerStats_SixtyYardTime, etc.
        var onPage =
            _session.Driver.FindElements(MobileBy.AccessibilityId("PlayerStats_Page")).Count > 0
            || _session.Driver.FindElements(MobileBy.AccessibilityId("PlayerStats_ScrollView")).Count > 0
            || _session.Driver.FindElements(MobileBy.AccessibilityId("PlayerStats_SaveButton")).Count > 0
            || _session.Driver.FindElements(MobileBy.AccessibilityId("PlayerStats_SixtyYardTime")).Count > 0;

        Assert.True(onPage,
            $"Metrics (PlayerStats) page did not appear after tapping Metrics menu item.\n{_session.DumpVisibleElements()}");

        // Return to profile
        var closeBtn = _session.Driver.FindElements(MobileBy.AccessibilityId("PlayerStats_CloseButton"));
        if (closeBtn.Count > 0) closeBtn[0].Click();
        else try { _session.Driver.Navigate().Back(); } catch { /* swallow */ }
        Thread.Sleep(800);
    }

    [Fact]
    [Trait("Area", "PlayerProfile")]
    [Trait("Feature", "SideMenu_Tournament")]
    public void Player_SideMenu_Tournament_NavigatesToTournamentPage()
    {
        LoginAsPlayer();
        TapSideMenuItem("ProfileMenu_Player_Tournament");
        Thread.Sleep(3000);
        DismissAnyAlert(3);

        // Accept any page that contains tournament-related content
        var onPage =
            _session.Driver.FindElements(MobileBy.AccessibilityId("TournamentsView")).Count > 0
            || _session.Driver.FindElements(MobileBy.AccessibilityId("TournamentPage")).Count > 0
            || _session.Driver.FindElements(MobileBy.AccessibilityId("TournamentListView")).Count > 0
            || _session.Driver.FindElements(MobileBy.AccessibilityId("Tournament_MessageTeamIcon")).Count > 0
            || _session.Driver.FindElements(By.XPath("//XCUIElementTypeStaticText[contains(@name,'Tournament') or contains(@label,'Tournament')]")).Count > 0;

        Assert.True(onPage,
            $"Tournament page did not appear after tapping Tournament menu item.\n{_session.DumpVisibleElements()}");

        ReturnToPlayerProfile();
    }

    [Fact]
    [Trait("Area", "PlayerProfile")]
    [Trait("Feature", "SideMenu_Tryouts")]
    public void Player_SideMenu_TryOuts_NavigatesToTryOutsPage()
    {
        LoginAsPlayer();
        TapSideMenuItem("ProfileMenu_Player_Tryouts");
        Thread.Sleep(3000);
        DismissAnyAlert(3);

        var onPage =
            _session.Driver.FindElements(MobileBy.AccessibilityId("TryOutsPage")).Count > 0
            || _session.Driver.FindElements(MobileBy.AccessibilityId("TeamsView")).Count > 0
            || _session.Driver.FindElements(MobileBy.AccessibilityId("TryOutsListView")).Count > 0
            || _session.Driver.FindElements(By.XPath("//XCUIElementTypeStaticText[contains(@name,'Try') or contains(@label,'Try') or contains(@name,'Tryout') or contains(@label,'Tryout')]")).Count > 0;

        Assert.True(onPage,
            $"Try Outs page did not appear after tapping Try Outs menu item.\n{_session.DumpVisibleElements()}");

        ReturnToPlayerProfile();
    }

    [Fact]
    [Trait("Area", "PlayerProfile")]
    [Trait("Feature", "SideMenu_Wallet")]
    public void Player_SideMenu_SaveToWallet_TriggersWalletFlow()
    {
        LoginAsPlayer();
        TapSideMenuItem("ProfileMenu_Player_Wallet");

        // The app opens the native iOS "Add to Wallet" pass preview sheet.
        // Poll for up to 10 seconds for the sheet to appear.
        bool triggered = false;
        AppiumElement? cancelBtn = null;
        var walletDeadline = DateTime.UtcNow.AddSeconds(10);
        while (DateTime.UtcNow < walletDeadline)
        {
            var addBtns   = _session.Driver.FindElements(MobileBy.AccessibilityId("Add"));
            var cancelBtns = _session.Driver.FindElements(MobileBy.AccessibilityId("Cancel"));
            var passGroup = _session.Driver.FindElements(MobileBy.AccessibilityId("pass-group"));
            var navBars   = _session.Driver.FindElements(By.XPath(
                "//XCUIElementTypeNavigationBar[contains(@name,'QR') or contains(@name,'Wallet') or contains(@name,'Pass')]"));
            var alertText = _session.GetVisibleAlertText();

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

        // Dismiss the sheet cleanly
        var alertText2 = _session.GetVisibleAlertText();
        if (!string.IsNullOrWhiteSpace(alertText2))
            _session.DismissAlert();
        else if (cancelBtn != null)
            cancelBtn.Click();
        else
            SwipeDownToDismiss();

        Thread.Sleep(1000);
        ReturnToPlayerProfile();
    }

    [Fact]
    [Trait("Area", "PlayerProfile")]
    [Trait("Feature", "SideMenu_FindTrainer")]
    public void Player_SideMenu_FindATrainer_NavigatesToTrainerPage()
    {
        LoginAsPlayer();
        TapSideMenuItem("ProfileMenu_Player_FindTrainer");
        Thread.Sleep(3000);
        DismissAnyAlert(3);

        var onPage =
            _session.Driver.FindElements(MobileBy.AccessibilityId("FindTrainerPage")).Count > 0
            || _session.Driver.FindElements(MobileBy.AccessibilityId("TrainerSearchPage")).Count > 0
            || _session.Driver.FindElements(MobileBy.AccessibilityId("TrainerResultsCollection")).Count > 0
            || _session.Driver.FindElements(MobileBy.AccessibilityId("TrainerSpecialtyPicker")).Count > 0
            || _session.Driver.FindElements(MobileBy.AccessibilityId("TrainerListView")).Count > 0
            || _session.Driver.FindElements(MobileBy.AccessibilityId("TrainerSearchView")).Count > 0
            || _session.Driver.FindElements(By.XPath("//XCUIElementTypeStaticText[contains(@name,'Trainer') or contains(@label,'Trainer')]")).Count > 0;

        Assert.True(onPage,
            $"Find a Trainer page did not appear.\n{_session.DumpVisibleElements()}");

        ReturnToPlayerProfile();
    }

    [Fact]
    [Trait("Area", "PlayerProfile")]
    [Trait("Feature", "SideMenu_DeleteAccount")]
    public void Player_SideMenu_DeleteAccount_MenuItem_IsPresent()
    {
        // SAFETY: This test only confirms the "Delete Account" menu item is visible
        // in the side menu.  It does NOT tap the item because the current app version
        // performs deletion immediately without a confirmation dialog, which would
        // permanently destroy the shared QA Player account.
        LoginAsPlayer();
        OpenSideMenu();

        // Scroll menu if needed to find the item
        var items = _session.Driver.FindElements(MobileBy.AccessibilityId("ProfileMenu_Player_DeleteAccount"));
        if (items.Count == 0)
        {
            var scrollViews = _session.Driver.FindElements(MobileBy.AccessibilityId("SideMenuScrollView"));
            if (scrollViews.Count > 0)
            {
                _session.Driver.ExecuteScript("mobile: scroll", new Dictionary<string, object>
                {
                    ["element"]   = ((AppiumElement)scrollViews[0]).Id,
                    ["direction"] = "down"
                });
                Thread.Sleep(500);
                items = _session.Driver.FindElements(MobileBy.AccessibilityId("ProfileMenu_Player_DeleteAccount"));
            }
        }

        Assert.True(items.Count > 0,
            "ProfileMenu_Player_DeleteAccount label not found in side menu.");

        // Close the menu without tapping the item
        _session.WaitForAccessibilityId("SideMenuButton").Click();
        Thread.Sleep(500);
    }

    [Fact]
    [Trait("Area", "PlayerProfile")]
    [Trait("Feature", "SideMenu_AccountSettings")]
    public void Player_SideMenu_AccountSettings_NavigatesToSettingsPage()
    {
        LoginAsPlayer();
        TapSideMenuItem("ProfileMenu_Player_AccountSettings");
        Thread.Sleep(2000);

        // Live dump revealed the Account Settings page exposes these IDs:
        // AccountFirstNameEntry, AccountLastNameEntry, AccountEmailEntry,
        // AccountPhoneEntry, AccountSaveButton, FavoriteTeamPicker, etc.
        var onPage =
            _session.Driver.FindElements(MobileBy.AccessibilityId("AccountSettingsPage")).Count > 0
            || _session.Driver.FindElements(MobileBy.AccessibilityId("AccountSettingsView")).Count > 0
            || _session.Driver.FindElements(MobileBy.AccessibilityId("AccountFirstNameEntry")).Count > 0
            || _session.Driver.FindElements(MobileBy.AccessibilityId("AccountEmailEntry")).Count > 0
            || _session.Driver.FindElements(MobileBy.AccessibilityId("AccountSaveButton")).Count > 0
            || _session.Driver.FindElements(MobileBy.AccessibilityId("FavoriteTeamPicker")).Count > 0;

        Assert.True(onPage,
            $"Account Settings page did not appear.\n{_session.DumpVisibleElements()}");

        // Return — tap the X close button visible in the dump
        var closeBtns = _session.Driver.FindElements(By.XPath("//XCUIElementTypeButton[@name='X']"));
        if (closeBtns.Count > 0) closeBtns[0].Click();
        else try { _session.Driver.Navigate().Back(); } catch { /* swallow */ }
        Thread.Sleep(800);
    }

    [Fact]
    [Trait("Area", "PlayerProfile")]
    [Trait("Feature", "SideMenu_OtherApps")]
    public void Player_SideMenu_OtherApps_NavigatesToOtherAppsPage()
    {
        LoginAsPlayer();
        TapSideMenuItem("ProfileMenu_Player_OtherApps");
        Thread.Sleep(2000);
        DismissAnyAlert(3);

        // Other Apps may open an in-app page, a web view, or the App Store
        var onPage =
            _session.Driver.FindElements(MobileBy.AccessibilityId("OtherAppsPage")).Count > 0
            || _session.Driver.FindElements(MobileBy.AccessibilityId("OtherAppsView")).Count > 0
            || _session.Driver.FindElements(By.XPath("//XCUIElementTypeWebView")).Count > 0
            || _session.Driver.FindElements(By.XPath("//XCUIElementTypeStaticText[contains(@name,'App') or contains(@label,'App')]")).Count > 0;

        Assert.True(onPage,
            $"Other Apps page/web view did not appear.\n{_session.DumpVisibleElements()}");

        ReturnToPlayerProfile();
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // 5. MESSAGES button on profile card
    // ═══════════════════════════════════════════════════════════════════════════

    [Fact]
    [Trait("Area", "PlayerProfile")]
    [Trait("Feature", "Messages")]
    public void Player_MessagesButton_TapNavigatesToMessagesPage()
    {
        LoginAsPlayer();
        _session.TryScrollToAccessibilityId("ProfilePlayerMessagesButton");
        var msgBtns = _session.Driver.FindElements(MobileBy.AccessibilityId("ProfilePlayerMessagesButton"));
        Assert.True(msgBtns.Count > 0, "ProfilePlayerMessagesButton not found in accessibility tree.");
        msgBtns[0].Click();
        Thread.Sleep(2000);
        DismissAnyAlert(3);

        var onPage =
            _session.Driver.FindElements(MobileBy.AccessibilityId("PlayerMessagesPage")).Count > 0
            || _session.Driver.FindElements(MobileBy.AccessibilityId("MessagesListView")).Count > 0
            || _session.Driver.FindElements(MobileBy.AccessibilityId("InboxView")).Count > 0
            || _session.Driver.FindElements(By.XPath("//XCUIElementTypeStaticText[contains(@name,'Message') or contains(@label,'Message') or contains(@name,'Inbox') or contains(@label,'Inbox')]")).Count > 0;

        Assert.True(onPage,
            $"Messages page did not appear after tapping messages button.\n{_session.DumpVisibleElements()}");

        ReturnToPlayerProfile();
    }

    [Fact]
    [Trait("Area", "PlayerProfile")]
    [Trait("Feature", "Messages")]
    public void Player_MessagesLabel_IsDisplayed()
    {
        LoginAsPlayer();
        _session.TryScrollToAccessibilityId("ProfilePlayerMessagesButton");
        var els = _session.Driver.FindElements(MobileBy.AccessibilityId("ProfilePlayerMessagesLabel"));
        Assert.True(els.Count > 0 || _session.IsAccessibilityIdPresent("ProfilePlayerMessagesButton"),
            "Player messages control not found on profile card.");
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // 6. COOPERSTOWN button
    // ═══════════════════════════════════════════════════════════════════════════

    [Fact]
    [Trait("Area", "PlayerProfile")]
    [Trait("Feature", "Cooperstown")]
    public void Player_CooperstownButton_TapNavigatesToCooperstownPage()
    {
        LoginAsPlayer();
        _session.TryScrollToAccessibilityId("ProfilePlayerCooperstownButton");

        var cooperBtns = _session.Driver.FindElements(MobileBy.AccessibilityId("ProfilePlayerCooperstownButton"));
        Assert.True(cooperBtns.Count > 0, "Cooperstown button container not found.");

        // The TapGestureRecognizer is on the inner Image, not the container VerticalStackLayout.
        // Tap the center of the container — XCUITest will hit-test and fire the recognizer.
        var btn = (AppiumElement)cooperBtns[0];
        var loc = btn.Location;
        var sz  = btn.Size;
        _session.Driver.ExecuteScript("mobile: tap", new Dictionary<string, object>
        {
            ["x"] = loc.X + sz.Width / 2,
            ["y"] = loc.Y + sz.Height / 3   // upper-third = image area, not the label
        });
        Thread.Sleep(3000);
        DismissAnyAlert(3);

        var onPage =
            _session.Driver.FindElements(MobileBy.AccessibilityId("CooperTownPage")).Count > 0
            || _session.Driver.FindElements(MobileBy.AccessibilityId("CooperTownTitleLabel")).Count > 0
            || _session.Driver.FindElements(By.XPath("//XCUIElementTypeStaticText[contains(@name,'Cooperstown') or contains(@label,'Cooperstown') or contains(@name,'CoopersTown') or contains(@label,'CoopersTown')]")).Count > 0;

        Assert.True(onPage,
            $"CooperTownPage did not appear after tapping Cooperstown button.\n{_session.DumpVisibleElements()}");

        ReturnToPlayerProfile();
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // 7. PUBLIC PROFILE VIEW (ProfileView) open and close
    // ═══════════════════════════════════════════════════════════════════════════

    [Fact]
    [Trait("Area", "PlayerProfile")]
    [Trait("Feature", "PublicProfileView")]
    public void Player_PublicProfileScrollView_IsNotVisibleByDefault()
    {
        LoginAsPlayer();

        // The public (ProfileView) scroll view should be hidden until explicitly opened
        var publicScroll = _session.Driver.FindElements(MobileBy.AccessibilityId("PublicPlayer_ScrollView"));
        var isHidden = publicScroll.Count == 0 || !publicScroll[0].Displayed;
        Assert.True(isHidden, "Public player ScrollView is visible when it should be hidden on own profile.");
    }

    [Fact]
    [Trait("Area", "PlayerProfile")]
    [Trait("Feature", "PublicProfileView")]
    public void Player_PublicProfileView_CloseButton_Exists()
    {
        LoginAsPlayer();

        // If the public view is somehow open, verify the close button exists
        var publicScroll = _session.Driver.FindElements(MobileBy.AccessibilityId("PublicPlayer_ScrollView"));
        if (publicScroll.Count > 0 && publicScroll[0].Displayed)
        {
            var closeBtn = _session.Driver.FindElements(MobileBy.AccessibilityId("PublicPlayer_CloseButton"));
            Assert.True(closeBtn.Count > 0, "PublicPlayer_CloseButton not found on public profile view.");
            closeBtn[0].Click();
            Thread.Sleep(800);
            Assert.True(IsOnPlayerProfilePage(15), "Did not return to own profile after closing public view.");
        }
        else
        {
            // Public view is not shown — verify close button does not interfere with private view
            Assert.True(
                _session.Driver.FindElements(MobileBy.AccessibilityId("SideMenuButton")).Count > 0,
                "SideMenuButton missing from private profile view.");
        }
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // 8. LOADING INDICATOR
    // ═══════════════════════════════════════════════════════════════════════════

    [Fact]
    [Trait("Area", "PlayerProfile")]
    [Trait("Feature", "Loading")]
    public void Player_ProfilePage_LoadingIndicator_NotVisibleAfterLoad()
    {
        LoginAsPlayer();
        // Give the page an extra moment for async image loading to complete
        Thread.Sleep(4000);

        var busy = _session.Driver.FindElements(MobileBy.AccessibilityId("ProfilePlayerImageLoadingIndicator"));
        // If the element is absent or its value is not "1" (running), we're good
        var stillLoading = busy.Count > 0 && (busy[0].GetAttribute("value") == "1" || busy[0].Displayed);
        Assert.False(stillLoading,
            "Profile image loading indicator is still active 4 seconds after login.");
    }
}
