// Apex Horizon unified game manager
using UnityEngine;
using UnityEngine.InputSystem;
using ApexHorizon.Player;
using ApexHorizon.Vehicles;
using ApexHorizon.World;
using ApexHorizon.Racing;
using ApexHorizon.AI;
using ApexHorizon.Empire;
using ApexHorizon.Environment;
using ApexHorizon.UI;

namespace ApexHorizon.Core
{
    /// <summary>
    /// Central unified coordinator for Apex Horizon.
    /// Bootstraps and connects all subsystems into one continuous open-world game,
    /// starting the player ON FOOT near Apex Motors Dealership Plaza beside their parked vehicles.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public partial class ApexGameManager : MonoBehaviour
    {
        public static ApexGameManager Instance { get; private set; }

        public GameState CurrentState { get; private set; } = GameState.MainMenu;
        public ApexSaveSystem SaveSystem { get; private set; }
        public OpenWorldBuilder WorldBuilder { get; private set; }
        public CarEmpireManager EmpireManager { get; private set; }
        public ApexPlayerController PlayerCharacter { get; private set; }
        public ApexVehicleController PlayerVehicle { get; private set; }
        public ApexCameraController CameraController { get; private set; }
        public ApexDriftSystem DriftSystem { get; private set; }
        public ApexRaceManager RaceManager { get; private set; }
        public TrafficSystem TrafficSystem { get; private set; }
        public PolicePursuitSystem PoliceSystem { get; private set; }
        public MissionManager MissionManager { get; private set; }
        public DynamicWeatherAndTimeSystem WeatherSystem { get; private set; }
        public GraphicsSettingsManager GraphicsManager { get; private set; }
        public ApexHUDAndMenuSystem HudSystem { get; private set; }

        public Transform ActivePlayerTransform =>
            (PlayerCharacter != null && PlayerCharacter.IsOnFoot)
                ? PlayerCharacter.transform
                : (PlayerVehicle != null ? PlayerVehicle.transform : transform);

        public string NearbyInteractionPrompt { get; private set; }
        private WorldPOI _nearbyPoi;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            BootstrapAllSystems();
        }

        private void BootstrapAllSystems()
        {
            SaveSystem = new ApexSaveSystem();

            // 1. Open World & Unified Road Network (REUSE baked scene world — never duplicate geometry!)
            WorldBuilder = FindAnyObjectByType<OpenWorldBuilder>();
            if (WorldBuilder == null)
            {
                var worldObj = new GameObject("ApexOpenWorld");
                WorldBuilder = worldObj.AddComponent<OpenWorldBuilder>();
            }
            WorldBuilder.BuildWorld();

            // 2. Car Empire Economy & Dealership
            EmpireManager = gameObject.AddComponent<CarEmpireManager>();
            EmpireManager.Initialize(SaveSystem);
            EmpireManager.OnVehicleModelRefreshRequested += RespawnPlayerVehicle;

            // 3. Camera
            Camera mainCam = Camera.main;
            if (mainCam == null)
            {
                var camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                mainCam = camObj.AddComponent<Camera>();
                camObj.AddComponent<AudioListener>();
            }
            mainCam.farClipPlane = 1800f;
            CameraController = mainCam.GetComponent<ApexCameraController>() ?? mainCam.gameObject.AddComponent<ApexCameraController>();

            // 4. Reuse baked Player Vehicle if present in scene, otherwise spawn parked at Dealership Plaza
            ApexVehicleController existingPlayer = null;
            foreach (var vc in FindObjectsByType<ApexVehicleController>())
            {
                if (vc.IsPlayerVehicle) { existingPlayer = vc; break; }
            }
            if (existingPlayer != null && existingPlayer.VehicleId == SaveSystem.Data.activeVehicleId)
            {
                PlayerVehicle = existingPlayer;
                var cust = SaveSystem.GetOrCreateCustomization(PlayerVehicle.VehicleId);
                PlayerVehicle.ApplySpec(VehicleCatalog.GetById(PlayerVehicle.VehicleId), cust);
                ApplyAssistSettingsToPlayer();
                CameraController.SetTarget(PlayerVehicle);
            }
            else
            {
                Vector3 spawnPos = existingPlayer != null ? existingPlayer.transform.position : new Vector3(48f, 0.25f, 30f);
                Quaternion spawnRot = existingPlayer != null ? existingPlayer.transform.rotation : Quaternion.Euler(0f, 155f, 0f);
                if (existingPlayer != null) Destroy(existingPlayer.gameObject);
                RespawnPlayerVehicle(SaveSystem.Data.activeVehicleId, spawnPos, spawnRot);
            }

            // Disable vehicle driving input at boot — game starts ON FOOT!
            if (PlayerVehicle != null)
            {
                var pi = PlayerVehicle.GetComponent<PlayerVehicleInputProvider>();
                if (pi != null) pi.InputEnabled = false;
            }

            // 4b. Spawn or reuse Playable Human Character ON FOOT beside the parked hero vehicle at Dealership Plaza
            PlayerCharacter = FindAnyObjectByType<ApexPlayerController>();
            if (PlayerCharacter == null)
            {
                Vector3 charPos = PlayerVehicle != null
                    ? PlayerVehicle.transform.position - PlayerVehicle.transform.right * 3.2f - PlayerVehicle.transform.forward * 1.4f
                    : new Vector3(44f, 0.05f, 25f);
                charPos.y = 0.05f;
                Quaternion charRot = PlayerVehicle != null
                    ? Quaternion.LookRotation((PlayerVehicle.transform.position - charPos).normalized, Vector3.up)
                    : Quaternion.Euler(0f, 18f, 0f);
                PlayerCharacter = ApexPlayerCharacterBuilder.SpawnPlayerCharacter(charPos, charRot);
            }
            CameraController.SetPlayerCharacter(PlayerCharacter);
            PlayerCharacter.OnEnteredVehicle += HandlePlayerEnteredVehicle;
            PlayerCharacter.OnExitedVehicle += HandlePlayerExitedVehicle;

            if (WorldBuilder.Streamer != null) WorldBuilder.Streamer.TrackedTarget = ActivePlayerTransform;

            // 5. Drift & 10-Mode Race Manager
            DriftSystem = gameObject.AddComponent<ApexDriftSystem>();
            DriftSystem.Vehicle = PlayerVehicle;

            RaceManager = gameObject.AddComponent<ApexRaceManager>();
            RaceManager.RoadNetwork = WorldBuilder.RoadNetwork;
            RaceManager.PlayerVehicle = PlayerVehicle;
            RaceManager.DriftSystem = DriftSystem;

            // 6. Traffic & Pedestrians
            TrafficSystem = gameObject.AddComponent<TrafficSystem>();
            TrafficSystem.Initialize(WorldBuilder.RoadNetwork, ActivePlayerTransform);

            // 7. Police Pursuit
            PoliceSystem = gameObject.AddComponent<PolicePursuitSystem>();
            PoliceSystem.PlayerVehicle = PlayerVehicle;

            // 8. Missions
            MissionManager = gameObject.AddComponent<MissionManager>();
            MissionManager.Initialize(PlayerVehicle, EmpireManager);

            // 9. Weather, Day/Night & URP Graphics Settings
            Light existingSun = FindAnyObjectByType<Light>();
            WeatherSystem = gameObject.AddComponent<DynamicWeatherAndTimeSystem>();
            WeatherSystem.TimeOfDayHours = SaveSystem.Data.savedTimeOfDay;
            WeatherSystem.CurrentWeather = (WeatherType)SaveSystem.Data.savedWeather;
            WeatherSystem.Initialize(existingSun, WorldBuilder.RoadAsphaltMaterial, WorldBuilder.StreetLights);
            WeatherSystem.PlayerVehicle = PlayerVehicle;
            WeatherSystem.TrafficSystem = TrafficSystem;

            GraphicsManager = gameObject.AddComponent<GraphicsSettingsManager>();
            GraphicsManager.Initialize(SaveSystem, WeatherSystem);

            // 10. Unified HUD & Menus
            HudSystem = gameObject.AddComponent<ApexHUDAndMenuSystem>();
            HudSystem.Initialize(this);

            // Wire event listeners
            ApexEvents.OnGameStateChanged += HandleStateChanged;
            ApexEvents.OnRaceFinished += HandleRaceFinished;
            ApexEvents.OnDriftBanked += HandleDriftBanked;

            SetGameState(GameState.MainMenu);

            // Runtime diagnostic verification log (confirms real baked 3D models & registry in standalone builds)
            int playerMeshes = PlayerVehicle != null ? PlayerVehicle.GetComponentsInChildren<MeshFilter>(true).Length : 0;
            int totalRenderers = FindObjectsByType<MeshRenderer>().Length;
            var reg = ApexAssetRegistry.Load();
            Debug.Log($"[ApexHorizon][RuntimeCheck] BakedWorld={WorldBuilder != null && WorldBuilder.IsBakedInScene} | ActiveVehicle={PlayerVehicle?.VehicleId} | PlayerMeshFilters={playerMeshes} | SceneMeshRenderers={totalRenderers} | RegistryLoaded={reg != null} | RegisteredVehicles={(reg != null ? reg.Vehicles.Count : 0)}");
        }

        private void OnDestroy()
        {
            ApexEvents.OnGameStateChanged -= HandleStateChanged;
            ApexEvents.OnRaceFinished -= HandleRaceFinished;
            ApexEvents.OnDriftBanked -= HandleDriftBanked;
            if (EmpireManager != null)
                EmpireManager.OnVehicleModelRefreshRequested -= RespawnPlayerVehicle;
            if (PlayerCharacter != null)
            {
                PlayerCharacter.OnEnteredVehicle -= HandlePlayerEnteredVehicle;
                PlayerCharacter.OnExitedVehicle -= HandlePlayerExitedVehicle;
            }
        }

        private void HandlePlayerEnteredVehicle(ApexVehicleController vehicle)
        {
            if (vehicle == null) return;
            PlayerVehicle = vehicle;
            PlayerVehicle.IsPlayerVehicle = true;
            ApplyAssistSettingsToPlayer();

            if (CameraController != null)
            {
                CameraController.SetTarget(PlayerVehicle);
                if (CameraController.ViewMode == CameraViewMode.Orbit)
                    CameraController.SetViewMode(CameraViewMode.Chase);
            }
            if (WorldBuilder?.Streamer != null) WorldBuilder.Streamer.TrackedTarget = PlayerVehicle.transform;
            if (TrafficSystem != null) TrafficSystem.PlayerTransform = PlayerVehicle.transform;
            if (DriftSystem != null) DriftSystem.Vehicle = PlayerVehicle;
            if (RaceManager != null) RaceManager.PlayerVehicle = PlayerVehicle;
            if (PoliceSystem != null) PoliceSystem.PlayerVehicle = PlayerVehicle;
            if (MissionManager != null) MissionManager.SetPlayer(PlayerVehicle);
            if (WeatherSystem != null) WeatherSystem.PlayerVehicle = PlayerVehicle;
        }

        private void HandlePlayerExitedVehicle(ApexVehicleController vehicle)
        {
            if (WorldBuilder?.Streamer != null && PlayerCharacter != null)
                WorldBuilder.Streamer.TrackedTarget = PlayerCharacter.transform;
            if (TrafficSystem != null && PlayerCharacter != null)
                TrafficSystem.PlayerTransform = PlayerCharacter.transform;
        }

        public void EnsurePlayerInVehicleForRace()
        {
            if (PlayerCharacter != null && PlayerCharacter.IsOnFoot && PlayerVehicle != null)
            {
                PlayerCharacter.EnterVehicle(PlayerVehicle);
            }
        }

        public void RespawnPlayerVehicle(string vehicleId)
        {
            Vector3 pos = PlayerVehicle != null ? PlayerVehicle.transform.position + Vector3.up * 0.4f : new Vector3(0f, 0.7f, -40f);
            Quaternion rot = PlayerVehicle != null ? PlayerVehicle.transform.rotation : Quaternion.identity;
            RespawnPlayerVehicle(vehicleId, pos, rot);
        }

        public void RespawnPlayerVehicle(string vehicleId, Vector3 pos, Quaternion rot)
        {
            if (PlayerVehicle != null)
            {
                var prevCust = SaveSystem.GetOrCreateCustomization(PlayerVehicle.VehicleId);
                prevCust.health = PlayerVehicle.CurrentHealth;
                prevCust.fuel = PlayerVehicle.FuelNormalized * 100f;
                Destroy(PlayerVehicle.gameObject);
            }

            var cust = SaveSystem.GetOrCreateCustomization(vehicleId);
            PlayerVehicle = ApexVehicleFactory.SpawnVehicle(vehicleId, pos, rot, true, cust);
            ApplyAssistSettingsToPlayer();

            if (CameraController != null) CameraController.SetTarget(PlayerVehicle);
            if (WorldBuilder?.Streamer != null) WorldBuilder.Streamer.TrackedTarget = PlayerVehicle.transform;
            if (DriftSystem != null) DriftSystem.Vehicle = PlayerVehicle;
            if (RaceManager != null) RaceManager.PlayerVehicle = PlayerVehicle;
            if (TrafficSystem != null) TrafficSystem.PlayerTransform = PlayerVehicle.transform;
            if (PoliceSystem != null) PoliceSystem.PlayerVehicle = PlayerVehicle;
            if (MissionManager != null) MissionManager.SetPlayer(PlayerVehicle);
            if (WeatherSystem != null) WeatherSystem.PlayerVehicle = PlayerVehicle;
        }

        public void ApplyAssistSettingsToPlayer()
        {
            if (PlayerVehicle == null || SaveSystem?.Data?.settings == null) return;
            var s = SaveSystem.Data.settings;
            PlayerVehicle.AbsEnabled = s.absEnabled;
            PlayerVehicle.TractionControlEnabled = s.tractionControlEnabled;
            PlayerVehicle.ManualTransmission = s.manualTransmission;
        }

        public void SetGameState(GameState state)
        {
            CurrentState = state;
            bool playing = state == GameState.FreeRoam || state == GameState.Racing || state == GameState.Mission;
            Time.timeScale = (state == GameState.Paused) ? 0f : 1f;

            bool onFoot = PlayerCharacter != null && PlayerCharacter.IsOnFoot;

            if (PlayerCharacter != null)
                PlayerCharacter.InputEnabled = playing;

            if (PlayerVehicle != null)
            {
                var pi = PlayerVehicle.GetComponent<PlayerVehicleInputProvider>();
                if (pi != null) pi.InputEnabled = playing && !onFoot && !(RaceManager != null && RaceManager.IsCountingDown);
            }

            if (CameraController != null && !onFoot)
            {
                if (state == GameState.MainMenu || state == GameState.Garage || state == GameState.Dealership)
                    CameraController.SetViewMode(CameraViewMode.Orbit);
                else if (CameraController.ViewMode == CameraViewMode.Orbit)
                    CameraController.SetViewMode(CameraViewMode.Chase);
            }
        }

        public void FastTravelTo(Vector3 pos, float headingDeg = 0f)
        {
            if (PlayerCharacter != null && PlayerCharacter.IsOnFoot)
            {
                var cc = PlayerCharacter.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                PlayerCharacter.transform.SetPositionAndRotation(pos + Vector3.up * 0.25f, Quaternion.Euler(0f, headingDeg, 0f));
                if (cc != null) cc.enabled = true;
                if (PlayerVehicle != null)
                {
                    PlayerVehicle.transform.SetPositionAndRotation(pos + Vector3.right * 4.0f + Vector3.up * 0.5f, Quaternion.Euler(0f, headingDeg, 0f));
                    if (PlayerVehicle.Rb != null)
                    {
                        PlayerVehicle.Rb.linearVelocity = Vector3.zero;
                        PlayerVehicle.Rb.angularVelocity = Vector3.zero;
                    }
                }
            }
            else if (PlayerVehicle != null)
            {
                PlayerVehicle.transform.SetPositionAndRotation(pos + Vector3.up * 0.7f, Quaternion.Euler(0f, headingDeg, 0f));
                if (PlayerVehicle.Rb != null)
                {
                    PlayerVehicle.Rb.linearVelocity = Vector3.zero;
                    PlayerVehicle.Rb.angularVelocity = Vector3.zero;
                }
            }
            SetGameState(GameState.FreeRoam);
            ApexEvents.RaiseNotification("Fast traveled to destination.");
        }

        public void SaveProgress()
        {
            if (SaveSystem == null) return;
            if (PlayerVehicle != null)
            {
                var cust = SaveSystem.GetOrCreateCustomization(PlayerVehicle.VehicleId);
                cust.health = PlayerVehicle.CurrentHealth;
                cust.fuel = PlayerVehicle.FuelNormalized * 100f;
            }
            if (WeatherSystem != null)
            {
                SaveSystem.Data.savedTimeOfDay = WeatherSystem.TimeOfDayHours;
                SaveSystem.Data.savedWeather = (int)WeatherSystem.CurrentWeather;
            }
            SaveSystem.Save();
        }

        private void Update()
        {
            if (PlayerVehicle == null) return;

            // Track total distance driven
            if (CurrentState == GameState.FreeRoam || CurrentState == GameState.Racing || CurrentState == GameState.Mission)
            {
                SaveSystem.Data.totalDistanceKm += (PlayerVehicle.SpeedMs * Time.deltaTime) / 1000f;
            }

            CheckNearbyPOI();
            HandleGlobalShortcuts();
        }

        private void CheckNearbyPOI()
        {
            NearbyInteractionPrompt = null;
            _nearbyPoi = null;
            if (WorldBuilder?.RoadNetwork == null || CurrentState != GameState.FreeRoam) return;

            var poi = WorldBuilder.RoadNetwork.FindNearestPOI(ActivePlayerTransform.position, null, out float dist);
            if (poi != null && dist < 24f)
            {
                _nearbyPoi = poi;
                NearbyInteractionPrompt = poi.poiType switch
                {
                    "PetrolStation" => $"[F] Refuel at {poi.displayName}",
                    "Garage" => $"[F] Enter {poi.displayName}",
                    "Dealership" => $"[F] Enter {poi.displayName}",
                    "RaceStart" => $"[F] Open Racing Menu ({poi.displayName})",
                    _ => null
                };
            }
        }

        private void HandleGlobalShortcuts()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.escapeKey.wasPressedThisFrame)
            {
                if (CurrentState == GameState.FreeRoam || CurrentState == GameState.Racing || CurrentState == GameState.Mission)
                    SetGameState(GameState.Paused);
                else if (CurrentState != GameState.MainMenu)
                    SetGameState(RaceManager != null && RaceManager.IsRaceActive ? GameState.Racing : GameState.FreeRoam);
            }

            if (CurrentState == GameState.MainMenu) return;

            if (kb.rKey.wasPressedThisFrame && (CurrentState == GameState.FreeRoam || CurrentState == GameState.Racing || CurrentState == GameState.Mission))
                PlayerVehicle.ResetUpright();

            if (kb.mKey.wasPressedThisFrame)
                SetGameState(CurrentState == GameState.WorldMap ? GameState.FreeRoam : GameState.WorldMap);

            if (kb.gKey.wasPressedThisFrame && !RaceManager.IsRaceActive)
                SetGameState(CurrentState == GameState.Garage ? GameState.FreeRoam : GameState.Garage);

            if (kb.bKey.wasPressedThisFrame && !RaceManager.IsRaceActive)
                SetGameState(CurrentState == GameState.Dealership ? GameState.FreeRoam : GameState.Dealership);

            if (kb.fKey.wasPressedThisFrame && _nearbyPoi != null && CurrentState == GameState.FreeRoam)
            {
                switch (_nearbyPoi.poiType)
                {
                    case "PetrolStation":
                        EmpireManager.TryRefuelVehicle(PlayerVehicle, out _);
                        break;
                    case "Garage":
                        SetGameState(GameState.Garage);
                        break;
                    case "Dealership":
                        SetGameState(GameState.Dealership);
                        break;
                    case "RaceStart":
                        HudSystem.OpenRacingModal();
                        break;
                }
            }
        }

        private void HandleStateChanged(GameState state)
        {
            SetGameState(state);
        }

        private void HandleRaceFinished(RaceMode mode, int pos, float time, int reward)
        {
            EmpireManager.AddCredits(reward);
            EmpireManager.AddReputation(RaceManager.LastResult.ReputationEarned);
            SaveSystem.Data.totalRacesCompleted++;
            if (pos == 1) SaveSystem.Data.totalRacesWon++;
            SaveSystem.RecordLeaderboard(mode.ToString(), time, RaceManager.LastResult.DriftScore, PlayerVehicle.VehicleId);
            SaveProgress();
        }

        private void HandleDriftBanked(float score, int credits)
        {
            if (score > SaveSystem.Data.bestDriftScore)
                SaveSystem.Data.bestDriftScore = score;
            if (credits > 0)
                EmpireManager.AddCredits(credits);
        }

        private void OnApplicationQuit()
        {
            SaveProgress();
        }
    }
}
