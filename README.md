# Ultratab

Ultratab is a Chrome extension that saves local web addresses and opens them as normal Chrome tabs. The app keeps running on this computer. The tab is a real Chrome tab, so it minimizes with Chrome.

This version does not launch programs, open remote sites, or put a native window inside Chrome.

## Load it unpacked

1. Open Chrome and go to `chrome://extensions`.
2. Turn on **Developer mode**.
3. Click **Load unpacked**.
4. Choose this `ultratab` folder (the folder that contains `manifest.json`).
5. Pin Ultratab from the puzzle-piece menu if you want it on the toolbar.

## Add a local address

1. Start the local web app on this computer, for example a server at `http://localhost:3000`.
2. Click the Ultratab toolbar button.
3. Enter a **name** and an **address**.
4. Click **Add**.

Accepted addresses:

- `http` or `https`
- Host `localhost`, `127.0.0.1`, or `::1`
- An optional port and path, such as `http://localhost:5173/app` or `http://[::1]:8080/`

If you leave off the scheme, Ultratab treats the address as `http`. Other hosts are rejected with a message. `file://` paths, program files, and remote sites are not accepted.

## Open or remove an app

In the popup, **Open** opens that address as a normal Chrome tab. **Remove** deletes it from the saved list. The list is stored in Chrome on this computer with `chrome.storage`.

## Limits

- The local server must already be running. Ultratab does not start it.
- Only loopback web addresses are allowed.
- Native `.exe` or `.app` windows are out of scope.
