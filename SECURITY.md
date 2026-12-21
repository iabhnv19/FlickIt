# Security Policy

## Supported versions

| Version | Supported |
|---------|-----------|
| `main` (latest) | Yes |

FlickIt is a source project; use the latest commit on `main`.

## Reporting a vulnerability

Please report security issues privately to `abhinav19007@gmail.com` or through GitHub's private vulnerability reporting for this repository. Include:

- A description of the issue
- Steps to reproduce
- Windows and .NET versions
- The affected gesture or action, if applicable

You should receive an acknowledgement within 72 hours. We will work with you on a fix and coordinate disclosure.

## Scope

FlickIt reads low-level mouse and keyboard input to detect gestures and fires local desktop actions. It does not open network connections, collect telemetry, or inject mouse clicks.

Security-relevant areas include:

- Unintended input injection
- Privilege escalation or administrator bypass
- Crashes or unstable hook behavior caused by malformed input
- Unsafe remote or third-party code execution paths

## Out of scope

- Behavior of third-party applications that receive the same input events
- Windows-level accessibility or focus behavior unrelated to FlickIt
- Issues requiring physical access to an unlocked machine
