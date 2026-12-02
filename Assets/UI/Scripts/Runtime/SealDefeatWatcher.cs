using System.Reflection;
using UnityEngine;

namespace PenguinGame
{
    /// <summary>
    /// Connects the team's seal boss to INTEGRATION POINT 2 without editing the seal's code.
    /// It watches the boss's health field (SealController.currentHealth by default). When the value reaches 0, it calls
    /// <see cref="SealDefeatedHandoff.NotifySealDefeated"/> once, and the ending cutscene loads.
    /// Put it on a separate object, not on the seal itself: the seal destroys itself 1.5 s after dying, and that would also stop the handoff's delay.
    /// The field is read by name, so this file compiles even in a project without the team's seal script.
    /// </summary>
    [RequireComponent(typeof(SealDefeatedHandoff))]
    public class SealDefeatWatcher : MonoBehaviour
    {
        [Tooltip("The seal's controller component (SealController).")]
        [SerializeField] private MonoBehaviour seal;
        [Tooltip("Name of the int/float health field or property on that component.")]
        [SerializeField] private string healthMember = "currentHealth";

        private FieldInfo field;
        private PropertyInfo property;
        private bool fired;
        private bool sawAlive;

        private void Awake()
        {
            if (seal == null) return;
            var type = seal.GetType();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            field = type.GetField(healthMember, flags);
            if (field == null) property = type.GetProperty(healthMember, flags);
            if (field == null && property == null)
                Debug.LogError($"[SealDefeatWatcher] {type.Name} has no field or property '{healthMember}'.");
        }

        private void Update()
        {
            if (fired) return;
            if (seal == null)
            {
                // The seal object was destroyed. That only happens after it died, if we saw it alive.
                if (sawAlive) Fire();
                return;
            }
            float health = ReadHealth();
            if (health > 0f) { sawAlive = true; return; }
            if (sawAlive) Fire();
        }

        private float ReadHealth()
        {
            object value = field != null ? field.GetValue(seal) : property?.GetValue(seal);
            return value switch
            {
                int i => i,
                float f => f,
                double d => (float)d,
                _ => 1f
            };
        }

        private void Fire()
        {
            fired = true;
            GetComponent<SealDefeatedHandoff>().NotifySealDefeated();
        }
    }
}
