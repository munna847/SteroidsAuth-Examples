# Steroid Auth — Official C++ Example (`SteroidsAuth-CPP-Example`)

Official header-only C++ integration for **https://steroidsauth.pages.dev**.

## Features Included
- Zero external third-party JSON/HTTP dependencies on Windows (uses native **WinHTTP TLS** + Windows **MachineGuid HWID**).
- Authenticate using **App Name + Owner ID + App Secret** OR **Public App ID**.
- **Initialize**, **Login**, **Register**, **License Key Only**, **Upgrade User License**, **Validate License**, **Session Check**, **Subscription Validation**, **Protected Variables**, and **Logout**.
- Ready for **Visual Studio 2022 / 2026** (`SteroidAuthCpp.sln`) AND **CMake** (`CMakeLists.txt`).

## Quick Start

1. Open [Dashboard -> Applications](https://steroidsauth.pages.dev/dashboard/applications) and copy your `Name`, `Owner ID`, and `App Secret` (or `Public App ID`).
2. Edit `SteroidAuthCpp/main.cpp`:
```cpp
steroid::SteroidAuthClient auth(
    "YourAppName",
    "own_your_owner_id",
    "sec_your_app_secret",
    "1.0.0",
    "https://steroidsauth.pages.dev"
);
```
3. Build & Run:
   - **Visual Studio**: Open `SteroidAuthCpp.sln`, select `Release | x64`, press `F5`.
   - **Developer Command Prompt / MSVC**:
     ```bat
     cl /EHsc /std:c++17 SteroidAuthCpp\main.cpp /link winhttp.lib advapi32.lib /out:SteroidsAuthCpp.exe
     ```
   - **CMake**:
     ```bash
     cmake -B build
     cmake --build build --config Release
     ```
