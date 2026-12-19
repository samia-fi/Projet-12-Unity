using UnityEngine;

public class Rows : ICleaningStrategy
{
    private int phase;
    private float timer;
    private float direction;

    public void Reset()
    {
        phase = 0;
        timer = 0f;
        direction = 1f;
    }

    public void Tick(RobotSensors s, float dt,
                     out float move, out float turn)
    {
        move = 0f;
        turn = 0f;

        bool blocked =
            s.obstacleFront ||
            s.bumperTriggered ||
            s.cliffLeft ||
            s.cliffRight;

        switch (phase)
        {
            case 0:
                if (blocked)
                {
                    phase = 1;
                    timer = 1f;
                }
                else
                {
                    move = 1f;
                }
                break;

            case 1:
                turn = direction;
                timer -= dt;

                if (timer <= 0f)
                {
                    phase = 2;
                    timer = 0.85f;
                }
                break;

            case 2:
                timer -= dt;

                if (!blocked)
                    move = 1f;

                if (timer <= 0f || blocked)
                {
                    phase = 3;
                    timer = 1f;
                }
                break;

            case 3:
                turn = direction;
                timer -= dt;

                if (timer <= 0f)
                {
                    direction *= -1f;
                    phase = 0;
                }
                break;
        }
    }
}