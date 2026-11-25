using UnityEngine;

namespace HearMe.Practice
{
    /// <summary>
    /// Lógica de atención de una persona del público: alterna entre atender al orador y distraerse
    /// (celular o mirar a un lado) según el <see cref="AudienceProfile"/>. La parte visual la resuelve
    /// un componente <see cref="IAudienceVisual"/> en el mismo objeto.
    /// </summary>
    public class AudienceMember : MonoBehaviour
    {
        private AudienceProfile profile;
        private IAudienceVisual visual;
        private float timer;
        private bool initialized;

        public AudienceState State { get; private set; } = AudienceState.Attentive;
        public bool IsDistracted => State != AudienceState.Attentive;

        public void Initialize(Transform lookTarget, AudienceProfile audienceProfile)
        {
            visual = GetComponent<IAudienceVisual>();
            if (visual == null)
            {
                Debug.LogError("[HearMe] AudienceMember necesita un componente visual (AudiencePrimitiveVisual o AudienceAnimatedVisual).", this);
                return;
            }

            profile = audienceProfile;
            visual.Initialize(lookTarget);
            SetState(AudienceState.Attentive, 0f);
            timer = Random.Range(0.5f, profile.MaxInterval);
            initialized = true;
        }

        /// <summary>Detiene la lógica de atención y reproduce una reacción predefinida (comportamiento simulado).</summary>
        public void React(string reaction)
        {
            if (!initialized)
            {
                return;
            }

            initialized = false;
            visual.PlayReaction(reaction);
        }

        private void Update()
        {
            if (!initialized)
            {
                return;
            }

            timer -= Time.deltaTime;
            if (timer <= 0f)
            {
                ChooseNextState();
            }
        }

        private void ChooseNextState()
        {
            if (Random.value < profile.DistractionChance)
            {
                AudienceState distraction = Random.value < 0.55f ? AudienceState.Phone : AudienceState.LookAway;
                float yaw = Random.value < 0.5f ? Random.Range(-70f, -35f) : Random.Range(35f, 70f);
                SetState(distraction, yaw);
                timer = Random.Range(profile.MinInterval, profile.MaxInterval) * 0.6f;
            }
            else
            {
                SetState(AudienceState.Attentive, 0f);
                timer = Random.Range(profile.MinInterval, profile.MaxInterval);
            }
        }

        private void SetState(AudienceState state, float lookAwayYaw)
        {
            State = state;
            visual.SetState(state, lookAwayYaw);
        }
    }
}
