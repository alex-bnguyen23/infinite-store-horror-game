using UnityEngine;

namespace InfiniteStore
{
    // At most MaxLights emergency lights cast real light at once: the ones nearest the player.
    public sealed class LightBudget : MonoBehaviour
    {
        public const int MaxLights = 4;

        [SerializeField] Transform player;

        readonly EmergencyLight[] chosen = new EmergencyLight[MaxLights];
        readonly float[] chosenDistance = new float[MaxLights];
        float nextUpdate;

        void Update()
        {
            if (Time.time < nextUpdate) return;
            nextUpdate = Time.time + 0.2f;

            int count = 0;
            Vector3 p = player.position;
            var all = EmergencyLight.All;

            for (int i = 0; i < all.Count; i++)
            {
                float d = (all[i].transform.position - p).sqrMagnitude;
                if (count < MaxLights)
                {
                    chosen[count] = all[i];
                    chosenDistance[count] = d;
                    count++;
                    continue;
                }
                int worst = 0;
                for (int k = 1; k < MaxLights; k++) if (chosenDistance[k] > chosenDistance[worst]) worst = k;
                if (d < chosenDistance[worst])
                {
                    chosen[worst] = all[i];
                    chosenDistance[worst] = d;
                }
            }

            for (int i = 0; i < all.Count; i++)
            {
                bool on = false;
                for (int k = 0; k < count; k++) if (chosen[k] == all[i]) { on = true; break; }
                all[i].SetBudgeted(on);
            }

            for (int k = 0; k < MaxLights; k++) chosen[k] = null;
        }
    }
}
