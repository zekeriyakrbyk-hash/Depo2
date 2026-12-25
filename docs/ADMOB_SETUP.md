# Neon Sprint 3D — AdMob integration

## Installed in this Unity project

- Google Mobile Ads Unity package: `com.google.ads.mobile` 11.8.0 via OpenUPM.
- Android manifest includes Google's official **test** AdMob application ID.
- Interstitial ads use Google's official Android test unit. They are requested only at the end of a run, every third completed run, with a maximum of three attempts per local day.
- Rewarded ads use Google's official Android test unit. They can unlock one cosmetic (up to the existing daily limit) or grant one continue per run after a rewarded video is completed.
- Ad requests use child-directed age treatment and a maximum G content rating.
- App-open ads are intentionally not included. Google states that apps complying with Google Play Families policy are not eligible for app-open ads.

## Before a public release

1. Register the Android app in the publisher's AdMob account.
2. Replace the test App ID in `Assets/Plugins/Android/AndroidManifest.xml` with the app's own AdMob App ID.
3. Replace the test interstitial and rewarded unit IDs in `Assets/Scripts/NeonAdMobProvider.cs` with the corresponding production unit IDs.
4. Complete the required privacy/consent setup for every distribution region, including a consent flow where required.
5. Confirm the app's target-audience declaration and Families/ads policy compliance in Google Play Console.
6. Build and test on a real Android device. This repository change has not been Unity-compiled or device-tested here.

**Do not publish with the sample test IDs.** Test ad units are for development and do not generate publisher revenue.
