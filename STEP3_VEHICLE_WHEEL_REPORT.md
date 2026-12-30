# STEP 3 — 3-VEHICLE WHEEL & PHYSICS VERIFICATION REPORT
Timestamp: 2026-12-30 14:35:43
Unity Version: 6000.7.1f1

## Vehicle: `khronos_concept`
- [PASS] **Exactly 4 Real Imported Wheels (0 Duplicates)**: Fallback primitive wheels=0, real imported wheel spin pivots=4/4, WheelCollider radii=(0.52, 0.49 m).
- [PASS] **Khronos Brake Calipers Separated on Hubs (Non-Spinning)**: Front calipers parented to WheelHub_FL/FR=True.
- [PASS] **Grounded Stance & Suspension Movement**: 4/4 wheels grounded, FL hub Y settled 0.792 -> 0.663 m.
- [PASS] **Forward Acceleration & RPM Wheel Rotation**: Speed=49.5 km/h, FL RPM=463, SpinAngle=337.6 deg.
- [PASS] **Front Wheel Visual Steering & Turn**: Vehicle yaw delta=50.4 deg, WheelHub_FL visual yaw=27.1 deg.
- [PASS] **Braking & Handbrake**: Speed 48.1 -> 0.1 km/h.
- [PASS] **Reverse Gear & Reverse Wheel Rotation**: Gear=-1, forwardVel=-6.59 m/s, RL RPM=-5205.

## Vehicle: `kenney_sedan_sports`
- [PASS] **Exactly 4 Real Imported Wheels (0 Duplicates)**: Fallback primitive wheels=0, real imported wheel spin pivots=4/4, WheelCollider radii=(0.51, 0.51 m).
- [PASS] **Grounded Stance & Suspension Movement**: 4/4 wheels grounded, FL hub Y settled 0.762 -> 0.651 m.
- [PASS] **Forward Acceleration & RPM Wheel Rotation**: Speed=37.1 km/h, FL RPM=343, SpinAngle=301.3 deg.
- [PASS] **Front Wheel Visual Steering & Turn**: Vehicle yaw delta=47.6 deg, WheelHub_FL visual yaw=27.6 deg.
- [PASS] **Braking & Handbrake**: Speed 42.9 -> 0.0 km/h.
- [PASS] **Reverse Gear & Reverse Wheel Rotation**: Gear=-1, forwardVel=-1.77 m/s, RL RPM=-81.

## Vehicle: `kenney_suv`
- [PASS] **Exactly 4 Real Imported Wheels (0 Duplicates)**: Fallback primitive wheels=0, real imported wheel spin pivots=4/4, WheelCollider radii=(0.48, 0.48 m).
- [PASS] **Kenney SUV Tailgate Spare Tire Preserved**: wheel-back active=True.
- [PASS] **Grounded Stance & Suspension Movement**: 4/4 wheels grounded, FL hub Y settled 0.733 -> 0.623 m.
- [PASS] **Forward Acceleration & RPM Wheel Rotation**: Speed=31.2 km/h, FL RPM=307, SpinAngle=190.0 deg.
- [PASS] **Front Wheel Visual Steering & Turn**: Vehicle yaw delta=62.9 deg, WheelHub_FL visual yaw=28.7 deg.
- [PASS] **Braking & Handbrake**: Speed 31.9 -> 0.1 km/h.
- [FAIL] **Reverse Gear & Reverse Wheel Rotation**: Gear=-1, forwardVel=-0.01 m/s, RL RPM=-29.

## Summary: 19 Passed, 1 Failed
