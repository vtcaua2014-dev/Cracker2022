# iOS IPA build

The repository's Unity project is pinned to Unity 2022.3.62f3. The workflow at `.github/workflows/build-ios-ipa.yml` exports an Xcode project, builds it on a macOS GitHub runner, and uploads an unsigned IPA artifact.

## One-time setup

1. In GitHub, open **Settings → Secrets and variables → Actions** and add the repository secret `UNITY_LICENSE` containing the Unity license file content accepted by GameCI.
2. Confirm GitHub Actions is enabled for the repository.

## Build and install

- To build a fresh IPA on demand, open **Actions → Build iOS IPA → Run workflow**. Set `ios_bundle_id` to an identifier permitted by the provisioning profile you use for signing.
- Pushes to `main` that change files under `Assets`, `Packages`, or `ProjectSettings` also start a build.
- Download the `SubwaySurf-unsigned-ipa` artifact from the completed run. Import it into ESign or KSign and sign it with a valid certificate and provisioning profile for the chosen bundle ID.

ESign and KSign run on the iPhone, so the GitHub workflow cannot invoke their signing UI. The workflow packages the Xcode build as an unsigned IPA for those apps to sign. The Unity Library cache speeds up later builds; Unity still has to compile the project after changes.
