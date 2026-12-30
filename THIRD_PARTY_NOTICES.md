# THIRD-PARTY NOTICES — APEX HORIZON

This document lists all third-party source code, algorithms, 3D models, textures, and packages incorporated into **Apex Horizon**, along with their original authors, licenses, and required attributions.

---

## 1. Source Code & Algorithms

### Infinity Horizon Racing (MIT License)
- **Source Repository**: https://github.com/v10042998-ops/infinity-horizon-racing
- **Author**: v10042998-ops
- **License**: MIT License
- **Usage**: Base Unity C# architecture and system foundations (vehicle controller base, race manager, drift detection, weather system, traffic object pooling, vehicle upgrades, save system, graphics settings) — substantially refactored, upgraded for Unity 6 URP & Input System, and integrated into `Assets/ApexHorizon/Scripts/`.

```text
MIT License

Copyright (c) 2026 v10042998-ops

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
```

### raceGPS (Apache License 2.0)
- **Source Repository**: https://github.com/lumenhelixlab/raceGPS
- **Author**: Lumen Helix Solutions
- **License**: Apache License, Version 2.0 (https://www.apache.org/licenses/LICENSE-2.0)
- **Usage**: C++ algorithms ported to Unity 6 C# — specifically drift scoring multiplier & session tracking (`DriftScoreSystem.cpp` -> `DriftSystem.cs`) and solar elevation / HSV sky-color / moon-floor lighting curves (`DayNightCycle.cpp` -> `DynamicWeatherAndTimeSystem.cs`).
- **Original Notice**:
  > raceGPS: Real World Driving
  > Copyright 2026 Lumen Helix Solutions

---

## 2. 3D Models, Textures & Assets

### Khronos Car Concept (CC BY 4.0)
- **Copyright**: Copyright 2024, Darmstadt Graphics Group GmbH. Model and textures by Eric Chadwick.
- **License**: Creative Commons Attribution 4.0 International (CC BY 4.0)
- **Source**: https://github.com/KhronosGroup/glTF-Sample-Assets/tree/main/Models/CarConcept (obtained via `Tritone1/3ddriving`)
- **Preserved License File**: `Assets/ThirdParty/Khronos/CarConcept/LICENSE.md`
- **Trademark Compliance**: Trademark-bearing license-plate nodes (`Khronos` / `3D Commerce` logos) are disabled at import/runtime; those trademarks remain property of their respective owners and are excluded from the CC BY 4.0 license.

### Kenney Car Kit 3.1 (CC0 1.0 Universal)
- **Author**: Kenney (`https://kenney.nl/assets/car-kit`)
- **License**: CC0 1.0 Universal (Public Domain Dedication)
- **Preserved License File**: `Assets/ThirdParty/Kenney/CarKit/License.txt`
- **Usage**: 15+ vehicle FBX models (sedans, sports cars, SUVs, race cars, police, taxi, ambulance, firetruck, garbage truck, vans, trucks), wheels, and debris props.

### Kenney City Kit Roads (CC0 1.0 Universal)
- **Author**: Kenney (`https://kenney.nl/assets/city-kit-roads`)
- **License**: CC0 1.0 Universal (Public Domain Dedication)
- **Preserved License File**: `Assets/ThirdParty/Kenney/CityKitRoads/License.txt`
- **Usage**: Modular road tiles, intersections, curves, bridges, streetlights, barriers, and roadside utility props.

### Quaternius Downtown City MegaKit Standard (CC0 1.0 Universal)
- **Author**: Quaternius (`@Quaternius`, `https://quaternius.com/packs/downtowncitymegakit.html`)
- **License**: CC0 1.0 Universal (Public Domain Dedication)
- **Preserved License File**: `Assets/ThirdParty/Quaternius/DowntownCityMegaKit/License_Standard.txt`
- **Usage**: Modular downtown city buildings, sidewalks, road decals, urban props, and PBR textures (BaseColor, Normal, ORM).

### 3DAssetsDev Petrol Station and Forecourt Shop (CC0 1.0 Universal)
- **Author**: 3D Assets (`https://3dassets.dev/packs/petrol-station-and-forecourt-shop`)
- **License**: CC0 1.0 Universal (Public Domain Dedication)
- **Preserved License File**: `Assets/ThirdParty/3DAssetsDev/PetrolStation/LICENSE.txt`
- **Usage**: Modular GLB fuel pumps, pump islands, canopy sections, and canopy columns for interactive petrol stations.

---

## 3. Unity Packages

### Unity glTFast 6.14.1
- **Copyright**: Unity Technologies and contributors
- **License**: Apache License 2.0 / Unity Companion License (preserved in `Packages/com.unity.cloud.gltfast/`)
- **Usage**: Runtime and Editor `.glb`/`.gltf` loading for `CarConcept.glb` and `PetrolStation/*.glb`.

---

## 4. Repositories Audited but Excluded from Direct Copying (License Compliance)

The following source repositories were thoroughly inspected during Stage 1–2. Because they lack an explicit open-source root license (All Rights Reserved by default) and/or contain commercial Unity Asset Store packs, **no source files or binary assets were copied from them**. Instead, their gameplay concepts and architectural ideas were reimplemented cleanly from scratch in C# for Unity 6:

1. `BarkinU/Mobile-Racing-Mission-Openworld-Game` — No root license; contains Asset Store packs. (Role-playing job concepts—Taxi, Delivery, Police, Ambulance—reimplemented independently.)
2. `Tritone1/3ddriving` (C# scripts only) — No root license on C# scripts (only verified third-party CC0/CC-BY asset packs and glTFast were extracted).
3. `lukashornych/cruiser-game` — No root license (Java/CSV). (Deep engine upgrade & petrol station/garage loop reimplemented independently.)
4. `amandeepjoka/Cop-Chase` — No root license (Unity 5 JS/CS). (Police pursuit, heat levels, evasion & raycast avoidance reimplemented independently.)
5. `Tolga-dev/CarDriver` — No root license; contains commercial Asset Store packs. (Multi-biome highway/mountain map concepts reimplemented independently.)
6. `Fa1nt/WorldRacer` — No root license; contains commercial Asset Store pack. (Anti-roll bar physics & city generator concepts reimplemented independently.)
7. `prashunbaral/Operation-Gearhead` — No root LICENSE file (2.9 GB repo with unverified third-party textures). (Mission board & radio/audio concepts reimplemented independently.)
8. `sahilkoditkar/game-turbo-tour` — No root license (Three.js; only Three.js vendor MIT). (Multi-district island layout, 16-event racing career & garage showroom concepts reimplemented independently.)
