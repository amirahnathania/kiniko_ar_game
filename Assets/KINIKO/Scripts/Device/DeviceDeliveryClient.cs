using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;

namespace Kiniko.Device
{
    [DefaultExecutionOrder(-1000)]
    public sealed class DeviceDeliveryClient : MonoBehaviour
    {
        private const float PollIntervalSeconds = 5f;
        private const float HeartbeatIntervalSeconds = 30f;
        private const int RequestTimeoutSeconds = 20;
        private const int MaximumImageBytes = 5 * 1024 * 1024;
        private const int MaximumBase64ImageCharacters =
            ((MaximumImageBytes + 2) / 3) * 4;

        private static DeviceDeliveryClient instance;

        // JsonUtility populates these fields from the API response.
#pragma warning disable CS0649
        [Serializable]
        private sealed class DeliveryEnvelope
        {
            public DeliveryInfo delivery;
            public QuizSetResponse quizSet;
        }

        [Serializable]
        private sealed class DeliveryInfo
        {
            public string id;
        }

        [Serializable]
        private sealed class QuizSetResponse
        {
            public string id;
            public string title;
            public string modeId;
            public QuizQuestionResponse[] questions;
        }

        [Serializable]
        private sealed class QuizQuestionResponse
        {
            public string text;
            public string image;
            public QuizOptionResponse[] options;
            public int correctIndex;
            public int timeDuration;
        }

        [Serializable]
        private sealed class QuizOptionResponse
        {
            public string text;
            public string image;
        }

        [Serializable]
        private sealed class FailureRequest
        {
            public string message;
        }
#pragma warning restore CS0649

        private string apiRoot;
        private string deviceToken;
        private string deliveryId;
        private string failureMessage;
        private bool readyForAcknowledgement;
        private float lastHeartbeatAt;
        private float nextErrorLogAt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void CreateClient()
        {
            if (instance != null) return;

            var clientObject = new GameObject(nameof(DeviceDeliveryClient));
            DontDestroyOnLoad(clientObject);
            clientObject.AddComponent<DeviceDeliveryClient>();
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += OnSceneLoaded;

            DeviceConnectionSettings settings =
                Resources.Load<DeviceConnectionSettings>("DeviceConnectionSettings");
            if (settings == null)
            {
                Debug.LogError(
                    "Create Assets/Resources/DeviceConnectionSettings.asset and configure the API URL and device token.");
                return;
            }

            if (!Uri.TryCreate(settings.ApiBaseUrl, UriKind.Absolute, out Uri apiUri) ||
                (apiUri.Scheme != Uri.UriSchemeHttps && apiUri.Scheme != Uri.UriSchemeHttp))
            {
                Debug.LogError("Device API URL must be an absolute HTTP or HTTPS URL.");
                return;
            }

            deviceToken = settings.DeviceToken;
            if (string.IsNullOrWhiteSpace(deviceToken))
            {
                Debug.LogError("Device token is missing from DeviceConnectionSettings.");
                return;
            }

            string baseUrl = settings.ApiBaseUrl;
            apiRoot = baseUrl.EndsWith("/api", StringComparison.OrdinalIgnoreCase)
                ? baseUrl
                : baseUrl + "/api";

            StartCoroutine(Synchronize());
        }

        private void OnDestroy()
        {
            if (instance != this) return;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            instance = null;
        }

        public static void NotifyQuizReady()
        {
            if (instance != null && !string.IsNullOrEmpty(instance.deliveryId))
                instance.readyForAcknowledgement = true;
        }

        public static void ReportQuizFailure(string message)
        {
            if (instance == null || string.IsNullOrEmpty(instance.deliveryId))
            {
                Debug.LogError(message);
                return;
            }

            instance.failureMessage = string.IsNullOrWhiteSpace(message)
                ? "The app could not load the quiz set."
                : message.Length > 500 ? message.Substring(0, 500) : message;
        }

        private IEnumerator Synchronize()
        {
            while (true)
            {
                if (!string.IsNullOrEmpty(failureMessage))
                {
                    yield return SubmitFailure();
                }
                else if (!string.IsNullOrEmpty(deliveryId))
                {
                    if (readyForAcknowledgement)
                    {
                        yield return SubmitAcknowledgement();
                    }
                    else if (Time.realtimeSinceStartup - lastHeartbeatAt >= HeartbeatIntervalSeconds)
                    {
                        yield return SendHeartbeat();
                    }
                }
                else if (SceneManager.GetActiveScene().name == "MainMenu")
                {
                    yield return PollForDelivery();
                }
                else if (Time.realtimeSinceStartup - lastHeartbeatAt >= HeartbeatIntervalSeconds)
                {
                    yield return SendHeartbeat();
                }

                yield return new WaitForSecondsRealtime(PollIntervalSeconds);
            }
        }

        private IEnumerator SendHeartbeat()
        {
            yield return SendRequest("POST", "/device/heartbeat", "{}",
                (success, statusCode, responseBody, requestError) =>
                {
                    lastHeartbeatAt = Time.realtimeSinceStartup;
                    if (!success)
                        LogRequestFailure("heartbeat", statusCode, requestError, responseBody);
                });
        }

        private IEnumerator PollForDelivery()
        {
            bool succeeded = false;
            long statusCode = 0;
            string responseBody = null;
            string requestError = null;

            yield return SendRequest("GET", "/device/deliveries/next", null,
                (success, status, body, error) =>
                {
                    succeeded = success;
                    statusCode = status;
                    responseBody = body;
                    requestError = error;
                    lastHeartbeatAt = Time.realtimeSinceStartup;
                });

            if (!succeeded)
            {
                LogRequestFailure("delivery poll", statusCode, requestError, responseBody);
                yield break;
            }

            DeliveryEnvelope envelope;
            try
            {
                envelope = JsonUtility.FromJson<DeliveryEnvelope>(responseBody);
            }
            catch (ArgumentException error)
            {
                LogRequestFailure("delivery response parsing", statusCode, error.Message, responseBody);
                yield break;
            }

            if (envelope == null || envelope.delivery == null) yield break;
            if (string.IsNullOrWhiteSpace(envelope.delivery.id))
            {
                LogRequestFailure("delivery response parsing", statusCode,
                    "The delivery response did not include an id.", responseBody);
                yield break;
            }

            deliveryId = envelope.delivery.id;
            if (envelope.quizSet == null)
            {
                failureMessage = "The delivery did not include a quiz set.";
                yield break;
            }

            string targetScene = GetSceneForMode(envelope.quizSet.modeId);
            if (targetScene == null)
            {
                failureMessage = $"Unsupported quiz mode '{envelope.quizSet.modeId}'.";
                yield break;
            }

            if (!Application.CanStreamedLevelBeLoaded(targetScene))
            {
                failureMessage = $"The Unity scene '{targetScene}' is not enabled in Build Settings.";
                yield break;
            }

            DeviceQuizSet quizSet = null;
            List<UnityEngine.Object> runtimeAssets = new List<UnityEngine.Object>();
            string mappingError = null;

            yield return BuildQuizSet(envelope.quizSet,
                (result, assets, error) =>
                {
                    quizSet = result;
                    if (assets != null) runtimeAssets = assets;
                    mappingError = error;
                });

            if (!string.IsNullOrEmpty(mappingError))
            {
                DestroyAssets(runtimeAssets);
                failureMessage = mappingError;
                yield break;
            }

            DeviceQuizSession.SetCurrent(quizSet, runtimeAssets);
            Debug.Log(
                $"KINIKO loaded {quizSet.ModeId} quiz with {quizSet.Questions.Length} questions.");
            SceneManager.LoadScene(targetScene);
        }

        private IEnumerator BuildQuizSet(
            QuizSetResponse source,
            Action<DeviceQuizSet, List<UnityEngine.Object>, string> completed)
        {
            int expectedOptions = source.modeId == "bubble-grab" ? 4 : 2;
            if (source.questions == null || source.questions.Length == 0 ||
                source.questions.Length > 15)
            {
                completed(null, null, "The quiz set must contain between 1 and 15 questions.");
                yield break;
            }

            var mappedSet = new DeviceQuizSet
            {
                Id = source.id,
                Title = source.title,
                ModeId = source.modeId,
                Questions = new DeviceQuizQuestion[source.questions.Length],
            };
            var assets = new List<UnityEngine.Object>();

            for (int i = 0; i < source.questions.Length; i++)
            {
                QuizQuestionResponse sourceQuestion = source.questions[i];
                if (sourceQuestion == null || sourceQuestion.options == null ||
                    sourceQuestion.options.Length != expectedOptions ||
                    sourceQuestion.correctIndex < 0 ||
                    sourceQuestion.correctIndex >= expectedOptions ||
                    sourceQuestion.timeDuration < 1)
                {
                    completed(null, assets, $"Question {i + 1} does not match the '{source.modeId}' format.");
                    yield break;
                }

                var question = new DeviceQuizQuestion
                {
                    Text = sourceQuestion.text ?? string.Empty,
                    Answers = new string[expectedOptions],
                    AnswerImages = new Sprite[expectedOptions],
                    CorrectIndex = sourceQuestion.correctIndex,
                    TimeDuration = sourceQuestion.timeDuration,
                };

                if (!string.IsNullOrWhiteSpace(sourceQuestion.image))
                {
                    Sprite promptImage = null;
                    string imageError = null;
                    yield return DownloadSprite(sourceQuestion.image,
                        (sprite, error) =>
                        {
                            promptImage = sprite;
                            imageError = error;
                        });

                    if (!string.IsNullOrEmpty(imageError))
                    {
                        completed(null, assets, $"Question {i + 1}: {imageError}");
                        yield break;
                    }

                    question.Image = promptImage;
                    AddRuntimeSprite(assets, promptImage);
                }

                if (string.IsNullOrWhiteSpace(question.Text) && question.Image == null)
                {
                    completed(null, assets, $"Question {i + 1} needs text or an image.");
                    yield break;
                }

                for (int optionIndex = 0; optionIndex < expectedOptions; optionIndex++)
                {
                    QuizOptionResponse sourceOption = sourceQuestion.options[optionIndex];
                    if (sourceOption == null)
                    {
                        completed(null, assets, $"Question {i + 1}, answer {optionIndex + 1} is empty.");
                        yield break;
                    }

                    question.Answers[optionIndex] = sourceOption.text ?? string.Empty;
                    if (!string.IsNullOrWhiteSpace(sourceOption.image))
                    {
                        Sprite answerImage = null;
                        string imageError = null;
                        yield return DownloadSprite(sourceOption.image,
                            (sprite, error) =>
                            {
                                answerImage = sprite;
                                imageError = error;
                            });

                        if (!string.IsNullOrEmpty(imageError))
                        {
                            completed(null, assets,
                                $"Question {i + 1}, answer {optionIndex + 1}: {imageError}");
                            yield break;
                        }

                        question.AnswerImages[optionIndex] = answerImage;
                        AddRuntimeSprite(assets, answerImage);
                    }

                    if (string.IsNullOrWhiteSpace(question.Answers[optionIndex]) &&
                        question.AnswerImages[optionIndex] == null)
                    {
                        completed(null, assets,
                            $"Question {i + 1}, answer {optionIndex + 1} needs text or an image.");
                        yield break;
                    }
                }

                mappedSet.Questions[i] = question;
            }

            completed(mappedSet, assets, null);
        }

        private IEnumerator DownloadSprite(
            string imageUrl,
            Action<Sprite, string> completed)
        {
            if (imageUrl.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            {
                if (!TryDecodeImageDataUrl(imageUrl, out byte[] imageBytes, out string dataError))
                {
                    completed(null, dataError);
                    yield break;
                }

                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!texture.LoadImage(imageBytes, true))
                {
                    Destroy(texture);
                    completed(null, "The embedded image could not be decoded.");
                    yield break;
                }

                completed(CreateSprite(texture), null);
                yield break;
            }

            if (!Uri.TryCreate(imageUrl, UriKind.Absolute, out Uri imageUri) ||
                imageUri.Scheme != Uri.UriSchemeHttps)
            {
                completed(null, "Images must use an absolute HTTPS URL.");
                yield break;
            }

            using (UnityWebRequest request = UnityWebRequestTexture.GetTexture(imageUrl, true))
            {
                request.timeout = RequestTimeoutSeconds;
                yield return request.SendWebRequest();

                if (request.result != UnityWebRequest.Result.Success)
                {
                    completed(null, $"Image download failed: {request.error}");
                    yield break;
                }

                Texture2D texture = DownloadHandlerTexture.GetContent(request);
                if (texture == null)
                {
                    completed(null, "The downloaded image could not be decoded.");
                    yield break;
                }

                completed(CreateSprite(texture), null);
            }
        }

        private static bool TryDecodeImageDataUrl(
            string dataUrl,
            out byte[] imageBytes,
            out string error)
        {
            imageBytes = null;
            error = null;

            int commaIndex = dataUrl.IndexOf(',');
            if (commaIndex < 0)
            {
                error = "The embedded image data URL is malformed.";
                return false;
            }

            string metadata = dataUrl.Substring(5, commaIndex - 5);
            const string base64Suffix = ";base64";
            if (!metadata.EndsWith(base64Suffix, StringComparison.OrdinalIgnoreCase))
            {
                error = "Embedded images must be base64-encoded.";
                return false;
            }

            string mediaType = metadata.Substring(0, metadata.Length - base64Suffix.Length);
            if (!string.Equals(mediaType, "image/jpeg", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(mediaType, "image/png", StringComparison.OrdinalIgnoreCase))
            {
                error = "Embedded images must use JPEG or PNG format.";
                return false;
            }

            string base64 = dataUrl.Substring(commaIndex + 1);
            if (base64.Length > MaximumBase64ImageCharacters)
            {
                error = "The embedded image exceeds the 5 MB limit.";
                return false;
            }

            try
            {
                imageBytes = Convert.FromBase64String(base64);
            }
            catch (FormatException)
            {
                error = "The embedded image contains invalid base64 data.";
                return false;
            }

            if (imageBytes.Length == 0 || imageBytes.Length > MaximumImageBytes)
            {
                imageBytes = null;
                error = "The embedded image is empty or exceeds the 5 MB limit.";
                return false;
            }

            return true;
        }

        private static Sprite CreateSprite(Texture2D texture)
        {
            return Sprite.Create(
                texture,
                new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, 0.5f));
        }

        private IEnumerator SubmitAcknowledgement()
        {
            string acknowledgedDelivery = deliveryId;
            yield return SendRequest("POST",
                $"/device/deliveries/{acknowledgedDelivery}/ack",
                "{}",
                (success, statusCode, responseBody, requestError) =>
                {
                    if (!success)
                    {
                        LogRequestFailure("delivery acknowledgement", statusCode,
                            requestError, responseBody);
                        return;
                    }

                    deliveryId = null;
                    readyForAcknowledgement = false;
                    ClearSessionIfOnMenu();
                    Debug.Log("KINIKO delivery acknowledged.");
                });
        }

        private IEnumerator SubmitFailure()
        {
            string failedDelivery = deliveryId;
            string message = failureMessage;
            string body = JsonUtility.ToJson(new FailureRequest { message = message });
            yield return SendRequest("POST",
                $"/device/deliveries/{failedDelivery}/fail",
                body,
                (success, statusCode, responseBody, requestError) =>
                {
                    if (!success)
                    {
                        LogRequestFailure("delivery failure report", statusCode,
                            requestError, responseBody);
                        return;
                    }

                    DeviceQuizSession.Clear();
                    deliveryId = null;
                    failureMessage = null;
                    readyForAcknowledgement = false;
                });
        }

        private IEnumerator SendRequest(
            string method,
            string path,
            string body,
            Action<bool, long, string, string> completed)
        {
            using (var request = new UnityWebRequest(apiRoot + path, method))
            {
                request.downloadHandler = new DownloadHandlerBuffer();
                if (body != null)
                    request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));

                request.SetRequestHeader("x-device-token", deviceToken);
                request.SetRequestHeader("Content-Type", "application/json");
                request.timeout = RequestTimeoutSeconds;

                yield return request.SendWebRequest();

                long statusCode = request.responseCode;
                string responseBody = request.downloadHandler?.text;
                string requestError = request.error;
                bool success = request.result == UnityWebRequest.Result.Success &&
                    statusCode >= 200 && statusCode < 300;
                completed(success, statusCode, responseBody, requestError);
            }
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "MainMenu" && string.IsNullOrEmpty(deliveryId))
                DeviceQuizSession.Clear();
        }

        private void ClearSessionIfOnMenu()
        {
            if (SceneManager.GetActiveScene().name == "MainMenu")
                DeviceQuizSession.Clear();
        }

        private static string GetSceneForMode(string modeId)
        {
            if (modeId == "bubble-grab") return "BubbleGrab";
            if (modeId == "move-jump") return "MoveAndJump";
            return null;
        }

        private static void AddRuntimeSprite(List<UnityEngine.Object> assets, Sprite sprite)
        {
            if (sprite == null) return;
            assets.Add(sprite);
            if (sprite.texture != null) assets.Add(sprite.texture);
        }

        private static void DestroyAssets(List<UnityEngine.Object> assets)
        {
            if (assets == null) return;
            for (int i = assets.Count - 1; i >= 0; i--)
            {
                if (assets[i] != null) Destroy(assets[i]);
            }
            assets.Clear();
        }

        private void LogRequestFailure(
            string action,
            long statusCode,
            string requestError,
            string responseBody)
        {
            if (Time.realtimeSinceStartup < nextErrorLogAt) return;
            nextErrorLogAt = Time.realtimeSinceStartup + 30f;

            string detail = !string.IsNullOrWhiteSpace(responseBody)
                ? responseBody
                : requestError;
            Debug.LogWarning(
                $"KINIKO {action} failed (HTTP {statusCode}): {detail}");
        }
    }
}
