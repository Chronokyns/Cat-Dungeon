using UnityEngine;

namespace PawsAndPanic
{
    /// <summary>
    /// Gentle atmospheric pendulum sway for hanging dungeon chains and ceiling lanterns.
    /// </summary>
    public class ChainSway : MonoBehaviour
    {
        public float swayAngle = 3.2f;
        public float swaySpeed = 1.4f;
        private float _phase;

        private void Start()
        {
            _phase = Random.Range(0f, Mathf.PI * 2f);
        }

        private void Update()
        {
            float ang = Mathf.Sin(Time.time * swaySpeed + _phase) * swayAngle;
            transform.localRotation = Quaternion.Euler(0f, 0f, ang);
        }
    }
}
