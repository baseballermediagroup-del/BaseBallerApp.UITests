# BaseBallerApp iOS UI Tests

This project contains Appium/XCUITest smoke tests for the iOS MAUI app. The tests run from Visual Studio Test Explorer or `dotnet test` after Appium is running on the Mac.

## Setup

Install Appium and the XCUITest driver on the Mac:

```bash
npm install -g appium
appium driver install xcuitest
appium --address 0.0.0.0 --port 4723
```

Deploy `BaseBallerApp` to the simulator once from Visual Studio, or set `IOS_APP_PATH` to the built `.app`. For a real device, install a development-signed build and sign WebDriverAgent.

Use one of the runsettings files in this folder:

- `iOS.iPhone15.runsettings`
- `iOS.iPadPro.runsettings`
- `iOS.RealDevice.runsettings`
- `iOS.iPhone15.Installed.runsettings`

In Visual Studio, select it from `Test` -> `Configure Run Settings` -> `Select Solution Wide runsettings File`.

## Test Coverage

The suite includes:

- Login smoke tests for player, team, and trainer QA accounts.
- Registration smoke tests for player, team, and trainer accounts.
- Under-18 registration checks that require a parent email before continuing.
- Community safety policy acceptance checks.
- Profile update smoke tests for player, team, and trainer profiles.
- Account update smoke tests for player, team, and trainer account settings.
- Delete-account smoke tests that confirm the app returns to login/home after deletion.
- Player, team, and trainer profile page checks for profile card content, menu access, QR, messages, badges, and navigation.
- Messaging tests for opening inboxes, returning to profile, opening compose prompts, and closing compose prompts.
- Cross-account feature workflows, including player/team/trainer messaging, tournament messaging, tryout applications, and Cooperstown position messaging.
- Subscription gate tests for unsubscribed team/trainer flows where applicable.
- Screenshot capture tests for manual documentation images.

## How The Helpers Work

`SmokeTestBase` owns the shared end-to-end flows: restart app, navigate to registration/login, fill QA credentials, submit forms, wait for profile pages, and handle profile setup if an account lands there.

`UiTestSession` owns the Appium driver and low-level actions: finding MAUI `AutomationId` elements, entering text, scrolling, setting pickers, selecting images, dismissing alerts, and dumping the current UI tree when a failure needs context.

iOS optional prompts are dismissed instead of accepted during tests. Biometric, Face ID, Touch ID, and push-notification prompts are treated as optional device features so smoke tests keep moving without granting permissions.

## Environment Variables

- `APPIUM_SERVER_URL` example: `http://192.168.4.122:4723`
- `IOS_PLATFORM_NAME` default: `iOS`
- `IOS_AUTOMATION_NAME` default: `XCUITest`
- `IOS_DEVICE_NAME` default: `iPhone 17`
- `IOS_PLATFORM_VERSION` default: `26.1`
- `IOS_UDID` optional exact simulator/device id
- `IOS_BUNDLE_ID` default: `com.baseballer.media`
- `IOS_APP_PATH` optional path to `.app` on Mac
- `IOS_XCODE_ORG_ID` Apple Developer Team ID
- `IOS_XCODE_SIGNING_ID` default: `Apple Development`
- `IOS_UPDATED_WDA_BUNDLE_ID` unique WebDriverAgent bundle id
- `IOS_SHOW_XCODE_LOG` default: `true`
- `IOS_USE_NEW_WDA` default: `false`
- `APPIUM_NEW_COMMAND_TIMEOUT_SECONDS` default: `180`
- `QA_PLAYER_FIRST_NAME`, `QA_PLAYER_LAST_NAME`, `QA_PLAYER_EMAIL`, `QA_PLAYER_PASSWORD`
- `QA_TEAM_FIRST_NAME`, `QA_TEAM_LAST_NAME`, `QA_TEAM_EMAIL`, `QA_TEAM_PASSWORD`
- `QA_TRAINER_FIRST_NAME`, `QA_TRAINER_LAST_NAME`, `QA_TRAINER_EMAIL`, `QA_TRAINER_PASSWORD`
- `QA_LOGIN_PLAYER_EMAIL`, `QA_LOGIN_PLAYER_PASSWORD`
- `QA_LOGIN_TEAM_EMAIL`, `QA_LOGIN_TEAM_PASSWORD`
- `QA_LOGIN_TRAINER_EMAIL`, `QA_LOGIN_TRAINER_PASSWORD`
- `QA_UNSUBSCRIBED_TEAM_EMAIL`, `QA_UNSUBSCRIBED_TEAM_PASSWORD`
- `QA_UNSUBSCRIBED_TRAINER_EMAIL`, `QA_UNSUBSCRIBED_TRAINER_PASSWORD`
- `TEST_SUBSCRIPTION_DISABLE_CHECKS` skips subscription-gate tests when true
- `TEST_UNDER18_DISABLE_CHECKS` skips under-18 tests when true
