using OpenQA.Selenium.Appium;
using Xunit;

namespace BaseBallerApp.UITests;

/// <summary>
/// Suite: Profile Update
/// Run with: dotnet test --filter "TypeName=BaseBallerApp.UITests.ProfileUpdateSmokeTests"
/// Depends on QA accounts already existing — run RegistrationSmokeTests first if needed.
/// Each test: logs in, opens Edit Profile via the side menu, fills the same ProfileSetupPage
/// fields used during registration, then taps the Update button instead of the Add/Save button.
/// </summary>
[Collection("04-ProfileUpdate")]
[Trait("Suite", "ProfileUpdate")]
public sealed class ProfileUpdateSmokeTests : SmokeTestBase, IClassFixture<UiTestSession>
{
    public ProfileUpdateSmokeTests(UiTestSession session) : base(session) { }

    [Fact]
    [Trait("Area", "ProfileUpdate")]
    [Trait("AccountType", "Player")]
    public void Player_Profile_Update_Succeeds_With_Qa_Credentials()
    {
        FillLogin(_session.Settings.QaLoginPlayerEmail, _session.Settings.QaLoginPlayerPassword);
        _session.WaitForAccessibilityId("SideMenuButton", 60);

        // Open side menu → Edit Profile
        _session.WaitForAccessibilityId("SideMenuButton").Click();
        Thread.Sleep(1000);
        _session.WaitForAccessibilityId("ProfileMenu_Player_EditProfile", 15).Click();

        // Wait for Player ProfileSetupPage
        Assert.True(WaitForPlayerProfileSetupOrFail(60), "Player ProfileSetupPage did not appear.");

        // Same fields as registration
        AssertScrolledTo("ProfileSetupPlayerImage");
        _session.SelectFirstImageFromGallery("ProfileSetupPlayerImage");
        _session.DismissPhotoPickerIfOpen();

        AssertScrolledTo("ProfileSetupGradYearEntry");
        _session.EnterTextByAccessibilityId("ProfileSetupGradYearEntry", "2027");
        Thread.Sleep(500);

        AssertScrolledTo("ProfileSetupPrimaryPositionPicker");
        _session.SelectPickerByAccessibilityId("ProfileSetupPrimaryPositionPicker", "Designated Hitter");
        Thread.Sleep(800);

        AssertScrolledTo("ProfileSetupSecondaryPositionPicker");
        _session.SelectPickerByAccessibilityId("ProfileSetupSecondaryPositionPicker", "Left Field");
        Thread.Sleep(800);

        AssertScrolledTo("ProfileSetupPerfectGameLinkEntry");
        _session.EnterTextByAccessibilityId("ProfileSetupPerfectGameLinkEntry", "https://perfectgame.test/qa-updated");

        AssertScrolledTo("ProfileSetupProspectWireLinkEntry");
        _session.EnterTextByAccessibilityId("ProfileSetupProspectWireLinkEntry", "https://prospectwire.test/qa-updated");
        _session.CloseSoftKeyboard();
        Thread.Sleep(500);

        // Tap Update button — scroll down to reveal it, try by AccessibilityId (Button, new binary) then by Frame containing "Next" label (old binary)
        _session.ScrollDown();
        Thread.Sleep(500);
        bool tapped;
        var updateBtns = _session.Driver.FindElements(MobileBy.AccessibilityId("ProfileSetupUpdateButton"));
        if (updateBtns.Count > 0)
        {
            updateBtns[0].Click();
            tapped = true;
        }
        else
        {
            tapped = _session.TapFrameContainingText("Next");
        }
        Assert.True(tapped, "Update/Next button not found on Player ProfileSetupPage.");

        // After update, app navigates to PlayerBio form — verify we landed there
        _session.WaitForAccessibilityId("BioFormSaveButton", 60);
        Assert.True(_session.Driver.FindElements(MobileBy.AccessibilityId("BioFormSaveButton")).Count > 0,
            "PlayerBio page did not appear after Player profile update.");
    }

    [Fact]
    [Trait("Area", "ProfileUpdate")]
    [Trait("AccountType", "Team")]
    public void Team_Profile_Update_Succeeds_With_Qa_Credentials()
    {
        FillLogin(_session.Settings.QaLoginTeamEmail, _session.Settings.QaLoginTeamPassword);
        _session.WaitForAccessibilityId("SideMenuButton", 60);

        // Open side menu → Edit Profile
        _session.WaitForAccessibilityId("SideMenuButton").Click();
        Thread.Sleep(1000);
        _session.WaitForAccessibilityId("ProfileMenu_Team_EditProfile", 15).Click();

        // Wait for Team ProfileSetupPage
        _session.WaitForAccessibilityId("ProfileSetupTeamNameEntry", 60);

        // Same fields as registration
        _session.SelectFirstImageFromGallery("ProfileSetupTeamImage");
        _session.DismissPhotoPickerIfOpen();
        _session.WaitForAccessibilityId("ProfileSetupTeamNameEntry", 30);

        try
        {
            _session.EnterTextByAccessibilityId("ProfileSetupTeamNameEntry", $"QA Team Updated {DateTime.UtcNow:HHmmss}");
        }
        catch (InvalidOperationException)
        {
            Assert.True(_session.IsAccessibilityIdPresent("ProfileSetupTeamNameEntry"),
                "ProfileSetupTeamNameEntry disappeared while updating team profile.");
        }

        Assert.True(_session.TryScrollToAccessibilityId("ProfileSetupTeamAddressEntry"));
        _session.EnterTextByAccessibilityId("ProfileSetupTeamAddressEntry", "Florida, Parrish");

        Assert.True(_session.TryScrollToAccessibilityId("ProfileSetupTeamPhoneEntry"));
        _session.EnterTextByAccessibilityId("ProfileSetupTeamPhoneEntry", "5559876543");

        Assert.True(_session.TryScrollToAccessibilityId("ProfileSetupHeadCoachEntry"));
        _session.EnterTextByAccessibilityId("ProfileSetupHeadCoachEntry", "QA Coach Updated");
        _session.CloseSoftKeyboard();

        // Tap Update instead of Add
        Assert.True(_session.TryScrollToAccessibilityId("ProfileSetupUpdateTeamFormButton"));
        _session.WaitForAccessibilityId("ProfileSetupUpdateTeamFormButton", 15).Click();

        // Verify back on ProfileViewPage
        WaitForTeamProfileViewAfterUpdate();
        Assert.True(_session.Driver.FindElements(MobileBy.AccessibilityId("SideMenuButton")).Count > 0,
            "ProfileViewPage did not return after Team profile update.");
    }

    private void WaitForTeamProfileViewAfterUpdate(int timeoutSeconds = 90)
    {
        var end = DateTime.UtcNow.AddSeconds(timeoutSeconds);
        while (DateTime.UtcNow < end)
        {
            var alertText = _session.GetVisibleAlertText();
            if (!string.IsNullOrWhiteSpace(alertText))
            {
                if (alertText.Contains("success", StringComparison.OrdinalIgnoreCase)
                 || alertText.Contains("updated", StringComparison.OrdinalIgnoreCase)
                 || alertText.Contains("saved", StringComparison.OrdinalIgnoreCase))
                {
                    _session.DismissAlert();
                    Thread.Sleep(1000);
                    continue;
                }

                throw new Xunit.Sdk.XunitException($"Team profile update displayed an alert: {alertText}");
            }

            if (_session.IsAccessibilityIdPresent("SideMenuButton")
             || _session.IsAccessibilityIdPresent("ProfileTeamProfileContainer"))
            {
                return;
            }

            Thread.Sleep(500);
        }

        throw new Xunit.Sdk.XunitException(
            $"ProfileViewPage did not return after Team profile update.\n{_session.DumpVisibleElements()}");
    }

    [Fact]
    [Trait("Area", "ProfileUpdate")]
    [Trait("AccountType", "Trainer")]
    public void Trainer_Profile_Update_Succeeds_With_Qa_Credentials()
    {
        FillLogin(_session.Settings.QaLoginTrainerEmail, _session.Settings.QaLoginTrainerPassword);
        _session.WaitForAccessibilityId("SideMenuButton", 60);

        // Open side menu → Edit Profile
        _session.WaitForAccessibilityId("SideMenuButton").Click();
        Thread.Sleep(1000);
        _session.WaitForAccessibilityId("ProfileMenu_Trainer_EditProfile", 15).Click();

        // Wait for Trainer ProfileSetupPage
        _session.WaitForAccessibilityId("ProfileSetupTrainerBirthdayPicker", 60);

        // Same fields as registration
        _session.SelectFirstImageFromGallery("ProfileSetupTrainerImage");
        _session.DismissPhotoPickerIfOpen();
        _session.WaitForAccessibilityId("ProfileSetupTrainerBirthdayPicker", 30);
        Thread.Sleep(2000);

        Assert.True(_session.TryScrollToAccessibilityId("ProfileSetupTrainerCollegeEntry"));
        _session.EnterTextByAccessibilityId("ProfileSetupTrainerCollegeEntry", "QA College Updated");

        Assert.True(_session.TryScrollToAccessibilityId("ProfileSetupTrainerProTeamEntry"));
        _session.EnterTextByAccessibilityId("ProfileSetupTrainerProTeamEntry", "QA Pro Team Updated");

        Assert.True(_session.TryScrollToAccessibilityId("ProfileSetupHistoryEditor"));
        _session.EnterTextByAccessibilityId("ProfileSetupHistoryEditor", "QA trainer history updated.");
        _session.CloseSoftKeyboard();

        // Tap Update instead of Save
        Assert.True(_session.TryScrollToAccessibilityId("ProfileSetupTrainerNextButton"));
        _session.WaitForAccessibilityId("ProfileSetupTrainerNextButton", 15).Click();

        // Verify back on ProfileViewPage
        WaitForTrainerProfileViewAfterUpdate();
        Assert.True(_session.Driver.FindElements(MobileBy.AccessibilityId("SideMenuButton")).Count > 0,
            "ProfileViewPage did not return after Trainer profile update.");
    }

    private void WaitForTrainerProfileViewAfterUpdate(int timeoutSeconds = 90)
    {
        var end = DateTime.UtcNow.AddSeconds(timeoutSeconds);
        while (DateTime.UtcNow < end)
        {
            var alertText = _session.GetVisibleAlertText();
            if (!string.IsNullOrWhiteSpace(alertText))
            {
                if (alertText.Contains("success", StringComparison.OrdinalIgnoreCase)
                 || alertText.Contains("updated", StringComparison.OrdinalIgnoreCase)
                 || alertText.Contains("saved", StringComparison.OrdinalIgnoreCase))
                {
                    _session.DismissAlert();
                    Thread.Sleep(1000);
                    continue;
                }

                throw new Xunit.Sdk.XunitException($"Trainer profile update displayed an alert: {alertText}");
            }

            if (_session.IsAccessibilityIdPresent("SideMenuButton")
             || _session.IsAccessibilityIdPresent("ProfileTrainerProfileContainer"))
            {
                return;
            }

            Thread.Sleep(500);
        }

        throw new Xunit.Sdk.XunitException(
            $"ProfileViewPage did not return after Trainer profile update.\n{_session.DumpVisibleElements()}");
    }
}
