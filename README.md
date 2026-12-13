<div align="center">

<img src="docs/images/icon.png" width="112" alt="D.Orlo's Simple PST OST Viewer icon">

# D.Orlo's Simple PST OST Viewer

**Open, read, search, print and export Outlook `.pst` and `.ost` files on Windows. Free, with no trial limits.**

No Outlook needed. No sign-up, no watermarks, no limits. One small download that just runs.

[![Download](https://img.shields.io/badge/Download-Windows%20x64-F08A24?style=for-the-badge&logo=windows&logoColor=white)](https://github.com/DAVIDMO-ArchITech/DOrlos-PST-OST-Viewer/releases/latest)

[![Latest release](https://img.shields.io/github/v/release/DAVIDMO-ArchITech/DOrlos-PST-OST-Viewer?color=1A6FD1)](https://github.com/DAVIDMO-ArchITech/DOrlos-PST-OST-Viewer/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/DAVIDMO-ArchITech/DOrlos-PST-OST-Viewer/total?color=19A979)](https://github.com/DAVIDMO-ArchITech/DOrlos-PST-OST-Viewer/releases)
[![License: MIT](https://img.shields.io/badge/License-MIT-6A717B)](LICENSE)
![Windows 10 | 11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4)

<br>

<img src="docs/images/main-window.png" alt="Main window: folders, message list and reading pane" width="900">

</div>

---

## Why this exists

Old Outlook mailboxes pile up as `.pst` and `.ost` files: on old laptops, backup drives, or left behind when someone changes jobs or email providers. Opening one usually means installing Outlook, or paying $30 to $100+ for a "PST viewer" whose free trial shows 25 items, watermarks every PDF, or nags you to upgrade.

This app does the everyday part (**open the file, find the email, read it, save the attachment, print it or save it as a PDF**) properly, for free.

## Features

| | |
|---|---|
| 📂 **Opens PST and OST** | Outlook 97 to 2003 (ANSI) and 2003 to Microsoft 365 (Unicode) data files, including offline `.ost` caches from Exchange and Outlook.com accounts. No Outlook installation or email account needed. |
| 🔒 **Read-only and safe** | The file is never changed. Email scripts never run. Pictures from the internet are **blocked by default** so senders can't tell you opened their mail. You choose "Show pictures" per message. |
| 🖥️ **Modern three-pane layout** | Folder tree with unread counts, messages grouped by date (Today, Yesterday, by month), sender initials, preview lines, and a full HTML reading pane. Works like the mail apps you already know. |
| 🔍 **Instant search** | Filter the current folder by sender, address, recipient, subject or preview text as you type. |
| 📎 **Attachments** | Click any attachment to save it, or save **all** of a message's attachments to a folder in one click. Pictures embedded in an email show in the message. |
| 🖨️ **Print** | Prints with a proper email header (From, Sent, To, Cc, Subject, Attachments), the way Outlook does. |
| 📄 **Export to PDF** | Saves a clean PDF of any message with the header included. No watermark, no page limit. |
| 🖱️ **Drag and drop** | Drop a `.pst` or `.ost` file onto the window, or open it from the command line: `DOrlos-PST-OST-Viewer.exe "C:\Mail\archive.pst"`. |
| ⚡ **Fast with big files** | Only what you look at is read, the list is virtualized, and previews load in the background, so multi-GB archives stay responsive. |
| 📦 **Portable** | One `.exe`. No installer, no admin rights, nothing written to the registry. Run it from a USB stick if you like. |

## Screenshots

<table>
<tr>
<td width="50%"><img src="docs/images/search.png" alt="Searching a folder"><br><sub><b>Search as you type</b>: the count shows how many messages match.</sub></td>
<td width="50%"><img src="docs/images/html-message.png" alt="Reading an HTML message"><br><sub><b>Long messages</b>: web addresses become clickable links that open in your browser after you confirm.</sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/images/welcome.png" alt="Welcome screen"><br><sub><b>Simple start</b>: open a file or drag one in.</sub></td>
<td width="50%"><img src="docs/images/main-window.png" alt="Attachments"><br><sub><b>Attachments</b>: click to save, or save them all at once.</sub></td>
</tr>
</table>

## How it compares

| | **This app** | Typical paid PST viewers | Their free trials |
|---|:---:|:---:|:---:|
| Price | **Free** | ~$30 to $100+ per license | Free |
| Opens `.pst` **and** `.ost` | ✅ | Often only in higher tiers | ✅ |
| Item or page limits | **None** | None | Often 25 to 50 items per folder |
| Watermarks on export | **None** | None | Common |
| Print with email header | ✅ | ✅ | Varies |
| Export message to PDF | ✅ | ✅ | Watermarked or locked |
| Save all attachments | ✅ | ✅ | Often locked |
| Blocks tracking pictures | ✅ | Rarely | Rarely |
| No installer, no admin rights | ✅ | Usually needs an installer | Usually needs an installer |
| Ads, upsells, sign-up | **None** | Upgrade prompts | Constant upgrade prompts |
| Open source | ✅ ([MIT](LICENSE)) | ❌ | ❌ |

> **Honest note:** commercial tools also do things this app doesn't, such as repairing corrupted PSTs, bulk-converting a whole mailbox to EML/MSG/MBOX, or opening password-protected files. If you need those, a paid tool may still be worth it. For opening, reading, searching, printing and saving, you shouldn't have to pay.

## Download and run

1. Go to **[Releases](https://github.com/DAVIDMO-ArchITech/DOrlos-PST-OST-Viewer/releases/latest)** and download **`DOrlos-PST-OST-Viewer-…-win-x64.exe`**. A `.zip` of the same file is also there.
2. Double-click it. There's nothing to install.
3. Click **Open File** (or press `Ctrl+O`) and pick your `.pst` or `.ost`.

> **"Windows protected your PC"?** The app isn't code-signed yet (signing certificates cost hundreds of dollars a year), so Windows SmartScreen warns about new downloads. Click **More info → Run anyway**. You can check the download against the SHA-256 hash in the release notes, or [build it yourself](#build-from-source).

**Requirements:** Windows 10 or 11, 64-bit. The .NET runtime is built in, and Microsoft Edge WebView2 (used to show messages) comes with Windows.

### Keyboard shortcuts

| Action | Keys |
|---|---|
| Open a file | `Ctrl+O` |
| Close the file | `Ctrl+W` |
| Search this folder | `Ctrl+F` (`Esc` clears) |
| Print message | `Ctrl+P` |
| Export message to PDF | `Ctrl+E` |
| Move through messages | `↑` / `↓` |

## Help and support

This is a one-person project, kept simple on purpose:

| I want to… | Go here |
|---|---|
| Ask a question or get help | 💬 [Discussions → Q&A](https://github.com/DAVIDMO-ArchITech/DOrlos-PST-OST-Viewer/discussions/categories/q-a) |
| Report a bug | 🐞 [Open a bug report](https://github.com/DAVIDMO-ArchITech/DOrlos-PST-OST-Viewer/issues/new?template=bug_report.yml) |
| Suggest a feature | 💡 [Discussions → Ideas](https://github.com/DAVIDMO-ArchITech/DOrlos-PST-OST-Viewer/discussions/categories/ideas) |
| Say thanks or show how you use it | 🙌 [Discussions → Show and tell](https://github.com/DAVIDMO-ArchITech/DOrlos-PST-OST-Viewer/discussions/categories/show-and-tell) |

**Please never upload your PST/OST file or real emails.** They contain private mail. A screenshot (with names blurred) and the file size are usually enough.

### FAQ

<details>
<summary><b>Do I need Outlook installed?</b></summary>
No. The app reads the file format directly.
</details>

<details>
<summary><b>Can it damage my PST file?</b></summary>
No. Files are opened read-only and nothing is ever written to them. If you're cautious, you can work on a copy anyway.
</details>

<details>
<summary><b>It says the file "could not be opened".</b></summary>
Make sure Outlook isn't running with that file open, since Outlook locks it. Copy the file somewhere else and try the copy. Password-protected and badly corrupted files aren't supported yet. Running Microsoft's <code>scanpst.exe</code> (the Inbox Repair Tool) on a <i>copy</i> often fixes corruption.
</details>

<details>
<summary><b>Where is my Outlook PST/OST file?</b></summary>
Usually <code>Documents\Outlook Files\</code> (PST) or <code>%LOCALAPPDATA%\Microsoft\Outlook\</code> (OST). Paste either path into the Open dialog's address bar.
</details>

<details>
<summary><b>Why are some pictures missing?</b></summary>
Pictures loaded from the internet are blocked for privacy. Click <b>Show pictures</b> in the yellow bar above the message.
</details>

<details>
<summary><b>Some old messages show as plain text.</b></summary>
Some older messages were saved only in RTF (rich text) format. The text is all there, shown without formatting. Better RTF display is on the roadmap.
</details>

<details>
<summary><b>Does it send anything over the internet?</b></summary>
No. There's no telemetry, no update checks and no accounts. The only network requests are internet pictures inside an email, and only after you click "Show pictures", plus links you choose to open in your browser.
</details>

## Roadmap

Ideas being considered (vote or suggest in [Ideas](https://github.com/DAVIDMO-ArchITech/DOrlos-PST-OST-Viewer/discussions/categories/ideas)):

- [ ] Search across all folders at once
- [ ] Export messages as `.eml` / `.msg`
- [ ] Better RTF message display
- [ ] Contacts and calendar views
- [ ] Dark mode
- [ ] Open attached emails (`.msg` inside a message) in place

## Build from source

You need the [.NET 11 SDK](https://dotnet.microsoft.com/download) (or Visual Studio 2026 with the .NET desktop workload).

```powershell
git clone https://github.com/DAVIDMO-ArchITech/DOrlos-PST-OST-Viewer.git
cd DOrlos-PST-OST-Viewer
dotnet run                 # run in debug
.\publish.ps1              # build the single-file release into .\dist
```

Built with C#, WPF (Fluent theme), [XstReader](https://github.com/iluvadev/XstReader) for reading PST/OST files, and [Microsoft Edge WebView2](https://developer.microsoft.com/microsoft-edge/webview2/) for showing messages.

## License

[MIT](LICENSE). Free for personal and commercial use. Third-party components are listed in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

Screenshots use public sample data: the [pst-extractor](https://github.com/epfromer/pst-extractor) test mailbox and the public Enron email dataset.

<div align="center"><sub>Made by D.Orlo · If this saved you from buying a PST viewer, a ⭐ on the repo is appreciated.</sub></div>
