using UnityEngine;

namespace Ethrakidz.Orbitarium
{
    /// <summary>
    /// Tombol waktu: henti, normal, cepat, laju. Sorotan mengikuti jam simulasi, jadi tetap benar
    /// walaupun kecepatannya diubah dari tempat lain (mis. tombol lompat komet).
    /// </summary>
    public class TimeControls : MonoBehaviour
    {
        [SerializeField] private SimulationClock clock;
        [SerializeField] private TimeButton[] buttons;

        private TimeButton selected;

        public TimeButton[] Buttons => buttons;
        public TimeButton Selected => selected;

        public void Configure(SimulationClock simulationClock) => clock = simulationClock;

        private void Awake()
        {
            foreach (var b in buttons)
            {
                var button = b;
                b.Button.onClick.AddListener(() => Apply(button));
            }
        }

        private void Apply(TimeButton button)
        {
            if (button.DaysPerSecond > 0f) clock.SetDaysPerSecond(button.DaysPerSecond);
            clock.SetPaused(button.DaysPerSecond <= 0f);
            Highlight();
        }

        private void Update() => Highlight();

        private void Highlight()
        {
            var now = Closest();
            if (now == selected) return;
            selected = now;
            foreach (var b in buttons) b.SetSelected(b == now);
        }

        /// <summary>Tombol yang kecepatannya paling dekat dengan jam simulasi sekarang.</summary>
        private TimeButton Closest()
        {
            TimeButton best = null;
            float bestGap = float.MaxValue;
            foreach (var b in buttons)
            {
                if (clock.IsPaused != b.DaysPerSecond <= 0f) continue;
                float gap = clock.IsPaused ? 0f : Mathf.Abs(Mathf.Log(b.DaysPerSecond / clock.DaysPerSecond));
                if (gap >= bestGap) continue;
                bestGap = gap;
                best = b;
            }
            return best;
        }
    }
}
