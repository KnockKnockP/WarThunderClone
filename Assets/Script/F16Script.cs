namespace WarThunderClone
{
    internal sealed class F16Script : AircraftScript
    {
        private void FixedUpdate()
        {
            UpdateTelemetry();
            UpdateFlightControls();
            aeroBody.Simulate();
        }
    }
}