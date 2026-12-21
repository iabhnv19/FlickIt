<div align="center">

# FlickIt

### Fast, private, and lightweight mouse gestures for Windows.

FlickIt is a small, open-source Windows utility that watches raw mouse input through low-level Win32 hooks and turns simple physical gestures — fast horizontal shakes, drawn circles, drags, and hovers — into desktop actions like Show Desktop, Minimize, Volume, Caps Lock, and Lock.

![Platform](https://img.shields.io/badge/platform-Windows-0078D6?style=for-the-badge&logo=windows&logoColor=white)
![Language](https://img.shields.io/badge/language-C%23-239120?style=for-the-badge&logo=csharp&logoColor=white)
![Runtime](https://img.shields.io/badge/runtime-.NET%2010-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![Input](https://img.shields.io/badge/input-Win32%20Hooks-6DB33F?style=for-the-badge)
![Privacy](https://img.shields.io/badge/privacy-100%25%20local-2EA44F?style=for-the-badge)
![License](https://img.shields.io/badge/license-Apache%202.0-red?style=for-the-badge)

</div>

---

## Why this exists

Common desktop actions such as **Win+D**, minimizing the active window, changing volume, or locking the PC usually mean reaching for the keyboard. FlickIt keeps the interaction where your hand already is: on the mouse.

It is built around a simple idea: the gesture path must stay cheap. FlickIt uses a low-level mouse hook, a bounded move history, a 500 ms hover timer, and a 1.5 s gesture debounce. There is no GUI to render, no background indexing, no network traffic, and no administrator requirement.

The workflow is predictable:

```text
Run FlickIt -> Move the mouse naturally -> Gesture detected -> Action fired instantly
```

There is no account system, sign-in flow, cloud sync, telemetry, analytics service, or tracking endpoint.

## What it provides

| Capability | Description |
|------------|-------------|
| Native Mouse Hooks | `WH_MOUSE_LL` receives raw mouse messages; cursor position is read with `GetCursorPos` |
| Keyboard Hook | `WH_KEYBOARD_LL` watches for the Win key followed by `D` (`Win+D`) |
| Gesture Detection | Shake, Circle, Drag, Hover, and Win+D |
| Action Dispatch | Minimize, Show Desktop, Volume Up/Down, Caps Lock, and Lock Workstation |
| Easy Remapping | One `GestureActions` dictionary controls every gesture-to-action mapping |
| Local & Private | No internet permission, no data collection, no admin rights |
| Tiny Footprint | Single app `.csproj`, two source files, and no app NuGet dependencies |

## Features

### Gesture Engine

- **Shake** — fast left/right oscillation (>=3 direction changes, >120 px horizontal travel in <=1.2 s)
- **Circle** — hold a mouse button and draw a closed `O` (roughly round path, at least 12 points)
- **Drag** — hold a button, move, then release; fires only if the stroke was not a Circle
- **Hover** — mouse idle for 4 s
- **Win+D** — hold the Windows key, then press `D`

Plain clicks no longer trigger actions. Repeated gestures are debounced for 1.5 s, and Hover fires only once per idle period, so actions do not spam.

### Native Win32 Actions

- Minimize the foreground window with `ShowWindow(hwnd, SW_MINIMIZE)`
- Show the desktop through the Shell COM `ToggleDesktop()` method
- Send volume and Caps Lock keys through `keybd_event`
- Lock the workstation with `LockWorkStation()`
- All mouse events are passed through with `CallNextHookEx`, so normal clicking and dragging are unaffected

### Customization

Every gesture is a plain string key in `GestureActions`:

```csharp
private static readonly Dictionary<string, string> GestureActions = new()
{
    { "Shake", "Minimize" },
    { "Circle", "ShowDesktop" },
    { "Drag", "VolumeUp" },
    { "Hover", "Lock" },
    { "Win+D", "Minimize" },
};
```

Change the action name or add more gestures in `GestureEngine` to extend the behavior.

### Privacy

- Runs completely offline
- Reads only mouse/keyboard input events needed for gesture detection
- Does not inject mouse clicks
- Does not write to files or the registry
- No administrator privileges required

## Quick start

### Requirements

- Windows 10 or Windows 11
- .NET 10 SDK
- A mouse

### Clone the repository

```bash
git clone https://github.com/iabhnv19/FlickIt.git
cd FlickIt
```

### Run

```bash
dotnet run --project FlickIt.csproj
```

The console prints `Mouse gesture engine running. Press Ctrl+C to stop.` and stays active in the background. Press `Ctrl+C` to exit.

## Build and test

### Windows

Build a debug binary:

```bat
dotnet build FlickIt.csproj
```

Build a release binary:

```bat
dotnet build FlickIt.csproj -c Release
```

Run without rebuilding:

```bat
dotnet run --project FlickIt.csproj --no-build
```

The output is written to `bin/Debug/net10.0-windows/FlickIt.dll` (or `bin/Release/net10.0-windows/FlickIt.dll`).

## Performance design

The input path is intentionally kept cheap:

- **Low-level hooks only** — no polling, no screen capture, no window enumeration during movement.
- **Bounded history** — only the last 80 move points are kept in memory.
- **Cheap position lookup** — a single `GetCursorPos` call per mouse event.
- **Sparse idle check** — Hover is evaluated by a 500 ms timer, not on every frame.
- **Debounced gestures** — the same gesture cannot fire twice within 1.5 s.
- **No UI thread pressure** — the console app only pumps messages for the hooks.
- **No dependencies** — the Win32 APIs are called directly through P/Invoke.

## How to use

### Remap a gesture

1. Open `Program.cs`.
2. Find the `GestureActions` dictionary.
3. Change the action value for the gesture you want to remap.
4. Save and run `dotnet run --project FlickIt.csproj`.

Available actions: `Minimize`, `ShowDesktop`, `VolumeUp`, `VolumeDown`, `CapsLock`, `Lock`.

### Tune the sensitivity

All thresholds live in `GestureEngine` and `Program.cs`:

| Setting | Default |
|---------|---------|
| Shake window | 1.2 s, >=3 horizontal direction changes, >120 px travel |
| Circle window | 2.5 s, >=12 points, near-full 360° loop, radius 25–400 px |
| Drag threshold | 12 px |
| Hover idle time | 4 s |
| Gesture debounce | 1.5 s |

### Stop the app

Press `Ctrl+C` in the console window. The hooks are unregistered automatically.

## Gesture map

```text
FlickIt
├── Mouse hook (WH_MOUSE_LL)
│   ├── MouseMove  -> Shake + stroke tracking
│   ├── MouseDown  -> start stroke
│   └── MouseUp    -> Circle | Drag
├── Keyboard hook (WH_KEYBOARD_LL)
│   └── Win + D    -> Win+D
├── Timer (500 ms)
│   └── Idle > 4 s -> Hover
└── Gesture event
    └── GestureActions -> Minimize | ShowDesktop | Volume | CapsLock | Lock
```

## Privacy and permissions

FlickIt is a local-only utility.

### Permissions used

- None. Low-level input hooks do not require administrator privileges.
- No `INTERNET` access, no stored credentials, no telemetry.

### Security & privacy features

- Input is observed but never logged to disk.
- Mouse events are forwarded unchanged to the system.
- Only the gesture map is configurable, and it lives in source code.
- All processing happens in the running process; nothing leaves the machine.

## Architecture

```mermaid
flowchart TD
    A[Mouse / Keyboard input] --> B[WH_MOUSE_LL / WH_KEYBOARD_LL]
    B --> C[MouseHookProc / KeyboardHookProc]
    C --> D[GestureEngine]
    D --> E{Gesture detected?}
    E -->|yes| F[Gesture event]
    F --> G[OnGestureDetected]
    G --> H[GestureActions lookup]
    H --> I[Minimize]
    H --> J[Show Desktop]
    H --> K[keybd_event: Volume / Caps Lock]
    H --> L[LockWorkStation]
    E -->|no| M[CallNextHookEx: normal input continues]
```

### Component responsibilities

| Component | Responsibility |
|-----------|----------------|
| `Program.Main` | Installs hooks, runs the message pump, and handles `Ctrl+C` cleanup |
| `MouseHookProc` | Routes raw mouse messages into the gesture engine |
| `KeyboardHookProc` | Detects the Win key followed by `D` |
| `GestureEngine` | Tracks move/click history and detects gestures |
| `OnGestureDetected` | Maps gesture names to actions and executes them |
| `GestureActions` | Single source of truth for gesture-to-action bindings |

## Project structure

```text
FlickIt/
├── .github/
│   ├── ISSUE_TEMPLATE/              # Bug report and feature request templates
│   └── PULL_REQUEST_TEMPLATE.md
├── CODE_OF_CONDUCT.md
├── CONTRIBUTING.md
├── LICENSE                          # Apache License 2.0
├── README.md
├── SECURITY.md
├── FlickIt.csproj                   # .NET 10 Windows console project
├── Program.cs                       # Hooks and action dispatch
├── GestureEngine.cs                 # Gesture detection logic
├── .gitignore
└── bin/                             # Build output (ignored)
    └── Debug/
        └── net10.0-windows/
```

## Dependencies

| Dependency | Purpose |
|------------|---------|
| .NET 10 SDK | Build and runtime |
| `user32.dll` | Low-level hooks, cursor position, window minimize, keyboard events, workstation lock |
| `kernel32.dll` | Module handle lookup |
| Shell COM (`Shell.Application`) | Show Desktop (`ToggleDesktop`) |

No NuGet packages are required.

## Troubleshooting

<details>
<summary><b>Build fails with a SourceLink hash error</b></summary>

The repository uses SHA-256 object format. `FlickIt.csproj` sets `EnableSourceControlManagerQueries=false` so SourceLink does not validate the 64-character commit hash.
</details>

<details>
<summary><b>"Failed to install the low-level mouse hook."</b></summary>

Low-level hooks require an active Windows desktop session. Run the app from a normal Windows user session, not inside a headless/service context. No administrator rights are needed.
</details>

<details>
<summary><b>"Unable to find an entry point named ..." at startup</b></summary>

Make sure you are building the latest source. Earlier versions declared `GetModuleHandle` in `user32.dll` and called a non-existent `ShowDesktop()` export; both are fixed.
</details>

<details>
<summary><b>Gestures feel too sensitive or too slow</b></summary>

Adjust the thresholds in `GestureEngine` (shake, circle, drag) and the hover timer in `Program.Main`. Restart the app after editing.
</details>

## Known limitations

- Windows only — the implementation depends on Win32 low-level hooks.
- No settings UI — gestures are configured in source code.
- Shake is horizontal only; vertical shaking is ignored.
- Circle must be drawn while a mouse button is held; it is detected on release.
- Hover is a simple 4 s idle timer, not a dwell gesture with visual feedback.

## Contributing

Contributions are welcome! Please read [CONTRIBUTING.md](CONTRIBUTING.md) and [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md) before opening issues or pull requests.

## Security

Report vulnerabilities privately as described in [SECURITY.md](SECURITY.md).

## License

FlickIt is released under the [Apache License 2.0](LICENSE).

## Developer

Developed By
<div align="center">

<table>
  <tr>
    <td align="center">
      <a href="https://github.com/iabhnv19">
        <img src="https://github.com/iabhnv19.png" width="80" height="80" alt="Abhinav's GitHub profile picture" />
        <br />
        <strong>Abhinav</strong>
        <br />
        @iabhnv19
      </a>
    </td>
  </tr>
</table>
</div>

<div align="center">

**Built with C#, .NET, and the Win32 API for a faster desktop workflow.**

</div>
