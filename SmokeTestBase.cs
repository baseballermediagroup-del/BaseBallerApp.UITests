using OpenQA.Selenium;
using OpenQA.Selenium.Appium;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Xunit;

namespace BaseBallerApp.UITests;

/// <summary>
/// Shared helpers for all smoke test suites.
/// </summary>
internal sealed class SubscriptionCheckFactAttribute : FactAttribute
{
    public SubscriptionCheckFactAttribute()
    {
        if (UiTestSettings.GetBool("TEST_SUBSCRIPTION_DISABLE_CHECKS", "SUBSCRIPTION_DISABLE_CHECKS", "Subscription__DisableChecks"))
        {
            Skip = "Subscription checks are disabled for this test run.";
        }
    }
}

internal sealed class Under18CheckFactAttribute : FactAttribute
{
    public Under18CheckFactAttribute()
    {
        if (UiTestSettings.GetBool("TEST_UNDER18_DISABLE_CHECKS", "UNDER18_DISABLE_CHECKS", "Under18__DisableChecks"))
        {
            Skip = "Under-18 checks are disabled for this test run.";
        }
    }
}

public abstract class SmokeTestBase
{
    protected readonly UiTestSession _session;

    protected SmokeTestBase(UiTestSession session)
    {
        _session = session;
    }

    protected void SkipIfSubscriptionChecksDisabled()
    {
        if (_session.Settings.DisableSubscriptionChecks)
        {
            throw Xunit.Sdk.SkipException.ForSkip("Subscription checks are disabled for this test run.");
        }
    }

    protected void SkipIfUnder18ChecksDisabled()
    {
        if (_session.Settings.DisableUnder18Checks)
        {
            throw Xunit.Sdk.SkipException.ForSkip("Under-18 checks are disabled for this test run.");
        }
    }

    protected void EnsureQaTeamFeatureSeedData(string tournamentTitle, string tryoutDescription)
    {
        using var client = new HttpClient
        {
            BaseAddress = new Uri(_session.Settings.ApiProductionUrl),
            Timeout = TimeSpan.FromSeconds(_session.Settings.ApiTimeoutSeconds)
        };

        var login = PostJson(client, "api/Login", new
        {
            email = _session.Settings.QaLoginTeamEmail,
            password = _session.Settings.QaLoginTeamPassword
        });

        using var loginDoc = JsonDocument.Parse(login);
        var userId = loginDoc.RootElement.GetProperty("userId").GetInt32();
        if (loginDoc.RootElement.TryGetProperty("token", out var tokenElement))
        {
            var token = tokenElement.GetString();
            if (!string.IsNullOrWhiteSpace(token))
            {
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
        }

        var teamJson = GetString(client, $"api/Team/User/{userId}");
        using var teamDoc = JsonDocument.Parse(teamJson);
        var teamId = teamDoc.RootElement.GetProperty("id").GetInt32();

        DeleteIfExists(client, $"api/TeamsTournament/{teamId}");
        DeleteIfExists(client, $"api/TeamsPosition/{teamId}");
        DeleteIfExists(client, $"api/CoopersTown/{teamId}");

        PostJson(client, "api/TeamsTournament", new
        {
            team_ID = teamId,
            id = 0,
            address = "123 QA Ballpark Way",
            state = "NY",
            county = "Otsego",
            tournament_Title = tournamentTitle,
            positions_Needed = new[] { new { position = "Pitcher" } },
            active = true
        });

        PostJson(client, "api/TeamsPosition", new
        {
            team_ID = teamId,
            position = new[] { new { position = "Pitcher" } },
            team_Social = new[] { new { socialurl = "https://baseballermedia.com" } },
            live_Till = DateTime.UtcNow.AddDays(30),
            description = tryoutDescription,
            active = true
        });

        PostJson(client, "api/CoopersTown", new
        {
            team_ID = teamId,
            positions = new[] { new { position = "Pitcher" } },
            dates_Needed = new[] { new { dateTime = DateTime.UtcNow.AddDays(14) } },
            trainers = new[]
            {
                new
                {
                    requestedPosition = "Pitching Coach",
                    message = "QA trainer specialty needed",
                    requestingUserId = userId,
                    requestType = "Team",
                    createdAt = DateTime.UtcNow
                }
            },
            active = true,
            updated_At = DateTime.UtcNow,
            created_At = DateTime.UtcNow
        });
    }

    private static string GetString(HttpClient client, string url)
    {
        using var response = client.GetAsync(url).GetAwaiter().GetResult();
        var body = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        response.EnsureSuccessStatusCode();
        return body;
    }

    private static string PostJson(HttpClient client, string url, object payload)
    {
        var json = JsonSerializer.Serialize(payload);
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        using var response = client.PostAsync(url, content).GetAwaiter().GetResult();
        var body = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        response.EnsureSuccessStatusCode();
        return body;
    }

    private static void DeleteIfExists(HttpClient client, string url)
    {
        using var response = client.DeleteAsync(url).GetAwaiter().GetResult();
        if (response.IsSuccessStatusCode || response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return;
        }

        response.EnsureSuccessStatusCode();
    }

    protected void FillRegistration(string accountType, string firstName, string lastName, string email, string password)
    {
        var deleteMenuItemId = accountType switch
        {
            "Team" => "ProfileMenu_Team_DeleteAccount",
            "Trainer" => "ProfileMenu_Trainer_DeleteAccount",
            _ => "ProfileMenu_Player_DeleteAccount",
        };
        TryDeleteExistingAccountByApi(email, password);
        TryDeleteExistingAccount(email, password, deleteMenuItemId);

        _session.RestartApp();
        NavigateToRegistration();

        Assert.True(_session.SelectRegistrationAccountType(accountType),
            $"Could not select account type '{accountType}'.\n{_session.DumpVisibleElements()}");

        Thread.Sleep(1000);

        EnterRegistrationFieldOrFail("FirstNameField", firstName);

        EnterRegistrationFieldOrFail("LastNameField", lastName);

        Assert.True(_session.TryScrollToAccessibilityId("BirthdayPicker"));
        _session.SetDatePickerYear("BirthdayPicker", DateTime.Today.AddYears(-25).Year);

        Assert.True(_session.TryScrollToAccessibilityId("EmailField"));
        EnterRegistrationFieldOrFail("EmailField", email);

        _session.CloseSoftKeyboard();
        Assert.True(_session.TryScrollToAccessibilityId("PasswordField"));
        EnterRegistrationFieldOrFail("PasswordField", password);

        _session.CloseSoftKeyboard();

        EnsureCheckboxState("UsagePolicyCheckbox", 0);
        EnsureCheckboxState("PrivacyPolicyCheckbox", 1);
        EnsureCheckboxState("CommunitySafetyPolicyCheckbox", 2);

        Assert.True(_session.TryScrollToAccessibilityId("SubmitButton"));
        var submitButton = _session.WaitForAccessibilityId("SubmitButton");
        Assert.True(submitButton.Enabled);
        submitButton.Click();
        _session.CloseSoftKeyboard();

        var deadline = DateTime.UtcNow.AddSeconds(30);
        while (DateTime.UtcNow < deadline)
        {
            var alertAfterSubmit = _session.GetVisibleAlertText();
            if (!string.IsNullOrWhiteSpace(alertAfterSubmit))
            {
                if (alertAfterSubmit.Contains("Parent Email Required", StringComparison.OrdinalIgnoreCase))
                {
                    EnterParentEmailPrompt();
                    Thread.Sleep(700);
                    continue;
                }

                if (alertAfterSubmit.Contains("success", StringComparison.OrdinalIgnoreCase)
                 || alertAfterSubmit.Contains("registered successfully", StringComparison.OrdinalIgnoreCase))
                {
                    _session.DismissAlert();
                    Thread.Sleep(700);
                    continue;
                }

                Assert.Fail($"Registration alert shown: {alertAfterSubmit}");
            }

            if (_session.IsAccessibilityIdPresent("ProfileSetupBirthdayPicker")
             || _session.IsAccessibilityIdPresent("ProfileSetupTeamNameEntry")
             || _session.IsAccessibilityIdPresent("ProfileSetupTrainerBirthdayPicker"))
            {
                return;
            }

            Thread.Sleep(500);
        }

        Assert.Fail($"Registration submit did not navigate to profile setup within 30 seconds.\n{_session.DumpVisibleElements()}");
    }

    protected void EnterParentEmailPrompt()
    {
        var fields = _session.Driver.FindElements(MobileBy.ClassName("XCUIElementTypeTextField"));
        var parentEmailField = fields.FirstOrDefault(field => field.Displayed);
        Assert.NotNull(parentEmailField);

        parentEmailField!.Click();
        parentEmailField.SendKeys("leadsingerstarke@yahoo.com");
        TapPromptKeyboardDone();

        var continueButton =
            WaitForVisibleElement(MobileBy.AccessibilityId("Continue"), TimeSpan.FromSeconds(3))
            ?? WaitForVisibleElement(By.XPath("//*[@name='Continue' or @label='Continue' or @value='Continue']"), TimeSpan.FromSeconds(3))
            ?? WaitForVisibleButtonNamed("Continue", TimeSpan.FromSeconds(3));

        if (continueButton != null)
        {
            continueButton.Click();
        }
    }

    private void TapPromptKeyboardDone()
    {
        foreach (var keyName in new[] { "Done", "Return", "Go", "OK", "Next" })
        {
            var key = _session.Driver.FindElements(MobileBy.AccessibilityId(keyName))
                .FirstOrDefault(element => element.Displayed);
            if (key == null)
                continue;

            key.Click();
            Thread.Sleep(300);
            return;
        }
    }

    private OpenQA.Selenium.IWebElement? WaitForVisibleElement(By by, TimeSpan timeout)
    {
        var end = DateTime.UtcNow.Add(timeout);
        while (DateTime.UtcNow < end)
        {
            var element = _session.Driver.FindElements(by).FirstOrDefault(candidate => candidate.Displayed);
            if (element != null)
            {
                return element;
            }

            Thread.Sleep(250);
        }

        return null;
    }

    private OpenQA.Selenium.IWebElement? WaitForVisibleButtonNamed(string buttonName, TimeSpan timeout)
    {
        var end = DateTime.UtcNow.Add(timeout);
        while (DateTime.UtcNow < end)
        {
            var element = _session.Driver.FindElements(MobileBy.ClassName("XCUIElementTypeButton"))
                .FirstOrDefault(candidate =>
                {
                    if (!candidate.Displayed)
                        return false;

                    var name = candidate.GetAttribute("name") ?? string.Empty;
                    var label = candidate.GetAttribute("label") ?? string.Empty;
                    return name.Equals(buttonName, StringComparison.OrdinalIgnoreCase)
                        || label.Equals(buttonName, StringComparison.OrdinalIgnoreCase);
                });

            if (element != null)
            {
                return element;
            }

            Thread.Sleep(250);
        }

        return null;
    }

    protected void EnterRegistrationFieldOrFail(string accessibilityId, string value)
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
        Thread.Sleep(1500);

        EnsureLoginFormVisible();

        _session.EnterTextByAccessibilityId("EmailField", email);
        _session.CloseSoftKeyboard();
        _session.EnterTextByAccessibilityId("PasswordField", password);
        _session.CloseSoftKeyboard();

        _session.TryScrollToAccessibilityId("SubmitButton", 8);
        _session.WaitForAccessibilityId("SubmitButton", 60).Click();
    }

    private void EnsureLoginFormVisible()
    {
        var deadline = DateTime.UtcNow.AddSeconds(75);
        while (DateTime.UtcNow < deadline)
        {
            if (_session.IsAccessibilityIdVisible("LoginLabel")
             || _session.IsAccessibilityIdVisible("EmailField"))
            {
                return;
            }

            if (_session.IsAccessibilityIdVisible("SideMenuButton"))
            {
                LogoutIfLoggedIn("ProfileMenu_Logout");
                Thread.Sleep(1000);
                continue;
            }

            var alertText = _session.GetVisibleAlertText();
            if (!string.IsNullOrWhiteSpace(alertText))
            {
                try { _session.DismissAlert(); } catch { }
                Thread.Sleep(500);
                continue;
            }

            var loginButtons = _session.Driver.FindElements(MobileBy.AccessibilityId("LoginButton"));
            var loginButton = loginButtons.FirstOrDefault(e => { try { return e.Displayed && e.Enabled; } catch { return false; } });
            if (loginButton != null)
            {
                loginButton.Click();
                Thread.Sleep(1000);
                continue;
            }

            Thread.Sleep(500);
        }

        Assert.Fail($"Login form did not appear before filling credentials.\n{_session.DumpVisibleElements()}");
    }

    protected void WaitForLoginSuccess(string accountType, int timeoutSeconds = 90)
    {
        var deadline = DateTime.UtcNow.AddSeconds(timeoutSeconds);

        while (DateTime.UtcNow < deadline)
        {
            if (_session.IsAccessibilityIdVisible("SideMenuButton"))
            {
                return;
            }

            var alertText = _session.GetVisibleAlertText();
            if (!string.IsNullOrWhiteSpace(alertText))
            {
                var isOptionalDeviceFeature =
                    alertText.Contains("biometric", StringComparison.OrdinalIgnoreCase) ||
                    alertText.Contains("Face ID", StringComparison.OrdinalIgnoreCase) ||
                    alertText.Contains("Touch ID", StringComparison.OrdinalIgnoreCase) ||
                    alertText.Contains("Push Notifications", StringComparison.OrdinalIgnoreCase);

                Assert.True(
                    isOptionalDeviceFeature,
                    $"{accountType} login displayed an unexpected alert: {alertText}");

                // Keep manual login available and avoid granting device permissions in smoke tests.
                _session.DismissAlert();
                Thread.Sleep(600);
                continue;
            }

            Thread.Sleep(500);
        }

        Assert.True(
            _session.IsAccessibilityIdVisible("SideMenuButton"),
            $"{accountType} profile did not load after login.\n{_session.DumpVisibleElements()}");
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
            var fallbackName = accessibilityId switch
            {
                "UsagePolicyCheckbox" => "UsageCheck",
                "PrivacyPolicyCheckbox" => "PrivacyCheck",
                "CommunitySafetyPolicyCheckbox" => "CommunitySafetyCheck",
                _ => accessibilityId
            };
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

    protected void TryDeleteExistingAccount(string email, string password, string deleteMenuItemId)
    {
        try
        {
            _session.RestartApp();

            if (!_session.IsAccessibilityIdVisible("LoginLabel"))
            {
                var loginButton = _session.WaitForAccessibilityId("LoginButton", 30);
                loginButton.Click();
                Thread.Sleep(800);
            }

            if (!_session.IsAccessibilityIdVisible("LoginLabel"))
            {
                return;
            }

            _session.EnterTextByAccessibilityId("EmailField", email);
            _session.CloseSoftKeyboard();
            _session.EnterTextByAccessibilityId("PasswordField", password);
            _session.CloseSoftKeyboard();
            _session.WaitForAccessibilityId("SubmitButton", 15).Click();

            var appeared = false;
            for (var i = 0; i < 40; i++)
            {
                var alert = _session.GetVisibleAlertText();
                if (!string.IsNullOrWhiteSpace(alert))
                {
                    _session.DismissAlert();
                    if (alert.Contains("invalid", StringComparison.OrdinalIgnoreCase)
                     || alert.Contains("failed", StringComparison.OrdinalIgnoreCase)
                     || alert.Contains("not found", StringComparison.OrdinalIgnoreCase))
                    {
                        return;
                    }
                }

                if (_session.IsAccessibilityIdVisible("SideMenuButton"))
                {
                    appeared = true;
                    break;
                }

                if (_session.IsAccessibilityIdVisible("RegisterButton")
                 || _session.IsAccessibilityIdVisible("LoginLabel"))
                {
                    return;
                }

                Thread.Sleep(1000);
            }

            if (!appeared)
            {
                return;
            }

            _session.WaitForAccessibilityId("SideMenuButton", 15).Click();
            Thread.Sleep(1000);

            for (var attempt = 0; attempt < 8; attempt++)
            {
                var items = _session.Driver.FindElements(MobileBy.AccessibilityId(deleteMenuItemId));
                var menuItem = items.FirstOrDefault(e => { try { return e.Displayed; } catch { return false; } })
                    ?? items.FirstOrDefault();
                if (menuItem != null)
                {
                    menuItem.Click();
                    Thread.Sleep(1000);
                    break;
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
            }

            var deadline = DateTime.UtcNow.AddSeconds(20);
            while (DateTime.UtcNow < deadline)
            {
                if (_session.IsAccessibilityIdVisible("LoginLabel")
                 || _session.IsAccessibilityIdVisible("RegisterButton")
                 || _session.IsAccessibilityIdVisible("LoginButton"))
                {
                    return;
                }

                if (_session.TapButtonByLabel("Delete")
                 || _session.TapButtonByLabel("Yes")
                 || _session.TapButtonByLabel("OK"))
                {
                    Thread.Sleep(1000);
                }

                Thread.Sleep(500);
            }
        }
        catch
        {
            // Pre-delete is best-effort. If login/deletion is unavailable, registration will report the real failure.
        }
    }

    protected void LogoutIfLoggedIn(string logoutMenuItemId)
    {
        try
        {
            if (!_session.IsAccessibilityIdVisible("SideMenuButton"))
            {
                return;
            }

            _session.WaitForAccessibilityId("SideMenuButton", 10).Click();
            Thread.Sleep(800);

            for (var attempt = 0; attempt < 8; attempt++)
            {
                if (_session.TapAccessibilityIdCenter(logoutMenuItemId)
                    || _session.TapButtonByLabel("Log Out"))
                {
                    Thread.Sleep(800);
                    break;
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
            }

            var deadline = DateTime.UtcNow.AddSeconds(15);
            while (DateTime.UtcNow < deadline)
            {
                if (_session.IsAccessibilityIdVisible("WelcomeLabel")
                 || _session.IsAccessibilityIdVisible("LoginLabel")
                 || _session.IsAccessibilityIdVisible("RegisterButton")
                 || _session.IsAccessibilityIdVisible("LoginButton"))
                {
                    return;
                }

                Thread.Sleep(500);
            }
        }
        catch
        {
            // Registration cleanup is best-effort; the test body should report the real failure.
        }
    }

    protected void TryDeleteExistingAccountByApi(string email, string password)
    {
        try
        {
            using var http = new HttpClient
            {
                BaseAddress = new Uri("https://baseballermedia.com/")
            };
            http.DefaultRequestHeaders.Accept.ParseAdd("application/json");

            var loginPayload = JsonSerializer.Serialize(new
            {
                Email = email,
                Password = password
            });
            using var loginContent = new StringContent(loginPayload, System.Text.Encoding.UTF8, "application/json");
            using var loginResponse = http.PostAsync("api/Login", loginContent).GetAwaiter().GetResult();
            if (!loginResponse.IsSuccessStatusCode)
            {
                return;
            }

            var loginJson = loginResponse.Content.ReadAsStringAsync().GetAwaiter().GetResult();
            using var login = JsonDocument.Parse(loginJson);
            var userId = GetJsonInt(login.RootElement, "userId", "UserId", "id", "ID");
            if (userId <= 0)
            {
                return;
            }

            var token = GetJsonString(login.RootElement, "token", "Token");
            if (!string.IsNullOrWhiteSpace(token))
            {
                http.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            }

            using var deleteResponse = http.DeleteAsync($"api/User/{userId}").GetAwaiter().GetResult();
            Thread.Sleep(500);
        }
        catch
        {
            // API cleanup is best-effort; UI deletion remains as a fallback.
        }
    }

    private static string? GetJsonString(JsonElement element, params string[] names)
    {
        foreach (var property in element.EnumerateObject())
        {
            if (names.Any(name => string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                return property.Value.ValueKind == JsonValueKind.String
                    ? property.Value.GetString()
                    : property.Value.ToString();
            }
        }

        return null;
    }

    private static int GetJsonInt(JsonElement element, params string[] names)
    {
        foreach (var property in element.EnumerateObject())
        {
            if (!names.Any(name => string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            if (property.Value.ValueKind == JsonValueKind.Number && property.Value.TryGetInt32(out var id))
            {
                return id;
            }

            if (int.TryParse(property.Value.ToString(), out id))
            {
                return id;
            }
        }

        return 0;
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

    protected bool WaitForVisibleTextContainingWithScroll(string text, int seconds = 20)
    {
        var end = DateTime.UtcNow.AddSeconds(seconds);
        while (DateTime.UtcNow < end)
        {
            if (_session.IsVisibleTextContaining(text))
            {
                return true;
            }

            _session.ScrollDown();
            Thread.Sleep(500);
        }

        return _session.IsVisibleTextContaining(text);
    }
}
