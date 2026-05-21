using UnityEngine;

namespace DoorScript
{
    [RequireComponent(typeof(AudioSource))]
    public class Door : MonoBehaviour
    {
        [Header("State")]
        public bool open;

        [Header("Animation")]
        public float smooth = 1.0f;
        [SerializeField] private float doorOpenAngle = -90.0f;
        [SerializeField] private float doorCloseAngle = 0.0f;

        [Header("Audio")]
        public AudioSource asource;
        public AudioClip openDoor;
        public AudioClip closeDoor;

        private void Start()
        {
            asource = GetComponent<AudioSource>();
        }

        private void Update()
        {
            Quaternion target = open
                ? Quaternion.Euler(0, doorOpenAngle, 0)
                : Quaternion.Euler(0, doorCloseAngle, 0);

            transform.localRotation = Quaternion.Slerp(
                transform.localRotation,
                target,
                Time.deltaTime * 5f * smooth
            );
        }

        /// <summary>
        /// Legacy behavior: toggles open/closed.
        /// Avoid using this for networking because toggles can desync.
        /// </summary>
        public void OpenDoor()
        {
            SetOpen(!open);
        }

        /// <summary>
        /// Deterministic: sets an exact open state (safe for networking).
        /// </summary>
        public void SetOpen(bool shouldOpen)
        {
            if (open == shouldOpen)
                return;

            open = shouldOpen;

            if (asource != null)
            {
                asource.clip = open ? openDoor : closeDoor;
                if (asource.clip != null)
                    asource.Play();
            }
        }
    }
}

