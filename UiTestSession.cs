using OpenQA.Selenium;
using OpenQA.Selenium.Appium;
using OpenQA.Selenium.Appium.iOS;
using OpenQA.Selenium.Support.UI;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Xunit;
using Xunit.Abstractions;

namespace BaseBallerApp.UITests;

public sealed class UiTestSession : IAsyncLifetime
{
    private readonly UiTestSettings _settings = UiTestSettings.FromEnvironment();

    internal UiTestSettings Settings => _settings;

    public IOSDriver Driver { get; private set; } = null!;

    public Task InitializeAsync()
    {
        var options = new AppiumOptions();

        options.PlatformName = _settings.PlatformName;
        options.AutomationName = _settings.AutomationName;
        options.DeviceName = _settings.DeviceName;
        if (!string.IsNullOrWhiteSpace(_settings.PlatformVersion))
        {
            options.PlatformVersion = _settings.PlatformVersion;
        }
        options.AddAdditionalAppiumOption("newCommandTimeout", (int)_settings.NewCommandTimeout.TotalSeconds);

        if (!string.IsNullOrWhiteSpace(_settings.Udid))
        {
            options.AddAdditionalAppiumOption("udid", _settings.Udid);
        }

        if (!string.IsNullOrWhiteSpace(_settings.AppPath))
        {
            options.App = _settings.AppPath;
        }
        else
        {
            options.AddAdditionalAppiumOption("bundleId", _settings.BundleId);
        }

        options.AddAdditionalAppiumOption("autoAcceptAlerts", false);
        options.AddAdditionalAppiumOption("autoDismissAlerts", false);
        options.AddAdditionalAppiumOption("showXcodeLog", _settings.ShowXcodeLog);
        options.AddAdditionalAppiumOption("useNewWDA", _settings.UseNewWda);

        if (!string.IsNullOrWhiteSpace(_settings.XcodeOrgId))
        {
            options.AddAdditionalAppiumOption("xcodeOrgId", _settings.XcodeOrgId);
        }

        if (!string.IsNullOrWhiteSpace(_settings.XcodeSigningId))
        {
            options.AddAdditionalAppiumOption("xcodeSigningId", _settings.XcodeSigningId);
        }

        if (!string.IsNullOrWhiteSpace(_settings.UpdatedWdaBundleId))
        {
            options.AddAdditionalAppiumOption("updatedWDABundleId", _settings.UpdatedWdaBundleId);
        }

        Driver = new IOSDriver(_settings.AppiumServerUri, options, TimeSpan.FromMinutes(2));

        return Task.CompletedTask;
    }

    public Task DisposeAsync()
    {
        Driver?.Quit();
        Driver?.Dispose();
        return Task.CompletedTask;
    }

    public IWebElement WaitForAccessibilityId(string accessibilityId, int seconds = 30)
    {
        var wait = new WebDriverWait(Driver, TimeSpan.FromSeconds(seconds));
        wait.IgnoreExceptionTypes(
            typeof(NoSuchElementException),
            typeof(StaleElementReferenceException),
            typeof(WebDriverException));

        WebDriverException? lastDriverError = null;
        var element = wait.Until(driver =>
        {
            try
            {
                var foundElement = driver.FindElement(MobileBy.AccessibilityId(accessibilityId));
                return foundElement.Displayed ? foundElement : null;
            }
            catch (WebDriverException ex)
            {
                lastDriverError = ex;
                return null;
            }
        });

        return element ?? throw new WebDriverTimeoutException(
            $"Timed out waiting for accessibility id '{accessibilityId}'. Last WebDriver error: {lastDriverError?.Message}");
    }

    public bool IsAccessibilityIdVisible(string accessibilityId)
    {
        var elements = Driver.FindElements(MobileBy.AccessibilityId(accessibilityId));
        foreach (var element in elements)
        {
            if (element.Displayed)
            {
                return true;
            }
        }

        return false;
    }

    public void CloseSoftKeyboard()
    {
        // 1. Try the Appium built-in
        try { Driver.HideKeyboard(); Thread.Sleep(300); } catch { }
        if (!IsKeyboardVisible()) return;

        // 2. Try tapping standard dismiss button names (includes iOS Editor toolbar chevron "selected")
        foreach (var key in new[] { "selected", "Done", "Go", "OK", "Hide keyboard", "Return" })
        {
            var elements = Driver.FindElements(By.XPath($"//*[@name='{key}']"));
            foreach (var element in elements)
            {
                if (element.Displayed)
                {
                    element.Click();
                    Thread.Sleep(300);
                    if (!IsKeyboardVisible()) return;
                }
            }
        }

        // 3. Tap a visible non-interactive label to resign first responder
        foreach (var labelName in new[] { "Grad Year", "Primary Position", "Birthday", "Tap to Add profile picture" })
        {
            try
            {
                var els = Driver.FindElements(By.XPath($"//XCUIElementTypeStaticText[@name='{labelName}']"));
                var visible = els.FirstOrDefault(e => { try { return e.Displayed; } catch { return false; } });
                if (visible != null)
                {
                    visible.Click();
                    Thread.Sleep(400);
                    if (!IsKeyboardVisible()) return;
                }
            }
            catch { }
        }

        // 4. Last resort: background the app and re-activate to force keyboard dismissal
        try
        {
            Driver.ExecuteScript("mobile: pressButton", new Dictionary<string, object> { ["name"] = "home" });
            Thread.Sleep(800);
            Driver.ActivateApp(_settings.BundleId);
            Thread.Sleep(600);
        }
        catch { }
    }

    private bool IsKeyboardVisible()
    {
        try
        {
            var keys = Driver.FindElements(MobileBy.ClassName("XCUIElementTypeKey"));
            return keys.Any(k => { try { return k.Displayed; } catch { return false; } });
        }
        catch { return false; }
    }

    public IWebElement EnterTextByAccessibilityId(string accessibilityId, string value, bool dismissKeyboard = true)
    {
        for (var attempt = 0; attempt < 3; attempt++)
        {
            TryScrollToAccessibilityId(accessibilityId, 2);
            var element = WaitForAccessibilityId(accessibilityId);
            try { element.Click(); } catch { TapElementCenter(element); }
            Thread.Sleep(250);
            element.Clear();
            element.SendKeys(value);
            if (dismissKeyboard)
            {
                CloseSoftKeyboard();
            }
            else
            {
                Thread.Sleep(250);
            }

            IWebElement refreshedElement;
            try
            {
                refreshedElement = WaitForAccessibilityId(accessibilityId, 5);
            }
            catch (WebDriverTimeoutException)
            {
                return element;
            }

            var currentValue = refreshedElement.GetAttribute("value") ?? string.Empty;
            if (currentValue.Contains(value, StringComparison.OrdinalIgnoreCase))
            {
                return refreshedElement;
            }

            if (accessibilityId.Equals("PasswordField", StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(currentValue)
                && !currentValue.Equals("Enter password", StringComparison.OrdinalIgnoreCase))
            {
                return refreshedElement;
            }

            if (TrySetElementValue(refreshedElement, value))
            {
                refreshedElement = WaitForAccessibilityId(accessibilityId, 5);
                currentValue = refreshedElement.GetAttribute("value") ?? string.Empty;
                if (currentValue.Contains(value, StringComparison.OrdinalIgnoreCase))
                {
                    return refreshedElement;
                }
            }
        }

        throw new InvalidOperationException(
            $"Could not enter '{value}' into field '{accessibilityId}'.\n{DumpVisibleElements()}");
    }

    public IWebElement EnterTextInSearchBar(string accessibilityId, string value)
    {
        TryScrollToAccessibilityId(accessibilityId, 2);
        var container = WaitForAccessibilityId(accessibilityId);
        var searchField = container
            .FindElements(MobileBy.ClassName("XCUIElementTypeSearchField"))
            .FirstOrDefault(element =>
            {
                try { return element.Displayed; }
                catch { return false; }
            });

        searchField ??= Driver
            .FindElements(MobileBy.ClassName("XCUIElementTypeSearchField"))
            .FirstOrDefault(element =>
            {
                try { return element.Displayed; }
                catch { return false; }
            });

        if (searchField == null)
        {
            throw new InvalidOperationException(
                $"Search field inside '{accessibilityId}' was not found.\n{DumpVisibleElements()}");
        }

        searchField.Click();
        searchField.Clear();
        searchField.SendKeys(value);
        Thread.Sleep(300);

        var currentValue = searchField.GetAttribute("value") ?? string.Empty;
        if (!currentValue.Equals(value, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Expected search value '{value}' but found '{currentValue}'.\n{DumpVisibleElements()}");
        }

        CloseSoftKeyboard();
        return searchField;
    }

    private bool TrySetElementValue(IWebElement element, string value)
    {
        if (element is not AppiumElement appiumElement)
        {
            return false;
        }

        try
        {
            Driver.ExecuteScript("mobile: setValue", new Dictionary<string, object>
            {
                ["elementId"] = appiumElement.Id,
                ["value"] = value
            });
            Thread.Sleep(250);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private void TapElementCenter(IWebElement element)
    {
        try
        {
            var location = element.Location;
            var size = element.Size;
            Driver.ExecuteScript("mobile: tap", new Dictionary<string, object>
            {
                ["x"] = location.X + size.Width / 2,
                ["y"] = location.Y + size.Height / 2
            });
            return;
        }
        catch
        {
        }

        element.Click();
    }

    public string GetFieldValue(string accessibilityId)
    {
        var element = WaitForAccessibilityId(accessibilityId);
        return element.GetAttribute("value") ?? string.Empty;
    }

    public string? TryGetAccessibilityValue(string accessibilityId, bool requireDisplayed = false)
    {
        var elements = Driver.FindElements(MobileBy.AccessibilityId(accessibilityId));
        foreach (var element in elements)
        {
            if (requireDisplayed && !element.Displayed)
            {
                continue;
            }

            var value = element.GetAttribute("value");
                if (string.IsNullOrWhiteSpace(value)) value = element.GetAttribute("label");
                if (string.IsNullOrWhiteSpace(value)) value = element.Text;
                if (!string.IsNullOrWhiteSpace(value))
                {
                    return value;
                }
        }

        return null;
    }

    public void RestartApp()
    {
        try
        {
            Driver.TerminateApp(_settings.BundleId);
            Thread.Sleep(1500);
        }
        catch
        {
        }

        // Clear app data so each test starts from the welcome/login screen
        try
        {
            Driver.ExecuteScript("mobile: clearApp", new Dictionary<string, object>
            {
                ["bundleId"] = _settings.BundleId
            });
            Thread.Sleep(500);
        }
        catch { }

        Exception? lastActivateError = null;
        for (var attempt = 0; attempt < 3; attempt++)
        {
            try
            {
                Driver.ActivateApp(_settings.BundleId);
                Thread.Sleep(2500);
                return;
            }
            catch (Exception ex)
            {
                lastActivateError = ex;
                Thread.Sleep(1000);
            }
        }

        throw new WebDriverException(
            $"Unable to activate app '{_settings.BundleId}' after 3 attempts. This indicates the Appium/WDA session is not healthy, not an app assertion failure.",
            lastActivateError);
    }

    public bool SelectRegistrationAccountType(string accountType)
    {
        try
        {
            ScrollRegistrationToTop();
            Thread.Sleep(300);

            if (IsSelectedAccountType(accountType))
            {
                return true;
            }

            if (!TryTapRegistrationAccountPicker())
            {
                return false;
            }
            Thread.Sleep(700);

            for (var attempt = 0; attempt < 8; attempt++)
            {
                var wheel = Driver.FindElements(MobileBy.ClassName("XCUIElementTypePickerWheel"))
                                  .FirstOrDefault(e => e.Displayed) as AppiumElement;
                if (wheel == null)
                {
                    break;
                }

                try
                {
                    wheel.SendKeys(accountType);
                    Thread.Sleep(500);
                    var sentValue = wheel.GetAttribute("value") ?? string.Empty;
                    if (ContainsAccountType(sentValue, accountType))
                    {
                        TapDoneIfVisible();
                        return WaitForSelectedAccountType(accountType, 5);
                    }
                }
                catch { }

                var currentValue = wheel.GetAttribute("value") ?? string.Empty;
                if (ContainsAccountType(currentValue, accountType))
                {
                    TapDoneIfVisible();
                    return WaitForSelectedAccountType(accountType, 5);
                }

                Driver.ExecuteScript("mobile: selectPickerWheelValue", new Dictionary<string, object>
                {
                    ["elementId"] = wheel.Id,
                    ["order"] = DeterminePickerDirection(currentValue, accountType),
                    ["offset"] = 0.2
                });
                Thread.Sleep(350);
            }

            TapDoneIfVisible();
            if (WaitForSelectedAccountType(accountType, 5))
            {
                return true;
            }

            if (TapVisibleElementByExactText(accountType))
            {
                return WaitForSelectedAccountType(accountType, 5);
            }
        }
        catch
        {
        }

        return IsSelectedAccountType(accountType);
    }

    private bool TryTapRegistrationAccountPicker()
    {
        try
        {
            var visiblePicker = Driver.FindElements(MobileBy.AccessibilityId("AccountTypePicker"))
                .FirstOrDefault(e => e.Displayed);
            if (visiblePicker != null)
            {
                try
                {
                    visiblePicker.Click();
                    if (WaitForPickerWheelVisible(2))
                    {
                        return true;
                    }
                }
                catch { }

                TapElementCenter(visiblePicker);
                if (WaitForPickerWheelVisible(2))
                {
                    return true;
                }
            }
        }
        catch { }

        try
        {
            var picker = Driver.FindElements(MobileBy.AccessibilityId("AccountTypePicker"))
                .FirstOrDefault();
            if (picker != null)
            {
                try
                {
                    picker.Click();
                    if (WaitForPickerWheelVisible(2))
                    {
                        return true;
                    }
                }
                catch { }

                TapElementCenter(picker);
                if (WaitForPickerWheelVisible(2))
                {
                    return true;
                }
            }
        }
        catch { }

        try
        {
            var firstName = Driver.FindElements(MobileBy.AccessibilityId("FirstNameField"))
                .FirstOrDefault(e => e.Displayed);
            if (firstName != null)
            {
                var location = firstName.Location;
                var size = firstName.Size;
                Driver.ExecuteScript("mobile: tap", new Dictionary<string, object>
                {
                    ["x"] = location.X + size.Width / 2,
                    ["y"] = Math.Max(90, location.Y - (int)(size.Height * 0.8))
                });
                return WaitForPickerWheelVisible(2);
            }
        }
        catch { }

        return false;
    }

    public bool IsAccessibilityIdPresent(string accessibilityId)
    {
        try
        {
            return Driver.FindElements(MobileBy.AccessibilityId(accessibilityId)).Count > 0;
        }
        catch
        {
            return false;
        }
    }

    private bool IsPickerWheelVisible()
    {
        try
        {
            return Driver.FindElements(MobileBy.ClassName("XCUIElementTypePickerWheel"))
                .Any(e => e.Displayed);
        }
        catch
        {
            return false;
        }
    }

    private bool WaitForPickerWheelVisible(int seconds)
    {
        var end = DateTime.UtcNow.AddSeconds(seconds);
        while (DateTime.UtcNow < end)
        {
            if (IsPickerWheelVisible())
            {
                return true;
            }

            Thread.Sleep(200);
        }

        return false;
    }

    private static bool ContainsAccountType(string currentValue, string targetValue)
    {
        return currentValue.Contains(targetValue, StringComparison.OrdinalIgnoreCase);
    }

    private static int AccountTypeIndex(string value)
    {
        if (value.Contains("Player", StringComparison.OrdinalIgnoreCase)) return 0;
        if (value.Contains("Team", StringComparison.OrdinalIgnoreCase)) return 1;
        if (value.Contains("Trainer", StringComparison.OrdinalIgnoreCase)) return 2;
        return -1;
    }

    private static string DeterminePickerDirection(string currentValue, string targetValue)
    {
        var currentIndex = AccountTypeIndex(currentValue);
        var targetIndex = AccountTypeIndex(targetValue);

        if (currentIndex < 0 || targetIndex < 0)
        {
            return "next";
        }

        var total = 3;
        var nextSteps = (targetIndex - currentIndex + total) % total;
        var prevSteps = (currentIndex - targetIndex + total) % total;
        return nextSteps <= prevSteps ? "next" : "previous";
    }

    public bool IsSelectedAccountType(string expectedValue)
    {
        if (IsPickerValue(expectedValue))
        {
            return true;
        }

        var bound = TryGetAccessibilityValue("SelectedAccountTypeValue");
        return !string.IsNullOrWhiteSpace(bound)
            && bound.Contains(expectedValue, StringComparison.OrdinalIgnoreCase);
    }

    private bool WaitForSelectedAccountType(string expectedValue, int seconds)
    {
        var end = DateTime.UtcNow.AddSeconds(seconds);
        while (DateTime.UtcNow < end)
        {
            if (IsSelectedAccountType(expectedValue))
            {
                return true;
            }

            Thread.Sleep(250);
        }

        return false;
    }

    private void TapDoneIfVisible()
    {
        var doneButtons = Driver.FindElements(By.XPath("//*[@name='Done' or @name='selected' or @label='Done' or @label='selected']"));
        foreach (var element in doneButtons)
        {
            if (element.Displayed)
            {
                element.Click();
                return;
            }
        }
    }

    private bool TapVisibleElementByExactText(string text)
    {
        try
        {
            var elements = Driver.FindElements(By.XPath(
                $"//*[@name='{text}' or @label='{text}' or @value='{text}']"));
            foreach (var element in elements)
            {
                if (element.Displayed)
                {
                    element.Click();
                    return true;
                }
            }
        }
        catch { }

        return false;
    }

    public bool IsPickerValue(string expectedValue)
    {
        var value = TryGetAccessibilityValue("AccountTypePicker", true) ?? string.Empty;
        return value.Contains(expectedValue, StringComparison.OrdinalIgnoreCase);
    }

    public void SelectPickerByAccessibilityId(string accessibilityId, string targetValue)
    {
        // Scrolling to and clicking the picker will also dismiss any open keyboard
        TryScrollToAccessibilityId(accessibilityId, 6);
        var picker = WaitForAccessibilityId(accessibilityId, 10);
        picker.Click();
        Thread.Sleep(600);

        // Try "next" direction first, then "previous" so we can reach any item
        // regardless of where the wheel is currently positioned.
        foreach (var direction in new[] { "next", "previous" })
        {
            for (var attempt = 0; attempt < 24; attempt++)
            {
                AppiumElement? wheel;
                try
                {
                    wheel = Driver.FindElements(MobileBy.ClassName("XCUIElementTypePickerWheel"))
                        .FirstOrDefault(e => e.Displayed) as AppiumElement;
                }
                catch
                {
                    wheel = null;
                }

                if (wheel == null)
                {
                    break;
                }

                var current = string.Empty;
                try
                {
                    current = wheel.GetAttribute("value") ?? string.Empty;
                }
                catch
                {
                }

                if (current.Contains(targetValue, StringComparison.OrdinalIgnoreCase))
                {
                    goto done;
                }

                try
                {
                    Driver.ExecuteScript("mobile: selectPickerWheelValue", new Dictionary<string, object>
                    {
                        ["elementId"] = wheel.Id,
                        ["order"] = direction,
                        ["offset"] = 0.2
                    });
                }
                catch
                {
                }

                Thread.Sleep(180);
            }
        }

        done:
        TapDoneIfVisible();
        Thread.Sleep(400);
    }

    public void SetDatePickerYear(string accessibilityId, int targetYear)
    {
        TryScrollToAccessibilityId(accessibilityId, 6);
        var picker = WaitForAccessibilityId(accessibilityId, 10);
        picker.Click();
        Thread.Sleep(600);

        var wheels = Driver.FindElements(MobileBy.ClassName("XCUIElementTypePickerWheel"))
            .Where(e => e.Displayed)
            .Cast<AppiumElement>()
            .ToList();

        if (wheels.Count == 0)
        {
            throw new InvalidOperationException($"No visible picker wheels found for '{accessibilityId}'.");
        }

        var target = targetYear.ToString();
        var yearWheel = wheels.FirstOrDefault(w => Regex.IsMatch(w.GetAttribute("value") ?? string.Empty, @"\b\d{4}\b"))
            ?? wheels[^1];

        yearWheel.SendKeys(target);
        Thread.Sleep(250);

        var yearValue = yearWheel.GetAttribute("value") ?? string.Empty;
        if (!yearValue.Contains(target, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Could not set picker year to '{targetYear}'. Current value: '{yearValue}'.");
        }

        TapDoneIfVisible();
        Thread.Sleep(400);
    }

    public bool SelectFirstImageFromGallery(string imageAccessibilityId)
    {
        TryScrollToAccessibilityId(imageAccessibilityId, 6);
        WaitForAccessibilityId(imageAccessibilityId, 10).Click();
        Thread.Sleep(700);

        var openedGallery = TryTapVisibleElementByName("Upload from Gallery")
            || TryTapVisibleElementContainingText("Upload")
            || TryTapVisibleElementContainingText("Gallery");
        if (!openedGallery)
        {
            return false;
        }

        Thread.Sleep(900);

        if (IsCameraPickerVisible())
        {
            DismissPhotoPickerIfOpen();
            WaitForAppPageAfterPhotoPicker(imageAccessibilityId);
            return false;
        }

        TryTapVisibleElementByName("Photos");
        Thread.Sleep(300);

        var selected = TryTapFirstVisibleByClassName("XCUIElementTypeCell")
            || TryTapFirstVisibleElementByXPath("//XCUIElementTypeCollectionView//XCUIElementTypeCell[1]")
            || TryTapFirstVisibleElementByXPath("//XCUIElementTypeCell[1]")
            || TryTapFirstVisibleByClassName("XCUIElementTypeButton")
            || TryTapFirstVisibleElementByXPath("//XCUIElementTypeCollectionView//XCUIElementTypeButton[1]")
            || TryTapFirstVisibleElementByXPath("//XCUIElementTypeCollectionView//XCUIElementTypeImage[1]")
            || TryTapFirstVisibleElementByXPath("//XCUIElementTypeCollectionView//XCUIElementTypeOther[1]")
            || TryTapVisibleElementByName("Recents");

        if (!selected && IsElementVisibleByName("Cancel"))
        {
            try
            {
                var size = Driver.Manage().Window.Size;
                Driver.ExecuteScript("mobile: tap", new Dictionary<string, object>
                {
                    ["x"] = size.Width / 2,
                    ["y"] = (int)(size.Height * 0.35)
                });
                Thread.Sleep(500);
                selected = true;
            }
            catch
            {
            }
        }

        if (!selected)
        {
            TryTapVisibleElementByName("Cancel");
            TryTapVisibleElementByName("Done");
            DismissPhotoPickerIfOpen();
            WaitForAppPageAfterPhotoPicker(imageAccessibilityId);
            return true;
        }

        Thread.Sleep(600);
        TryTapVisibleElementByName("Add");
        TryTapVisibleElementByName("Choose");
        TryTapVisibleElementByName("Done");
        if (IsElementVisibleByName("Cancel"))
        {
            TryTapVisibleElementByName("Cancel");
        }

        Thread.Sleep(900);
        WaitForAppPageAfterPhotoPicker(imageAccessibilityId);
        return true;
    }

    public void DismissPhotoPickerIfOpen()
    {
        if (!IsElementVisibleByName("Cancel") &&
            !IsElementVisibleByName("DismissImagePickerButton") &&
            !IsElementVisibleByName("PhotoCapture") &&
            !IsElementVisibleByName("Viewfinder"))
        {
            return;
        }

        TryTapVisibleElementByName("DismissImagePickerButton");
        Thread.Sleep(400);

        if (!IsElementVisibleByName("Cancel") &&
            !IsElementVisibleByName("PhotoCapture") &&
            !IsElementVisibleByName("Viewfinder"))
        {
            return;
        }

        TryTapVisibleElementByName("Cancel");
        Thread.Sleep(400);

        if (!IsElementVisibleByName("Cancel") &&
            !IsElementVisibleByName("PhotoCapture") &&
            !IsElementVisibleByName("Viewfinder"))
        {
            return;
        }

        try
        {
            Driver.ExecuteScript("mobile: tap", new Dictionary<string, object>
            {
                ["x"] = 20,
                ["y"] = 60
            });
            Thread.Sleep(400);
        }
        catch
        {
        }

        if (!IsElementVisibleByName("Cancel") &&
            !IsElementVisibleByName("PhotoCapture") &&
            !IsElementVisibleByName("Viewfinder"))
        {
            return;
        }

        try
        {
            Driver.Navigate().Back();
        }
        catch
        {
        }
    }

    private bool IsCameraPickerVisible()
    {
        return IsElementVisibleByName("PhotoCapture")
            || IsElementVisibleByName("DismissImagePickerButton")
            || IsElementVisibleByName("Viewfinder");
    }

    private bool IsAppPageVisible()
    {
        return IsAccessibilityIdVisible("ProfileSetupScrollView")
            || IsAccessibilityIdVisible("ProfileSetupBirthdayPicker")
            || IsAccessibilityIdVisible("RegistrationLabel")
            || IsAccessibilityIdVisible("WelcomeLabel")
            || IsAccessibilityIdVisible("LoginLabel")
            || IsAccessibilityIdVisible("SideMenuButton");
    }

    private void WaitForAppPageAfterPhotoPicker(string expectedAccessibilityId)
    {
        for (var i = 0; i < 12; i++)
        {
            if (IsAccessibilityIdVisible(expectedAccessibilityId) || IsAppPageVisible())
            {
                return;
            }

            if (IsCameraPickerVisible() || IsElementVisibleByName("Cancel"))
            {
                DismissPhotoPickerIfOpen();
            }

            Thread.Sleep(500);
        }
    }

    private bool TryTapVisibleElementByName(string name)
    {
        try
        {
            var elements = Driver.FindElements(By.XPath($"//*[@name='{name}']"));
            foreach (var element in elements)
            {
                if (element.Displayed)
                {
                    element.Click();
                    return true;
                }
            }
        }
        catch
        {
        }

        return false;
    }

    private bool IsElementVisibleByName(string name)
    {
        try
        {
            var elements = Driver.FindElements(By.XPath($"//*[@name='{name}']"));
            return elements.Any(e => e.Displayed);
        }
        catch
        {
            return false;
        }
    }

    public bool TapStaticTextIfVisible(string textName)
    {
        try
        {
            var elements = Driver.FindElements(By.XPath(
                $"//XCUIElementTypeStaticText[@name='{textName}']"));
            foreach (var el in elements)
            {
                if (el.Displayed)
                {
                    el.Click();
                    Thread.Sleep(300);
                    return true;
                }
            }
        }
        catch
        {
        }

        return false;
    }

    // Scrolls to a StaticText by label text (works even without an AutomationId) then taps it.
    public bool ScrollToTextAndTap(string textName)
    {
        try
        {
            Driver.ExecuteScript("mobile: scroll", new Dictionary<string, object>
            {
                ["predicateString"] = $"label == '{textName}' AND elementType == 48"
            });
            Thread.Sleep(500);
        }
        catch { }

        // Tap the element directly — XCUITest can action off-screen elements even if not Displayed
        try
        {
            var elements = Driver.FindElements(By.XPath(
                $"//XCUIElementTypeStaticText[@name='{textName}']"));
            if (elements.Count > 0)
            {
                elements[0].Click();
                Thread.Sleep(500);
                return true;
            }
        }
        catch { }

        return false;
    }

    // Taps the XCUIElementTypeOther (Frame) that has a direct XCUIElementTypeStaticText child with the given name.
    // This fires the Frame's TapGestureRecognizer rather than just the inner label.
    public bool TapFrameContainingText(string textName)
    {
        try
        {
            // Direct child match — avoids matching ancestor containers
            var parents = Driver.FindElements(By.XPath(
                $"//XCUIElementTypeOther[XCUIElementTypeStaticText[@name='{textName}']]"));
            foreach (var el in parents)
            {
                if (el.Displayed)
                {
                    el.Click();
                    Thread.Sleep(500);
                    return true;
                }
            }
        }
        catch
        {
        }

        return false;
    }

    public void ScrollDown()
    {
        try
        {
            var size = Driver.Manage().Window.Size;
            Driver.ExecuteScript("mobile: dragFromToForDuration", new Dictionary<string, object>
            {
                ["fromX"] = size.Width / 2,
                ["fromY"] = (int)(size.Height * 0.70),
                ["toX"]   = size.Width / 2,
                ["toY"]   = (int)(size.Height * 0.20),
                ["duration"] = 0.5
            });
        }
        catch { }
    }

    public void ScrollDownInAccessibilityId(string accessibilityId, int times = 1)
    {
        for (var i = 0; i < times; i++)
        {
            try
            {
                var containers = Driver.FindElements(MobileBy.AccessibilityId(accessibilityId));
                var container = containers.FirstOrDefault(e =>
                {
                    try { return e.Displayed; }
                    catch { return false; }
                }) as AppiumElement;

                if (container != null)
                {
                    var location = container.Location;
                    var size = container.Size;
                    Driver.ExecuteScript("mobile: dragFromToForDuration", new Dictionary<string, object>
                    {
                        ["fromX"] = location.X + size.Width / 2,
                        ["fromY"] = location.Y + (int)(size.Height * 0.86),
                        ["toX"] = location.X + size.Width / 2,
                        ["toY"] = location.Y + (int)(size.Height * 0.30),
                        ["duration"] = 0.55
                    });
                    Thread.Sleep(500);
                    continue;
                }
            }
            catch { }

            ScrollDown();
            Thread.Sleep(350);
        }
    }

    public void ScrollUpInAccessibilityId(string accessibilityId, int times = 1)
    {
        for (var i = 0; i < times; i++)
        {
            try
            {
                var containers = Driver.FindElements(MobileBy.AccessibilityId(accessibilityId));
                var container = containers.FirstOrDefault(e =>
                {
                    try { return e.Displayed; }
                    catch { return false; }
                }) as AppiumElement;

                if (container != null)
                {
                    var location = container.Location;
                    var size = container.Size;
                    Driver.ExecuteScript("mobile: dragFromToForDuration", new Dictionary<string, object>
                    {
                        ["fromX"] = location.X + size.Width / 2,
                        ["fromY"] = location.Y + (int)(size.Height * 0.30),
                        ["toX"] = location.X + size.Width / 2,
                        ["toY"] = location.Y + (int)(size.Height * 0.86),
                        ["duration"] = 0.55
                    });
                    Thread.Sleep(500);
                    continue;
                }
            }
            catch { }

            try
            {
                var size = Driver.Manage().Window.Size;
                Driver.ExecuteScript("mobile: dragFromToForDuration", new Dictionary<string, object>
                {
                    ["fromX"] = size.Width / 2,
                    ["fromY"] = (int)(size.Height * 0.30),
                    ["toX"] = size.Width / 2,
                    ["toY"] = (int)(size.Height * 0.86),
                    ["duration"] = 0.55
                });
                Thread.Sleep(500);
            }
            catch { }
        }
    }

    // Drags upward within the side menu panel (left 125px) to reveal lower menu items
    public void ScrollDownInSideMenu()
    {
        try
        {
            var size = Driver.Manage().Window.Size;
            Driver.ExecuteScript("mobile: dragFromToForDuration", new Dictionary<string, object>
            {
                ["fromX"] = 62,
                ["fromY"] = (int)(size.Height * 0.80),
                ["toX"]   = 62,
                ["toY"]   = (int)(size.Height * 0.20),
                ["duration"] = 0.6
            });
            Thread.Sleep(500);
        }
        catch { }
    }

    private bool TryTapFirstVisibleByClassName(string className)
    {
        try
        {
            var elements = Driver.FindElements(MobileBy.ClassName(className));
            foreach (var element in elements)
            {
                if (element.Displayed)
                {
                    element.Click();
                    return true;
                }
            }
        }
        catch
        {
        }

        return false;
    }

    private bool TryTapVisibleElementContainingText(string text)
    {
        try
        {
            var xpath =
                $"//*[contains(@name,'{text}') or contains(@label,'{text}') or contains(@value,'{text}') or contains(normalize-space(text()),'{text}')]";
            var elements = Driver.FindElements(By.XPath(xpath));
            foreach (var element in elements)
            {
                if (element.Displayed)
                {
                    element.Click();
                    return true;
                }
            }
        }
        catch
        {
        }

        return false;
    }

    private bool TryTapFirstVisibleElementByXPath(string xpath)
    {
        try
        {
            var elements = Driver.FindElements(By.XPath(xpath));
            foreach (var element in elements)
            {
                if (element.Displayed)
                {
                    element.Click();
                    return true;
                }
            }
        }
        catch
        {
        }

        return false;
    }

    public bool TryScrollToAccessibilityId(string accessibilityId, int attempts = 6)
    {
        if (IsAccessibilityIdVisible(accessibilityId))
        {
            return true;
        }

        // Try XCUITest direct scroll-to-element by predicateString (most reliable)
        try
        {
            Driver.ExecuteScript("mobile: scroll", new Dictionary<string, object>
            {
                ["predicateString"] = $"name == '{accessibilityId}'"
            });
            Thread.Sleep(500);
            if (IsAccessibilityIdVisible(accessibilityId))
                return true;
        }
        catch { }

        // Fallback: find the named scroll view and scroll it by element reference
        for (var i = 0; i < attempts; i++)
        {
            if (IsAccessibilityIdVisible(accessibilityId))
                return true;

            try
            {
                // Try named scroll containers in priority order
                foreach (var containerId in new[] { "AccountScrollView", "ProfileSetupScrollView", "RegistrationScrollView", "BioFormScrollView", "ProfileSetupTeamScrollView", "ProfileSetupTrainerScrollView", "PublicPlayer_ScrollView" })
                {
                    var containers = Driver.FindElements(MobileBy.AccessibilityId(containerId));
                    if (containers.Count > 0)
                    {
                        Driver.ExecuteScript("mobile: scroll", new Dictionary<string, object>
                        {
                            ["element"] = ((AppiumElement)containers[0]).Id,
                            ["direction"] = "down"
                        });
                        Thread.Sleep(500);
                        break;
                    }
                }
            }
            catch
            {
                try
                {
                    // Last resort: drag gesture within the content area (above keyboard)
                    var size = Driver.Manage().Window.Size;
                    Driver.ExecuteScript("mobile: dragFromToForDuration", new Dictionary<string, object>
                    {
                        ["fromX"] = size.Width / 2,
                        ["fromY"] = (int)(size.Height * 0.55),
                        ["toX"]   = size.Width / 2,
                        ["toY"]   = (int)(size.Height * 0.10),
                        ["duration"] = 0.5
                    });
                    Thread.Sleep(500);
                }
                catch { }
            }
        }

        return IsAccessibilityIdVisible(accessibilityId);
    }

    private void ScrollRegistrationToTop()
    {
        for (var i = 0; i < 3 && !IsAccessibilityIdVisible("AccountTypePicker"); i++)
        {
            try
            {
                var containers = Driver.FindElements(MobileBy.AccessibilityId("RegistrationScrollView"));
                if (containers.Count > 0)
                {
                    Driver.ExecuteScript("mobile: dragFromToForDuration", new Dictionary<string, object>
                    {
                        ["element"] = ((AppiumElement)containers[0]).Id,
                        ["fromX"] = 180,
                        ["fromY"] = 250,
                        ["toX"] = 180,
                        ["toY"] = 650,
                        ["duration"] = 0.4
                    });
                    Thread.Sleep(400);
                    continue;
                }
            }
            catch { }

            try
            {
                var size = Driver.Manage().Window.Size;
                Driver.ExecuteScript("mobile: dragFromToForDuration", new Dictionary<string, object>
                {
                    ["fromX"] = size.Width / 2,
                    ["fromY"] = (int)(size.Height * 0.30),
                    ["toX"] = size.Width / 2,
                    ["toY"] = (int)(size.Height * 0.75),
                    ["duration"] = 0.4
                });
                Thread.Sleep(400);
            }
            catch { }
        }
    }

    public string? GetVisibleAlertText()
    {
        var alerts = Driver.FindElements(MobileBy.ClassName("XCUIElementTypeAlert"));
        foreach (var alert in alerts)
        {
            try
            {
                if (!alert.Displayed)
                {
                    continue;
                }

                var name = alert.GetAttribute("name") ?? string.Empty;
                var label = alert.GetAttribute("label") ?? string.Empty;
                var staticTexts = alert.FindElements(MobileBy.ClassName("XCUIElementTypeStaticText"))
                    .Select(e => e.Text)
                    .Where(t => !string.IsNullOrWhiteSpace(t));

                var details = string.Join(" | ", staticTexts.Distinct());
                return $"{name} {label} {details}".Trim();
            }
            catch (StaleElementReferenceException)
            {
                // Alert was dismissed between FindElements and accessing it
            }
        }

        return null;
    }

    /// <summary>
    /// Returns a human-readable summary of every named/labelled element currently
    /// visible in the XCUITest tree.  Call this inside a failing test assertion to
    /// understand what is actually on screen.
    /// </summary>
    public string DumpVisibleElements()
    {
        try
        {
            var xml = Driver.PageSource;
            var doc = XDocument.Parse(xml);
            var sb = new StringBuilder();
            sb.AppendLine("=== Visible Elements Dump ===");

            foreach (var el in doc.Descendants())
            {
                var type  = el.Name.LocalName;
                var name  = (string?)el.Attribute("name")  ?? string.Empty;
                var label = (string?)el.Attribute("label") ?? string.Empty;
                var value = (string?)el.Attribute("value") ?? string.Empty;
                var vis   = (string?)el.Attribute("visible") ?? string.Empty;
                var x = (string?)el.Attribute("x") ?? string.Empty;
                var y = (string?)el.Attribute("y") ?? string.Empty;
                var width = (string?)el.Attribute("width") ?? string.Empty;
                var height = (string?)el.Attribute("height") ?? string.Empty;

                if (string.IsNullOrWhiteSpace(name) && string.IsNullOrWhiteSpace(label))
                    continue;

                sb.AppendLine($"  [{type}] name='{name}' label='{label}' value='{value}' visible='{vis}' bounds='x:{x}, y:{y}, w:{width}, h:{height}'");
            }

            sb.AppendLine("=== End Dump ===");
            return sb.ToString();
        }
        catch (Exception ex)
        {
            return $"DumpVisibleElements failed: {ex.Message}";
        }
    }

    public void DismissAlert()
    {
        try
        {
            var alert = Driver.SwitchTo().Alert();
            var text = alert.Text ?? string.Empty;
            var isOptionalDeviceFeature =
                text.Contains("biometric", StringComparison.OrdinalIgnoreCase) ||
                text.Contains("Face ID", StringComparison.OrdinalIgnoreCase) ||
                text.Contains("Touch ID", StringComparison.OrdinalIgnoreCase) ||
                text.Contains("Push Notifications", StringComparison.OrdinalIgnoreCase);

            if (isOptionalDeviceFeature)
            {
                alert.Dismiss();
            }
            else
            {
                alert.Accept();
            }
            return;
        }
        catch { }

        var dismissNames = new[] { "OK", "Dismiss", "Close", "Done" };
        foreach (var name in dismissNames)
        {
            var buttons = Driver.FindElements(By.XPath($"//*[@name='{name}']"));
            foreach (var button in buttons)
            {
                if (button.Displayed)
                {
                    button.Click();
                    return;
                }
            }
        }
    }

    /// <summary>
    /// Enters text into a TextField or TextArea matched by its placeholder value.
    /// Used when the element has no AutomationId.
    /// </summary>
    public bool EnterTextByPlaceholder(string placeholder, string value)
    {
        try
        {
            var xpath = $"//XCUIElementTypeTextField[@value='{placeholder}'] | //XCUIElementTypeTextView[@value='{placeholder}']";
            var elements = Driver.FindElements(By.XPath(xpath));
            var el = elements.FirstOrDefault(e => { try { return e.Displayed; } catch { return false; } });
            if (el != null)
            {
                el.Click();
                el.Clear();
                el.SendKeys(value);
                CloseSoftKeyboard();
                return true;
            }
        }
        catch { }
        return false;
    }

    /// <summary>
    /// Taps a visible button or label whose label/name exactly matches the given text.
    /// </summary>
    public bool TapButtonByLabel(string label)
    {
        try
        {
            var xpath = $"//*[@label='{label}' or @name='{label}']";
            var elements = Driver.FindElements(By.XPath(xpath));
            foreach (var el in elements)
            {
                try
                {
                    if (el.Displayed) { el.Click(); Thread.Sleep(400); return true; }
                }
                catch { }
            }
        }
        catch { }
        return false;
    }

    public bool TapAccessibilityIdCenter(string accessibilityId)
    {
        try
        {
            var element = Driver.FindElements(MobileBy.AccessibilityId(accessibilityId))
                .FirstOrDefault(e =>
                {
                    try { return e.Displayed; }
                    catch { return false; }
                });

            if (element == null)
            {
                return false;
            }

            TapElementCenter(element);
            Thread.Sleep(400);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public bool IsVisibleTextContaining(string text)
    {
        try
        {
            var xpathText = ToXPathLiteral(text);
            var xpath = $"//*[contains(@label,{xpathText}) or contains(@name,{xpathText}) or contains(@value,{xpathText}) or contains(normalize-space(text()),{xpathText})]";
            return Driver.FindElements(By.XPath(xpath))
                .Any(e =>
                {
                    try { return e.Displayed; }
                    catch { return false; }
                });
        }
        catch
        {
            return false;
        }
    }

    private static string ToXPathLiteral(string value)
    {
        if (!value.Contains('\''))
        {
            return $"'{value}'";
        }

        if (!value.Contains('"'))
        {
            return $"\"{value}\"";
        }

        return "concat(" +
               string.Join(", \"'\", ", value.Split('\'').Select(part => $"'{part}'")) +
               ")";
    }

    public bool WaitForVisibleTextContaining(string text, int seconds = 20)
    {
        var end = DateTime.UtcNow.AddSeconds(seconds);
        while (DateTime.UtcNow < end)
        {
            if (IsVisibleTextContaining(text))
            {
                return true;
            }

            Thread.Sleep(300);
        }

        return false;
    }

    /// <summary>
    /// Taps an item in a native iOS action sheet (DisplayActionSheet).
    /// to handle all iOS action sheet presentations.
    /// </summary>
    public bool TapActionSheetItem(string itemText, int waitSeconds = 10)
    {
        var deadline = DateTime.UtcNow.AddSeconds(waitSeconds);
        while (DateTime.UtcNow < deadline)
        {
            try
            {
                // 1. Search inside Sheet containers
                foreach (var containerClass in new[] { "XCUIElementTypeSheet", "XCUIElementTypeAlert" })
                {
                    var containers = Driver.FindElements(MobileBy.ClassName(containerClass));
                    foreach (var container in containers)
                    {
                        if (!container.Displayed) continue;
                        foreach (var childClass in new[] { "XCUIElementTypeButton", "XCUIElementTypeStaticText", "XCUIElementTypeCell" })
                        {
                            var children = container.FindElements(MobileBy.ClassName(childClass));
                            foreach (var child in children)
                            {
                                var label = child.GetAttribute("label") ?? child.GetAttribute("name") ?? child.Text ?? string.Empty;
                                if (label.Contains(itemText, StringComparison.OrdinalIgnoreCase))
                                {
                                    child.Click();
                                    Thread.Sleep(400);
                                    return true;
                                }
                            }
                        }
                    }
                }

                // 2. Fallback: search all visible buttons at root level (action sheet items rendered as free-floating buttons on some iOS versions)
                var allButtons = Driver.FindElements(MobileBy.ClassName("XCUIElementTypeButton"));
                foreach (var btn in allButtons)
                {
                    try
                    {
                        if (!btn.Displayed) continue;
                        var label = btn.GetAttribute("label") ?? btn.GetAttribute("name") ?? btn.Text ?? string.Empty;
                        if (label.Contains(itemText, StringComparison.OrdinalIgnoreCase))
                        {
                            btn.Click();
                            Thread.Sleep(400);
                            return true;
                        }
                    }
                    catch { }
                }

                // 3. XPath search for any element whose label/name matches
                var xpath = $"//*[contains(@label,'{itemText}') or contains(@name,'{itemText}')]";
                var matches = Driver.FindElements(By.XPath(xpath));
                foreach (var el in matches)
                {
                    try
                    {
                        if (el.Displayed)
                        {
                            el.Click();
                            Thread.Sleep(400);
                            return true;
                        }
                    }
                    catch { }
                }
            }
            catch { }
            Thread.Sleep(400);
        }
        return false;
    }
}
