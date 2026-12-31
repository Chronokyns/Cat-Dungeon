using UnityEngine;

namespace PawsAndPanic
{
    /// <summary>
    /// Seamless horizontal parallax scrolling layer for dungeon backgrounds.
    /// </summary>
    public class ParallaxLayer : MonoBehaviour
    {
        public float parallaxFactorX = 0.25f;
        public float parallaxFactorY = 0.08f;
        public float tileWidth = 24f;

        private Transform _cam;
        private Vector3 _startPos;
        private Vector3 _camStartPos;

        private void Start()
        {
            if (Camera.main != null)
            {
                _cam = Camera.main.transform;
                _camStartPos = _cam.position;
            }
            _startPos = transform.position;
        }

        private void LateUpdate()
        {
            if (_cam == null)
            {
                if (Camera.main == null) return;
                _cam = Camera.main.transform;
                _camStartPos = _cam.position;
            }

            float deltaX = _cam.position.x - _camStartPos.x;
            float deltaY = _cam.position.y - _camStartPos.y;

            float newX = _startPos.x + deltaX * (1f - parallaxFactorX);
            float newY = _startPos.y + deltaY * (1f - parallaxFactorY);

            if (tileWidth > 0.1f)
            {
                float rel = _cam.position.x - newX;
                if (rel > tileWidth) _startPos.x += tileWidth;
                else if (rel < -tileWidth) _startPos.x -= tileWidth;
                newX = _startPos.x + deltaX * (1f - parallaxFactorX);
            }

            transform.position = new Vector3(newX, newY, transform.position.z);
        }
    }
}
