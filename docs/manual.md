# WiFi Password Viewer: user manual

| Version | Date | Author | Repository | Licence |
|---|---|---|---|---|
| 1.0.0 | 26 December 2026 | Dhananjana Keshara (D. Kezara) | d-keshara/wifi-password-viewer | MIT |

**Contents:** [What it does](#what-it-does) · [Requirements](#requirements) · [Installation](#installation) · [Quick start](#quick-start) · [Reading the results](#reading-the-results) · [Main tasks](#main-tasks) · [Buttons](#buttons) · [Troubleshooting](#troubleshooting) · [Privacy and limits](#privacy-and-limits) · [Updating and removing](#updating-and-removing) · [Support](#support)

## What it does
Lists the WiFi networks saved on your Windows computer and shows their passwords when you ask.

## Requirements
Windows 10 or 11 with a WiFi adapter. It uses Windows PowerShell 5.1, which is already there.

## Installation
None. Unzip the folder anywhere and keep the files together.

## Quick start
Double-click `Open WiFi Viewer.bat`. A small PowerShell window sits minimised while the app is open.

## Reading the results
| Password column | Meaning |
|---|---|
| Dots | Saved and hidden |
| `-` | No password to show (open network or work login) |
| `locked` | Windows needs administrator access to show it |

## Main tasks
- **Find a network:** type part of its name in Search.
- **See a password:** select the row, press Show password. Selecting another row hides it again.
- **Join from a phone:** press Show password, then point the phone camera at the QR code.
- **Copy:** press Copy password. It is kept out of Windows clipboard history, but stays on the clipboard until you copy something else.

## Buttons
| Button | Does |
|---|---|
| Show / Hide password | Turns the selected password and its QR code on or off |
| Copy password | Copies the selected password |
| Refresh | Reads the saved networks again |
| Run as administrator | Appears only if something is locked; restarts with Windows' permission prompt |

## Troubleshooting
| Problem | Try |
|---|---|
| "The WiFi service is not available" or "No WiFi adapter found" | Turn WiFi on, then press Refresh |
| Windows warns about a downloaded file | Right-click the ZIP, Properties, Unblock, then unzip. Read the scripts first: they are short |
| Antivirus blocks it | Tools that show saved passwords can be flagged. Read the code and decide; do not turn your antivirus off |
| No QR code | Work logins have none; very long names and passwords may not fit |

## Privacy and limits
No internet connection, no log, no file written. Anyone looking at your screen can see a shown password or scan the code.

## Updating and removing
Replace the folder to update. Delete the folder to remove; nothing else was added to the computer.

## Support
Open an issue on the repository. Never paste a real password or network name.

Dhananjana Keshara (D. Kezara)
