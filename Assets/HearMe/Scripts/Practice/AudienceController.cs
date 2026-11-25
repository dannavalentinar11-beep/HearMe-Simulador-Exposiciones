using UnityEngine;

namespace HearMe.Practice
{
    /// <summary>
    /// Configura a todo el público provisional con el perfil de la dificultad elegida.
    /// </summary>
    public class AudienceController : MonoBehaviour
    {
        [SerializeField] private AudienceMember[] members = System.Array.Empty<AudienceMember>();

        [Tooltip("Punto al que mira el público atento (normalmente la cámara del orador).")]
        [SerializeField] private Transform lookTarget;

        public int MemberCount => members.Length;

        private void Start()
        {
            if (lookTarget == null)
            {
                Debug.LogError("[HearMe] AudienceController: falta asignar 'Look Target'.", this);
                return;
            }

            AudienceProfile profile = AudienceProfile.For(PracticeSessionStore.ActiveConfig.difficulty);
            foreach (AudienceMember member in members)
            {
                if (member != null)
                {
                    member.Initialize(lookTarget, profile);
                }
            }
        }

        /// <summary>
        /// El público aplaude al terminar la exposición. Es una reacción programada (no detecta la calidad
        /// de la exposición): casi todos aplauden, con pequeños desfases para que no parezca sincronizado.
        /// </summary>
        public void Applaud()
        {
            foreach (AudienceMember member in members)
            {
                if (member != null && Random.value < 0.9f)
                {
                    member.React("SittingClap");
                }
            }
        }

        public int CountDistracted()
        {
            int count = 0;
            foreach (AudienceMember member in members)
            {
                if (member != null && member.IsDistracted)
                {
                    count++;
                }
            }

            return count;
        }
    }
}
