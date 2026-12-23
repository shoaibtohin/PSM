# Get a Windows EXE without installing a compiler

This project now includes a GitHub Actions workflow. GitHub's Windows build machine compiles the app and gives you an EXE artifact.

1. Create a free GitHub account at https://github.com/ if you do not already have one.
2. Create a new **Public** repository named `ApexHardwareBar` (public repositories get standard GitHub-hosted Actions runners at no charge within applicable limits).
3. Extract this ZIP on your PC.
4. On the repository page, choose **Add file → Upload files**. Upload the project files and folders from the extracted directory, including the hidden `.github/workflows/build-windows.yml` file. If the website hides `.github`, use GitHub Desktop or create the workflow file using **Add file → Create new file** with the path `.github/workflows/build-windows.yml`.
5. Commit the files to the `main` branch.
6. Open the repository's **Actions** tab. The workflow named **Build Apex Hardware Bar (Windows)** should run automatically.
7. Open the completed run, scroll to **Artifacts**, and download `ApexHardwareBar-Windows-x64`.
8. Extract the artifact ZIP. It contains `ApexHardwareBar.exe`. Run it.

Important: this only compiles the current prototype. It has not yet been tested on the user's Ryzen 7 5800X / RX 560 PC. Sensor support, weather-area overlay positioning, and taskbar behavior still need real-device testing. FPS is currently a placeholder. Do not enable automatic startup until the overlay and sensors are verified.
