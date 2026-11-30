using System;
using System.Collections.Generic;
using static System.Linq.Enumerable;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace WarThunderClone
{
    internal sealed class GameManager : Singleton<GameManager>
    {
        private const int Sa6LaunchersPerRadar = 4, GroundSpawnAttempts = 100;
        //m
        private const float Sa6LauncherRadius = 1852f;

        private static readonly AircraftType[] AircraftOrder = (AircraftType[])Enum.GetValues(typeof(AircraftType));

        [Header("Dependencies"), SerializeField] private CursorManager cursorManager = null;

        [Header("Player"), SerializeField] private GameObject playerAircraft = null;
        [SerializeField] private Transform spawnPosition = null;
        [SerializeField] private AircraftSlot[] additionalAircraft = null;
        //m/s
        [Min(0f), SerializeField] private float initialSpeed = 200f;
        private GameObject _spawnedPlayer;
        private AircraftScript _spawnedAircraft;
        private AircraftCamera _aircraftCamera;
        private Transform _playerRoot;
        private readonly Dictionary<AircraftType, AircraftScript> _aircraft = new();
        private AircraftType _currentAircraftType = AircraftType.F_14;
        private AircraftType? _requestedAircraft;
        private float _nextManualSwitchTime;
        internal Rigidbody PlayerRigidbody { get; private set; }

        [Header("Area"), SerializeField, FormerlySerializedAs("zsu232Prefab")] private GameObject zu232Prefab = null;
        [SerializeField] private Sa6Radar sa6RadarPrefab = null;
        [SerializeField] private Sa6Launcher sa6LauncherPrefab = null;
        [SerializeField] private CombatArea[] areas = null;
        [SerializeField] private AircraftSlot[] enemyAircraft = Array.Empty<AircraftSlot>();
        [SerializeField] private AircraftSpottingLabel spottingLabelPrefab = null;
        [SerializeField] private WeaponEngagementCatalog weaponEngagementCatalog = null;
        private WeaponEngagementCatalog WeaponEngagements => weaponEngagementCatalog;
        private readonly List<TargetScript> _spawnedTargets = new();

        private readonly Dictionary<Terrain, Rect> _terrainBounds = new();
        private Vector2 _mapCenter;

        [Header("Objectives UI"), SerializeField] private RectTransform objectivesUi = null;
        [SerializeField] private TMP_Text objectivesText = null, hitReportPrefab = null;
        private readonly Dictionary<AircraftScript, AircraftType> _aircraftTypes = new();
        private int _totalTargets;

        [Header("Result UI"), SerializeField] private GameObject resultPanel = null;
        [SerializeField] private Text resultText = null;
        private bool _gameEnded;

        private readonly List<Transform> _playerProjectiles = new();

        private static Vector3 GetRandomPoint(Bounds bounds) => new(Random.Range(bounds.min.x, bounds.max.x),
                                                                    bounds.max.y,
                                                                    Random.Range(bounds.min.z, bounds.max.z));
        
        private static bool TryGetGround(Vector3 position,
                                         Bounds bounds,
                                         out Vector3 ground,
                                         int layerMask = Physics.DefaultRaycastLayers)
        {
            position.y = bounds.max.y;

            bool hit = Physics.Raycast(position,
                                       Vector3.down,
                                       out RaycastHit raycastHit,
                                       bounds.size.y,
                                       layerMask,
                                       QueryTriggerInteraction.Ignore);
            ground = hit ? raycastHit.point : position;
            return hit;
        }

        //AI
        private static Vector3 GetSa6SpawnPosition(CombatArea area,
                                                   Vector3 center,
                                                   bool isLauncher)
        {
            Bounds bounds = area.Bounds;
            for (int attempt = 0; attempt < GroundSpawnAttempts; ++attempt)
            {
                Vector3 position;
                if (isLauncher)
                {
                    Bounds launcherBounds = bounds;
                    launcherBounds.SetMinMax(Vector3.Max(bounds.min, center - Vector3.one * Sa6LauncherRadius),  Vector3.Min(bounds.max, center + Vector3.one * Sa6LauncherRadius));
                    position = GetRandomPoint(launcherBounds);

                    Vector2 offset = new(position.x - center.x, position.z - center.z);
                    if (offset.sqrMagnitude > Sa6LauncherRadius * Sa6LauncherRadius)
                        continue;
                }
                else
                    position = Vector3.Lerp(GetRandomPoint(bounds),
                                            center,
                                            area.Sa6TargetBias);

                if (TryGetGround(position,
                                 bounds,
                                 out Vector3 ground,
                                 LayerMask.GetMask("World")))
                    return ground;
            }

            throw new InvalidOperationException("Failed to find SA-6 spawn location.");
        }

        private static void HandoffTargetTracks(AircraftScript previous, AircraftScript replacement)
        {
            IrSource[] irSources = replacement.EngineSources;
            foreach (IrSource source in irSources)
                source.Level = replacement.Controls.Throttle;

            RadarReflectionSource previousSource = previous.GetComponent<RadarReflectionSource>(), replacementSource = replacement.GetComponent<RadarReflectionSource>();
            foreach (AircraftRadar radar in FindObjectsByType<AircraftRadar>())
                radar.ReplaceTarget(previousSource, replacementSource);

            foreach (Sa6Radar radar in FindObjectsByType<Sa6Radar>())
                radar.ReplaceTarget(previousSource, replacementSource);
            
            foreach (RadarMissile missile in FindObjectsByType<RadarMissile>())
                missile.ReplaceTarget(previousSource, replacementSource);
            
            foreach (IrSeeker seeker in FindObjectsByType<IrSeeker>())
                seeker.ReplaceTarget(previous.transform, irSources);
        }

        protected override void Awake()
        {
            base.Awake();
            if (Instance != this)
                return;

            Time.timeScale = 1f;
            resultPanel.SetActive(false);
            SpawnPlayerAircraft();
            SpawnAdditionalAircraft();

            _spawnedAircraft.InitializeLoadout(LoadoutManager.GetLoadout(AircraftType.F_14), _playerRoot);
            _spawnedPlayer.GetComponent<AircraftPlayerUi>().SetVisible(true);
            InitializeCamera();

            foreach (CombatArea area in areas)
                SpawnArea(area);

            _totalTargets = _spawnedTargets.Count;
            UpdateBattleStatus();
        }

        private void Start() => CacheTerrainBounds();

        private void FixedUpdate()
        {
            if (_gameEnded)
                return;

            if (_spawnedAircraft.IsDestroyed)
            {
                _requestedAircraft = null;
                SwitchDestroyedAircraft();
                return;
            }

            ReturnPlayerFromOob();

            if (!_requestedAircraft.HasValue)
                return;

            AircraftType aircraftType = _requestedAircraft.Value;
            _requestedAircraft = null;
            if (TrySwitchAircraft(aircraftType))
            {
                const float manualSwitchCooldown = 5f;
                _nextManualSwitchTime = Time.fixedTime + manualSwitchCooldown;
            }
        }

        private void Update()
        {
            if (_gameEnded || _spawnedAircraft.IsDestroyed)
                return;

            UpdateAircraftSwitchInput();
            if (_spawnedTargets.RemoveAll(target => target == null) > 0)
                UpdateBattleStatus();
            if (_spawnedTargets.Count == 0)
                EndGame(GameEndReason.ObjectivesCompleted);
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (areas == null)
                return;

            Gizmos.color = Color.yellow;
            foreach (CombatArea area in areas)
                if (area != null)
                    Gizmos.DrawWireCube(area.Bounds.center, area.Bounds.size);
        }
#endif

        //AI
        private void CacheTerrainBounds()
        {
            Vector2 min = new(float.PositiveInfinity, float.PositiveInfinity), max = min;
            foreach (Terrain terrain in Terrain.activeTerrains)
            {
                Vector3 origin = terrain.GetPosition(), size = terrain.terrainData.size;
                Rect bounds = new(new Vector2(origin.x, origin.z), new Vector2(size.x, size.z));
                _terrainBounds.Add(terrain, bounds);
                
                min = Vector2.Min(min, bounds.min);
                max = Vector2.Max(max, bounds.max);
            }
            
            _mapCenter = (min + max) * 0.5f;
        }

        //AI
        private void ReturnPlayerFromOob()
        {
            Vector3 position = PlayerRigidbody.position;
            Vector2 horizontalPosition = new(position.x, position.z);
            if (_terrainBounds.Values.Any(bounds => bounds.Contains(horizontalPosition)))
                return;
            
            const float returnDistance = 18520f;
            horizontalPosition = Vector2.MoveTowards(horizontalPosition,
                                                     _mapCenter,
                                                     returnDistance);
            position.x = horizontalPosition.x;
            position.z = horizontalPosition.y;
            foreach (Terrain terrain in
                     from entry
                         in _terrainBounds
                     let terrain = entry.Key
                     where entry.Value.Contains(horizontalPosition)
                     select terrain)
            {
                const float minimumGroundClearance = 50f;
                float groundHeight = terrain.SampleHeight(position) + terrain.GetPosition().y;
                position.y = Mathf.Max(position.y, groundHeight + minimumGroundClearance);
                break;
            }

            FlightState state = _spawnedAircraft.CaptureFlightState();
            state.Position = position;
            _spawnedAircraft.ApplyFlightState(state);
        }

        private void SpawnPlayerAircraft()
        {
            _playerRoot = new GameObject("Player").transform;

            _spawnedPlayer = Instantiate(playerAircraft,
                                         spawnPosition.position,
                                         spawnPosition.rotation,
                                         _playerRoot);
            _spawnedAircraft = _spawnedPlayer.GetComponent<AircraftScript>();
            _spawnedPlayer.GetComponent<RadarReflectionSource>().Iff = Iff.Blufor;
            PlayerRigidbody = _spawnedPlayer.GetComponent<Rigidbody>();
            _spawnedAircraft.ApplyFlightState(new FlightState
            {
                Position = spawnPosition.position,
                Rotation = spawnPosition.rotation,
                Velocity = spawnPosition.forward * initialSpeed,
                Throttle = 1f
            });
            _aircraft.Add(AircraftType.F_14, _spawnedAircraft);
            _aircraftTypes.Add(_spawnedAircraft, AircraftType.F_14);
        }

        private void SpawnAdditionalAircraft()
        {
            Transform aircraftBuffer = new GameObject("Aircraft Buffer").transform;
            aircraftBuffer.SetParent(_playerRoot, false);
            aircraftBuffer.gameObject.SetActive(false);
            foreach (AircraftSlot slot in additionalAircraft)
            {
                if (slot.Prefab == null || slot.Aircraft == AircraftType.F_14)
                    continue;

                AircraftScript aircraft = Instantiate(slot.Prefab, aircraftBuffer);
                aircraft.GetComponent<RadarReflectionSource>().Iff = Iff.Blufor;
                _aircraft.Add(slot.Aircraft, aircraft);
                _aircraftTypes.Add(aircraft, slot.Aircraft);

                aircraft.gameObject.SetActive(false);
                aircraft.transform.SetParent(_playerRoot, false);
            }
            Destroy(aircraftBuffer.gameObject);
        }

        private void InitializeCamera()
        {
            Camera camera = FindAnyObjectByType<Camera>();
            _aircraftCamera = camera.GetComponent<AircraftCamera>();
            _aircraftCamera.Initialize(_spawnedPlayer.transform);
        }

        private void SpawnArea(CombatArea area)
        {
            Bounds bounds = area.Bounds;

            Vector3 targetPosition = GetRandomPoint(bounds);
            if (TryGetGround(targetPosition,
                             bounds,
                             out Vector3 targetGround))
            {
                targetPosition = targetGround;
                _spawnedTargets.Add(Instantiate(area.TargetPrefab,
                                                targetPosition,
                                                Quaternion.identity));
            }

            int count = Random.Range(area.MinZu232Count, area.MaxZu232Count + 1);
            for (int i = 0; i < count; ++i)
            {
                Vector3 position = Vector3.Lerp(GetRandomPoint(bounds),
                                                targetPosition,
                                                area.Zu232TargetBias);
                if (TryGetGround(position,
                                 bounds,
                                 out Vector3 ground))
                    Instantiate(zu232Prefab,
                                ground,
                                Quaternion.identity);
            }

            SpawnSa6(area, targetPosition);
            SpawnAircraft(area);
        }

        private void SpawnSa6(CombatArea area, Vector3 targetPosition)
        {
            if (area.Sa6Count <= 0)
                return;

            GameObject group = new($"{area.name} SA-6");
            group.SetActive(false);
            try
            {
                for (int i = 0; i < area.Sa6Count; ++i)
                {
                    Vector3 radarPosition = GetSa6SpawnPosition(area,
                                                                targetPosition,
                                                                false);
                    Sa6Radar radar = Instantiate(sa6RadarPrefab,
                                                 radarPosition,
                                                 Quaternion.identity,
                                                 group.transform);
                    for (int launcherIndex = 0; launcherIndex < Sa6LaunchersPerRadar; ++launcherIndex)
                    {
                        Vector3 launcherPosition = GetSa6SpawnPosition(area,
                                                                       radarPosition,
                                                                       true);
                        Sa6Launcher launcher = Instantiate(sa6LauncherPrefab,
                                                           launcherPosition,
                                                           Quaternion.identity,
                                                           group.transform);
                        radar.Launchers.Add(launcher);
                    }
                }

                group.SetActive(true);
            }
            catch
            {
                Destroy(group);
                throw;
            }
        }

        private void SpawnAircraft(CombatArea area)
        {
            int count = Random.Range(area.MinAircraftCount, area.MaxAircraftCount + 1);
            if (count == 0)
                return;
            
            List<AircraftSlot> candidates = enemyAircraft.Where(slot => area.AllowsAircraft(slot.Aircraft)).ToList();

            if (candidates.Count == 0)
                return;

            Transform aircraftRoot = new GameObject($"{area.name} AI").transform;
            Bounds bounds = area.Bounds;
            for (int i = 0; i < count; i++)
            {
                const float minimumAircraftAltitude = 1524f, maximumAircraftAltitude = 9144f;
                Vector3 position = new(Random.Range(bounds.min.x, bounds.max.x),
                                       Random.Range(minimumAircraftAltitude, maximumAircraftAltitude),
                                       Random.Range(bounds.min.z, bounds.max.z));
                Quaternion rotation = Quaternion.Euler(0f,
                                                       Random.Range(0f, 360f),
                                                       0f);
                AircraftSlot slot = candidates[Random.Range(0, candidates.Count)];
                AircraftScript aircraft = Instantiate(slot.Prefab,
                                                      position,
                                                      rotation,
                                                      aircraftRoot);
                aircraft.GetComponent<RadarReflectionSource>().Iff = Iff.Redfor;
                _aircraftTypes.Add(aircraft, slot.Aircraft);
                aircraft.InitializeLoadout(area.GetAiLoadout(slot.Aircraft));
                aircraft.ApplyFlightState(new FlightState
                {
                    Position = position,
                    Rotation = rotation,
                    Velocity = rotation * Vector3.forward * initialSpeed,
                    Throttle = 1f
                });
                aircraft.GetComponent<AircraftAiController>().StartPatrol(area.GetRandomPatrolLegLength());
                aircraft.GetComponent<AircraftAiEngagement>().Initialize(WeaponEngagements);
                
                AircraftSpottingLabel spottingLabel = Instantiate(spottingLabelPrefab, aircraft.transform);
                spottingLabel.Initialize(aircraft,
                                         slot.Aircraft,
                                         this,
                                         _aircraftCamera.transform);
            }
        }

        //AI
        private bool TrySwitchAircraft(AircraftType aircraftType)
        {
            if (!_aircraft.TryGetValue(aircraftType, out AircraftScript next))
                return false;

            bool unavailableAircraft = next == _spawnedAircraft || next.IsDestroyed;
            if (unavailableAircraft)
                return false;

            AircraftScript previous = _spawnedAircraft;
            FlightState flightState = previous.CaptureFlightState();
            AircraftInput previousInput = _spawnedPlayer.GetComponent<AircraftInput>();
            _spawnedAircraft.FireWeaponStop();
            previousInput.ClearWeaponCommands();

            _spawnedAircraft.Radar.ClearMissileLinks();
            _spawnedPlayer.SetActive(false);

            next.gameObject.SetActive(true);
            next.InitializeLoadout(LoadoutManager.GetLoadout(aircraftType), _playerRoot);
            next.ApplyFlightState(flightState);

            AircraftInput input = next.GetComponent<AircraftInput>();
            input.ClearWeaponCommands();

            _spawnedAircraft = next;
            _spawnedPlayer = next.gameObject;
            _currentAircraftType = aircraftType;

            PlayerRigidbody = next.GetComponent<Rigidbody>();
            Physics.SyncTransforms();
            HandoffTargetTracks(previous, next);

            RefreshPlayerWeaponCollisions();

            next.GetComponent<AircraftPlayerUi>().SetVisible(true);
            _aircraftCamera.SetTarget(next.transform);
            return true;
        }

        private void SwitchDestroyedAircraft()
        {
            int currentIndex = Array.IndexOf(AircraftOrder, _currentAircraftType);
            for (int i = 1; i < AircraftOrder.Length; ++i)
            {
                AircraftType type = AircraftOrder[(currentIndex + i) % AircraftOrder.Length];
                if (TrySwitchAircraft(type))
                    return;
            }

            EndGame(GameEndReason.AllAircraftLost);
        }

        //AI
        private void RefreshPlayerWeaponCollisions()
        {
            _spawnedAircraft.RefreshWeaponCollisions();
            _playerProjectiles.RemoveAll(projectile => projectile == null);

            Collider[] aircraftColliders = _spawnedPlayer.GetComponentsInChildren<Collider>();
            foreach (Transform projectile in _playerProjectiles)
                ProjectileCollisions.IgnoreOwner(projectile, aircraftColliders);
        }

        private void UpdateAircraftSwitchInput()
        {
            if (GameInput.Aircraft1.WasPressedThisFrame())
                RequestAircraftSwitch(AircraftType.F_14);
            else if (GameInput.Aircraft2.WasPressedThisFrame())
                RequestAircraftSwitch(AircraftType.MiG_29);
            else if (GameInput.Aircraft3.WasPressedThisFrame())
                RequestAircraftSwitch(AircraftType.F_16);
            else if (GameInput.Aircraft4.WasPressedThisFrame())
                RequestAircraftSwitch(AircraftType.F_15);
        }

        private void RequestAircraftSwitch(AircraftType aircraft)
        {
            bool switchCooldownElapsed = Time.time >= _nextManualSwitchTime;
            if (!switchCooldownElapsed)
                return;

            bool hasAircraft = _aircraft.TryGetValue(aircraft, out AircraftScript available);
            if (hasAircraft && !available.IsDestroyed)
                _requestedAircraft = aircraft;
        }

        private void UpdateBattleStatus() => objectivesText.text = $"HVT Destroyed {_totalTargets - _spawnedTargets.Count} / {_totalTargets}";

        internal void OnAircraftHit(Transform owner,
                                    WeaponType weapon,
                                    AircraftScript target)
        {
            if (_gameEnded)
                return;

            string attacker = owner == _playerRoot ? "Player" : "Enemy";
            TMP_Text report = Instantiate(hitReportPrefab, objectivesUi);
            report.text = $"{attacker} {weapon} {_aircraftTypes[target]}";

            const float reportLifetimeSeconds = 5f;
            Destroy(report.gameObject, reportLifetimeSeconds);
        }

        private void EndGame(GameEndReason reason)
        {
            _gameEnded = true;
            
            resultText.text = reason switch
            {
                GameEndReason.ObjectivesCompleted => "You Win",
                GameEndReason.AllAircraftLost => "Shot Down",
                GameEndReason.GroundCollision => "Ground Collision",
                _ => resultText.text
            };
            resultPanel.SetActive(true);

            _spawnedPlayer.GetComponent<AircraftInput>().enabled = false;
            _aircraftCamera.enabled = false;
            cursorManager.State = CursorState.UI;
            Time.timeScale = 0f;
        }

        internal void OnGroundCollision(AircraftScript aircraft)
        {
            if (_gameEnded || aircraft != _spawnedAircraft)
                return;

            aircraft.CurrentHealth = 0f;
            EndGame(GameEndReason.GroundCollision);
        }

        //AI
        internal void RegisterProjectile(Transform projectile, Transform owner)
        {
            ProjectileCollisions.IgnoreOwner(projectile, owner);

            if (owner != _playerRoot)
                return;

            _playerProjectiles.Add(projectile);
            if (projectile.TryGetComponent<WeaponScript>(out _))
                _aircraftCamera.SetLatestOrdnance(projectile);
        }

        public void ToMainMenu() => SceneManager.LoadScene("MainMenu");

        public void Restart()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}