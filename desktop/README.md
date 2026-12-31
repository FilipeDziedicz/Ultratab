# Ultratab for Windows

Ultratab groups windows that are already running on the computer and shows them as tabs. Clicking a tab shows that real app window. The apps keep running.

This is a window group. Ultratab does not draw Notepad, Chrome, or any other app inside its own window. Each app stays a whole window. Chrome keeps its own tabs.

The earlier Chrome extension in the repository root is unused by this app.

## What you can do

1. Open the apps you want, including Chrome, the way you usually open them.
2. Start Ultratab.
3. Click **Add window** and pick a running window. Each window becomes one tab.
4. Click a tab to show that real window. The other grouped windows stay open and are hidden.
5. Click **Remove tab** to take the selected window out of the group. The app stays open.
6. Minimize Ultratab to minimize the grouped windows together.

Drag the Ultratab bar to move the selected window with it. If you move or resize the selected app window, the bar follows it.

## Build and run on Windows

You need Windows 10 or Windows 11 and the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

From this `desktop` folder:

```bat
dotnet build Ultratab.Desktop.sln
dotnet run --project src\Ultratab.Desktop\Ultratab.Desktop.csproj
```

To publish a folder you can copy to another Windows PC:

```bat
dotnet publish src\Ultratab.Desktop\Ultratab.Desktop.csproj -c Release -r win-x64 --self-contained true -o publish
```

Then run `publish\Ultratab.exe`.

Portable tests, which do not open real windows:

```bat
dotnet test tests\Ultratab.Core.Tests\Ultratab.Core.Tests.csproj
```

## Limits

- Dialogs, owned windows, tool windows, overlays, and very small windows stay outside the group. They can still open on top of a grouped app.
- A Chrome window is one tab. Chrome’s pages stay inside Chrome. Ultratab does not turn each Chrome tab into an Ultratab tab.
- Ultratab hides the other grouped windows. It does not close them. Closing Ultratab shows those windows again.
- If Ultratab is still running, the tray menu **Show grouped windows** shows every grouped window again. If Ultratab is killed, a hidden window may stay hidden until that process is closed from Task Manager. Closing Ultratab normally shows the grouped windows again.
- Some windows refuse to move, hide, or come to the front. Elevated windows and some packaged app frames are the usual cases.
- This first version keeps one group. It does not save groups or launch apps.
- Extra windows an app opens later stay outside the group until you add them.

## What this version does not do

It does not embed another program’s window with `SetParent`. Embedding fails for some apps and complicates keyboard focus. The tab bar shows and focuses the real window instead.
