using UnityEngine;

namespace VoidExplorer.Rocket
{
    /// <summary>
    /// Once a Stage is detached, this component takes over its GameObject and
    /// turns it into a freely-floating physics body that drifts off-screen.
    /// It self-destructs after a few seconds so the scene does not leak.
    /// </summary>
    [DisallowMultipleComponent]
    public class JettisonedStagePiece : MonoBehaviour
    {
        [SerializeField] private float lifetimeSeconds = 6f;
        [SerializeField] private float gravityScale = 1.2f;
        [SerializeField] private float sidewaysKick = 1.5f;
        [SerializeField] private float violentSidewaysKick = 4f;
        [SerializeField] private float spinDegPerSec = 180f;
        [SerializeField] private float violentSpinDegPerSec = 540f;

        /// <summary>
        /// Convert this object into a rigid body and kick it off. inheritVelocity
        /// is the rocket's current velocity at the moment of jettison; the
        /// piece keeps moving with the rocket plus a small sideways nudge.
        /// </summary>
        public void Launch(Vector2 inheritVelocity, bool violent)
        {
            // Make sure we have a Rigidbody2D and configure it.
            if (!TryGetComponent(out Rigidbody2D rb))
                rb = gameObject.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = gravityScale;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            float kick = violent ? violentSidewaysKick : sidewaysKick;
            float spin = violent ? violentSpinDegPerSec : spinDegPerSec;

            Vector2 v = inheritVelocity;
            v.x += Random.Range(-kick, kick);
            v.y -= violent ? 2f : 0.5f; // shed a little upward velocity so it falls behind
            rb.linearVelocity = v;
            rb.angularVelocity = Random.Range(-spin, spin);

            // Prevent the dropped piece from re-colliding with the live rocket.
            int dropLayer = LayerMask.NameToLayer("JettisonedDebris");
            if (dropLayer >= 0) gameObject.layer = dropLayer;

            Destroy(gameObject, lifetimeSeconds);
        }
    }
}
