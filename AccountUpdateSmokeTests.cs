using OpenQA.Selenium.Appium;
using Xunit;

namespace BaseBallerApp.UITests;

/// <summary>
/// Suite: Account Update
/// Run with: dotnet test --filter "TypeName=BaseBallerApp.UITests.AccountUpdateSmokeTests"
/// Depends on QA accounts already existing — run RegistrationSmokeTests first if needed.
/// Each test: logs in, opens Account Settings via the side menu, fills account fields, taps Save,
/// and verifies navigation back to ProfileViewPage (SideMenuButton visible).
/// </summary>
[Collection("03-AccountUpdate")]
[Trait("Suite", "AccountUpdate")]
public sealed class AccountUpdateSmokeTests : SmokeTestBase, IClassFixture<UiTestSession>
{
    public AccountUpdateSmokeTests(UiTestSession session) : base(session) { }

    // Navigates to Account Settings from the side menu.
    // Requires the app to be redeployed with the SideMenuScrollView fix in ProfileViewPage.xaml.
    private void TapAccountSettingsMenuItem(string automationId)
    {
        // Try direct tap (works after redeploy with correct AutomationId)
        var items = _session.Driver.FindElements(MobileBy.AccessibilityId(automationId));
        if (items.Count > 0) { items[0].Click(); return; }

        // Scroll the side menu ScrollView (works after redeploy with SideMenuScrollView)
        var scrollViews = _session.Driver.FindElements(MobileBy.AccessibilityId("SideMenuScrollView"));
        if (scrollViews.Count > 0)
        {
            _session.Driver.ExecuteScript("mobile: scroll", new Dictionary<string, object>
            {
                ["element"] = ((OpenQA.Selenium.Appium.AppiumElement)scrollViews[0]).Id,
                ["direction"] = "down"
            });
            Thread.Sleep(500);
            var scrolledItems = _session.Driver.FindElements(MobileBy.AccessibilityId(automationId));
            if (scrolledItems.Count > 0) { scrolledItems[0].Click(); return; }
        }

        Assert.Fail($"Account Settings menu item '{automationId}' not found. " +
                    "The app must be redeployed with the SideMenuScrollView fix in ProfileViewPage.xaml.");
    }

    [Fact]
    [Trait("Area", "AccountUpdate")]
    [Trait("AccountType", "Player")]
    public void Player_Account_Update_Succeeds_With_Qa_Credentials()
    {
        FillLogin(_session.Settings.QaLoginPlayerEmail, _session.Settings.QaLoginPlayerPassword);
        _session.WaitForAccessibilityId("SideMenuButton", 60);

        // Open side menu → Account Settings
        _session.WaitForAccessibilityId("SideMenuButton").Click();
        Thread.Sleep(1000);
        TapAccountSettingsMenuItem("ProfileMenu_Player_AccountSettings");
        Thread.Sleep(500);

        // Wait for AccountViewPage
        _session.WaitForAccessibilityId("AccountFirstNameEntry", 60);

        // Fill contact fields
        _session.EnterTextByAccessibilityId("AccountFirstNameEntry", "QA");
        _session.EnterTextByAccessibilityId("AccountLastNameEntry", "Player");
        _session.EnterTextByAccessibilityId("AccountEmailEntry", _session.Settings.QaLoginPlayerEmail);
        _session.EnterTextByAccessibilityId("AccountPhoneEntry", "5550001111");

        // Fill address fields
        Assert.True(_session.TryScrollToAccessibilityId("AccountAddressLine1Entry"));
        _session.EnterTextByAccessibilityId("AccountAddressLine1Entry", "123 QA Street");
        _session.EnterTextByAccessibilityId("AccountCityEntry", "QA City");
        _session.EnterTextByAccessibilityId("AccountStateEntry", "FL");
        _session.EnterTextByAccessibilityId("AccountZipCodeEntry", "33101");

        // Favorite team picker
        Assert.True(_session.TryScrollToAccessibilityId("FavoriteTeamPicker"));
        _session.SelectPickerByAccessibilityId("FavoriteTeamPicker", "New York Yankees");

        // Tap Save
        Assert.True(_session.TryScrollToAccessibilityId("AccountSaveButton"));
        _session.WaitForAccessibilityId("AccountSaveButton", 10).Click();

        // Verify back on ProfileViewPage
        _session.WaitForAccessibilityId("SideMenuButton", 60);
        Assert.True(_session.Driver.FindElements(MobileBy.AccessibilityId("SideMenuButton")).Count > 0,
            "ProfileViewPage did not appear after Player account update.");
    }

    [Fact]
    [Trait("Area", "AccountUpdate")]
    [Trait("AccountType", "Team")]
    public void Team_Account_Update_Succeeds_With_Qa_Credentials()
    {
        FillLogin(_session.Settings.QaLoginTeamEmail, _session.Settings.QaLoginTeamPassword);
        _session.WaitForAccessibilityId("SideMenuButton", 60);

        // Open side menu → Account Settings
        _session.WaitForAccessibilityId("SideMenuButton").Click();
        Thread.Sleep(1000);
        TapAccountSettingsMenuItem("ProfileMenu_Team_AccountSettings");
        Thread.Sleep(500);

        // Wait for AccountViewPage
        _session.WaitForAccessibilityId("AccountFirstNameEntry", 60);

        // Fill contact fields (Team has no phone or address)
        _session.EnterTextByAccessibilityId("AccountFirstNameEntry", "QA");
        _session.EnterTextByAccessibilityId("AccountLastNameEntry", "Team");
        _session.EnterTextByAccessibilityId("AccountEmailEntry", _session.Settings.QaLoginTeamEmail);

        // Favorite team picker
        Assert.True(_session.TryScrollToAccessibilityId("FavoriteTeamPicker"));
        _session.SelectPickerByAccessibilityId("FavoriteTeamPicker", "New York Yankees");

        // Tap Save
        Assert.True(_session.TryScrollToAccessibilityId("AccountSaveButton"));
        _session.WaitForAccessibilityId("AccountSaveButton", 10).Click();

        // Verify back on ProfileViewPage
        _session.WaitForAccessibilityId("SideMenuButton", 60);
        Assert.True(_session.Driver.FindElements(MobileBy.AccessibilityId("SideMenuButton")).Count > 0,
            "ProfileViewPage did not appear after Team account update.");
    }

    [Fact]
    [Trait("Area", "AccountUpdate")]
    [Trait("AccountType", "Trainer")]
    public void Trainer_Account_Update_Succeeds_With_Qa_Credentials()
    {
        FillLogin(_session.Settings.QaLoginTrainerEmail, _session.Settings.QaLoginTrainerPassword);
        _session.WaitForAccessibilityId("SideMenuButton", 60);

        // Open side menu → Account Settings
        _session.WaitForAccessibilityId("SideMenuButton").Click();
        Thread.Sleep(1000);
        TapAccountSettingsMenuItem("ProfileMenu_Trainer_AccountSettings");
        Thread.Sleep(500);

        // Wait for AccountViewPage
        _session.WaitForAccessibilityId("AccountFirstNameEntry", 60);

        // Fill contact fields
        _session.EnterTextByAccessibilityId("AccountFirstNameEntry", "QA");
        _session.EnterTextByAccessibilityId("AccountLastNameEntry", "Trainer");
        _session.EnterTextByAccessibilityId("AccountEmailEntry", _session.Settings.QaLoginTrainerEmail);
        _session.EnterTextByAccessibilityId("AccountPhoneEntry", "5550003333");

        // Fill address fields
        Assert.True(_session.TryScrollToAccessibilityId("AccountAddressLine1Entry"));
        _session.EnterTextByAccessibilityId("AccountAddressLine1Entry", "789 QA Blvd");
        _session.EnterTextByAccessibilityId("AccountCityEntry", "QA City");
        _session.EnterTextByAccessibilityId("AccountStateEntry", "FL");
        _session.EnterTextByAccessibilityId("AccountZipCodeEntry", "33103");

        // Favorite team picker
        Assert.True(_session.TryScrollToAccessibilityId("FavoriteTeamPicker"));
        _session.SelectPickerByAccessibilityId("FavoriteTeamPicker", "New York Yankees");

        // Tap Save
        Assert.True(_session.TryScrollToAccessibilityId("AccountSaveButton"));
        _session.WaitForAccessibilityId("AccountSaveButton", 10).Click();

        // Verify back on ProfileViewPage
        _session.WaitForAccessibilityId("SideMenuButton", 60);
        Assert.True(_session.Driver.FindElements(MobileBy.AccessibilityId("SideMenuButton")).Count > 0,
            "ProfileViewPage did not appear after Trainer account update.");
    }
}
