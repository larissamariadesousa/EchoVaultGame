// ECHO VAULT - slides an object to its target tile so moves look smooth.
using UnityEngine;

namespace EchoVault
{
    public class GridMover : MonoBehaviour
    {
        [Tooltip("Tiles per second")]
        public float speed = 14f;
        public Vector3 target;

        public void SnapTo(Vector3 position)
        {
            target = position;
            transform.position = position;
        }

        void Update()
        {
            transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
        }
    }
}
