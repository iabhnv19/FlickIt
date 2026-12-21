# Contributing to FlickIt

Thanks for helping improve FlickIt.

## Prerequisites

- Windows 10 or Windows 11
- .NET 10 SDK
- Git

## Local setup

```bash
git clone https://github.com/iabhnv19/FlickIt.git
cd FlickIt
dotnet build FlickIt.csproj
dotnet run --project FlickIt.csproj
```

## Making changes

1. Create a branch from `main`.
2. Keep changes focused — one gesture, one action, or one bug fix per pull request.
3. If you add a gesture:
   - Implement detection in `GestureEngine`.
   - Fire a named gesture via `Fire("YourGesture")`.
   - Register an action in `GestureActions`.
   - Document the gesture in `README.md`.
4. If you add an action:
   - Implement it in `OnGestureDetected`.
   - Update the gesture table and the available-actions list in `README.md`.

## Before opening a pull request

- `dotnet build FlickIt.csproj` succeeds with no warnings or errors.
- You manually tested the affected gesture/action on Windows.
- No debug logging or unrelated files are included.
- README is updated if behavior or defaults changed.

## Commit messages

Use short, imperative messages, for example:

```text
Add swipe-left gesture
Fix hover re-firing during long idle
Update gesture tuning defaults
```

## Reporting bugs and requesting features

Use the issue templates in `.github/ISSUE_TEMPLATE`. Include your Windows version, .NET version, the gesture used, and the expected vs actual behavior.

By contributing, you agree that your contributions are licensed under the [Apache License 2.0](LICENSE).
