# Sunpatch

**See where sunlight from your real window will fall in your room, at any hour and on any day of the year.**

Sunpatch is a mixed reality app for PICO headsets, built in Unity with the PICO Unity Integration SDK.
Through passthrough you touch a controller to your window to place it, tell Sunpatch which way the
window faces, and then scrub through the day. The patch of direct sunlight slides across your real
floor, the sun's path hangs outside the window with the hours marked, and a sun-hours map shows
which spots of floor get the most direct light on that day.

It is made for deciding where a plant should go, where a desk will get glare on the screen, where a
sofa will fade, or simply what a room will feel like in winter before you move in.

## What it does

- **Place your window:** hold the right controller against the glass and pull the trigger. Resize the
  frame to match the real window with the right stick.
- **Set the compass:** turn the left stick until the window's facing (N, NE, E, ...) is right. A red
  north arrow on the floor shows the result. Press Y to switch city (latitude, longitude and time zone).
- **Sun position:** computed from NOAA's solar position equations for the chosen city, date and clock time.
- **Sunlit patch:** each window corner is projected along the sunbeam onto the floor, giving the exact
  patch of direct sun, drawn with its light beams. The panel shows its area.
- **Sun path:** the sun's arc for the chosen day is drawn outside the window, with hour labels.
- **Play the day:** press A and the day runs at one hour per second, with a soft haptic tick on each hour.
- **Sun-hours map:** press grip for a floor map, in 10 cm cells, of how many hours of direct sun each
  spot gets that day (blue = little, yellow, red = most).
- **Pin a spot:** point at the floor and pull the trigger to pin a spot, for example where a plant
  stands. The panel shows its hours of sun today and a bar for every month of the year.

## Controls

| Action | PICO controllers | Unity Editor (no headset) |
|---|---|---|
| Switch set-up / explore mode | B | E |
| Set-up: place the window | touch the glass, right trigger | left mouse button (2 m along the mouse ray) |
| Set-up: window width and height | right stick | arrow keys |
| Set-up: window facing (compass) | left stick left/right | J and L |
| Set-up: move the window up or down | left stick up/down | I and K |
| Explore: time of day | right stick left/right | left and right arrows |
| Explore: date | right stick up/down | up and down arrows |
| Explore: play the day | A | Space |
| Explore: sun-hours map on or off | right grip | G |
| Explore: pin a spot on the floor | point at the floor, right trigger | point with mouse, left button |
| Next city | Y | C |
| Jump to now | X | H |
| Look around | headset | hold right mouse button and move |

## Build and run

Requirements: Unity 2022.3 LTS with Android Build Support (OpenJDK, Android SDK and NDK).

1. Open this folder in Unity Hub (Add project from disk). Unity downloads the packages in
   `Packages/manifest.json`, including the PICO Unity Integration SDK 3.4.0 from PICO's GitHub.
   If Unity asks to enable the new Input System backends, choose Yes.
2. Menu **Sunpatch > 1. Configure Android player settings for PICO** (Android, IL2CPP, ARM64, API 29+).
3. **Edit > Project Settings > XR Plug-in Management > Android tab**: tick **PICO**.
4. Menu **Sunpatch > 2. Create the Sunpatch scene**.
5. **File > Build Settings > Build** to make `Sunpatch.apk`.
6. Install on a PICO headset or the PICO emulator, for example `adb install -r Sunpatch.apk`.

Press Play in the Editor to try it with mouse and keyboard. The app also starts by itself in any scene,
through `SunpatchBootstrap`.

## Project layout

```
Assets/Sunpatch/Scripts
  SunpatchApp.cs        main app: modes, input, window, sun path, floor patch, sun-hours map, panel
  SolarPosition.cs      NOAA solar position (elevation and compass bearing), cities
  SunlightModel.cs      window geometry, floor patch projection, lit test, sun-hours grid
  SunpatchXrRig.cs      head and controller tracking, Editor fallback controls
  SunpatchPlatform.cs   PICO SDK calls: passthrough (PXR_Manager) and haptics (PXR_Input)
  SunpatchMaterials.cs  shared unlit materials, labels and lines
  SunpatchBootstrap.cs  starts the app in any scene
Assets/Sunpatch/Editor
  SunpatchSetup.cs      menu items for Android settings and the scene
```

## Limits and next steps

- Only the window and its wall block the sun; furniture, balconies, trees and buildings outside do not.
- The floor is assumed flat and open; light that would hit a far wall is still drawn on the floor.
- Times use each city's standard time, without daylight saving.
- Next: PICO scene understanding to find the window and walls automatically, and the device location
  instead of a city list.

## License

MIT, see LICENSE.
