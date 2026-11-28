namespace WarThunderClone
{
    internal sealed class F15Script : AircraftScript
    {
        private void FixedUpdate()
        {
            UpdateTelemetry();
            UpdateFlightControls();
            aeroBody.Simulate();
        }
    }
}