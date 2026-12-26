# WiFi Password Viewer

Forgot the WiFi password your own laptop already knows? This Windows app lists the networks the computer has saved, shows a password when you ask, and makes a QR code so a phone can join.

![The app showing made-up networks](docs/window.png)

## How to use it
1. Download the project (**Code > Download ZIP**) and unzip it.
2. Double-click **`build.bat`** once. It makes `WiFiPasswordViewer.exe` with the compiler that is already in Windows.
3. Open **`WiFiPasswordViewer.exe`**, pick a network and press **Show password**.

Needs 64-bit Windows 10 or 11. Nothing to install. The exe is a single file you can copy anywhere.

## Limitations
- Only networks this computer has saved. It cannot find, guess or break a password.
- Windows only. It cannot read a phone.
- Work or university logins (username and password) have no shared password to show.
- Windows already offers this with `netsh wlan show profile name="NAME" key=clear`, and NirSoft WirelessKeyView is a long-standing tool for it. This is a small, readable version with a window and a QR code.

## Privacy and responsible use
Nothing is saved to disk or sent anywhere. Use it only on your own computer, or with the owner's permission.

## Documentation
- [User manual](docs/manual.md)
- [How it works](docs/how-it-works.md)
- [Changelog](CHANGELOG.md)

## Tests
```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tests\test.ps1
```

## Author and licence
Dhananjana Keshara (D. Kezara). [MIT licence](LICENSE).
