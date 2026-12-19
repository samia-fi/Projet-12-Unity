using UnityEngine;

public class Spiral : ICleaningStrategy
{
    private float elapsed;
    private float avoidanceTimer;
    private float direction;

    public void Reset()
    {
        elapsed = 0f;
        avoidanceTimer = 0f;
        direction = 1f;
    }

    public void Tick(RobotSensors s, float dt,
                     out float move, out float turn)
    {
        move = 0f;
        turn = 0f;

        if (avoidanceTimer > 0f)
        {
            avoidanceTimer -= dt;
            turn = direction;
            return;
        }

        if (s.obstacleFront || s.bumperTriggered ||
            s.cliffLeft || s.cliffRight)
        {
            elapsed = 0f;
            avoidanceTimer = 1.5f;
            direction = s.obstacleRight ? -1f : 1f;
            turn = direction;
            return;
        }

        elapsed += dt;

        move = 1f;
        turn = Mathf.Max(0.08f,
                         1f / (1f + elapsed * 0.3f));
    }
}