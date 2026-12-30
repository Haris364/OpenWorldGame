# OpenWorldGame — Apex Horizon: Car Empire

A realistic open-world automotive, racing, and car-empire simulator built with **Unity 6 (`6000.7.1f1`)** and **Universal Render Pipeline (URP `17.7.0`)** for Windows PC (C#).

## Key Features
- **Playable Human Character (On-Foot Start)**: Starts on foot at Apex Motors Dealership Plaza with walking (`WASD`), running (`Shift`), 3rd-person & 1st-person cameras (`V`), gravity/grounding, procedural footsteps, and smooth vehicle entry/exit (`E`).
- **Realistic Vehicles & Real Imported Wheels**: 16 licensed vehicles (Khronos Concept + Kenney Car Kit) with zero duplicate wheel geometry, non-spinning brake calipers, RPM-synced wheel rotation, front steering, suspension travel, ABS, TCS, handbrake, drifting, and exhaust smoke.
- **Full 3D Functional Cockpit & 5 Driving Cameras (`C`)**: Rotating 3-spoke steering wheel, analog RPM & speed needles, live 3D digital LCD cluster (`km/h`, Gear, Fuel %), headlight-reactive dashboard glow, real-time Rear-View + Left/Right Wing Mirrors (`RenderTexture`), plus `Chase`, `CloseChase`, `Hood`, `Cockpit`, and `Orbit` camera views.
- **Connected Multi-District Open World**: Baked `ApexHorizon_Main.unity` + additive district scenes (`District_Downtown`, `District_Circuit`, `District_Mountain`) featuring Unity Terrain, 430 PBR wet-asphalt road renderers, Quaternius downtown buildings, Dealership Plaza, Garage, Petrol Stations, and 116 multi-branch LOD trees.
- **Living World AI**: 16 road-following AI traffic vehicles with smooth braking, corner speed control, lane changes, 3-ray collision avoidance, stuck recovery, and live spinning/steering wheels; 18 articulated sidewalk pedestrians with crosswalk vehicle detection; competitive racing AI opponents; and police pursuit heat levels.
- **Car Empire & 10 Racing Modes**: Dealership buying/selling, customer car orders, Garage with 5-tier performance upgrades + paint/spoiler/rim customization, repair/refuel, dynamic weather & day/night cycle with procedural cumulus clouds, 10 race modes, missions, minimap/world map fast travel, and JSON save/load persistence.
- **Custom URP 17.7 Shaders & Post-Processing**: Clearcoat metallic flake car paint, wet asphalt with puddle ripples, architectural POM, foliage SSS, volumetric fog & god rays (`RecordRenderGraph`), planar reflections, volumetric smoke, heat haze, and per-object motion blur.

## Controls
| Mode | Controls |
| :--- | :--- |
| **On Foot** | `WASD` Walk • `Shift` Run • `Right-Click` Look • `V` 1st/3rd-Person Camera • `E` Enter Nearby Car • `F` Interact |
| **Driving** | `WASD` Drive/Steer/Reverse • `Space` Handbrake • `Shift` Nitro • `C` Cycle 5 Cameras • `E` Exit Car • `L` Headlights • `R` Reset Upright |
| **Global** | `M` World Map • `G` Garage • `B` Dealership • `Esc` Pause / Settings |

## Opening in Unity
1. Open the repository folder in **Unity 6 (`6000.7.1f1`)** via Unity Hub.
2. Open `Assets/ApexHorizon/Scenes/ApexHorizon_Main.unity`.
3. Press **Play**.

## Third-Party Licensing & Provenance
See [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) and [ASSET_PROVENANCE_REGISTER.md](ASSET_PROVENANCE_REGISTER.md) for complete attribution and license records (MIT, Apache 2.0, CC BY 4.0, CC0 1.0).
