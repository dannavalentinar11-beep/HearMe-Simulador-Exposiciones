using UnityEngine;

namespace HearMe.Practice
{
    /// <summary>
    /// Visual provisional hecho con primitivas: gira la cabeza, "respira" y enciende un celular.
    /// Se usa solo si no hay personajes 3D importados.
    /// </summary>
    public class AudiencePrimitiveVisual : MonoBehaviour, IAudienceVisual
    {
        [SerializeField] private Transform head;
        [SerializeField] private Transform body;
        [SerializeField] private GameObject phone;
        [SerializeField] private float turnSpeed = 3f;

        private Transform lookTarget;
        private AudienceState state;
        private float lookAwayYaw;
        private float breathingOffset;
        private Vector3 bodyBaseScale;
        private Vector3 attentionNoise;

        public void Initialize(Transform target)
        {
            lookTarget = target;
            breathingOffset = Random.value * 10f;
            bodyBaseScale = body != null ? body.localScale : Vector3.one;
            attentionNoise = new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(-0.2f, 0.2f), 0f);
        }

        public void PlayReaction(string reaction)
        {
            // Las figuras provisionales no tienen animaciones de reacción.
        }

        public void SetState(AudienceState newState, float yaw)
        {
            state = newState;
            lookAwayYaw = yaw;
            if (phone != null)
            {
                phone.SetActive(newState == AudienceState.Phone);
            }
        }

        private void Update()
        {
            if (head == null)
            {
                return;
            }

            float dt = Time.deltaTime;
            head.rotation = Quaternion.Slerp(head.rotation, DesiredHeadRotation(), 1f - Mathf.Exp(-turnSpeed * dt));

            if (body != null)
            {
                float breath = 1f + Mathf.Sin(Time.time * 1.6f + breathingOffset) * 0.015f;
                body.localScale = new Vector3(bodyBaseScale.x, bodyBaseScale.y * breath, bodyBaseScale.z);
            }
        }

        private Quaternion DesiredHeadRotation()
        {
            switch (state)
            {
                case AudienceState.Phone:
                    return transform.rotation * Quaternion.Euler(40f, 0f, 0f);
                case AudienceState.LookAway:
                    return transform.rotation * Quaternion.Euler(8f, lookAwayYaw, 0f);
                default:
                    if (lookTarget == null)
                    {
                        return transform.rotation;
                    }

                    Vector3 direction = lookTarget.position + attentionNoise - head.position;
                    return direction.sqrMagnitude > 0.001f ? Quaternion.LookRotation(direction, Vector3.up) : head.rotation;
            }
        }
    }
}
