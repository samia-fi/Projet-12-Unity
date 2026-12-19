public interface ICleaningStrategy
{
    void Reset();
    void Tick(RobotSensors sensors, float dt,
              out float move, out float turn);
}