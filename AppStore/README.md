# Heroes by Fire · App Store release

Bundle ID `com.xufagroup.heroesbyfire` · Version 1.0 · Build 1 · Minimum iOS 15.0

## Export from the project root with Unity closed

```sh
UNITY=/Applications/Unity/Hub/Editor/6000.6.10f1/Unity.app/Contents/MacOS/Unity
"$UNITY" -batchmode -nographics -quit -projectPath "$PWD" -buildTarget iOS -executeMethod IosSubmission.ExportDevelopment -logFile "$PWD/Logs/ios-dev.log"
"$UNITY" -batchmode -nographics -quit -projectPath "$PWD" -buildTarget iOS -executeMethod IosSubmission.ExportRelease -logFile "$PWD/Logs/ios-release.log"
```

Use Builds/iOS-Dev for device QA with Google test inventory. Use Builds/iOS-Release for distribution. Open Unity-iPhone.xcworkspace when present, otherwise Unity-iPhone.xcodeproj. The Google SDKs resolve through Swift Package Manager. The generated Podfile has no dependencies in this configuration. Verify both GoogleMobileAds and GoogleUserMessagingPlatform appear in the Xcode package graph. Select your team for Unity-iPhone and confirm the App Store Connect identifier and unused build number. Archive for a generic iOS device, validate in Organizer and distribute to TestFlight. Register test devices in AdMob before exercising production units. Never click live ads during testing.

## Preflight

- In AdMob, verify the iOS app and rewarded unit, publishing status, app-ads.txt and applicable Privacy & messaging forms. Leave the IDFA explainer off for this configuration. Verify ad partners do not track users across companies. Non-personalized requests alone do not establish compliance.
- Review the [published policy](https://www.freeprivacypolicy.com/live/0dbb6ea7-6fa5-4f44-b4f2-c07a2d98c761) against the actual game and providers. Use the same URL in App Store Connect. Review [Google data disclosures](https://developers.google.com/admob/ios/privacy/data-disclosure), the Xcode archive privacy report and [Apple privacy definitions](https://developer.apple.com/app-store/app-privacy-details/). Include applicable advertising, identifiers, location, usage and diagnostics data. Check retention, contact and deletion terms against actual practices.
- Test fresh install, both Night 1 starts, notches, audio, background/resume, saved progress and a busy boss wave on iPhone and iPad. Check Privacy policy opens from camp with and without Ad privacy visible. Exercise UMP accept, decline, change choices and offline restart.
- Win Night 5 for free doubling. On Nights 6 and 12, skip for base payout, dismiss before earning for no bonus, then retry and complete for one extra payout. Verify after relaunch. Check offline failure, reconnect, retry and replay.
- Capture landscape iPhone and iPad screenshots at [accepted dimensions](https://developer.apple.com/help/app-store-connect/reference/app-information/screenshot-specifications/). Lead with campfire defense. Verify the 1024px icon. Supply working support URL, review contact, age rating including advertising and fantasy combat, content rights, export compliance, pricing and regions.

## Suggested policy addition for publisher review

Heroes by Fire stores game progress and settings on your device. We use Google AdMob to offer optional rewarded ads and Google's User Messaging Platform to manage privacy choices. The game can request ads before you choose to watch one. Google may process your IP address, approximate location, device identifiers, ad interactions and diagnostics for ad delivery, measurement, fraud prevention and service reliability. On iOS we request non-personalized ads. Where available, open Ad privacy in camp to review or change your choices. See [how Google uses information from partner apps](https://policies.google.com/technologies/partner-sites).

## English listing draft

**Heroes by Fire**  
**Defend the fire until dawn**

Gather wood before the fire fades. Recruit defenders, place beacons and hold back waves of enemies until sunrise. Each map changes where you can build and how your enemies approach. Choose upgrades between battles and prepare for the next boss.

Start with a guided night or jump straight into the fight. Every sixth night offers an optional rewarded ad to double your victory embers. Keep your base reward even if you skip it.

**Keywords**  
tower defense,survival,strategy,pixel art,campfire,fantasy,boss,offline,castle

**Review notes**  
No sign-in required. Choose a night from camp. After winning Night 6 or another multiple of six, tap Watch ad to double embers when available. Camp hub accepts the base reward without an ad. Other victories offer free doubling. Privacy policy is in camp. Ad privacy appears where required.

## SDK manifest review

The following entries come from the resolved iOS SDK manifests. They are a starting point for the publisher’s App Privacy answers. Confirm actual configuration, any additional partners and the signed archive privacy report before submitting.

| SDK | Data | Linked | Tracking | Purposes |
|---|---|---|---|---|
| GoogleMobileAds | Other Diagnostic Data | False | False | Third Party Advertising, Developer Advertising, Analytics |
| GoogleMobileAds | Coarse Location | True | False | Third Party Advertising, Analytics, Developer Advertising |
| GoogleMobileAds | Performance Data | False | False | Third Party Advertising, Developer Advertising, Analytics |
| GoogleMobileAds | Crash Data | False | False | Analytics |
| GoogleMobileAds | Advertising Data | True | False | Third Party Advertising, Developer Advertising, Analytics |
| GoogleMobileAds | Product Interaction | True | False | Analytics, Developer Advertising, Third Party Advertising |
| GoogleMobileAds | Device ID | True | True | Third Party Advertising, Analytics, Developer Advertising |
| UserMessagingPlatform | Coarse Location | False | False | App Functionality |
| UserMessagingPlatform | Performance Data | False | False | App Functionality |
| UserMessagingPlatform | Product Interaction | False | False | App Functionality |
