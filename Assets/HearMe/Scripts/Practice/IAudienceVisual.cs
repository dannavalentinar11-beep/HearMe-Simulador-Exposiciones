using UnityEngine;

namespace HearMe.Practice
{
    /// <summary>
    /// Representación visual de una persona del público. <see cref="AudienceMember"/> decide el estado
    /// y la representación (primitivas o personaje animado) lo muestra.
    /// </summary>
    public interface IAudienceVisual
    {
        void Initialize(Transform lookTarget);

        /// <param name="lookAwayYaw">Grados hacia los que mira cuando se distrae mirando a un lado.</param>
        void SetState(AudienceState state, float lookAwayYaw);

        /// <summary>Reacción breve predefinida (por ejemplo, aplaudir al final). Es un comportamiento simulado.</summary>
        void PlayReaction(string reaction);
    }
}
