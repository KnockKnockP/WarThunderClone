using System.Collections.Generic;
using static System.Linq.Enumerable;
using UnityEngine;

namespace WarThunderClone
{
    internal sealed class AircraftAiEngagement : MonoBehaviour
    {
        [Header("Dependencies"), SerializeField] private AircraftScript aircraft = null;
        [SerializeField] private AircraftAiController controller = null;
        [SerializeField] private GameObject burningEffectPrefab = null;
        [SerializeField] private Explosion groundImpactExplosionPrefab = null;
        private WeaponEngagementCatalog _catalog;
        private readonly List<WeaponEngagementRanges> _availableRanges = new();
        private readonly Dictionary<RadarReflectionSource, AiTargetObservation> _observations = new();
        private RadarMissile _supportedMissile;
        private Missile _lastLaunchedMissile;
        private float _postLaunchCooldownUntil, _nextReleaseAttempt;

        private readonly HashSet<IrMissile> _detectedIrMissiles = new();
        private int _remainingFlares;
        private float _nextFlareTime;

        private readonly List<RwrContact> _launchWarnings = new();
        private RwrContact _defenseContact;
        private Vector3 _defenseDirection;
        private double _defenseReceptionTime;
        private float _nextChaffTime;
        private float _defenseBearing, _defenseAltitude;
        private bool _notching;

        private void FixedUpdate()
        {
            if (aircraft.IsDestroyed)
            {
                CreateWreck();
                return;
            }

            aircraft.Reload(true);
            UpdateFlareDefense();

            if (UpdateDefense())
                return;

            CollectObservations();
            AircraftRadar radar = aircraft.Radar;
            bool supportingMissile = _supportedMissile is SemiActiveRadarMissile { NeedsIllumination: true } &&
                                     radar.Mode == RadarMode.Stt &&
                                     radar.AcquiredReturn.HasValue;
            if (supportingMissile && radar.Transmitter.IsIlluminating)
            {
                controller.SetPursuitDestination(radar.AcquiredReturn.Value.Position);
                return;
            }

            _supportedMissile = null;
            _catalog.GetAvailableRanges(aircraft, _availableRanges);
            if (!TryFindTarget(out RadarReflectionSource target, out AiTargetObservation observation))
            {
                controller.SetPursuitDestination(null);
                if (radar.Mode == RadarMode.Stt)
                    radar.BreakLock();
                
                return;
            }

            controller.SetPursuitDestination(observation.Position);
            
            float now = Time.fixedTime;
            bool canAttemptRelease = now >= _nextReleaseAttempt, previousShotComplete = _lastLaunchedMissile == null || now >= _postLaunchCooldownUntil;
            if (canAttemptRelease && previousShotComplete)
                UpdateWeaponEmployment(target, observation);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!enabled || collision.gameObject.layer != LayerMask.NameToLayer("World"))
                return;

            aircraft.CurrentHealth = 0f;
            CreateWreck().Settle(collision);
        }

        private void OnDisable()
        {
            _detectedIrMissiles.Clear();
            _remainingFlares = 0;
            _launchWarnings.Clear();
            _defenseContact = null;
            controller.SetPursuitDestination(null);
        }

        internal void Initialize(WeaponEngagementCatalog catalog)
        {
            _catalog = catalog;
            enabled = true;
        }

        private void UpdateFlareDefense()
        {
            const float detectionRange = 3704f;
            Vector3 position = aircraft.transform.position;
            _detectedIrMissiles.RemoveWhere(missile => missile == null);
            
            foreach (IrSource source in IrSource.ActiveSources)
            {
                if ((source.transform.position - position).sqrMagnitude > detectionRange * detectionRange)
                    continue;

                IrMissile missile = source.GetComponentInParent<IrMissile>();
                if (missile == null ||
                    !missile.Launched ||
                    missile.Owner == aircraft.transform ||
                    !_detectedIrMissiles.Add(missile))
                    continue;

                const float flareProbability = 0.5f, flareFraction = 0.25f;
                if (Random.value >= flareProbability)
                    continue;

                if (_remainingFlares == 0)
                    _nextFlareTime = Time.fixedTime;

                _remainingFlares += Mathf.CeilToInt(aircraft.FlareCapacity * flareFraction);
            }

            _remainingFlares = Mathf.Min(_remainingFlares, aircraft.FlareCount);
            if (_remainingFlares == 0 ||
                aircraft.IsReloading ||
                Time.fixedTime < _nextFlareTime)
                return;

            aircraft.DispenseFlare();
            --_remainingFlares;

            const float flareInterval = 0.1f;
            _nextFlareTime = Time.fixedTime + flareInterval;
        }

        private bool UpdateDefense()
        {
            RwrReceiver rwr = aircraft.Rwr;
            _launchWarnings.RemoveAll(contact => contact.Assessment.State != RwrThreatState.Launch || !rwr.Contacts.Contains(contact));
            foreach (RwrContact contact in rwr.Contacts)
                if (contact.Assessment.State == RwrThreatState.Launch && !_launchWarnings.Contains(contact))
                    _launchWarnings.Add(contact);

            if (_launchWarnings.Count == 0)
            {
                _defenseContact = null;
                return false;
            }

            RwrContact warning = _launchWarnings[0];
            bool newWarning = warning != _defenseContact;
            if (newWarning)
            {
                _defenseContact = warning;

                const float notchingProbability = 0.5f;
                _notching = Random.value < notchingProbability;
                _defenseAltitude = aircraft.transform.position.y;
                _nextChaffTime = Time.fixedTime;
                
                float notchBearing = rwr.GetReportedBearing(warning.Direction.x) <= 180f ? 90f : 270f;
                _defenseBearing = _notching ? notchBearing : 180f;
                
                aircraft.FireWeaponStop();
            }

            if (newWarning || warning.LastReceptionTime != _defenseReceptionTime)
            {
                _defenseDirection = rwr.transform.TransformDirection(RadarMath.GetGimbalRotation(warning.Direction) * Vector3.forward);
                _defenseReceptionTime = warning.LastReceptionTime;
            }

            float reportedBearing = rwr.GetReportedBearing(RadarMath.GetGimbalAngles(rwr.transform.InverseTransformDirection(_defenseDirection)).x),
                  turn = Mathf.DeltaAngle(_defenseBearing, reportedBearing);
            
            const float defenseDistance = 5000f;
            Vector3 heading = Quaternion.AngleAxis(turn, Vector3.up) * Vector3.ProjectOnPlane(aircraft.transform.forward, Vector3.up).normalized,
                    destination = aircraft.transform.position + heading * defenseDistance;
            destination.y = _defenseAltitude;
            controller.SetPursuitDestination(destination);
            
            const float establishedBearingTolerance = 5f;
            bool shouldDispenseChaff = _notching && Mathf.Abs(turn) <= establishedBearingTolerance;
            if (shouldDispenseChaff && Time.fixedTime >= _nextChaffTime)
            {
                aircraft.DispenseChaff();
                
                const float chaffInterval = 0.25f;
                _nextChaffTime = Time.fixedTime + chaffInterval;
            }

            return true;
        }

        private AircraftWreck CreateWreck()
        {
            controller.enabled = false;
            aircraft.Radar.enabled = false;
            aircraft.Rwr.enabled = false;
            aircraft.GetComponent<RadarReflectionSource>().enabled = false;
            foreach (IrSource source in aircraft.GetComponentsInChildren<IrSource>())
                source.enabled = false;

            aircraft.DisableFlight();
            
            AircraftWreck wreck = aircraft.gameObject.AddComponent<AircraftWreck>();
            wreck.Initialize(aircraft.GetComponent<Rigidbody>(),
                             burningEffectPrefab,
                             groundImpactExplosionPrefab);
            enabled = false;
            return wreck;
        }

        private bool TryFindTarget(out RadarReflectionSource target, out AiTargetObservation observation)
        {
            target = null;
            observation = default;
            
            Vector3 position = aircraft.transform.position;
            float nearestDistance = float.PositiveInfinity;
            foreach (KeyValuePair<RadarReflectionSource, AiTargetObservation> contact in _observations)
            {
                float distance = Vector3.Distance(contact.Value.Position, position);
                if (distance > nearestDistance || !CanEngage(contact.Key, distance))
                    continue;

                nearestDistance = distance;
                target = contact.Key;
                observation = contact.Value;
            }

            return target != null;
        }

        private bool CanEngage(RadarReflectionSource target, float distance)
        {
            foreach (WeaponEngagementRanges range in _availableRanges)
            {
                if (distance <= range.EngagementRange)
                    return true;

                bool canOverrideRange = range.OverrideRanges && distance <= range.EmploymentRange;
                if (!canOverrideRange)
                    continue;

                bool hasTrackedIrTarget = aircraft.GetNextWeapon(range.Weapon) is IrMissile missile && missile.Seeker.IsTracking(target.transform);
                if (hasTrackedIrTarget)
                    return true;
            }

            return false;
        }

        private void UpdateWeaponEmployment(RadarReflectionSource target, AiTargetObservation observation)
        {
            float distance = Vector3.Distance(observation.Position, aircraft.transform.position);
            (RadarMissile Missile, float CooldownSeconds) sarh = default, arh = default;
            foreach (WeaponEngagementRanges range in _availableRanges)
            {
                if (distance > range.EmploymentRange)
                    continue;

                WeaponScript weapon = aircraft.GetNextWeapon(range.Weapon);
                if (weapon is IrMissile missile)
                {
                    bool withinLaunchRange = range.OverrideRanges || distance <= range.EngagementRange, hasFiringSolution = withinLaunchRange && missile.Seeker.IsTracking(target.transform);
                    if (hasFiringSolution && TryRelease(missile, range.PostLaunchCooldownSeconds))
                        return;
                }
                else if (distance <= range.EngagementRange && weapon is RadarMissile radarMissile)
                {
                    switch (radarMissile.SeekerMode)
                    {
                        case RadarSeekerMode.SemiActive:
                            sarh = (radarMissile, range.PostLaunchCooldownSeconds);
                            break;

                        case RadarSeekerMode.Active:
                            arh = (radarMissile, range.PostLaunchCooldownSeconds);
                            break;
                    }
                }
            }

            AircraftRadar radar = aircraft.Radar;
            if (radar.Mode == RadarMode.Stt)
            {
                if (sarh.Missile == null || radar.AcquiredReturn?.Source != target)
                    radar.BreakLock();
                else if (observation.RadarReturn.HasValue && TryRelease(sarh.Missile, sarh.CooldownSeconds))
                    _supportedMissile = sarh.Missile;
                return;
            }

            if (!observation.RadarReturn.HasValue || radar.Mode != RadarMode.Ltws)
                return;

            RadarReturn radarReturn = observation.RadarReturn.Value;
            bool hasSelectedArhTarget = arh.Missile != null && radar.TrySelectReturn(radarReturn);
            if (hasSelectedArhTarget && TryRelease(arh.Missile, arh.CooldownSeconds))
                return;

            if (sarh.Missile != null && radar.MissileLinks.All(link => link.Missile.SeekerMode == RadarSeekerMode.SemiActive))
                radar.TryAcquire(radarReturn);
        }

        private bool TryRelease(Missile missile, float cooldownSeconds)
        {
            float now = Time.fixedTime;
            if (!aircraft.TryFireWeapon(missile.Weapon))
            {
                _nextReleaseAttempt = now + 1f;
                return false;
            }

            _nextReleaseAttempt = now;
            _lastLaunchedMissile = missile;
            _postLaunchCooldownUntil = now + cooldownSeconds;
            return true;
        }

        private void CollectObservations()
        {
            _observations.Clear();

            AircraftRadar radar = aircraft.Radar;
            if (radar.isActiveAndEnabled)
                foreach (RadarReturn radarReturn in radar.Returns)
                {
                    RadarReflectionSource source = radarReturn.Source;
                    bool isActiveSource = source != null && source.isActiveAndEnabled;
                    if (isActiveSource && source.Iff == Iff.Blufor)
                        _observations[source] = new AiTargetObservation(radarReturn.Position, radarReturn);
                }

            Vector3 position = aircraft.transform.position;
            foreach (RadarReflectionSource source in RadarReflectionSource.ActiveSources)
            {
                if (source.Iff != Iff.Blufor)
                    continue;

                Vector3 sourcePosition = source.Position;
                
                const float proximityRange = 9260f;
                if ((sourcePosition - position).sqrMagnitude > proximityRange * proximityRange)
                    continue;

                _observations.TryGetValue(source, out AiTargetObservation observation);
                _observations[source] = new AiTargetObservation(sourcePosition, observation.RadarReturn);
            }
        }
    }
}