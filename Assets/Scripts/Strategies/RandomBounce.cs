using UnityEngine;

public class RandomBounce : ICleaningStrategy
{
    private float turnTimer;
    private float direction;

    public void Reset()
    {
        turnTimer = 0f;
        direction = 1f;
    }

    public void Tick(RobotSensors s, float dt,
                     out float move, out float turn)
    {
        move = 0f;
        turn = 0f;

        if (turnTimer > 0f)
        {
            turnTimer -= dt;
            turn = direction;
            return;
        }

        if (s.obstacleFront || s.bumperTriggered ||
            s.cliffLeft || s.cliffRight)
        {
            if (s.obstacleLeft && !s.obstacleRight)
                direction = 1f;
            else if (s.obstacleRight && !s.obstacleLeft)
                direction = -1f;
            else
                direction = Random.value < 0.5f ? -1f : 1f;

            turnTimer = Random.Range(0.8f, 2f);
            turn = direction;
            return;
        }

        move = 1f;
    }
}