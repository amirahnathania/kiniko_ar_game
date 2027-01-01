using UnityEngine;

namespace Kiniko.Device
{
    [CreateAssetMenu(
        fileName = "DeviceConnectionSettings",
        menuName = "KINIKO/Device Connection Settings")]
    public sealed class DeviceConnectionSettings : ScriptableObject
    {
        [SerializeField] private string apiBaseUrl;
        [SerializeField] private string deviceToken;

        public string ApiBaseUrl => apiBaseUrl?.TrimEnd('/') ?? string.Empty;
        public string DeviceToken => deviceToken?.Trim() ?? string.Empty;
    }
}
