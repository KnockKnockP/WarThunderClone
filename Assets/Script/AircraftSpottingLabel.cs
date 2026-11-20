using TMPro;
using UnityEngine;

namespace WarThunderClone
{
    internal sealed class AircraftSpottingLabel : MonoBehaviour
    {
        private static readonly float SpottingRange = UnitConvertor.NauticalMilesToMetres(5f);

        [SerializeField] private TextMeshPro label = null;
        [Min(0f), SerializeField] private float labelOffset = 7f, labelScale = 0.0015f;

        private AircraftScript _aircraft;
        private GameManager _gameManager;
        private Transform _camera;

        private void LateUpdate()
        {
            Vector3 position = _aircraft.transform.position;
            bool visible = !_aircraft.IsDestroyed && (position - _gameManager.PlayerRigidbody.transform.position).sqrMagnitude <= SpottingRange * SpottingRange;
            label.enabled = visible;
            if (!visible)
                return;

            Vector3 labelPosition = position + Vector3.up * labelOffset;
            transform.SetPositionAndRotation(labelPosition, _camera.rotation);
            transform.localScale = Vector3.one * (Vector3.Distance(labelPosition, _camera.position) * labelScale);
        }

        internal void Initialize(AircraftScript aircraft,
                                 AircraftType aircraftType,
                                 GameManager gameManager,
                                 Transform camera)
        {
            _aircraft = aircraft;
            _gameManager = gameManager;
            _camera = camera;
            
            label.text = aircraftType.ToString();
            label.enabled = false;
        }
    }
}