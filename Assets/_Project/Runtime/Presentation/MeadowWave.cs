using UnityEngine;

namespace Titan.Awakening
{
    public sealed class MeadowWave : MonoBehaviour
    {
        public FlightMotor motor;
        int wave;
        float start;
        bool sent, running;

        void OnEnable()
        {
            wave = Shader.PropertyToID("_TitanReturnWave");
            Shader.SetGlobalFloat(wave, 1000);
            motor.Completed += Send;
        }

        void Send()
        {
            if (sent) return;
            start = Time.time;
            sent = running = true;
        }

        void Update()
        {
            if (!running) return;
            float offset = 4 - (Time.time-start)*4.3f;
            running = offset > -34;
            Shader.SetGlobalFloat(wave, running ? offset : 1000);
        }

        void OnDisable()
        {
            motor.Completed -= Send;
            Shader.SetGlobalFloat(wave, 1000);
        }
    }
}
