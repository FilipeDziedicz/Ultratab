# Ultratab

Ultratab is a Windows desktop app that groups real windows already running on the computer, including Chrome, and shows them as tabs. Clicking a tab shows that real app window. The apps keep running.

The Windows app lives in [`desktop/`](desktop/README.md). Build and run instructions are there.

This is a window group. Ultratab does not draw Notepad or Chrome inside a browser tab or inside the Ultratab window. Chrome stays a whole window and keeps its own tabs. Dialogs and other extra windows can stay outside the group.

## Earlier Chrome extension

The files in the repository root are an earlier Chrome extension. It saved local web addresses and opened them as Chrome tabs. That extension is not the Windows app, and the Windows build does not use it.

The extension files are kept so they do not block the desktop app. They are unused unless you load them yourself in Chrome.

## Limits

See [`desktop/README.md`](desktop/README.md) for build steps and the window-group limits, including dialogs that stay outside the tabs.
