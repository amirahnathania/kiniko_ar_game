using UnityEngine;

public class KotakPutar : MonoBehaviour
{
    [SerializeField] private float kecepatan = 60f; // derajat per detik

    private void Update()
    {
        transform.Rotate(0f, kecepatan * Time.deltaTime, 0f, Space.World);
    }
}