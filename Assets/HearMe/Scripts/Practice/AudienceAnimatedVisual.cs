using UnityEngine;

namespace HearMe.Practice
{
    /// <summary>
    /// Visual de un personaje humano animado (Humanoid). Usa animaciones sentadas y cinemática inversa:
    /// - Atento: mira al orador.
    /// - Celular: baja la mirada, junta las manos frente al pecho y enciende el teléfono.
    /// - Mirar a un lado: gira la cabeza y, si existe, usa la animación de hablar.
    /// Requiere un Animator con "IK Pass" activo en la capa base.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class AudienceAnimatedVisual : MonoBehaviour, IAudienceVisual
    {
        [SerializeField] private Animator animator;
        [SerializeField] private GameObject phone;
        [SerializeField] private string[] idleStates = { "SittingIdle" };
        [SerializeField] private string lookAwayState = "SittingTalking";
        [SerializeField, Min(0.05f)] private float crossFadeSeconds = 0.6f;
        [SerializeField] private float blendSpeed = 3f;

        private Transform lookTarget;
        private AudienceState state;
        private float lookAwayYaw;
        private string idleState;
        private Vector3 attentionNoise;
        private Vector3 smoothedLookPoint;
        private float lookWeight;
        private float handWeight;
        private bool hasLookAwayState;

        public void Initialize(Transform target)
        {
            if (animator == null)
            {
                animator = GetComponent<Animator>();
            }

            lookTarget = target;
            attentionNoise = new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(-0.15f, 0.15f), 0f);
            idleState = idleStates != null && idleStates.Length > 0 ? idleStates[Random.Range(0, idleStates.Length)] : null;
            hasLookAwayState = !string.IsNullOrEmpty(lookAwayState) && animator.HasState(0, Animator.StringToHash(lookAwayState));

            // Desincroniza a las personas para que no se muevan igual.
            animator.speed = Random.Range(0.9f, 1.1f);
            if (!string.IsNullOrEmpty(idleState))
            {
                animator.Play(idleState, 0, Random.value);
            }

            smoothedLookPoint = DesiredLookPoint();
        }

        public void PlayReaction(string reaction)
        {
            if (animator != null && !string.IsNullOrEmpty(reaction) && animator.HasState(0, Animator.StringToHash(reaction)))
            {
                state = AudienceState.Attentive;
                animator.CrossFadeInFixedTime(reaction, 0.3f, 0, Random.value * 0.4f);
            }
        }

        public void SetState(AudienceState newState, float yaw)
        {
            AudienceState previous = state;
            state = newState;
            lookAwayYaw = yaw;

            if (phone != null)
            {
                phone.SetActive(newState == AudienceState.Phone);
            }

            string target = newState == AudienceState.LookAway && hasLookAwayState ? lookAwayState : idleState;
            if (!string.IsNullOrEmpty(target) && previous != newState)
            {
                animator.CrossFadeInFixedTime(target, crossFadeSeconds, 0, Random.value * 2f);
            }
        }

        private void Update()
        {
            float t = 1f - Mathf.Exp(-blendSpeed * Time.deltaTime);
            float targetLook = state == AudienceState.Attentive ? 0.9f : 0.75f;
            float targetHands = state == AudienceState.Phone ? 1f : 0f;
            lookWeight = Mathf.Lerp(lookWeight, targetLook, t);
            handWeight = Mathf.Lerp(handWeight, targetHands, t);
            smoothedLookPoint = Vector3.Lerp(smoothedLookPoint, DesiredLookPoint(), t);
        }

        private void OnAnimatorIK(int layerIndex)
        {
            if (animator == null)
            {
                return;
            }

            animator.SetLookAtWeight(lookWeight, 0.15f, 0.9f, 0f, 0.6f);
            animator.SetLookAtPosition(smoothedLookPoint);

            if (handWeight > 0.01f)
            {
                Vector3 phonePoint = PhonePoint();
                Vector3 right = transform.right * 0.07f;
                animator.SetIKPositionWeight(AvatarIKGoal.RightHand, handWeight);
                animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, handWeight);
                animator.SetIKPosition(AvatarIKGoal.RightHand, phonePoint + right);
                animator.SetIKPosition(AvatarIKGoal.LeftHand, phonePoint - right);
            }
            else
            {
                animator.SetIKPositionWeight(AvatarIKGoal.RightHand, 0f);
                animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, 0f);
            }
        }

        private Vector3 DesiredLookPoint()
        {
            Vector3 headPosition = HeadPosition();
            switch (state)
            {
                case AudienceState.Phone:
                    return PhonePoint();
                case AudienceState.LookAway:
                    return headPosition + Quaternion.Euler(0f, lookAwayYaw, 0f) * transform.forward * 2f + Vector3.down * 0.2f;
                default:
                    return lookTarget != null ? lookTarget.position + attentionNoise : headPosition + transform.forward * 3f;
            }
        }

        /// <summary>Punto frente al pecho donde se sostiene el celular.</summary>
        private Vector3 PhonePoint()
        {
            Transform chest = animator.GetBoneTransform(HumanBodyBones.Chest);
            Vector3 origin = chest != null ? chest.position : transform.position + Vector3.up * 0.9f;
            return origin + transform.forward * 0.3f + Vector3.down * 0.2f;
        }

        private Vector3 HeadPosition()
        {
            Transform head = animator != null ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
            return head != null ? head.position : transform.position + Vector3.up * 1.2f;
        }
    }
}
