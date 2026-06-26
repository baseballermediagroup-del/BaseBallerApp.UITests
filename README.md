# BaseBallerApp UI automation (`xUnit` + `Appium`)

This project provides automated UI smoke tests for the iOS MAUI app and runs from Visual Studio Test Explorer.

## 1) One-time setup on Mac Mini

Install Appium + XCUITest driver:

```bash
npm install -g appium
appium driver install xcuitest
```

Keep Appium running on the Mac Mini:

```bash
appium --address 0.0.0.0 --port 4723
```

## 2) Build/deploy the app for simulator

From Visual Studio (paired to Mac), deploy `BaseBallerApp` to the iOS simulator once, or provide the `.app` path via `IOS_APP_PATH`.

For a real iOS device, install a development-signed build on the device and do not set `IOS_APP_PATH` to an `iossimulator-arm64` app bundle. WebDriverAgent must also be signed for the device.

## 3) Configure profile in Visual Studio

Use the runsettings files in this folder:
- `iOS.iPhone15.runsettings`
- `iOS.iPadPro.runsettings`
- `iOS.RealDevice.runsettings`

In Visual Studio:
`Test` -> `Configure Run Settings` -> `Select Solution Wide runsettings File`

## 4) Run tests

Run tests from Test Explorer.

The tests currently validate:
- player registration screen can be opened and QA credentials entered
- team registration screen can be opened and QA credentials entered
- trainer registration screen can be opened and QA credentials entered

## Environment variables used

- `APPIUM_SERVER_URL` (example: `http://192.168.1.50:4723`)
- `IOS_PLATFORM_NAME` (default `iOS`)
- `IOS_AUTOMATION_NAME` (default `XCUITest`)
- `IOS_DEVICE_NAME` (example `iPhone 15`)
- `IOS_PLATFORM_VERSION` (optional; omit for a real device when `IOS_UDID` is set)
- `IOS_UDID` (optional, pins exact simulator)
- `IOS_BUNDLE_ID` (default `com.baseballer.media`)
- `IOS_APP_PATH` (optional path to `.app` on Mac)
- `IOS_XCODE_ORG_ID` (Apple Developer Team ID for signing WebDriverAgent)
- `IOS_XCODE_SIGNING_ID` (default `iPhone Developer`)
- `IOS_UPDATED_WDA_BUNDLE_ID` (unique WebDriverAgent bundle id)
- `IOS_SHOW_XCODE_LOG` (default `true`)
- `IOS_USE_NEW_WDA` (default `false`)
- `APPIUM_NEW_COMMAND_TIMEOUT_SECONDS` (default `180`)
- `QA_PLAYER_FIRST_NAME` (default `QA`)
- `QA_PLAYER_LAST_NAME` (default `Player`)
- `QA_PLAYER_EMAIL` (default `qa.player@baseballer.test`)
- `QA_PLAYER_PASSWORD` (default `QaPassword!123`)
- `QA_TEAM_FIRST_NAME` (default `QA`)
- `QA_TEAM_LAST_NAME` (default `Team`)
- `QA_TEAM_EMAIL` (default `qa.team@baseballer.test`)
- `QA_TEAM_PASSWORD` (default `QaPassword!123`)
- `QA_TRAINER_FIRST_NAME` (default `QA`)
- `QA_TRAINER_LAST_NAME` (default `Trainer`)
- `QA_TRAINER_EMAIL` (default `qa.trainer@baseballer.test`)
- `QA_TRAINER_PASSWORD` (default `QaPassword!123`)
