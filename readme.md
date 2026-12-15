# Player Details Logger (VRChat UdonSharp)

A lightweight World Space UI logger for VRChat worlds built with **UdonSharp** and **TextMeshPro**. It tracks active players in the instance, displays each player's session elapsed time alongside their **current local time** (via `PlayerData` UTC offset sync), logs join/leave events using your local clock, and includes a Unity Editor prefab builder with scrollable sections.

## Features

- **Active Player List:** Displays elapsed session duration (`MM:SS`), each player's live local clock (`HH:MM AM/PM`), display name, `[master]` tag, and `(you)` tag for the local player.
- **Live Local Timezone Sync:** Clients publish their local UTC offset in minutes via `PlayerData` so every user's clock updates in real time relative to UTC.
- **Local-Clock Join / Leave Log:** Records player join (`+`) and leave (`-`) events stamped with your own local time (`DateTime.Now`).
- **Scrollable UI Sections:** Both the player list and join/leave log use `ScrollRect` viewports with dynamic content height sizing and auto-scroll on new log entries.
- **Editor Prefab Builder:** Includes `PlayerDetailsPrefabBuilder` (`Tools > VRChat > Build Player Details Prefab`) with `UdonSharpEditorUtility.CopyProxyToUdon` serialization so references stay intact across Play mode and prefab saves.

## Scripts

- `PlayerDetailsLogger.cs` — Runtime UdonSharp behaviour (`[UdonBehaviourSyncMode(BehaviourSyncMode.None)]`).
- `Editor/PlayerDetailsPrefabBuilder.cs` — Unity Editor menu script that generates `Assets/Prefabs/PlayerDetailsPanel.prefab`.

## Setup

1. Place `PlayerDetailsLogger.cs` in your runtime scripts folder and `PlayerDetailsPrefabBuilder.cs` inside an `Editor` folder.
2. Wait for Unity / UdonSharp compilation to finish with zero console errors.
3. In the Unity top menu, click **Tools > VRChat > Build Player Details Prefab**.
4. Drag `Assets/Prefabs/PlayerDetailsPanel.prefab` into your scene and position/scale it as needed.
5. *(Optional)* Enable **Persistence** on your VRChat World Descriptor if you want remote players' UTC offsets to sync via `PlayerData`.

## Inspector Settings

| Field | Description | Default |
| --- | --- | --- |
| `Details Text` / `Details Content Rect` / `Details Scroll Rect` | UI references for the active player list | Wired by builder |
| `Event Log Text` / `Event Log Content Rect` / `Event Log Scroll Rect` | UI references for the join/leave event log | Wired by builder |
| `Refresh Interval` | Seconds between UI and timezone refreshes | `1.0` |
| `Max Event Lines` | Maximum number of buffered join/leave lines | `30` |
| `Line Height` / `Log Line Height` | Per-line height used to resize scroll content | `32` / `24` |

## Notes

- VRChat Udon does not expose external real-world system clocks for other clients directly, so remote local times rely on `PlayerData` offset sharing and `DateTime.UtcNow`.
- If you modify UI references manually in the scene, save the scene (`Ctrl+S`) and copy proxy changes to Udon if editing via custom editor scripts.

## License

MIT License

Copyright (c) 2026 kershvrc

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.