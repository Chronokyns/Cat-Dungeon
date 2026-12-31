using UnityEngine;

namespace PawsAndPanic
{
    /// <summary>
    /// Smooth 2D platformer camera with horizontal look-ahead, level bounds clamping,
    /// boss arena lock support, and impact screen shake.
    /// </summary>
    public class CameraFollow2D : MonoBehaviour
    {
        public static CameraFollow2D Instance { get; private set; }

        [Header("Target & Follow")]
        public Transform target;
        public Vector3 offset = new Vector3(0f, 1.35f, -10f);
        public float smoothSpeed = 6.5f;
        public float lookAheadDistance = 1.6f;

        [Header("Level Bounds")]
        public bool useBounds = true;
        public float minX = -2f;
        public float maxX = 120f;
        public float minY = -2f;
        public float maxY = 18f;

        private bool _arenaLocked;
        private Vector3 _arenaLockPos;
        private float _shakeTimer;
        private float _shakeMagnitude;
        private float _currentLookAhead;

        private void Awake()
        {
            Instance = this;
        }

        private void LateUpdate()
        {
            Vector3 desired;
            if (_arenaLocked)
            {
                desired = new Vector3(_arenaLockPos.x, _arenaLockPos.y, offset.z);
            }
            else
            {
                if (target == null)
                {
                    var player = FindAnyObjectByType<MaxPlayerController>();
                    if (player != null) target = player.transform;
                }

                if (target == null) return;

                float facing = Mathf.Sign(target.localScale.x);
                if (Mathf.Approximately(facing, 0f)) facing = 1f;
                _currentLookAhead = Mathf.Lerp(_currentLookAhead, facing * lookAheadDistance, Time.deltaTime * 4f);

                desired = target.position + offset + new Vector3(_currentLookAhead, 0f, 0f);
                if (useBounds)
                {
                    desired.x = Mathf.Clamp(desired.x, minX, maxX);
                    desired.y = Mathf.Clamp(desired.y, minY, maxY);
                }
            }

            Vector3 smoothed = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-smoothSpeed * Time.deltaTime));

            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.unscaledDeltaTime;
                Vector2 jitter = Random.insideUnitCircle * _shakeMagnitude;
                smoothed.x += jitter.x;
                smoothed.y += jitter.y;
            }

            smoothed.z = offset.z;
            transform.position = smoothed;
        }

        public void TriggerShake(float duration, float magnitude)
        {
            _shakeTimer = Mathf.Max(_shakeTimer, duration);
            _shakeMagnitude = Mathf.Max(_shakeMagnitude, magnitude);
        }

        public void LockToArena(Vector2 center)
        {
            _arenaLocked = true;
            _arenaLockPos = new Vector3(center.x, center.y, offset.z);
        }

        public void UnlockArena()
        {
            _arenaLocked = false;
        }
    }
}
