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
        [Header("Dependencies"), SerializeField] private CursorManager cursorManager;

        [Header("Player"), SerializeField] private GameObject playerAircraft;
        [SerializeField] private Transform spawnPosition;

        [Header("Area"), SerializeField] private GameObject dummyAAAPrefab;
        [SerializeField] private Area[] areas;

        [Header("Result UI"), SerializeField] private GameObject resultPanel;
        [SerializeField] private Text resultText;
        
        [Serializable]
        private sealed class Area
        {
            public BoxCollider bounds;
            public TargetScript targetPrefab;
            
            [Min(0)] public int minDummyAAACount, maxDummyAAACount;
            [Range(0f, 1f)] public float dummyAAATargetBias;
        }

        private GameObject _spawnedPlayer;
        private AircraftScript _spawnedAircraft;

        private AircraftCamera _aircraftCamera;
        private bool _gameEnded;
        private readonly List<TargetScript> _spawnedTargets = new();

        internal Rigidbody PlayerRigidbody { get; private set; }

        protected override void Awake()
        {
            base.Awake();
            if (Instance != this)
                return;

            Time.timeScale = 1f;
            resultPanel.SetActive(false);

            LoadoutManager manager = LoadoutManager.Instance;
            AircraftLoadoutDefinition loadout = manager.GetLoadout(AircraftType.F_14);

            _spawnedPlayer = Instantiate(playerAircraft,
                                         spawnPosition.position,
                                         spawnPosition.rotation);
            _spawnedAircraft = _spawnedPlayer.GetComponent<AircraftScript>();
            PlayerRigidbody = _spawnedPlayer.GetComponent<Rigidbody>();
            _spawnedAircraft.InitializeLoadout(loadout);
            _spawnedAircraft.InstantiateUI();
            
            Camera camera = FindAnyObjectByType<Camera>();
            _aircraftCamera = camera.GetComponent<AircraftCamera>();
            _aircraftCamera.Initialize(_spawnedPlayer.transform);

            foreach (Area area in areas)
                SpawnArea(area);
        }

        private void Update()
        {
            if (_gameEnded)
                return;

            _spawnedTargets.RemoveAll(target => target == null);
            if (_spawnedTargets.Count == 0)
                EndGame("You Win");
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