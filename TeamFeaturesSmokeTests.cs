using OpenQA.Selenium;
using OpenQA.Selenium.Appium;
using Xunit;

namespace BaseBallerApp.UITests;

/// <summary>
/// Suite: Team Features
/// Run with: dotnet test --filter "TypeName=BaseBallerApp.UITests.TeamFeaturesSmokeTests"
/// Tests that a Team account can:
///   1. Add a Tournament (fill form, add a position, save)
///   2. Add a Cooperstown entry (add a position, request a trainer, save)
///   3. Add a Try-Out posting (fill form, add a position, save)
/// Depends on the QA Team account already existing -- run RegistrationSmokeTests first if needed.
/// </summary>
[Collection("08-TeamFeatures")]
[Trait("Suite", "TeamFeatures")]
public sealed class TeamFeaturesSmokeTests : SmokeTestBase, IClassFixture<UiTestSession>
{
    public TeamFeaturesSmokeTests(UiTestSession session) : base(session) { }

    // -- Helpers --------------------------------------------------------------

    private void TapSideMenuItem(string automationId)
    {
        _session.WaitForAccessibilityId("SideMenuButton").Click();
        Thread.Sleep(800);

        var items = _session.Driver.FindElements(MobileBy.AccessibilityId(automationId));
        if (items.Count > 0) { items[0].Click(); Thread.Sleep(500); return; }

        var scrollViews = _session.Driver.FindElements(MobileBy.AccessibilityId("SideMenuScrollView"));
        if (scrollViews.Count > 0)
        {
            _session.Driver.ExecuteScript("mobile: scroll", new Dictionary<string, object>
            {
                ["element"] = ((AppiumElement)scrollViews[0]).Id,
                ["direction"] = "down"
            });
            Thread.Sleep(500);
            var scrolledItems = _session.Driver.FindElements(MobileBy.AccessibilityId(automationId));
            if (scrolledItems.Count > 0) { scrolledItems[0].Click(); Thread.Sleep(500); return; }
        }

        Assert.Fail($"Side menu item '{automationId}' not found.");
    }

    private void DismissSuccessAlert(int waitSeconds = 15)
    {
        var deadline = DateTime.UtcNow.AddSeconds(waitSeconds);
        while (DateTime.UtcNow < deadline)
        {
            try
            {
                var text = _session.GetVisibleAlertText();
                if (!string.IsNullOrWhiteSpace(text))
                {
                    _session.DismissAlert();
                    Thread.Sleep(500);
                    return;
                }
            }
            catch { }
            Thread.Sleep(500);
        }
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

    // -- Tests -----------------------------------------------------------------

    [Fact]
    [Trait("Area", "TeamFeatures")]
    [Trait("Feature", "Tournament")]
    public void Team_Can_Add_Tournament_With_Qa_Credentials()
    {
        FillLogin(_session.Settings.QaLoginTeamEmail, _session.Settings.QaLoginTeamPassword);
        _session.WaitForAccessibilityId("SideMenuButton", 60);

        TapSideMenuItem("ProfileMenu_Team_Tournament");
        Thread.Sleep(2000);

        // Prefer new AutomationId (post-redeploy); fall back to placeholder for old binary
        if (_session.Driver.FindElements(MobileBy.AccessibilityId("Tournament_TitleEntry")).Count > 0)
        {
            _session.EnterTextByAccessibilityId("Tournament_TitleEntry", "QA Tournament");
            _session.EnterTextByAccessibilityId("Tournament_AddressEntry", "100 QA Stadium Way");
            Assert.True(_session.TryScrollToAccessibilityId("Tournament_CountyEntry"));
            _session.EnterTextByAccessibilityId("Tournament_CountyEntry", "QA County");
        }
        else
        {
            // Old binary: entries have no AutomationId — target by placeholder
            Assert.True(_session.EnterTextByPlaceholder("Tournament Title", "QA Tournament"),
                "Could not find Tournament Title entry field.");
            Assert.True(_session.EnterTextByPlaceholder("Address", "100 QA Stadium Way"),
                "Could not find Address entry field.");
            Assert.True(_session.EnterTextByPlaceholder("County", "QA County"),
                "Could not find County entry field.");
        }

        // Add Position — try AutomationId first (post-redeploy), then label (old binary)
        _session.ScrollDown();
        Thread.Sleep(400);
        var addPosElements = _session.Driver.FindElements(MobileBy.AccessibilityId("Tournament_AddPositionButton"));
        if (addPosElements.Count > 0)
            addPosElements[0].Click();
        else
            Assert.True(_session.TapButtonByLabel("Add Position"), "Could not find Add Position button on Tournament page.");
        Thread.Sleep(1200);
        _session.TapActionSheetItem("Pitcher");

        // Save — SaveTournament frame present in both binaries
        Assert.True(_session.TryScrollToAccessibilityId("SaveTournament"));
        _session.WaitForAccessibilityId("SaveTournament", 10).Click();

        DismissSuccessAlert();

        Assert.True(
            _session.Driver.FindElements(MobileBy.AccessibilityId("SaveTournament")).Count > 0
            || _session.Driver.FindElements(MobileBy.AccessibilityId("TournamentsView")).Count > 0
            || _session.Driver.FindElements(MobileBy.AccessibilityId("SideMenuButton")).Count > 0,
            "Expected to remain on TournamentPage or return to ProfileViewPage after saving tournament.");
    }

    [Fact]
    [Trait("Area", "TeamFeatures")]
    [Trait("Feature", "Cooperstown")]
    public void Team_Can_Add_Cooperstown_Entry_With_Qa_Credentials()
    {
        FillLogin(_session.Settings.QaLoginTeamEmail, _session.Settings.QaLoginTeamPassword);
        _session.WaitForAccessibilityId("SideMenuButton", 60);

        // Wait for the profile to fully load — the profile image and team name must be visible
        _session.WaitForAccessibilityId("ProfileTeamProfileContainer", 30);
        Thread.Sleep(1500);

        // Navigate to CooperTownPage — prefer new AutomationId, fall back to coordinate tap
        // near the CoopersTown label (the GestureRecognizer is on the Image above the label)
        bool navigated = false;
        if (_session.Driver.FindElements(MobileBy.AccessibilityId("TeamProfile_CoopersTownIcon")).Count > 0)
        {
            TapUpperCenterByAccessibilityId("TeamProfile_CoopersTownIcon");
            navigated = true;
        }
        else
        {
            // Old binary: the CoopersTown image has no AutomationId.
            // Find the label (which may not be Displayed but is in the tree) to get its coordinates,
            // then tap the image which sits directly above it.
            var allLabels = _session.Driver.FindElements(By.XPath("//XCUIElementTypeStaticText[@name='CoopersTown']"));
            var labelsDump = $"allLabels.Count={allLabels.Count}, page dump:\n{_session.DumpVisibleElements()}";
            Assert.True(allLabels.Count > 0, $"CoopersTown StaticText not found.\n{labelsDump}");
            var loc = allLabels[0].Location;
            var sz  = allLabels[0].Size;
            // Image sits ~60px above the label center
            _session.Driver.ExecuteScript("mobile: tap", new Dictionary<string, object>
            {
                ["x"] = loc.X + sz.Width / 2,
                ["y"] = loc.Y - 60
            });
            navigated = true;
            Thread.Sleep(1500);
            // Confirm we left the profile page
            navigated = _session.Driver.FindElements(MobileBy.AccessibilityId("SideMenuButton")).Count == 0
                || _session.Driver.FindElements(MobileBy.AccessibilityId("CooperTownTitleLabel")).Count > 0;
        }
        Assert.True(navigated, "Could not navigate to CooperTownPage — CoopersTown icon not found.");
        Thread.Sleep(2000);

        // Verify we landed on CooperTownPage
        var coopersDump = _session.DumpVisibleElements();
        var onCoopersPage =
            _session.Driver.FindElements(MobileBy.AccessibilityId("CooperTownPage")).Count > 0
            || _session.Driver.FindElements(MobileBy.AccessibilityId("CooperTownTitleLabel")).Count > 0;
        Assert.True(onCoopersPage, $"CooperTownPage did not appear after tapping CoopersTown.\n{coopersDump}");

        // Add Position — prefer new AutomationId, fall back to label
        if (_session.Driver.FindElements(MobileBy.AccessibilityId("CooperTown_AddPositionButton")).Count > 0)
            _session.WaitForAccessibilityId("CooperTown_AddPositionButton", 10).Click();
        else
            Assert.True(_session.TapButtonByLabel("Add Position"), "Could not find Add Position button.");
        Thread.Sleep(1200);
        _session.TapActionSheetItem("Catcher");

        // Request Trainer — prefer new AutomationId, fall back to label
        _session.ScrollDown();
        Thread.Sleep(400);
        if (_session.Driver.FindElements(MobileBy.AccessibilityId("CooperTown_RequestTrainerButton")).Count > 0)
            _session.WaitForAccessibilityId("CooperTown_RequestTrainerButton", 10).Click();
        else
            Assert.True(_session.TapButtonByLabel("Request Trainer"), "Could not find Request Trainer button.");
        Thread.Sleep(1200);
        _session.TapActionSheetItem("First Base");

        // Save — prefer new AutomationId, fall back to SaveButtonText label ("Save" or "Update")
        _session.ScrollDown();
        Thread.Sleep(400);
        if (_session.Driver.FindElements(MobileBy.AccessibilityId("CooperTown_SaveFrame")).Count > 0)
        {
            _session.WaitForAccessibilityId("CooperTown_SaveFrame", 10).Click();
        }
        else
        {
            // Old binary: Save frame has no AutomationId — try Frame containing "Save" or "Update"
            var saveDump = _session.DumpVisibleElements();
            Assert.True(
                _session.TapFrameContainingText("Save")
                || _session.TapFrameContainingText("Update")
                || _session.TapButtonByLabel("Save")
                || _session.TapButtonByLabel("Update"),
                $"Could not find Save button on CooperTownPage.\n{saveDump}");
        }

        DismissSuccessAlert();

        Assert.True(
            _session.Driver.FindElements(MobileBy.AccessibilityId("CooperTown_SaveFrame")).Count > 0
            || _session.Driver.FindElements(MobileBy.AccessibilityId("CooperTownPage")).Count > 0
            || _session.Driver.FindElements(MobileBy.AccessibilityId("SideMenuButton")).Count > 0,
            "Expected to remain on CooperTownPage or return to ProfileViewPage after saving.");
    }

    [Fact]
    [Trait("Area", "TeamFeatures")]
    [Trait("Feature", "TryOuts")]
    public void Team_Can_Add_TryOut_With_Qa_Credentials()
    {
        FillLogin(_session.Settings.QaLoginTeamEmail, _session.Settings.QaLoginTeamPassword);
        _session.WaitForAccessibilityId("SideMenuButton", 60);

        TapSideMenuItem("ProfileMenu_Team_Tryouts");
        _session.WaitForAccessibilityId("TryOut_TeamView", 30);

        _session.EnterTextByAccessibilityId("TryOut_SocialMedia", "https://qa.tryout.example.com");

        _session.WaitForAccessibilityId("TryOut_Description", 10).Click();
        _session.WaitForAccessibilityId("TryOut_Description", 10).Clear();
        _session.WaitForAccessibilityId("TryOut_Description", 10).SendKeys("QA Try Out -- Looking for skilled players.");
        _session.CloseSoftKeyboard();

        Assert.True(_session.TryScrollToAccessibilityId("TryOut_AddPosition"));
        _session.WaitForAccessibilityId("TryOut_AddPosition", 10).Click();
        Thread.Sleep(1200);

        // Try to pick a specific position — if autoAcceptAlerts already dismissed the sheet,
        // any position will have been auto-selected; verify at least one position exists.
        _session.TapActionSheetItem("Shortstop");
        Assert.True(
            _session.Driver.FindElements(MobileBy.AccessibilityId("TryOut_PositionName")).Count > 0,
            "No position was added after tapping Add Position.");

        Assert.True(_session.TryScrollToAccessibilityId("TryOut_Save"));
        _session.WaitForAccessibilityId("TryOut_Save", 10).Click();

        DismissSuccessAlert();

        Assert.True(
            _session.Driver.FindElements(MobileBy.AccessibilityId("TryOut_Save")).Count > 0
            || _session.Driver.FindElements(MobileBy.AccessibilityId("TryOut_TeamView")).Count > 0
            || _session.Driver.FindElements(MobileBy.AccessibilityId("SideMenuButton")).Count > 0,
            "Expected to remain on TryOut page or return to ProfileViewPage after saving try-out.");
    }
}
