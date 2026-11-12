using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace WarThunderClone
{
    internal sealed class GameManager : Singleton<GameManager>
    {
        [Serializable]
        private struct AircraftSlot
        {
            public AircraftType aircraft;
            public AircraftScript prefab;
        }
        
        [Serializable]
        private sealed class Area
        {
            public BoxCollider bounds;
            public TargetScript targetPrefab;
            
            [Min(0)] public int minDummyAAACount, maxDummyAAACount;
            [Range(0f, 1f)] public float dummyAAATargetBias;
        }
        
        [Header("Dependencies"), SerializeField] private CursorManager cursorManager;

        [Header("Player"), SerializeField] private GameObject playerAircraft;
        [SerializeField] private Transform spawnPosition;
        [SerializeField] private AircraftSlot[] additionalAircraft = Array.Empty<AircraftSlot>();

        [Header("Area"), SerializeField] private GameObject dummyAAAPrefab;
        [SerializeField] private Area[] areas;

        [Header("Result UI"), SerializeField] private GameObject resultPanel;
        [SerializeField] private Text resultText;

        private GameObject _spawnedPlayer;
        private AircraftScript _spawnedAircraft;

        private AircraftCamera _aircraftCamera;
        private bool _gameEnded;
        private readonly List<TargetScript> _spawnedTargets = new();
        
        private Transform _playerRoot;
        private readonly Dictionary<AircraftType, AircraftScript> _aircraft = new();
        private AircraftType? _requestedAircraft;
        
        private readonly List<Transform> _playerProjectiles = new();

        internal Rigidbody PlayerRigidbody { get; private set; }

        protected override void Awake()
        {
            base.Awake();
            if (Instance != this)
                return;

            Time.timeScale = 1f;
            resultPanel.SetActive(false);

            LoadoutManager manager = LoadoutManager.Instance;
            SpawnPlayerAircraft();
            SpawnAdditionalAircraft();

            _spawnedAircraft.InitializeLoadout(manager.GetLoadout(AircraftType.F_14), _playerRoot);
            _spawnedAircraft.InstantiateUI();
            InitializeCamera();

            foreach (Area area in areas)
                SpawnArea(area);
        }

        private void Update()
        {
            if (_gameEnded)
                return;

            UpdateAircraftSwitchInput();
            _spawnedTargets.RemoveAll(target => target == null);
            if (_spawnedTargets.Count == 0)
                EndGame("You Win");
        }
        
        private void FixedUpdate()
        {
            if (_gameEnded || !_requestedAircraft.HasValue)
                return;

            AircraftType aircraftType = _requestedAircraft.Value;
            _requestedAircraft = null;
            SwitchAircraft(aircraftType);
        }
        
        private void UpdateAircraftSwitchInput()
        {
            if (Input.GetKeyDown(KeyCode.Alpha1))
                RequestAircraftSwitch(AircraftType.F_14);
            else if (Input.GetKeyDown(KeyCode.Alpha2))
                RequestAircraftSwitch(AircraftType.MiG_29);
            else if (Input.GetKeyDown(KeyCode.Alpha3))
                RequestAircraftSwitch(AircraftType.F_16);
            else if (Input.GetKeyDown(KeyCode.Alpha4))
                RequestAircraftSwitch(AircraftType.F_15);
        }
        
        private void SpawnPlayerAircraft()
        {
            _playerRoot = new GameObject("Player").transform;

            _spawnedPlayer = Instantiate(playerAircraft,
                                         spawnPosition.position,
                                         spawnPosition.rotation,
                                         _playerRoot);
            _spawnedAircraft = _spawnedPlayer.GetComponent<AircraftScript>();
            PlayerRigidbody = _spawnedPlayer.GetComponent<Rigidbody>();
            _aircraft.Add(AircraftType.F_14, _spawnedAircraft);
        }

        private void SpawnAdditionalAircraft()
        {
            Transform aircraftBuffer = new GameObject("Aircraft Buffer").transform;
            aircraftBuffer.SetParent(_playerRoot, false);
            aircraftBuffer.gameObject.SetActive(false);
            foreach (AircraftSlot slot in additionalAircraft)
            {
                if (slot.prefab == null || slot.aircraft == AircraftType.F_14)
                    continue;

                AircraftScript aircraft = Instantiate(slot.prefab, aircraftBuffer);
                _aircraft.Add(slot.aircraft, aircraft);
                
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

        private void SwitchAircraft(AircraftType aircraftType)
        {
            AircraftScript next = _aircraft[aircraftType];
            if (next == null || next == _spawnedAircraft)
                return;

            FlightState flightState = _spawnedAircraft.CaptureFlightState();
            AircraftInput previousInput = _spawnedPlayer.GetComponent<AircraftInput>();
            Vector3 stick = previousInput.Stick;
            
            _spawnedAircraft.FireWeaponStop();
            previousInput.ClearWeaponCommands();
            
            _spawnedAircraft.SetUIVisible(false);
            _spawnedPlayer.SetActive(false);

            next.gameObject.SetActive(true);
            next.InitializeLoadout(LoadoutManager.Instance.GetLoadout(aircraftType), _playerRoot);
            next.ApplyFlightState(flightState);
            
            AircraftInput input = next.GetComponent<AircraftInput>();
            input.ClearWeaponCommands();
            input.Stick = stick;

            _spawnedAircraft = next;
            _spawnedPlayer = next.gameObject;
            
            PlayerRigidbody = next.GetComponent<Rigidbody>();
            Physics.SyncTransforms();
            
            RefreshPlayerWeaponCollisions();
            
            next.SetUIVisible(true);
            _aircraftCamera.SetTarget(next.transform);
        }

        internal void RequestAircraftSwitch(AircraftType aircraft)
        {
            if (!_gameEnded && _aircraft.ContainsKey(aircraft))
                _requestedAircraft = aircraft;
        }

        internal void RegisterProjectile(Transform projectile, Transform owner)
        {
            ProjectileCollisions.IgnoreOwner(projectile, owner);

            if (owner != _playerRoot)
                return;

            _playerProjectiles.Add(projectile);
        }

        private void RefreshPlayerWeaponCollisions()
        {
            _spawnedAircraft.RefreshWeaponCollisions();
            _playerProjectiles.RemoveAll(projectile => projectile == null);
            
            Collider[] aircraftColliders = _spawnedPlayer.GetComponentsInChildren<Collider>();
            foreach (Transform projectile in _playerProjectiles)
                ProjectileCollisions.IgnoreOwner(projectile, aircraftColliders);
        }

        private void EndGame(string message)
        {
            _gameEnded = true;
            resultText.text = message;
            resultPanel.SetActive(true);

            _spawnedPlayer.GetComponent<AircraftInput>().enabled = false;
            _aircraftCamera.enabled = false;
            cursorManager.State = CursorState.UI;
            Time.timeScale = 0f;
        }

        public void ToMainMenu() => SceneManager.LoadScene("MainMenu");

        public void Restart()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void SpawnArea(Area area)
        {
            Bounds bounds = area.bounds.bounds;
            area.bounds.enabled = false;

            Vector3 targetPosition = GetRandomPoint(bounds);
            if (TryGetGround(targetPosition,
                             bounds,
                             out Vector3 targetGround))
            {
                targetPosition = targetGround;
                _spawnedTargets.Add(Instantiate(area.targetPrefab,
                                                targetPosition,
                                                Quaternion.identity));
            }

            int count = Random.Range(area.minDummyAAACount, area.maxDummyAAACount + 1);
            for (int i = 0; i < count; ++i)
            {
                Vector3 position = Vector3.Lerp(GetRandomPoint(bounds),
                                                targetPosition,
                                                area.dummyAAATargetBias);
                if (TryGetGround(position,
                                 bounds,
                                 out Vector3 ground))
                    Instantiate(dummyAAAPrefab,
                                ground,
                                Quaternion.identity);
            }
        }

        private static Vector3 GetRandomPoint(Bounds bounds) => new(Random.Range(bounds.min.x, bounds.max.x),
                                                                    bounds.max.y,
                                                                    Random.Range(bounds.min.z, bounds.max.z));

        private static bool TryGetGround(Vector3 position,
                                         Bounds bounds,
                                         out Vector3 ground)
        {
            position.y = bounds.max.y;
            
            bool hit = Physics.Raycast(position,
                                       Vector3.down,
                                       out RaycastHit raycastHit,
                                       bounds.size.y,
                                       Physics.DefaultRaycastLayers,
                                       QueryTriggerInteraction.Ignore);
            ground = hit ? raycastHit.point : position;
            return hit;
        }
    }
}