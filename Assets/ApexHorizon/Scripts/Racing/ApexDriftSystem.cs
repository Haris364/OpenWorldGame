// Combines Infinity Horizon Racing DriftDetector (MIT, v10042998-ops)
// and raceGPS DriftScoreSystem.cpp (Apache 2.0, Copyright 2026 Lumen Helix Solutions).
using System.Collections.Generic;
using UnityEngine;
using ApexHorizon.Core;
using ApexHorizon.Vehicles;

namespace ApexHorizon.Racing
{
    public struct DriftSessionRecord
    {
        public float PeakAngle;
        public float AverageSpeedKmh;
        public float Score;
    }

    public class ApexDriftSystem : MonoBehaviour
    {
        [Header("Drift Thresholds (raceGPS + Infinity Horizon)")]
        public float AngleThresholdDeg = 14f;
        public float SpeedThresholdKmh = 28f;
        public float BaseMultiplier = 1.0f;
        public float ComboGraceSeconds = 1.8f;

        public ApexVehicleController Vehicle { get; set; }
        public bool IsDrifting { get; private set; }
        public float CurrentDriftScore { get; private set; }
        public float CurrentMultiplier { get; private set; } = 1f;
        public float TotalSessionDriftScore { get; private set; }
        public List<DriftSessionRecord> History { get; } = new List<DriftSessionRecord>();

        private float _peakAngle;
        private float _speedSum;
        private int _samples;
        private float _graceTimer;

        private void Update()
        {
            if (Vehicle == null) return;

            float angle = Mathf.Abs(Vehicle.SideslipAngleDeg);
            float speedKmh = Vehicle.SpeedKmh;
            bool qualifying = speedKmh >= SpeedThresholdKmh && (angle >= AngleThresholdDeg || (Vehicle.IsHandbraking && angle >= 8f));

            if (qualifying)
            {
                if (!IsDrifting)
                {
                    IsDrifting = true;
                    CurrentDriftScore = 0f;
                    _peakAngle = 0f;
                    _speedSum = 0f;
                    _samples = 0;
                }

                _graceTimer = ComboGraceSeconds;
                _peakAngle = Mathf.Max(_peakAngle, angle);
                _speedSum += speedKmh;
                _samples++;

                CurrentMultiplier = CalculateMultiplier(angle, speedKmh);
                float pts = (angle * 0.45f + speedKmh * 0.12f) * CurrentMultiplier * Time.deltaTime * 12f;
                CurrentDriftScore += pts;
                ApexEvents.RaiseDriftUpdated(CurrentDriftScore, CurrentMultiplier);
            }
            else if (IsDrifting)
            {
                _graceTimer -= Time.deltaTime;
                if (_graceTimer <= 0f)
                {
                    BankCurrentDrift();
                }
            }
        }

        // Ported from raceGPS DriftScoreSystem.cpp (Apache 2.0)
        private float CalculateMultiplier(float angleDeg, float speedKmh)
        {
            float angleBonus = Mathf.Clamp((angleDeg - AngleThresholdDeg) / 30f, 0f, 3f);
            float speedBonus = Mathf.Clamp((speedKmh - SpeedThresholdKmh) / 50f, 0f, 2f);
            return BaseMultiplier + angleBonus + speedBonus;
        }

        private void BankCurrentDrift()
        {
            IsDrifting = false;
            if (CurrentDriftScore >= 100f)
            {
                TotalSessionDriftScore += CurrentDriftScore;
                History.Add(new DriftSessionRecord
                {
                    PeakAngle = _peakAngle,
                    AverageSpeedKmh = _samples > 0 ? _speedSum / _samples : 0f,
                    Score = CurrentDriftScore
                });
                int credits = Mathf.RoundToInt(CurrentDriftScore * 0.25f);
                ApexEvents.RaiseDriftBanked(CurrentDriftScore, credits);
            }
            CurrentDriftScore = 0f;
            CurrentMultiplier = 1f;
        }

        public void ResetSessionScore()
        {
            TotalSessionDriftScore = 0f;
            CurrentDriftScore = 0f;
            CurrentMultiplier = 1f;
            IsDrifting = false;
        }
    }
}
