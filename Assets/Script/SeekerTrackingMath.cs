using UnityEngine;

namespace WarThunderClone
{
    internal static class SeekerTrackingMath
    {
        internal static float GetAngle(Vector3 current, Vector3 target) => Mathf.Atan2(Vector3.Cross(current, target).magnitude, Vector3.Dot(current, target));
        
        internal static Vector3 RotateDirectionTowards(Vector3 current,
                                                       Vector3 target,
                                                       float maximumRadiansDelta)
        {
            float angle = GetAngle(current, target);
            return angle > 0f ? Vector3.Slerp(current,
                                             target,
                                             Mathf.Min(1f, maximumRadiansDelta / angle)) : current;
        }

        //AI
        internal static Vector3 PredictDirection(Vector3 trackedDirection,
                                                 Vector3 angularVelocity,
                                                 float deltaTime)
        {
            float angularSpeed = angularVelocity.magnitude;
            return angularSpeed > 0f ? Quaternion.AngleAxis(angularSpeed * deltaTime * Mathf.Rad2Deg, angularVelocity / angularSpeed) * trackedDirection : trackedDirection;
        }

        //AI
        internal static (Vector3 Direction, Vector3 AngularVelocity) FilterTrack(Vector3 predictedDirection,
                                                                                 Vector3 measuredDirection,
                                                                                 Vector3 angularVelocity,
                                                                                 float responseTime,
                                                                                 float deltaTime)
        {
            float retention = Mathf.Exp(-deltaTime / responseTime),
                  directionGain = 1f - retention * retention,
                  rateGain = (1f - retention) * (1f - retention);
            Vector3 axis = Vector3.Cross(predictedDirection, measuredDirection);
            float sine = axis.magnitude, error = GetAngle(predictedDirection, measuredDirection);

            Vector3 trackedDirection = Vector3.Slerp(predictedDirection,
                                                     measuredDirection,
                                                     directionGain);
            if (sine > 0f)
                angularVelocity += axis / sine * (error * rateGain / deltaTime);
            angularVelocity = Vector3.ProjectOnPlane(angularVelocity, trackedDirection);
            return (trackedDirection, angularVelocity);
        }
    }
}