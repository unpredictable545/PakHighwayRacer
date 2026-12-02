# Pak Highway Racer — CI

## Build the APK (automatic)

Every push to `main` runs **Actions → Build APK**. When it finishes:

1. Open the workflow run
2. Scroll to **Artifacts**
3. Download **`PakHighwayRacer-apk`** → contains `PakHighwayRacer.apk`
4. Copy to your phone → install (enable "Install unknown apps")

You can also run it manually: **Actions → Build APK → Run workflow**.

## First-time setup: Unity license (one time, ~10 min, free)

The build machine needs a free Unity Personal license:

1. Go to **Actions** tab → select **"Get Unity activation file"** → **Run workflow**
2. When it finishes, download the **`unity-activation-file`** artifact (a `.alf` file)
3. Create a free Unity account if you don't have one: https://id.unity.com/account/new
4. Go to https://license.unity3d.com/manual → upload the `.alf` → download the `.ulf`
5. In your repo: **Settings → Secrets and variables → Actions → New repository secret**
   - Name: `UNITY_LICENSE`
   - Value: paste the **entire contents** of the `.ulf` file (open it in a text editor, select-all, copy)
6. Re-run **Build APK**

## No code needed

- Change coins/cars/colors → see `README.md` at the repo root
- Commit any change → the APK rebuilds automatically
