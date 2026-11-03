using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace WarThunderClone
{
    internal sealed class GameManager : MonoBehaviour
    {
        [Header("Dependencies"), SerializeField] private CursorManager cursorManager;

        [Header("Player"), SerializeField] private GameObject playerAircraft;
        [SerializeField] private Transform spawnPosition;

        [Header("Dummy AAA"), SerializeField] private GameObject dummyAAAPrefab;
        [SerializeField] private Vector3 boundaryStart = new(-5000f, 0f, -5000f), boundaryEnd = new(5000f, 10f, 5000f);
        [Min(0), SerializeField] private int dummyAAACount = 20;

        [Header("Result UI"), SerializeField] private GameObject resultPanel;
        [SerializeField] private Text resultText;
        [SerializeField] private Button restartButton;
        
        private GameObject _spawnedPlayer;
        private AircraftScript _spawnedAircraft;
        private AircraftMouseAim _mouseAim;

        private AircraftCamera _aircraftCamera;
        private bool _gameEnded;

        private void Awake()
        {
            Time.timeScale = 1f;
            resultPanel.SetActive(false);
            restartButton.onClick.AddListener(Restart);

            _spawnedPlayer = Instantiate(playerAircraft,
                                         spawnPosition.position,
                                         spawnPosition.rotation);
            _spawnedAircraft = _spawnedPlayer.GetComponent<AircraftScript>();
            _spawnedAircraft.InstantiateUI();
            
            Camera camera = FindAnyObjectByType<Camera>();
            _aircraftCamera = camera.GetComponent<AircraftCamera>();
            _aircraftCamera.Initialize(_spawnedPlayer.transform);

            _mouseAim = camera.GetComponent<AircraftMouseAim>();
            _mouseAim.Initialize(_spawnedPlayer.transform);
            _spawnedPlayer.GetComponent<AircraftInput>().MouseAim = _mouseAim;

            SpawnDummyAAA();
        }

        private void Update()
        {
            if (_gameEnded)
                return;

            if (_spawnedAircraft.CurrentHealth <= 0f)
            {
                EndGame("You Died");
                return;
            }

            if (FindAnyObjectByType<DummyAAAScript>(FindObjectsInactive.Include) == null)
            {
                EndGame("You Win");
                return;
            }

            if (Input.GetKeyDown(KeyCode.I))
                _mouseAim.enabled = !_mouseAim.enabled;
        }

        private void EndGame(string message)
        {
            _gameEnded = true;
            resultText.text = message;
            resultPanel.SetActive(true);

            _spawnedPlayer.GetComponent<AircraftInput>().enabled = false;
            _mouseAim.enabled = false;
            _aircraftCamera.enabled = false;
            cursorManager.State = CursorState.UI;
            Time.timeScale = 0f;
        }

        private void Restart()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void SpawnDummyAAA()
        {
            Vector3 minimum = Vector3.Min(boundaryStart, boundaryEnd), maximum = Vector3.Max(boundaryStart, boundaryEnd);
            for (int i = 0; i < dummyAAACount; ++i)
            {
                Vector3 position = new(Random.Range(minimum.x, maximum.x),
                                       maximum.y,
                                       Random.Range(minimum.z, maximum.z));

                if (Physics.Raycast(position,
                                    Vector3.down,
                                    out RaycastHit hit,
                                    maximum.y - minimum.y,
                                    Physics.DefaultRaycastLayers,
                                    QueryTriggerInteraction.Ignore))
                    Instantiate(dummyAAAPrefab, hit.point, Quaternion.identity);
            }
        }
    }
}