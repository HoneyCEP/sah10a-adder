# Changelog

## 0.0.24 (pre-release)

- **Fixed: lights far too bright at night.** The two red beacons lit up half of the hull; now only the beacons themselves flash. The landing light that looks down no longer burns a white spot into the ground, and the front one is weaker too. All are now about as bright as on the game's Chicane
- **Fixed: wing tip missiles standing upright with a gap to the wing.** This happened when `AdderRules.dll` was missing or did not load. The tip stations are now turned in the aircraft itself. The dll is still needed for everything else
- **Fixed: no cockpit in the helicopter's shadow** on the ground while you look out of the cockpit

## 0.0.22 (pre-release)

- **Fixed: the nose kept climbing after a hard pull** at speed (about 240 km/h and up) with high throttle. The flight computer ran out of forward stick; the rotor can now tilt further, so it stops the nose in time
- `AdderRules.dll` now carries its name, author, version and a link to its source code. Windows Defender warned some players about the mod; files without these details look more suspicious to it. This may help, but is no guarantee

## 0.0.20 (pre-release)

- Fixed tail rotor anti-torque and yaw control for the anticlockwise main rotor (flipped tail thrust vector to match game yaw/FBW convention, reversed automatic anti-torque trim sign, and added a safety guard in `AdderRules.dll` 0.0.14).

## 0.0.19 (pre-release)

First public version.
