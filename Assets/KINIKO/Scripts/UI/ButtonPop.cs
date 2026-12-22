using UnityEngine;
using UnityEngine.EventSystems;

namespace Kiniko.UI
{
    public class ButtonPop : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private float pressedScale = 0.93f;
        [SerializeField] private float speed = 15f;
        private float target = 1f;

        public void OnPointerDown(PointerEventData e) => target = pressedScale;
        public void OnPointerUp(PointerEventData e) => target = 1f;

        private void OnDisable()
        {
            target = 1f;
            transform.localScale = Vector3.one;
        }

        private void Update()
        {
            transform.localScale = Vector3.Lerp(transform.localScale,
                Vector3.one * target, Time.unscaledDeltaTime * speed);
        }
    }
}