# Changelog

## 0.2.0

- Target Unity 6000.6.3f1 and require Object Pooling 0.3.0.
- Require God 0.22.0 as the Unity 6000.6.3f1-compatible shared brick.

## 0.1.1

- Invalidate returned and disposed playback generations; reject stale cleanup callbacks.
- Require Git-distributed Pooling 0.2.1 and God 0.20.0; validate against FMOD Unity 2.03.14.

## 0.1.0 — unreleased

- Add lease-owned FMOD playback/pause/completion and owned stop/release cleanup as a separate optional package.
- Compile against FMOD Unity 2.02.35 and pass two invalid/unconfigured/stale failure-boundary Editor tests.
- Successful event-bank playback and player/stripping validation remain blocked on compatible banks. No remote publication or live installation is included.
