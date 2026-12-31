using UnityEngine;

namespace PawsAndPanic
{
    /// <summary>
    /// Seals the Cerberus boss arena, locks camera framing, and awakens Cerberus when Max steps in!
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class BossArenaTrigger : MonoBehaviour
    {
        public CerberusBoss boss;
        public GameObject entranceGate;
        public Vector2 cameraArenaCenter;

        private bool _triggered;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_triggered || other == null) return;
            var player = other.GetComponentInParent<MaxPlayerController>();
            if (player == null) return;

            _triggered = true;
            if (entranceGate != null) entranceGate.SetActive(true);
            CameraFollow2D.Instance?.LockToArena(cameraArenaCenter);
            boss?.AwakenBoss();
        }
    }
}
