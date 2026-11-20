using UnityEngine;

namespace WarThunderClone
{
    internal sealed class R27ERScript : SemiActiveRadarMissile
    {
        //m
        [Header("Terminal"), Min(0f), SerializeField] private float terminalAcquisitionRange = 30000f;

        protected override bool CanReceive => Launched &&
                                              base.CanReceive &&
                                              DataLink.TargetReturn.HasValue &&
                                              (HasRadarSource || (DataLink.PredictedTargetPosition - transform.position).sqrMagnitude <= terminalAcquisitionRange * terminalAcquisitionRange);
    }
}