using UnityEngine;

namespace WarThunderClone
{
    internal sealed class AircraftPlayerUi : MonoBehaviour
    {
        [Header("Dependencies"), SerializeField] private AircraftScript aircraft = null;
        [SerializeField] private AircraftControls controls = null;

        [Header("Displays"), SerializeField] private AircraftTelemetry telemetryPrefab = null;
        [SerializeField] private AircraftHUD hudPrefab = null;
        [SerializeField] private AircraftHmd hmdPrefab = null;
        [SerializeField] private RadarDisplay radarDisplayPrefab = null;
        [SerializeField] private WesternRwrDisplay rwrDisplayPrefab = null;
        [SerializeField] private Spo15LmRwrDisplay spo15DisplayPrefab = null;
        private AircraftTelemetry _telemetry;
        private AircraftHUD _hud;
        private AircraftHmd _hmd;
        private RadarDisplay _radarDisplay;
        private WesternRwrDisplay _rwrDisplay;
        private Spo15LmRwrDisplay _spo15Display;
        internal Vector3 RadarAimDirection => _hmd != null && _hmd.IsVisible ? _hmd.AimDirection : aircraft.transform.forward;

        private void LateUpdate()
        {
            if (_telemetry != null)
                _telemetry.SetData(aircraft, controls.Throttle);
        }

        private void OnDisable() => SetVisible(false);

        private void OnDestroy()
        {
            if (_telemetry != null)
                Destroy(_telemetry.gameObject);

            if (_hud != null)
                Destroy(_hud.gameObject);

            if (_hmd != null)
                Destroy(_hmd.gameObject);

            if (_radarDisplay != null)
                Destroy(_radarDisplay.gameObject);

            if (_rwrDisplay != null)
                Destroy(_rwrDisplay.gameObject);

            if (_spo15Display != null)
                Destroy(_spo15Display.gameObject);
        }

        internal void SetVisible(bool visible)
        {
            if (visible)
                InstantiateUI();
            else
            {
                if (_telemetry != null)
                    _telemetry.gameObject.SetActive(false);

                if (_hud != null)
                    _hud.gameObject.SetActive(false);

                if (_hmd != null)
                    _hmd.gameObject.SetActive(false);

                if (_radarDisplay != null)
                    _radarDisplay.gameObject.SetActive(false);

                if (_rwrDisplay != null)
                    _rwrDisplay.gameObject.SetActive(false);

                if (_spo15Display != null)
                    _spo15Display.gameObject.SetActive(false);
            }
        }

        private void InstantiateUI()
        {
            if (_telemetry == null)
                _telemetry = Instantiate(telemetryPrefab);

            if (hmdPrefab != null && _hmd == null)
            {
                _hmd = Instantiate(hmdPrefab);
                _hmd.Initialize(aircraft);
            }

            if (_hud == null)
            {
                _hud = Instantiate(hudPrefab);
                _hud.Initialize(aircraft, _hmd);
            }

            if (_radarDisplay == null)
            {
                _radarDisplay = Instantiate(radarDisplayPrefab);
                _radarDisplay.Initialize(aircraft);
            }

            if (_rwrDisplay == null && aircraft.Rwr is WesternRwr westernRwr)
            {
                _rwrDisplay = Instantiate(rwrDisplayPrefab);
                _rwrDisplay.Initialize(westernRwr);
            }

            if (_spo15Display == null && aircraft.Rwr is Spo15LmRwrReceiver spo15)
            {
                _spo15Display = Instantiate(spo15DisplayPrefab);
                _spo15Display.Initialize(spo15);
            }

            _telemetry.gameObject.SetActive(true);
            _hud.gameObject.SetActive(true);

            if (_hmd != null)
                _hmd.gameObject.SetActive(true);

            _radarDisplay.gameObject.SetActive(true);

            if (_rwrDisplay != null)
                _rwrDisplay.gameObject.SetActive(true);

            if (_spo15Display != null)
                _spo15Display.gameObject.SetActive(true);

            _telemetry.SetData(aircraft, controls.Throttle);
        }
    }
}