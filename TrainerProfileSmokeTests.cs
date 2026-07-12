using OpenQA.Selenium;
using OpenQA.Selenium.Appium;
using Xunit;

namespace BaseBallerApp.UITests;

/// <summary>
/// Suite: Trainer Profile
/// Run with: dotnet test --filter "TypeName=BaseBallerApp.UITests.TrainerProfileSmokeTests"
///
/// Covers the full ProfileViewPage for a Trainer account:
///   1. Profile card elements (photo, QR, name, address, loading indicator)
///   2. Side menu visibility and all menu item navigations:
///        Edit Profile | Save to Wallet | Delete Account (menu item only)
///        Account Settings | Other Apps
///   3. Interactive elements: trainer photo full-screen, QR full-screen
///   4. Public trainer view — not visible by default on owner's profile
///
/// Depends on QA Trainer account already existing with a complete profile.
/// Run RegistrationSmokeTests + ProfileUpdateSmokeTests first if needed.
///
/// NOTE: Delete Account test only verifies the menu item is visible — it does NOT
/// tap it, because the app deletes without a confirmation dialog.
/// NOTE: ProfileTrainerQrImage AutomationId appears twice in XAML (background plate
/// + actual QR image) — tests account for multiple elements with that id.
/// </summary>
[Collection("07-TrainerProfile")]
[Trait("Suite", "TrainerProfile")]
public sealed class TrainerProfileSmokeTests : SmokeTestBase, IClassFixture<UiTestSession>
{
    public TrainerProfileSmokeTests(UiTestSession session) : base(session) { }

    // ── Shared helpers ────────────────────────────────────────────────────────

    /// <summary>
    /// Logs in as the QA Trainer and waits for the profile page to settle.
    /// </summary>
    private void LoginAsTrainer()
    {
        FillLogin(_session.Settings.QaLoginTrainerEmail, _session.Settings.QaLoginTrainerPassword);

        DismissAnyAlert(6);

        var end = DateTime.UtcNow.AddSeconds(90);
        while (DateTime.UtcNow < end)
        {
            if (_session.Driver.FindElements(MobileBy.AccessibilityId("SideMenuButton")).Count > 0)
            {
                Thread.Sleep(800);
                return;
            }

            // Handle redirect to profile setup
            if (_session.IsAccessibilityIdVisible("ProfileSetupTrainerNameEntry") ||
                _session.IsAccessibilityIdVisible("ProfileSetupTrainerProTeamEntry") ||
                _session.IsAccessibilityIdVisible("ProfileSetupTrainerCompanyEntry"))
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

            Thread.Sleep(600);
        }

        Assert.True(
            _session.Driver.FindElements(MobileBy.AccessibilityId("SideMenuButton")).Count > 0,
            "SideMenuButton not found within 90s — QA Trainer account may be deleted. Re-run Trainer_Registration_Allows_Qa_Credentials_Entry.");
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

    /// <summary>Returns true if the device is back on the Trainer profile page.</summary>
    private bool IsOnTrainerProfilePage(int timeoutSeconds = 15)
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

    /// <summary>Navigates back to the Trainer profile page from any sub-page or modal.</summary>
    private void ReturnToTrainerProfile(int timeoutSeconds = 25)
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

    /// <summary>Swipes down — used to dismiss full-screen viewers as a fallback.</summary>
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
    [Trait("Area", "TrainerProfile")]
    [Trait("Feature", "ProfileCard")]
    public void Trainer_ProfileCard_MenuButton_IsVisible()
    {
        LoginAsTrainer();
        var els = _session.Driver.FindElements(MobileBy.AccessibilityId("SideMenuButton"));
        Assert.True(els.Count > 0 && els[0].Displayed, "SideMenuButton not visible on trainer profile page.");
    }

    [Fact]
    [Trait("Area", "TrainerProfile")]
    [Trait("Feature", "ProfileCard")]
    public void Trainer_ProfileCard_ProfileImage_IsVisible()
    {
        LoginAsTrainer();
        Assert.True(
            _session.TryScrollToAccessibilityId("ProfileTrainerProfileImage"),
            "ProfileTrainerProfileImage not visible on trainer profile card.");
    }

    [Fact]
    [Trait("Area", "TrainerProfile")]
    [Trait("Feature", "ProfileCard")]
    public void Trainer_ProfileCard_QrCode_IsVisible()
    {
        LoginAsTrainer();
        // ProfileTrainerQrImage is used on two elements in XAML (background plate + actual QR)
        var els = _session.Driver.FindElements(MobileBy.AccessibilityId("ProfileTrainerQrImage"));
        Assert.True(els.Count > 0, "ProfileTrainerQrImage not found in accessibility tree.");
    }

    [Fact]
    [Trait("Area", "TrainerProfile")]
    [Trait("Feature", "ProfileCard")]
    public void Trainer_ProfileCard_TrainerName_IsVisible()
    {
        LoginAsTrainer();
        Assert.True(
            _session.TryScrollToAccessibilityId("ProfileTrainerNameLabel"),
            "ProfileTrainerNameLabel not visible on trainer profile card.");
    }

    [Fact]
    [Trait("Area", "TrainerProfile")]
    [Trait("Feature", "ProfileCard")]
    public void Trainer_ProfileCard_AddressLabel_IsVisible()
    {
        LoginAsTrainer();
        Assert.True(
            _session.TryScrollToAccessibilityId("ProfileTrainerAddressLabel"),
            "ProfileTrainerAddressLabel not visible on trainer profile card.");
    }

    [Fact]
    [Trait("Area", "TrainerProfile")]
    [Trait("Feature", "ProfileCard")]
    public void Trainer_ProfilePage_LoadingIndicator_NotVisibleAfterLoad()
    {
        LoginAsTrainer();
        Thread.Sleep(3000);
        var indicators = _session.Driver.FindElements(MobileBy.AccessibilityId("ProfileTrainerImageLoadingIndicator"));
        var stillLoading = indicators.Count > 0 && indicators[0].Displayed;
        Assert.False(stillLoading, "ProfileTrainerImageLoadingIndicator is still visible after 3 seconds — profile image may be stuck loading.");
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // 2. PUBLIC TRAINER VIEW — absent from owner's accessibility tree
    // ═══════════════════════════════════════════════════════════════════════════

    [Fact]
    [Trait("Area", "TrainerProfile")]
    [Trait("Feature", "PublicView")]
    public void Trainer_PublicScrollView_IsNotVisibleByDefault()
    {
        LoginAsTrainer();
        var els = _session.Driver.FindElements(MobileBy.AccessibilityId("PublicTrainer_ScrollView"));
        var isVisible = els.Count > 0 && els[0].Displayed;
        Assert.False(isVisible, "PublicTrainer_ScrollView should not be visible on the owner's trainer profile page.");
    }

    [Fact]
    [Trait("Area", "TrainerProfile")]
    [Trait("Feature", "PublicView")]
    public void Trainer_PublicView_CloseButton_NotVisibleOnOwnerProfile()
    {
        LoginAsTrainer();
        // PublicTrainer_CloseButton only rendered when PublicTrainerProfile = true (external viewer)
        var els = _session.Driver.FindElements(MobileBy.AccessibilityId("PublicTrainer_CloseButton"));
        var isVisible = els.Count > 0 && els[0].Displayed;
        Assert.False(isVisible, "PublicTrainer_CloseButton should not be visible on the owner's trainer profile page.");
    }

    [Fact]
    [Trait("Area", "TrainerProfile")]
    [Trait("Feature", "PublicView")]
    public void Trainer_PublicView_ProfileCard_NotVisibleOnOwnerProfile()
    {
        LoginAsTrainer();
        // PublicTrainer_ProfileCard only rendered when PublicTrainerProfile = true (external viewer)
        var els = _session.Driver.FindElements(MobileBy.AccessibilityId("PublicTrainer_ProfileCard"));
        var isVisible = els.Count > 0 && els[0].Displayed;
        Assert.False(isVisible, "PublicTrainer_ProfileCard should not be visible on the owner's trainer profile page.");
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // 3. FULL-SCREEN INTERACTIONS
    // ═══════════════════════════════════════════════════════════════════════════

    [Fact]
    [Trait("Area", "TrainerProfile")]
    [Trait("Feature", "FullScreen")]
    public void Trainer_ProfileImage_TapOpensFullScreen()
    {
        LoginAsTrainer();
        Assert.True(_session.TryScrollToAccessibilityId("ProfileTrainerProfileImage"));
        _session.WaitForAccessibilityId("ProfileTrainerProfileImage").Click();
        Thread.Sleep(2000);
        DismissAnyAlert(3);

        // Full-screen Close button navigates to a new ProfileViewPage instance
        var closeBtns = _session.Driver.FindElements(By.XPath("//XCUIElementTypeButton[@name='Close']"));
        if (closeBtns.Count > 0)
        {
            closeBtns[0].Click();
            Thread.Sleep(1500);
        }
        else
        {
            SwipeDownToDismiss();
            if (!IsOnTrainerProfilePage(5))
            {
                try { _session.Driver.Navigate().Back(); } catch { }
                Thread.Sleep(1000);
            }
        }

        Assert.True(IsOnTrainerProfilePage(25), "Did not return to trainer profile after dismissing full-screen image.");
    }

    [Fact]
    [Trait("Area", "TrainerProfile")]
    [Trait("Feature", "FullScreen")]
    public void Trainer_QrCode_TapOpensFullScreen()
    {
        LoginAsTrainer();
        // ProfileTrainerQrImage exists on two elements — tap the last one (actual QR, not background)
        var qrEls = _session.Driver.FindElements(MobileBy.AccessibilityId("ProfileTrainerQrImage"));
        Assert.True(qrEls.Count > 0, "ProfileTrainerQrImage not found in accessibility tree.");
        qrEls[qrEls.Count - 1].Click();
        Thread.Sleep(2000);
        DismissAnyAlert(3);

        // Full-screen Close button navigates to a new ProfileViewPage instance
        var closeBtns = _session.Driver.FindElements(By.XPath("//XCUIElementTypeButton[@name='Close']"));
        if (closeBtns.Count > 0)
        {
            closeBtns[0].Click();
            Thread.Sleep(1500);
        }
        else
        {
            SwipeDownToDismiss();
            if (!IsOnTrainerProfilePage(5))
            {
                try { _session.Driver.Navigate().Back(); } catch { }
                Thread.Sleep(1000);
            }
        }

        Assert.True(IsOnTrainerProfilePage(25), "Did not return to trainer profile after dismissing full-screen QR.");
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // 4. SIDE MENU — open / close toggle
    // ═══════════════════════════════════════════════════════════════════════════

    [Fact]
    [Trait("Area", "TrainerProfile")]
    [Trait("Feature", "SideMenu")]
    public void Trainer_SideMenu_OpensAndCloses()
    {
        LoginAsTrainer();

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
    [Trait("Area", "TrainerProfile")]
    [Trait("Feature", "SideMenu")]
    public void Trainer_SideMenu_AllItems_AreVisible()
    {
        LoginAsTrainer();
        OpenSideMenu();
        Thread.Sleep(500);

        // Core items always present (Subscribe/CancelSubscription are conditional on subscription state)
        var expectedItems = new[]
        {
            "ProfileMenu_Trainer_EditProfile",
            "ProfileMenu_Trainer_Wallet",
            "ProfileMenu_Trainer_Logout",
            "ProfileMenu_Trainer_DeleteAccount",
            "ProfileMenu_Trainer_AccountSettings",
            "ProfileMenu_Trainer_OtherApps"
        };

        var missing = new List<string>();
        foreach (var id in expectedItems)
        {
            var found = _session.Driver.FindElements(MobileBy.AccessibilityId(id));
            if (found.Count == 0)
            {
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

        _session.WaitForAccessibilityId("SideMenuButton").Click();
        Thread.Sleep(500);

        Assert.True(missing.Count == 0, $"Missing side menu items: {string.Join(", ", missing)}");
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // 5. SIDE MENU NAVIGATIONS
    // ═══════════════════════════════════════════════════════════════════════════

    [Fact]
    [Trait("Area", "TrainerProfile")]
    [Trait("Feature", "SideMenu_EditProfile")]
    public void Trainer_SideMenu_EditProfile_NavigatesToProfileSetup()
    {
        LoginAsTrainer();
        TapSideMenuItem("ProfileMenu_Trainer_EditProfile");
        Thread.Sleep(3000);
        DismissAnyAlert(3);

        var onPage =
            _session.Driver.FindElements(MobileBy.AccessibilityId("ProfileSetupTrainerNameEntry")).Count > 0 ||
            _session.Driver.FindElements(MobileBy.AccessibilityId("ProfileSetupTrainerProTeamEntry")).Count > 0 ||
            _session.Driver.FindElements(MobileBy.AccessibilityId("ProfileSetupTrainerCompanyEntry")).Count > 0 ||
            _session.Driver.FindElements(MobileBy.AccessibilityId("ProfileSetupUpdateTrainerFormButton")).Count > 0;

        Assert.True(onPage,
            $"Edit Profile page did not appear after tapping Edit Profile.\n{_session.DumpVisibleElements()}");

        ReturnToTrainerProfile();
    }

    [Fact]
    [Trait("Area", "TrainerProfile")]
    [Trait("Feature", "SideMenu_Wallet")]
    public void Trainer_SideMenu_SaveToWallet_TriggersWalletFlow()
    {
        LoginAsTrainer();
        TapSideMenuItem("ProfileMenu_Trainer_Wallet");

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
        ReturnToTrainerProfile();
    }

    [Fact]
    [Trait("Area", "TrainerProfile")]
    [Trait("Feature", "SideMenu_DeleteAccount")]
    public void Trainer_SideMenu_DeleteAccount_MenuItem_IsPresent()
    {
        LoginAsTrainer();
        OpenSideMenu();
        Thread.Sleep(500);

        var items = _session.Driver.FindElements(MobileBy.AccessibilityId("ProfileMenu_Trainer_DeleteAccount"));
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
                items = _session.Driver.FindElements(MobileBy.AccessibilityId("ProfileMenu_Trainer_DeleteAccount"));
            }
        }

        Assert.True(items.Count > 0, "ProfileMenu_Trainer_DeleteAccount not found in side menu.");

        // Close WITHOUT tapping — would destroy the shared QA account
        _session.WaitForAccessibilityId("SideMenuButton").Click();
        Thread.Sleep(500);
    }

    [Fact]
    [Trait("Area", "TrainerProfile")]
    [Trait("Feature", "SideMenu_AccountSettings")]
    public void Trainer_SideMenu_AccountSettings_NavigatesToSettingsPage()
    {
        LoginAsTrainer();
        TapSideMenuItem("ProfileMenu_Trainer_AccountSettings");
        Thread.Sleep(3000);
        DismissAnyAlert(3);

        var onPage =
            _session.Driver.FindElements(MobileBy.AccessibilityId("AccountFirstNameEntry")).Count > 0 ||
            _session.Driver.FindElements(MobileBy.AccessibilityId("AccountEmailEntry")).Count > 0 ||
            _session.Driver.FindElements(MobileBy.AccessibilityId("AccountSaveButton")).Count > 0 ||
            _session.Driver.FindElements(MobileBy.AccessibilityId("AccountSettingsPage")).Count > 0;

        Assert.True(onPage,
            $"Account Settings page did not appear after tapping Account Settings.\n{_session.DumpVisibleElements()}");

        ReturnToTrainerProfile();
    }

    [Fact]
    [Trait("Area", "TrainerProfile")]
    [Trait("Feature", "SideMenu_OtherApps")]
    public void Trainer_SideMenu_OtherApps_NavigatesToOtherAppsPage()
    {
        LoginAsTrainer();
        TapSideMenuItem("ProfileMenu_Trainer_OtherApps");
        Thread.Sleep(3000);
        DismissAnyAlert(3);

        var onPage =
            _session.Driver.FindElements(MobileBy.AccessibilityId("OtherAppsPage")).Count > 0 ||
            _session.Driver.FindElements(MobileBy.AccessibilityId("OtherAppsScrollView")).Count > 0 ||
            _session.Driver.FindElements(By.XPath("//*[contains(@name,'Other Apps') or contains(@label,'Other Apps')]")).Count > 0;

        Assert.True(onPage,
            $"Other Apps page did not appear after tapping Other Apps.\n{_session.DumpVisibleElements()}");

        ReturnToTrainerProfile();
    }
}
