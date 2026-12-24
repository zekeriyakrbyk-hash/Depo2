# Signed Android App Bundle

The release workflow creates an Android App Bundle (AAB) using the existing upload-key
configuration supplied through GitHub Actions secrets.

Required repository secrets:
- ANDROID_KEYSTORE_BASE64
- ANDROID_KEYSTORE_PASSWORD
- ANDROID_KEY_ALIAS
- ANDROID_KEY_PASSWORD

The workflow deliberately stops before the release build if any value is missing.
It verifies the resulting AAB signature with jarsigner and publishes the signed bundle
as the `neon-sprint-3d-aab-signed` workflow artifact.

Do not generate a replacement upload key for an app already enrolled in Google Play
App Signing. If the original upload key is unavailable, use Google Play Console's
upload-key reset process instead.
