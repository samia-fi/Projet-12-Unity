using UnityEngine;

public class WallFollow : ICleaningStrategy
{
    private float turnTimer;

    public void Reset()
    {
        turnTimer = 0f;
    }

    public void Tick(RobotSensors s, float dt,
                     out float move, out float turn)
    {
        move = 0f;
        turn = 0f;

        if (turnTimer > 0f)
        {
            turnTimer -= dt;
            turn = -1f;
            return;
        }

        if (s.obstacleFront || s.bumperTriggered ||
            s.cliffLeft || s.cliffRight)
        {
            turnTimer = 1f;
            turn = -1f;
            return;
        }

        move = 0.8f;

        if (!s.obstacleRight)
            turn = 0.4f;
        else
            turn = -0.1f;
    }
}