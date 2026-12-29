using UnityEngine;

namespace Kiniko.UI
{
    [RequireComponent(typeof(CalibrationHeaderUI))]
    public class CountdownHeaderUI : MonoBehaviour
    {
        private CalibrationHeaderUI headerDasar;

        private void Awake()
        {
            headerDasar = GetComponent<CalibrationHeaderUI>();
        }

        public void Tampilkan()
        {
            if (headerDasar == null) return;

            string judul =
                headerDasar.Mode == CalibrationHeaderUI.ModeKalibrasi.BubbleGrab
                ? "Bubble Grab"
                : "Move And Jump";

            headerDasar.TampilkanJudul(judul);
        }

        public void Sembunyikan()
        {
            if (headerDasar != null)
                headerDasar.Sembunyikan();
        }
    }
}