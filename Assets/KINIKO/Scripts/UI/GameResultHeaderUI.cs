using UnityEngine;

namespace Kiniko.UI
{
    [RequireComponent(typeof(CalibrationHeaderUI))]
    public class GameResultHeaderUI : MonoBehaviour
    {
        private CalibrationHeaderUI headerDasar;

        private void Awake()
        {
            headerDasar = GetComponent<CalibrationHeaderUI>();
        }

        public void Tampilkan()
        {
            if (headerDasar != null)
                headerDasar.TampilkanJudul("Permainan Selesai");
        }

        public void Sembunyikan()
        {
            if (headerDasar != null)
                headerDasar.Sembunyikan();
        }
    }
}