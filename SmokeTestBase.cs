using OpenQA.Selenium;
using OpenQA.Selenium.Appium;
using Xunit;

namespace BaseBallerApp.UITests;

/// <summary>
/// Shared helpers for all smoke test suites.
/// </summary>
public abstract class SmokeTestBase
{
    protected readonly UiTestSession _session;

    protected SmokeTestBase(UiTestSession session)
    {
        _session = session;
    }

    protected void FillRegistration(string accountType, string firstName, string lastName, string email, string password)
    {
        _session.RestartApp();
        NavigateToRegistration();

        Assert.True(_session.SelectRegistrationAccountType(accountType),
            $"Could not select account type '{accountType}'.\n{_session.DumpVisibleElements()}");

        EnterRegistrationFieldOrFail("FirstNameField", firstName);

        EnterRegistrationFieldOrFail("LastNameField", lastName);

        Assert.True(_session.TryScrollToAccessibilityId("EmailField"));
        EnterRegistrationFieldOrFail("EmailField", email);

        _session.CloseSoftKeyboard();
        Assert.True(_session.TryScrollToAccessibilityId("PasswordField"));
        EnterRegistrationFieldOrFail("PasswordField", password);

        _session.CloseSoftKeyboard();

        EnsureCheckboxState("UsagePolicyCheckbox", 0);
        EnsureCheckboxState("PrivacyPolicyCheckbox", 1);

        Assert.True(_session.TryScrollToAccessibilityId("SubmitButton"));
        var submitButton = _session.WaitForAccessibilityId("SubmitButton");
        Assert.True(submitButton.Enabled);
        submitButton.Click();
        _session.CloseSoftKeyboard();

        var alertAfterSubmit = _session.GetVisibleAlertText();
        Assert.False(!string.IsNullOrWhiteSpace(alertAfterSubmit), $"Registration alert shown: {alertAfterSubmit}");
    }

    private void EnterRegistrationFieldOrFail(string accessibilityId, string value)
    {
        _session.EnterTextByAccessibilityId(accessibilityId, value);
        if (accessibilityId.Equals("PasswordField", StringComparison.OrdinalIgnoreCase))
        {
            var boundPassword = _session.TryGetAccessibilityValue("SelectedPasswordValue") ?? string.Empty;
            Assert.Contains(value, boundPassword, StringComparison.OrdinalIgnoreCase);
            return;
        }

        var actualValue = _session.TryGetAccessibilityValue(accessibilityId, true) ?? string.Empty;
        Assert.Contains(value, actualValue, StringComparison.OrdinalIgnoreCase);
    }

    protected void FillLogin(string email, string password)
    {
        _session.RestartApp();

        if (!_session.IsAccessibilityIdVisible("LoginLabel"))
        {
            _session.WaitForAccessibilityId("LoginButton", 30).Click();
            _session.WaitForAccessibilityId("LoginLabel", 30);
        }

        _session.EnterTextByAccessibilityId("EmailField", email);
        _session.CloseSoftKeyboard();
        _session.EnterTextByAccessibilityId("PasswordField", password);
        _session.CloseSoftKeyboard();

        _session.WaitForAccessibilityId("SubmitButton", 10).Click();
    }

    protected void NavigateToRegistration()
    {
        if (_session.IsAccessibilityIdVisible("RegistrationLabel"))
        {
            for (var attempt = 0; attempt < 3 && !_session.IsAccessibilityIdVisible("RegisterButton"); attempt++)
            {
                try
                {
                    _session.Driver.ExecuteScript("mobile: tap", new Dictionary<string, object>
                    {
                        ["x"] = 45,
                        ["y"] = 115
                    });
                    Thread.Sleep(800);
                }
                catch { }

                if (_session.IsAccessibilityIdVisible("RegisterButton"))
                {
                    break;
                }

                try
                {
                    _session.Driver.Navigate().Back();
                    Thread.Sleep(800);
                }
                catch { }

                if (_session.IsAccessibilityIdVisible("RegisterButton"))
                {
                    break;
                }

                try
                {
                    var closeButtons = _session.Driver.FindElements(By.XPath("//*[@name='BackButton' and (@label='X' or @value='X')]"));
                    var closeButton = closeButtons.FirstOrDefault(e => e.Displayed);
                    if (closeButton != null)
                    {
                        closeButton.Click();
                        Thread.Sleep(800);
                    }
                }
                catch { }
            }
        }

        var registerButton = _session.WaitForAccessibilityId("RegisterButton");
        registerButton.Click();
        _session.WaitForAccessibilityId("RegistrationLabel");
    }

    protected void EnsureCheckboxState(string accessibilityId, int fallbackSwitchIndex, bool shouldBeChecked = true)
    {
        AppiumElement? checkbox = null;

        if (_session.TryScrollToAccessibilityId(accessibilityId))
        {
            checkbox = (AppiumElement)_session.WaitForAccessibilityId(accessibilityId);
        }
        else
        {
            var fallbackName = accessibilityId == "UsagePolicyCheckbox" ? "UsageCheck" : "PrivacyCheck";
            if (_session.TryScrollToAccessibilityId(fallbackName))
            {
                checkbox = (AppiumElement)_session.WaitForAccessibilityId(fallbackName);
            }
        }

        if (checkbox is null)
        {
            var switches = _session.Driver.FindElements(MobileBy.ClassName("XCUIElementTypeSwitch"));
            if (switches.Count > fallbackSwitchIndex)
            {
                checkbox = (AppiumElement)switches[fallbackSwitchIndex];
            }
        }

        Assert.NotNull(checkbox);

        var value = checkbox.GetAttribute("value") ?? string.Empty;
        var isChecked = value.Equals("1", StringComparison.OrdinalIgnoreCase)
            || value.Equals("true", StringComparison.OrdinalIgnoreCase);

        if (isChecked != shouldBeChecked)
        {
            checkbox.Click();
        }
    }

    protected void AssertSubmitEnabledState(bool expectedState, int timeoutSeconds = 10)
    {
        var end = DateTime.UtcNow.AddSeconds(timeoutSeconds);
        while (DateTime.UtcNow < end)
        {
            Assert.True(_session.TryScrollToAccessibilityId("SubmitButton", 2));
            var submitButton = _session.WaitForAccessibilityId("SubmitButton", 5);
            if (submitButton.Enabled == expectedState)
            {
                return;
            }

            Thread.Sleep(250);
        }

        var finalButton = _session.WaitForAccessibilityId("SubmitButton", 5);
        Assert.True(finalButton.Enabled == expectedState,
            $"Expected SubmitButton.Enabled to be '{expectedState}' but was '{finalButton.Enabled}'.");
    }

    protected string WaitForAlertText(int timeoutSeconds)
    {
        var end = DateTime.UtcNow.AddSeconds(timeoutSeconds);
        while (DateTime.UtcNow < end)
        {
            var alertText = _session.GetVisibleAlertText();
            if (!string.IsNullOrWhiteSpace(alertText))
            {
                return alertText;
            }

            Thread.Sleep(300);
        }

        throw new Xunit.Sdk.XunitException("Expected an alert but none was displayed.");
    }

    protected static string BuildUniqueEmail(string baseEmail, string accountType)
    {
        var at = baseEmail.IndexOf('@');
        if (at <= 0)
        {
            return $"qa.{accountType.ToLowerInvariant()}.{DateTime.UtcNow:yyyyMMddHHmmss}@baseballer.test";
        }

        var local = baseEmail[..at];
        var domain = baseEmail[(at + 1)..];
        return $"{local}+{accountType.ToLowerInvariant()}{DateTime.UtcNow:yyyyMMddHHmmss}@{domain}";
    }

    protected bool WaitForPlayerProfileSetupOrFail(int timeoutSeconds)
    {
        var end = DateTime.UtcNow.AddSeconds(timeoutSeconds);
        while (DateTime.UtcNow < end)
        {
            if (_session.IsAccessibilityIdVisible("ProfileSetupBirthdayPicker"))
            {
                return true;
            }

            var alertText = _session.GetVisibleAlertText();
            if (!string.IsNullOrWhiteSpace(alertText))
            {
                if (alertText.Contains("registered successfully", StringComparison.OrdinalIgnoreCase) ||
                    alertText.Contains("Success", StringComparison.OrdinalIgnoreCase))
                {
                    _session.DismissAlert();
                    Thread.Sleep(500);
                    continue;
                }

                throw new Xunit.Sdk.XunitException($"Registration did not continue. Alert shown: {alertText}");
            }

            Thread.Sleep(500);
        }

        return false;
    }

    protected void AssertScrolledTo(string accessibilityId, int attempts = 10)
    {
        if (!_session.TryScrollToAccessibilityId(accessibilityId, attempts))
        {
            var dump = _session.DumpVisibleElements();
            throw new Xunit.Sdk.XunitException(
                $"Element '{accessibilityId}' not found after {attempts} scroll attempts.\n{dump}");
        }
    }
}
