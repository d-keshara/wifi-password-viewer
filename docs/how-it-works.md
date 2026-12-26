# How it works

| File | Job |
|---|---|
| `Wlan.cs` | Asks the Windows WLAN API for each saved profile as XML, in memory |
| `Profiles.cs` | Reads name, security type and password from the XML; builds the QR text |
| `QrCode.cs` | QR encoder: byte mode, error correction M, versions 1 to 10 |
| `App.cs` | The window |
| `build.bat` | Compiles the four files into one exe with the C# compiler in Windows |

**Why the API and not `netsh`:** `netsh` output changes with the Windows language, and exporting profiles writes passwords to disk.

**Where the password comes from:** Windows stores it encrypted. `WlanGetProfile` with the plain-text flag returns it if your account is allowed; otherwise it stays protected and the app shows `locked`.

**QR text:** phones understand `WIFI:T:WPA;S:name;P:password;;`, with `\ ; , : "` escaped.

**Lesson for defenders:** anyone using your unlocked account can read saved WiFi passwords. Lock your screen, and use a guest network for visitors.
