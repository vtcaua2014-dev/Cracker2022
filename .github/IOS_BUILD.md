# iOS IPA build

The repository's Unity project is pinned to Unity 2022.3.62f3. The workflow at `.github/workflows/build-ios-ipa.yml` exports an Xcode project, builds it on a macOS GitHub runner, and uploads an unsigned IPA artifact.

## One-time Unity license setup

The workflow is configured for a Unity Personal license:

1. Install Unity Hub on your own computer and sign in to your Unity account.
2. In Unity Hub, open **Preferences → Licenses → Add → Get a free Personal license** and complete activation.
3. Copy the resulting license file content into a repository Actions secret named `UNITY_LICENSE`. Typical locations are:
   - Windows: `C:\ProgramData\Unity\Unity_lic.ulf`
   - macOS: `/Library/Application Support/Unity/Unity_lic.ulf`
   - Linux: `~/.local/share/unity3d/Unity/Unity_lic.ulf`
4. In **GitHub → Settings → Secrets and variables → Actions**, also add `UNITY_EMAIL` and `UNITY_PASSWORD` as secrets for the same Unity account.

Do not put the license file or account credentials in the repository or send them in chat. GitHub Actions workflows can access these secrets, so restrict write access to trusted maintainers. If you are using a paid Unity license, use its assigned organization seat and adapt the workflow to GameCI's professional-license setup instead of putting a paid license in `UNITY_LICENSE`.

## Build and install

- To build a fresh IPA on demand, open **Actions → Build iOS IPA → Run workflow**. Set `ios_bundle_id` to an identifier permitted by the provisioning profile you use for signing.
- Pushes to `main` that change files under `Assets`, `Packages`, or `ProjectSettings` also start a build.
- Download the `SubwaySurf-unsigned-ipa` artifact from the completed run. Import it into ESign or KSign and sign it with a valid certificate and provisioning profile for the chosen bundle ID.

ESign and KSign run on the iPhone, so the GitHub workflow cannot invoke their signing UI. The workflow packages the Xcode build as an unsigned IPA for those apps to sign. The Unity Library cache speeds up later builds; Unity still has to compile the project after changes.
