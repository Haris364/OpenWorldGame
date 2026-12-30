using System;
using UnityEngine;
using ApexHorizon.Core;
using ApexHorizon.Vehicles;
using ApexHorizon.Racing;
using ApexHorizon.Empire;
using ApexHorizon.Environment;

namespace ApexHorizon.UI
{
    /// <summary>
    /// Complete unified runtime UI for Apex Horizon:
    /// Main Menu, Driving HUD + Minimap, World Map, Dealership & Car Orders, Garage & Customization,
    /// 10-Mode Racing Menu & Leaderboards, Missions & Business, Profile, Race Results, Pause & Settings.
    /// Zero external prefab dependencies — guaranteed functional at any resolution.
    /// </summary>
    public class ApexHUDAndMenuSystem : MonoBehaviour
    {
        private ApexGameManager _gm;
        private string _activeModal = ""; // "", "Racing", "Missions", "Profile", "Settings"
        private string _toastText = "";
        private float _toastTimer;
        private Vector2 _scrollPos;
        private DifficultyLevel _selectedDifficulty = DifficultyLevel.Normal;
        private Texture2D _darkBg;
        private Texture2D _accentBg;
        private Texture2D _barBg;
        private Texture2D _barFill;
        private Texture2D _redFill;
        private Texture2D _greenFill;
        private Texture2D _amberFill;

        private GUIStyle _titleStyle;
        private GUIStyle _headerStyle;
        private GUIStyle _labelStyle;
        private GUIStyle _bigSpeedStyle;
        private GUIStyle _buttonStyle;
        private GUIStyle _boxStyle;
        private bool _stylesInit;

        public void Initialize(ApexGameManager gm)
        {
            _gm = gm;
            ApexEvents.OnNotification += ShowToast;
            _darkBg = MakeTex(new Color(0.06f, 0.08f, 0.12f, 0.88f));
            _accentBg = MakeTex(new Color(0.10f, 0.44f, 0.86f, 0.92f));
            _barBg = MakeTex(new Color(0.16f, 0.18f, 0.22f, 0.9f));
            _barFill = MakeTex(new Color(0.14f, 0.72f, 0.98f, 1f));
            _redFill = MakeTex(new Color(0.92f, 0.20f, 0.20f, 1f));
            _greenFill = MakeTex(new Color(0.18f, 0.85f, 0.42f, 1f));
            _amberFill = MakeTex(new Color(0.98f, 0.74f, 0.14f, 1f));
        }

        private void OnDestroy()
        {
            ApexEvents.OnNotification -= ShowToast;
        }

        public void OpenRacingModal()
        {
            _activeModal = "Racing";
            _gm.SetGameState(GameState.Paused);
        }

        private void ShowToast(string msg)
        {
            _toastText = msg;
            _toastTimer = 4.0f;
        }

        private void Update()
        {
            if (_toastTimer > 0f) _toastTimer -= Time.unscaledDeltaTime;
        }

        private void EnsureStyles()
        {
            if (_stylesInit) return;
            _stylesInit = true;
            _titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _titleStyle.normal.textColor = Color.white;
            _headerStyle = new GUIStyle(GUI.skin.label) { fontSize = 19, fontStyle = FontStyle.Bold };
            _headerStyle.normal.textColor = new Color(0.45f, 0.84f, 1f);
            _labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 14 };
            _labelStyle.normal.textColor = new Color(0.92f, 0.94f, 0.98f);
            _bigSpeedStyle = new GUIStyle(GUI.skin.label) { fontSize = 42, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight };
            _bigSpeedStyle.normal.textColor = Color.white;
            _buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 14, fontStyle = FontStyle.Bold };
            _boxStyle = new GUIStyle(GUI.skin.box);
            _boxStyle.normal.background = _darkBg;
        }

        private void OnGUI()
        {
            if (_gm == null) return;
            EnsureStyles();

            switch (_gm.CurrentState)
            {
                case GameState.MainMenu:
                    DrawMainMenu();
                    break;
                case GameState.FreeRoam:
                case GameState.Racing:
                case GameState.Mission:
                    DrawDrivingHUD();
                    break;
                case GameState.Garage:
                    DrawGarageScreen();
                    break;
                case GameState.Dealership:
                    DrawDealershipScreen();
                    break;
                case GameState.WorldMap:
                    DrawWorldMapScreen();
                    break;
                case GameState.RaceResults:
                    DrawRaceResultsScreen();
                    break;
                case GameState.Paused:
                    if (_activeModal == "Racing") DrawRacingModal();
                    else if (_activeModal == "Missions") DrawMissionsModal();
                    else if (_activeModal == "Profile") DrawProfileModal();
                    else if (_activeModal == "Settings") DrawSettingsModal();
                    else DrawPauseMenu();
                    break;
            }

            // Toast Banner
            if (_toastTimer > 0f && !string.IsNullOrEmpty(_toastText))
            {
                Rect r = new Rect(Screen.width * 0.5f - 240f, 18f, 480f, 38f);
                GUI.Box(r, "", _boxStyle);
                var centered = new GUIStyle(_labelStyle) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                GUI.Label(r, _toastText, centered);
            }
        }

        private void DrawMainMenu()
        {
            if (_activeModal == "Settings")
            {
                DrawSettingsModal();
                return;
            }

            Rect panel = new Rect(Screen.width * 0.5f - 220f, Screen.height * 0.5f - 210f, 440f, 420f);
            GUI.Box(panel, "", _boxStyle);
            GUILayout.BeginArea(new Rect(panel.x + 24, panel.y + 20, panel.width - 48, panel.height - 40));

            GUILayout.Label("APEX HORIZON", _titleStyle);
            GUILayout.Label("Open-World Automotive & Car Empire Simulator", new GUIStyle(_labelStyle) { alignment = TextAnchor.MiddleCenter });
            GUILayout.Space(22);

            if (GUILayout.Button("CONTINUE CAREER (FREE ROAM)", _buttonStyle, GUILayout.Height(42)))
                _gm.SetGameState(GameState.FreeRoam);

            GUILayout.Space(8);
            if (GUILayout.Button("QUICK RACE (10 MODES)", _buttonStyle, GUILayout.Height(38)))
                OpenRacingModal();

            GUILayout.Space(8);
            if (GUILayout.Button("GARAGE & DEALERSHIP", _buttonStyle, GUILayout.Height(38)))
                _gm.SetGameState(GameState.Dealership);

            GUILayout.Space(8);
            if (GUILayout.Button("NEW CAREER (RESET SAVE)", _buttonStyle, GUILayout.Height(36)))
            {
                _gm.SaveSystem.ResetNewCareer();
                _gm.RespawnPlayerVehicle(_gm.SaveSystem.Data.activeVehicleId);
                _gm.SetGameState(GameState.FreeRoam);
            }

            GUILayout.Space(8);
            if (GUILayout.Button("GRAPHICS & AUDIO SETTINGS", _buttonStyle, GUILayout.Height(36)))
                _activeModal = "Settings";

            GUILayout.Space(8);
            if (GUILayout.Button("QUIT TO DESKTOP", _buttonStyle, GUILayout.Height(34)))
            {
                _gm.SaveProgress();
                Application.Quit();
            }

            GUILayout.Space(12);
            GUILayout.Label($"Driver: {_gm.SaveSystem.Data.playerName} | Lv.{_gm.SaveSystem.Data.driverLevel} | ${_gm.SaveSystem.Data.credits:N0} | Cars: {_gm.SaveSystem.Data.ownedVehicleIds.Count}",
                new GUIStyle(_labelStyle) { alignment = TextAnchor.MiddleCenter, fontSize = 12 });
            GUILayout.EndArea();
        }

        private void DrawDrivingHUD()
        {
            var v = _gm.PlayerVehicle;
            if (v == null) return;

            // Top-Left: Economy, District, Time & Weather + Quick Action Bar
            Rect topLeft = new Rect(14, 14, 370, 96);
            GUI.Box(topLeft, "", _boxStyle);
            GUILayout.BeginArea(new Rect(topLeft.x + 12, topLeft.y + 8, topLeft.width - 24, topLeft.height - 12));
            GUILayout.Label($"${_gm.SaveSystem.Data.credits:N0}   |   REP: {_gm.SaveSystem.Data.reputation} (Lv.{_gm.SaveSystem.Data.driverLevel})", _headerStyle);
            GUILayout.Label($"{_gm.WorldBuilder.Streamer.CurrentDistrictName}   •   {_gm.WeatherSystem.GetFormattedTime()}   •   {_gm.WeatherSystem.CurrentWeather}", _labelStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Map [M]", GUILayout.Height(24))) _gm.SetGameState(GameState.WorldMap);
            if (GUILayout.Button("Garage [G]", GUILayout.Height(24))) _gm.SetGameState(GameState.Garage);
            if (GUILayout.Button("Dealer [B]", GUILayout.Height(24))) _gm.SetGameState(GameState.Dealership);
            if (GUILayout.Button("Races", GUILayout.Height(24))) { _activeModal = "Racing"; _gm.SetGameState(GameState.Paused); }
            if (GUILayout.Button("Jobs", GUILayout.Height(24))) { _activeModal = "Missions"; _gm.SetGameState(GameState.Paused); }
            GUILayout.EndHorizontal();
            GUILayout.EndArea();

            // Top-Right: Minimap
            DrawMinimap(new Rect(Screen.width - 196, 14, 182, 182));

            // Center Race / Mission / Police / Drift HUD
            if (_gm.RaceManager.IsRaceActive)
            {
                Rect raceBox = new Rect(Screen.width * 0.5f - 190, 64, 380, 74);
                GUI.Box(raceBox, "", _boxStyle);
                GUILayout.BeginArea(new Rect(raceBox.x + 12, raceBox.y + 6, raceBox.width - 24, raceBox.height - 10));
                if (_gm.RaceManager.IsCountingDown)
                {
                    GUILayout.Label($"STARTING IN {Mathf.CeilToInt(_gm.RaceManager.CountdownTimer)}...", _titleStyle);
                }
                else
                {
                    GUILayout.Label($"{_gm.RaceManager.ActiveMode}  |  POS: {_gm.RaceManager.PlayerPosition}/{_gm.RaceManager.TotalParticipants}  |  LAP: {_gm.RaceManager.CurrentLap}/{_gm.RaceManager.TotalLaps}", _headerStyle);
                    GUILayout.Label($"Time: {_gm.RaceManager.RaceElapsedTime:F1}s   |   Checkpoint: {_gm.RaceManager.CurrentCheckpointIndex}/{_gm.RaceManager.TotalCheckpoints}", _labelStyle);
                }
                GUILayout.EndArea();
            }
            else if (_gm.MissionManager.HasActiveMission)
            {
                Rect mBox = new Rect(Screen.width * 0.5f - 210, 64, 420, 62);
                GUI.Box(mBox, "", _boxStyle);
                float dist = Vector3.Distance(v.transform.position, _gm.MissionManager.ActiveDestination);
                GUILayout.BeginArea(new Rect(mBox.x + 12, mBox.y + 6, mBox.width - 24, mBox.height - 10));
                GUILayout.Label($"MISSION: {_gm.MissionManager.ActiveMission.title}", _headerStyle);
                GUILayout.Label($"Distance: {dist:F0}m   |   Time Left: {_gm.MissionManager.TimeRemaining:F0}s   |   Reward: ${_gm.MissionManager.ActiveMission.creditReward:N0}", _labelStyle);
                GUILayout.EndArea();
            }

            // Drift live score banner
            if (_gm.DriftSystem.IsDrifting && _gm.DriftSystem.CurrentDriftScore > 20f)
            {
                Rect dBox = new Rect(Screen.width * 0.5f - 140, 148, 280, 44);
                GUI.Box(dBox, "", _boxStyle);
                GUI.Label(dBox, $"DRIFT {_gm.DriftSystem.CurrentDriftScore:N0} pts  (x{_gm.DriftSystem.CurrentMultiplier:F1})",
                    new GUIStyle(_headerStyle) { alignment = TextAnchor.MiddleCenter });
            }

            // Police Heat Warning
            if (_gm.PoliceSystem.HeatLevel > 0)
            {
                Rect pBox = new Rect(14, 120, 260, 56);
                GUI.Box(pBox, "", _boxStyle);
                GUILayout.BeginArea(new Rect(pBox.x + 10, pBox.y + 6, pBox.width - 20, pBox.height - 8));
                GUILayout.Label($"POLICE HEAT: {new string('*', _gm.PoliceSystem.HeatLevel)}", _headerStyle);
                DrawProgressBar(new Rect(0, 28, pBox.width - 20, 12), _gm.PoliceSystem.EvasionProgress, _greenFill, "Evasion");
                GUILayout.EndArea();
            }

            bool onFoot = _gm.PlayerCharacter != null && _gm.PlayerCharacter.IsOnFoot;

            // Nearby Vehicle Enter Prompt (when on foot)
            if (onFoot && _gm.PlayerCharacter.NearbyVehicle != null)
            {
                var nearSpec = VehicleCatalog.GetById(_gm.PlayerCharacter.NearbyVehicle.VehicleId);
                string nearName = nearSpec != null ? nearSpec.displayName : _gm.PlayerCharacter.NearbyVehicle.VehicleId;
                Rect vr = new Rect(Screen.width * 0.5f - 190, Screen.height - 168, 380, 38);
                GUI.Box(vr, "", _boxStyle);
                GUI.Label(vr, $"[E] Enter {nearName}", new GUIStyle(_headerStyle) { alignment = TextAnchor.MiddleCenter });
            }

            // Nearby POI prompt
            if (!string.IsNullOrEmpty(_gm.NearbyInteractionPrompt))
            {
                Rect pr = new Rect(Screen.width * 0.5f - 180, Screen.height - 125, 360, 38);
                GUI.Box(pr, "", _boxStyle);
                GUI.Label(pr, _gm.NearbyInteractionPrompt, new GUIStyle(_headerStyle) { alignment = TextAnchor.MiddleCenter });
            }

            if (onFoot)
            {
                // Bottom-Right: On-Foot Character Status Panel
                Rect footPanel = new Rect(Screen.width - 278, Screen.height - 134, 264, 120);
                GUI.Box(footPanel, "", _boxStyle);
                GUILayout.BeginArea(new Rect(footPanel.x + 14, footPanel.y + 10, footPanel.width - 28, footPanel.height - 16));
                string stance = _gm.PlayerCharacter.HorizontalSpeed > 0.25f
                    ? (_gm.PlayerCharacter.IsRunning ? "RUNNING" : "WALKING")
                    : "STANDING";
                GUILayout.Label($"ON FOOT  •  {stance}", _headerStyle);
                string camModeStr = _gm.PlayerCharacter.FirstPersonMode ? "1st-Person [V]" : "3rd-Person [V]";
                GUILayout.Label($"Camera: {camModeStr}", _labelStyle);
                var activeSpec = VehicleCatalog.GetById(v.VehicleId);
                GUILayout.Label($"Car: {(activeSpec != null ? activeSpec.displayName : v.VehicleId)}", _labelStyle);
                GUILayout.Label("Walk near any car & press [E]", new GUIStyle(_labelStyle) { fontSize = 12 });
                GUILayout.EndArea();

                GUI.Label(new Rect(14, Screen.height - 34, 720, 24),
                    "WASD Walk | Shift Run | Right-Click Look | V 1st/3rd Cam | E Enter Vehicle | F Interact | M Map | Esc Pause", _labelStyle);
            }
            else
            {
                // Bottom-Right: Tachometer, Speedometer, Gear, Fuel, Health, Nitro, Assists
                Rect speedPanel = new Rect(Screen.width - 278, Screen.height - 166, 264, 152);
                GUI.Box(speedPanel, "", _boxStyle);
                GUI.Label(new Rect(speedPanel.x + 10, speedPanel.y + 6, 175, 52), $"{Mathf.RoundToInt(v.SpeedKmh)}", _bigSpeedStyle);
                GUI.Label(new Rect(speedPanel.x + 190, speedPanel.y + 24, 64, 28), "KM/H", _labelStyle);
                string gearStr = v.CurrentGear < 0 ? "R" : (v.CurrentGear == 0 ? "N" : v.CurrentGear.ToString());
                GUI.Label(new Rect(speedPanel.x + 18, speedPanel.y + 14, 60, 36), $"G:{gearStr}", _headerStyle);

                DrawProgressBar(new Rect(speedPanel.x + 14, speedPanel.y + 62, 236, 14), Mathf.InverseLerp(800f, 7600f, v.EngineRpm), _redFill, $"RPM {Mathf.RoundToInt(v.EngineRpm)}");
                DrawProgressBar(new Rect(speedPanel.x + 14, speedPanel.y + 82, 236, 14), v.FuelNormalized, _amberFill, $"FUEL {Mathf.RoundToInt(v.FuelNormalized * 100f)}%");
                DrawProgressBar(new Rect(speedPanel.x + 14, speedPanel.y + 102, 236, 14), v.HealthNormalized, _greenFill, $"HULL {Mathf.RoundToInt(v.HealthNormalized * 100f)}%");
                DrawProgressBar(new Rect(speedPanel.x + 14, speedPanel.y + 122, 236, 14), v.NitroNormalized, _barFill, "NITRO [Shift]");

                string assists = $"[{(v.AbsEnabled ? "ABS" : "---")}] [{(v.TractionControlEnabled ? "TCS" : "---")}] [{_gm.CameraController.ViewMode}]";
                GUI.Label(new Rect(14, Screen.height - 34, 720, 24), $"WASD Drive | Space Handbrake | Shift Nitro | C Camera | E Exit Car | L Lights | R Reset   {assists}", _labelStyle);
            }
        }

        private void DrawMinimap(Rect rect)
        {
            GUI.Box(rect, "", _boxStyle);
            Vector3 playerPos = _gm.ActivePlayerTransform.position;
            float scale = 0.085f; // world meters -> minimap pixels
            Vector2 center = rect.center;

            // Draw POIs
            foreach (var poi in _gm.WorldBuilder.RoadNetwork.PointsOfInterest)
            {
                Vector2 rel = new Vector2(poi.position.x - playerPos.x, -(poi.position.z - playerPos.z)) * scale;
                if (Mathf.Abs(rel.x) > rect.width * 0.45f || Mathf.Abs(rel.y) > rect.height * 0.45f) continue;
                Texture2D dot = poi.poiType == "PetrolStation" ? _amberFill : (poi.poiType == "Garage" ? _greenFill : _barFill);
                GUI.DrawTexture(new Rect(center.x + rel.x - 3, center.y + rel.y - 3, 6, 6), dot);
            }

            // Active Checkpoint or Mission Target
            if (_gm.RaceManager.HasActiveCheckpoint || _gm.MissionManager.HasActiveMission)
            {
                Vector3 target = _gm.RaceManager.HasActiveCheckpoint ? _gm.RaceManager.NextCheckpointPosition : _gm.MissionManager.ActiveDestination;
                Vector2 rel = new Vector2(target.x - playerPos.x, -(target.z - playerPos.z)) * scale;
                rel = Vector2.ClampMagnitude(rel, rect.width * 0.44f);
                GUI.DrawTexture(new Rect(center.x + rel.x - 5, center.y + rel.y - 5, 10, 10), _amberFill);
            }

            // AI Racers & Police
            foreach (var ai in _gm.RaceManager.GetActiveAIRacers())
            {
                if (ai == null) continue;
                Vector2 rel = new Vector2(ai.transform.position.x - playerPos.x, -(ai.transform.position.z - playerPos.z)) * scale;
                if (rel.magnitude < rect.width * 0.45f)
                    GUI.DrawTexture(new Rect(center.x + rel.x - 3, center.y + rel.y - 3, 6, 6), _redFill);
            }

            // Player dot at center
            GUI.DrawTexture(new Rect(center.x - 4, center.y - 4, 8, 8), _greenFill);
            GUI.Label(new Rect(rect.x + 6, rect.y + rect.height - 20, rect.width - 12, 18), "MINIMAP (N ↑)", new GUIStyle(_labelStyle) { fontSize = 11 });
        }

        private void DrawDealershipScreen()
        {
            Rect panel = new Rect(40, 40, Screen.width - 80, Screen.height - 80);
            GUI.Box(panel, "", _boxStyle);
            GUILayout.BeginArea(new Rect(panel.x + 20, panel.y + 16, panel.width - 40, panel.height - 32));
            GUILayout.BeginHorizontal();
            GUILayout.Label($"APEX MOTORS DEALERSHIP & ORDERS   |   Credits: ${_gm.SaveSystem.Data.credits:N0}   |   Rep: {_gm.SaveSystem.Data.reputation}", _headerStyle);
            if (GUILayout.Button("BACK TO ROAD", _buttonStyle, GUILayout.Width(140), GUILayout.Height(30)))
                _gm.SetGameState(GameState.FreeRoam);
            GUILayout.EndHorizontal();

            GUILayout.Space(8);
            _scrollPos = GUILayout.BeginScrollView(_scrollPos);

            GUILayout.Label("ACTIVE CUSTOMER CAR ORDERS (BUSINESS CONTRACTS)", _headerStyle);
            foreach (var ord in _gm.EmpireManager.ActiveCarOrders)
            {
                var spec = VehicleCatalog.GetById(ord.requestedVehicleId);
                GUILayout.BeginHorizontal("box");
                GUILayout.Label($"{ord.clientName}: Wants {spec.displayName} (Engine Tier {ord.minEngineLevel}+) — Payout: ${ord.payoutCredits:N0} + {ord.rewardReputation} Rep", _labelStyle);
                if (ord.completed)
                    GUILayout.Label("DELIVERED", _headerStyle, GUILayout.Width(110));
                else if (GUILayout.Button("DELIVER ORDER", GUILayout.Width(130)))
                    _gm.EmpireManager.TryFulfillCarOrder(ord, out _);
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(12);
            GUILayout.Label("SHOWROOM CATALOG (16 LICENSED VEHICLES)", _headerStyle);
            foreach (var spec in VehicleCatalog.All)
            {
                bool owned = _gm.EmpireManager.OwnsVehicle(spec.id);
                bool active = _gm.SaveSystem.Data.activeVehicleId == spec.id;
                GUILayout.BeginHorizontal("box");
                GUILayout.Label($"{spec.displayName} [{spec.category}]  •  {spec.drivetrain}  •  Top: {spec.maxSpeedKmh} km/h  •  Price: ${spec.price:N0}  •  Req Rep: {spec.requiredReputation}", _labelStyle);
                if (owned)
                {
                    if (!active && GUILayout.Button("DRIVE", GUILayout.Width(85)))
                        _gm.EmpireManager.SelectActiveVehicle(spec.id);
                    if (GUILayout.Button("SELL", GUILayout.Width(75)))
                        _gm.EmpireManager.TrySellVehicle(spec.id, out _);
                }
                else
                {
                    if (GUILayout.Button($"BUY ${spec.price:N0}", GUILayout.Width(135)))
                        _gm.EmpireManager.TryBuyVehicle(spec.id, out _);
                }
                GUILayout.EndHorizontal();
            }

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawGarageScreen()
        {
            Rect panel = new Rect(40, 40, 460, Screen.height - 80);
            GUI.Box(panel, "", _boxStyle);
            GUILayout.BeginArea(new Rect(panel.x + 18, panel.y + 14, panel.width - 36, panel.height - 28));
            GUILayout.BeginHorizontal();
            GUILayout.Label($"GARAGE & TUNING  |  ${_gm.SaveSystem.Data.credits:N0}", _headerStyle);
            if (GUILayout.Button("DRIVE", _buttonStyle, GUILayout.Width(90), GUILayout.Height(28)))
                _gm.SetGameState(GameState.FreeRoam);
            GUILayout.EndHorizontal();

            string activeId = _gm.SaveSystem.Data.activeVehicleId;
            var cust = _gm.SaveSystem.GetOrCreateCustomization(activeId);

            _scrollPos = GUILayout.BeginScrollView(_scrollPos);

            GUILayout.Label("OWNED VEHICLES", _headerStyle);
            foreach (var id in _gm.SaveSystem.Data.ownedVehicleIds)
            {
                var spec = VehicleCatalog.GetById(id);
                if (GUILayout.Button((id == activeId ? "★ " : "") + spec.displayName + $" ({spec.drivetrain}, {spec.maxSpeedKmh} km/h)", GUILayout.Height(28)))
                    _gm.EmpireManager.SelectActiveVehicle(id);
            }

            GUILayout.Space(10);
            GUILayout.Label("SERVICE & MAINTENANCE", _headerStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button($"REPAIR ({Mathf.RoundToInt(_gm.PlayerVehicle.CurrentHealth)}%)", GUILayout.Height(30)))
                _gm.EmpireManager.TryRepairVehicle(_gm.PlayerVehicle, out _);
            if (GUILayout.Button($"REFUEL ({Mathf.RoundToInt(_gm.PlayerVehicle.FuelNormalized * 100f)}%)", GUILayout.Height(30)))
                _gm.EmpireManager.TryRefuelVehicle(_gm.PlayerVehicle, out _);
            GUILayout.EndHorizontal();

            GUILayout.Space(10);
            GUILayout.Label("PERFORMANCE UPGRADES (5 TIERS)", _headerStyle);
            DrawUpgradeRow(activeId, "engine", "Engine Block", cust.engineLevel);
            DrawUpgradeRow(activeId, "turbo", "Turbocharger", cust.turboLevel);
            DrawUpgradeRow(activeId, "brakes", "Carbon Brakes", cust.brakesLevel);
            DrawUpgradeRow(activeId, "suspension", "Coilover Suspension", cust.suspensionLevel);
            DrawUpgradeRow(activeId, "tires", "Racing Slicks", cust.tiresLevel);

            GUILayout.Space(10);
            GUILayout.Label("VISUAL CUSTOMIZATION", _headerStyle);
            for (int i = 0; i < VehicleCatalog.PaintNames.Length; i += 2)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(VehicleCatalog.PaintNames[i], GUILayout.Height(26)))
                    _gm.EmpireManager.SetPaint(activeId, i);
                if (i + 1 < VehicleCatalog.PaintNames.Length && GUILayout.Button(VehicleCatalog.PaintNames[i + 1], GUILayout.Height(26)))
                    _gm.EmpireManager.SetPaint(activeId, i + 1);
                GUILayout.EndHorizontal();
            }
            if (GUILayout.Button($"Toggle Rear GT Spoiler ({(cust.hasSpoiler ? "INSTALLED" : "NONE")})", GUILayout.Height(28)))
                _gm.EmpireManager.SetPaint(activeId, cust.paintIndex, true);

            GUILayout.Space(8);
            GUILayout.Label("ALLOY RIM FINISH", _headerStyle);
            for (int i = 0; i < CarEmpireManager.RimColorNames.Length; i += 2)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(CarEmpireManager.RimColorNames[i], GUILayout.Height(24)))
                    _gm.EmpireManager.SetRimColor(activeId, i);
                if (i + 1 < CarEmpireManager.RimColorNames.Length && GUILayout.Button(CarEmpireManager.RimColorNames[i + 1], GUILayout.Height(24)))
                    _gm.EmpireManager.SetRimColor(activeId, i + 1);
                GUILayout.EndHorizontal();
            }

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawUpgradeRow(string vehicleId, string key, string label, int level)
        {
            GUILayout.BeginHorizontal("box");
            GUILayout.Label($"{label}: Tier {level}/5", _labelStyle);
            if (level < 5)
            {
                int cost = VehicleCatalog.GetUpgradeCost(level);
                if (GUILayout.Button($"Upgrade ${cost:N0}", GUILayout.Width(135)))
                    _gm.EmpireManager.TryUpgradePart(vehicleId, key, out _);
            }
            else
            {
                GUILayout.Label("MAXED", _headerStyle, GUILayout.Width(80));
            }
            GUILayout.EndHorizontal();
        }

        private void DrawWorldMapScreen()
        {
            Rect panel = new Rect(60, 40, Screen.width - 120, Screen.height - 80);
            GUI.Box(panel, "", _boxStyle);
            GUILayout.BeginArea(new Rect(panel.x + 20, panel.y + 16, panel.width - 40, panel.height - 32));
            GUILayout.BeginHorizontal();
            GUILayout.Label("APEX HORIZON WORLD MAP — FAST TRAVEL & DISTRICTS", _headerStyle);
            if (GUILayout.Button("CLOSE MAP [M]", _buttonStyle, GUILayout.Width(140), GUILayout.Height(30)))
                _gm.SetGameState(GameState.FreeRoam);
            GUILayout.EndHorizontal();

            _scrollPos = GUILayout.BeginScrollView(_scrollPos);
            GUILayout.Label("POINTS OF INTEREST (DEALERSHIPS, GARAGES, PETROL STATIONS, TRACKS)", _headerStyle);
            foreach (var poi in _gm.WorldBuilder.RoadNetwork.PointsOfInterest)
            {
                GUILayout.BeginHorizontal("box");
                GUILayout.Label($"[{poi.poiType}]  {poi.displayName}  —  District: {poi.district}", _labelStyle);
                if (GUILayout.Button("FAST TRAVEL", GUILayout.Width(120)))
                    _gm.FastTravelTo(poi.position, poi.headingDeg);
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(12);
            GUILayout.Label("OPEN-WORLD DISTRICTS (STREAMING CHUNKS)", _headerStyle);
            foreach (var c in _gm.WorldBuilder.Streamer.GetChunks())
            {
                GUILayout.BeginHorizontal("box");
                GUILayout.Label($"{c.Name}  —  Status: {(c.IsLoaded ? "LOADED" : "STREAMED OUT")}", _labelStyle);
                if (GUILayout.Button("TRAVEL", GUILayout.Width(100)))
                    _gm.FastTravelTo(c.Center);
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawRacingModal()
        {
            Rect panel = new Rect(60, 40, Screen.width - 120, Screen.height - 80);
            GUI.Box(panel, "", _boxStyle);
            GUILayout.BeginArea(new Rect(panel.x + 20, panel.y + 16, panel.width - 40, panel.height - 32));
            GUILayout.BeginHorizontal();
            GUILayout.Label("APEX RACING HUB — ALL 10 MODES & LEADERBOARDS", _headerStyle);
            if (GUILayout.Button("CLOSE", _buttonStyle, GUILayout.Width(100), GUILayout.Height(28)))
            {
                _activeModal = "";
                _gm.SetGameState(GameState.FreeRoam);
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("AI Difficulty:", _labelStyle, GUILayout.Width(100));
            foreach (DifficultyLevel d in Enum.GetValues(typeof(DifficultyLevel)))
            {
                if (GUILayout.Button((_selectedDifficulty == d ? "● " : "") + d.ToString(), GUILayout.Height(28)))
                    _selectedDifficulty = d;
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(8);
            _scrollPos = GUILayout.BeginScrollView(_scrollPos);
            foreach (RaceMode mode in Enum.GetValues(typeof(RaceMode)))
            {
                if (mode == RaceMode.FreeRoam) continue;
                var lb = _gm.SaveSystem.Data.leaderboards.Find(e => e.raceId == mode.ToString());
                string bestStr = lb != null ? $"Best: {lb.bestTimeSeconds:F1}s" : "No Record Yet";
                GUILayout.BeginHorizontal("box");
                GUILayout.Label($"{mode}   •   {bestStr}", _labelStyle);
                if (GUILayout.Button("START EVENT", _buttonStyle, GUILayout.Width(140), GUILayout.Height(30)))
                {
                    _activeModal = "";
                    _gm.EnsurePlayerInVehicleForRace();
                    _gm.RaceManager.StartRace(mode, _selectedDifficulty);
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawMissionsModal()
        {
            Rect panel = new Rect(60, 40, Screen.width - 120, Screen.height - 80);
            GUI.Box(panel, "", _boxStyle);
            GUILayout.BeginArea(new Rect(panel.x + 20, panel.y + 16, panel.width - 40, panel.height - 32));
            GUILayout.BeginHorizontal();
            GUILayout.Label("OPEN-WORLD MISSIONS & CAR EMPIRE JOBS", _headerStyle);
            if (GUILayout.Button("CLOSE", _buttonStyle, GUILayout.Width(100), GUILayout.Height(28)))
            {
                _activeModal = "";
                _gm.SetGameState(GameState.FreeRoam);
            }
            GUILayout.EndHorizontal();

            _scrollPos = GUILayout.BeginScrollView(_scrollPos);
            foreach (var m in _gm.MissionManager.AvailableMissions)
            {
                GUILayout.BeginHorizontal("box");
                GUILayout.BeginVertical();
                GUILayout.Label($"{m.title}  [{m.type}]  —  Reward: ${m.creditReward:N0} + {m.reputationReward} Rep", _headerStyle);
                GUILayout.Label(m.description, _labelStyle);
                GUILayout.EndVertical();
                if (GUILayout.Button("ACCEPT", _buttonStyle, GUILayout.Width(110), GUILayout.Height(36)))
                {
                    _activeModal = "";
                    _gm.MissionManager.StartMission(m);
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawProfileModal()
        {
            var d = _gm.SaveSystem.Data;
            Rect panel = new Rect(Screen.width * 0.5f - 260, 70, 520, 420);
            GUI.Box(panel, "", _boxStyle);
            GUILayout.BeginArea(new Rect(panel.x + 22, panel.y + 18, panel.width - 44, panel.height - 36));
            GUILayout.Label("PLAYER PROFILE & CAR EMPIRE STATS", _headerStyle);
            GUILayout.Space(10);
            GUILayout.Label($"Driver: {d.playerName}  (Level {d.driverLevel})", _labelStyle);
            GUILayout.Label($"Credits: ${d.credits:N0}   |   Reputation: {d.reputation}", _labelStyle);
            GUILayout.Label($"Owned Vehicles: {d.ownedVehicleIds.Count} / {VehicleCatalog.All.Count}", _labelStyle);
            GUILayout.Label($"Races Won / Completed: {d.totalRacesWon} / {d.totalRacesCompleted}", _labelStyle);
            GUILayout.Label($"Missions Completed: {d.totalMissionsCompleted}   |   Cars Sold/Delivered: {d.totalCarsSold}", _labelStyle);
            GUILayout.Label($"Best Drift Score: {d.bestDriftScore:N0} pts   |   Distance Driven: {d.totalDistanceKm:F2} km", _labelStyle);
            GUILayout.Space(20);
            if (GUILayout.Button("CLOSE", _buttonStyle, GUILayout.Height(36)))
                _activeModal = "";
            GUILayout.EndArea();
        }

        private void DrawSettingsModal()
        {
            var s = _gm.SaveSystem.Data.settings;
            Rect panel = new Rect(Screen.width * 0.5f - 280, 50, 560, 520);
            GUI.Box(panel, "", _boxStyle);
            GUILayout.BeginArea(new Rect(panel.x + 22, panel.y + 18, panel.width - 44, panel.height - 36));
            GUILayout.Label("GRAPHICS, AUDIO, ASSISTS & ENVIRONMENT SETTINGS", _headerStyle);
            GUILayout.Space(8);

            GUILayout.Label($"URP Quality Preset: {GraphicsSettingsManager.GetPresetName(s.qualityLevel)}", _labelStyle);
            GUILayout.BeginHorizontal();
            for (int i = 0; i < 4; i++)
                if (GUILayout.Button(GraphicsSettingsManager.GetPresetName(i), GUILayout.Height(28)))
                    _gm.GraphicsManager.SetPreset(i);
            GUILayout.EndHorizontal();

            s.vsync = GUILayout.Toggle(s.vsync, " VSync Enabled");
            s.wetRoadReflections = GUILayout.Toggle(s.wetRoadReflections, " Wet Road PBR Reflections");
            s.absEnabled = GUILayout.Toggle(s.absEnabled, " Anti-Lock Braking System (ABS)");
            s.tractionControlEnabled = GUILayout.Toggle(s.tractionControlEnabled, " Traction Control System (TCS)");
            s.manualTransmission = GUILayout.Toggle(s.manualTransmission, " Manual Gearbox (Q/E Shift)");

            GUILayout.Label($"Master Volume: {Mathf.RoundToInt(s.masterVolume * 100f)}%", _labelStyle);
            s.masterVolume = GUILayout.HorizontalSlider(s.masterVolume, 0f, 1f);

            GUILayout.Space(8);
            GUILayout.Label($"Time of Day: {_gm.WeatherSystem.GetFormattedTime()}  |  Weather: {_gm.WeatherSystem.CurrentWeather}", _headerStyle);
            float newHour = GUILayout.HorizontalSlider(_gm.WeatherSystem.TimeOfDayHours, 0f, 23.9f);
            if (Mathf.Abs(newHour - _gm.WeatherSystem.TimeOfDayHours) > 0.05f)
                _gm.WeatherSystem.SetTimeOfDay(newHour);

            GUILayout.BeginHorizontal();
            foreach (WeatherType w in Enum.GetValues(typeof(WeatherType)))
                if (GUILayout.Button(w.ToString(), GUILayout.Height(26)))
                    _gm.WeatherSystem.ApplyWeather(w);
            GUILayout.EndHorizontal();

            GUILayout.Space(14);
            if (GUILayout.Button("APPLY & SAVE SETTINGS", _buttonStyle, GUILayout.Height(36)))
            {
                _gm.GraphicsManager.ApplyCurrentSettings();
                _gm.ApplyAssistSettingsToPlayer();
                _gm.SaveProgress();
                _activeModal = "";
            }
            GUILayout.EndArea();
        }

        private void DrawPauseMenu()
        {
            Rect panel = new Rect(Screen.width * 0.5f - 190, Screen.height * 0.5f - 210, 380, 420);
            GUI.Box(panel, "", _boxStyle);
            GUILayout.BeginArea(new Rect(panel.x + 24, panel.y + 20, panel.width - 48, panel.height - 40));
            GUILayout.Label("PAUSED", _titleStyle);
            GUILayout.Space(10);
            if (GUILayout.Button("RESUME", _buttonStyle, GUILayout.Height(36)))
                _gm.SetGameState(_gm.RaceManager.IsRaceActive ? GameState.Racing : GameState.FreeRoam);
            if (GUILayout.Button("RACING EVENTS (10 MODES)", _buttonStyle, GUILayout.Height(34))) _activeModal = "Racing";
            if (GUILayout.Button("MISSIONS & JOBS", _buttonStyle, GUILayout.Height(34))) _activeModal = "Missions";
            if (GUILayout.Button("PLAYER PROFILE & STATS", _buttonStyle, GUILayout.Height(34))) _activeModal = "Profile";
            if (GUILayout.Button("SETTINGS & WEATHER", _buttonStyle, GUILayout.Height(34))) _activeModal = "Settings";
            if (GUILayout.Button("TRIGGER TEST POLICE CHASE", _buttonStyle, GUILayout.Height(32)))
            {
                _gm.PoliceSystem.SetHeatLevel(2);
                _gm.SetGameState(GameState.FreeRoam);
            }
            if (GUILayout.Button("SAVE GAME NOW", _buttonStyle, GUILayout.Height(32)))
            {
                _gm.SaveProgress();
                ShowToast("Game saved!");
            }
            if (GUILayout.Button("MAIN MENU", _buttonStyle, GUILayout.Height(32)))
            {
                _gm.RaceManager.AbortRace();
                _gm.SetGameState(GameState.MainMenu);
            }
            GUILayout.EndArea();
        }

        private void DrawRaceResultsScreen()
        {
            var r = _gm.RaceManager.LastResult;
            Rect panel = new Rect(Screen.width * 0.5f - 230, Screen.height * 0.5f - 170, 460, 340);
            GUI.Box(panel, "", _boxStyle);
            GUILayout.BeginArea(new Rect(panel.x + 24, panel.y + 20, panel.width - 48, panel.height - 40));
            GUILayout.Label("RACE COMPLETE!", _titleStyle);
            GUILayout.Space(8);
            GUILayout.Label($"{r.RouteName} ({r.Mode})", _headerStyle);
            GUILayout.Label($"Final Position: #{r.Position} / {r.TotalRacers}", _labelStyle);
            GUILayout.Label($"Elapsed Time: {r.ElapsedTime:F2} seconds", _labelStyle);
            if (r.DriftScore > 0f) GUILayout.Label($"Drift Score: {r.DriftScore:N0} pts", _labelStyle);
            GUILayout.Label($"Rewards: +${r.CreditsEarned:N0} Credits  |  +{r.ReputationEarned} Rep", _headerStyle);
            GUILayout.Space(18);
            if (GUILayout.Button("RETURN TO FREE ROAM", _buttonStyle, GUILayout.Height(40)))
                _gm.SetGameState(GameState.FreeRoam);
            if (GUILayout.Button("RACE AGAIN", _buttonStyle, GUILayout.Height(36)))
                _gm.RaceManager.StartRace(r.Mode, _selectedDifficulty);
            GUILayout.EndArea();
        }

        private void DrawProgressBar(Rect r, float norm, Texture2D fill, string label)
        {
            GUI.DrawTexture(r, _barBg);
            GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(norm), r.height), fill);
            GUI.Label(new Rect(r.x + 4, r.y - 2, r.width, r.height + 4), label, new GUIStyle(_labelStyle) { fontSize = 11 });
        }

        private static Texture2D MakeTex(Color col)
        {
            var t = new Texture2D(1, 1);
            t.SetPixel(0, 0, col);
            t.Apply();
            return t;
        }
    }
}
