using UnityEngine;

namespace WarThunderClone
{
    internal sealed class R27ERScript : SemiActiveRadarMissile
    {
        //m
        [Header("Terminal"), Min(0f), SerializeField] private float terminalAcquisitionRange = 30000f;

        protected override bool CanReceive
        {
            get
            {
                bool seekerReady = Launched && base.CanReceive;
                if (!seekerReady || !DataLink.TargetReturn.HasValue)
                    return false;

                if (HasRadarSource)
                    return true;

                Vector3 targetOffset = DataLink.PredictedTargetPosition - transform.position;
                return targetOffset.sqrMagnitude <= terminalAcquisitionRange * terminalAcquisitionRange;
            }
        }
    }
}