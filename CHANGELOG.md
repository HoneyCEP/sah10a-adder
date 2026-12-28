# Changelog

## 0.0.22 (pre-release)

- **Fixed: the nose kept climbing after a hard pull** at speed (about 240 km/h and up) with high throttle. The flight computer ran out of forward stick; the rotor can now tilt further, so it stops the nose in time
- `AdderRules.dll` now carries its name, author, version and a link to its source code. Windows Defender warned some players about the mod; files without these details look more suspicious to it. This may help, but is no guarantee

## 0.0.20 (pre-release)

- Fixed tail rotor anti-torque and yaw control for the anticlockwise main rotor (flipped tail thrust vector to match game yaw/FBW convention, reversed automatic anti-torque trim sign, and added a safety guard in `AdderRules.dll` 0.0.14).

## 0.0.19 (pre-release)

First public version.
