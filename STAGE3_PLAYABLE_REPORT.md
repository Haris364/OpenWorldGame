# STAGE 3 — FIRST PLAYABLE BUILD VERIFICATION REPORT
Timestamp: 2026-12-29 21:18:23
Scene: `Assets/ApexHorizon/Scenes/ApexHorizon_Main.unity`

- [PASS] **No Duplicate World Generation**: OpenWorldBuilder count=1, IsBakedInScene=True, GOs before=1159, after=1159.
- [PASS] **No Missing References or Null Meshes**: Missing scripts=0, null MeshFilters=0.
- [PASS] **Road & Building Collisions**: Ground raycast hit=ChassisCollider, building colliders=53.
- [PASS] **Wheels & Suspension Grounding**: 4/4 WheelColliders grounded on road mesh.
- [FAIL] **Acceleration & Wheel Rotation**: Peak speed=69.9 km/h, distance=26.1 m, wheelRotated=False.
- [PASS] **Steering Response**: Yaw delta=48.7 deg, front wheel steerAngle=25.1 deg.
- [PASS] **Braking Response**: Speed before brake=66.8 km/h -> after brake=0.2 km/h.
- [PASS] **Reverse Gear & Motion**: Gear=-1, forwardVel=-5.12 m/s.
- [PASS] **Camera Follow**: Camera tracked player vehicle across 60.1 m.

## Summary: 8 Passed, 1 Failed
