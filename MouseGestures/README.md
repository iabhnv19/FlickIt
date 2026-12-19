# MouseGestures

A Windows (net8.0-windows) console app that watches raw mouse input via a
low-level mouse hook and fires *gestures* mapped to actions.

## Build & run (on Windows)

```
dotnet run --project MouseGestures
```

The app installs two low-level hooks (mouse + keyboard) and keeps running.
Press `Ctrl+C` to stop.

## Gestures

| Gesture      | Trigger                                                        | Default action |
|--------------|----------------------------------------------------------------|----------------|
| `Shake`      | Mouse moves quickly back and forth (oscillation) within ~1.5s | Minimize       |
| `DoubleClick`| Two clicks of the same button within 500ms, within ~30px      | Show Desktop   |
| `TripleClick`| Three clicks of the same button within 500ms total           | Minimize       |
| `Drag`       | Press a button, then move more than 12px before release       | Volume Up      |
| `Hover`      | Mouse idle (no input) for 4s                                 | Lock           |
| `Win+D`      | Hold Win, then press D                                        | Minimize       |

Other actions available in the code (change the `GestureActions` table to
wire them to gestures): `Minimize`, `ShowDesktop`, `VolumeUp`, `VolumeDown`,
`CapsLock`, `Lock`.

Tuning knobs (in `Program.cs` / `GestureEngine`):
- double-click window: 500 ms / 30 px
- drag threshold: 12 px
- shake window: last 1.5 s, at least 5 moves, >60 px total travel, and
  direction changes along an axis

## How it works

- `SetWindowsHookEx(WH_MOUSE_LL, ...)` receives raw mouse messages; cursor
  position is read with `GetCursorPos`.
- `SetWindowsHookEx(WH_KEYBOARD_LL, ...)` watches for the Win key, then D.
- Actions are performed with `ShowWindow`, `ShowDesktop`, `keybd_event` and
  `LockWorkStation`.

## Notes

- Must run on Windows (Win32 APIs).
- Low-level hooks do not require admin.
- The gestures above are the defaults; edit the `GestureActions` dictionary
  (or add your own detection logic in `GestureEngine`) to remap them.
