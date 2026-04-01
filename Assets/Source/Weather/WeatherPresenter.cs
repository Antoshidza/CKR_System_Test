using System;
using Cysharp.Threading.Tasks;
using R3;
using Source.Common.Presentation;
using Source.Common.Requests;
using Source.Common.Time;
using Source.Tabs;
using Source.WebRequests;
using UnityEngine;
using UnityEngine.Networking;
using Zenject;

namespace Source.Weather
{
    public class WeatherPresenter : APresenter, IDisposable
    {
        private const string ForecastUrl = "https://api.weather.gov/gridpoints/TOP/32,81/forecast";

        private readonly WeatherView _view;
        private readonly Interval _requestInterval;
        private readonly TaskQueue _webRequestQueue;
        private readonly IDisposable _sub;

        private QueuedTaskHandle _weatherRequestHandle;
        private QueuedTaskHandle _iconRequestHandle;
        private bool _hasActiveWeatherRequest;
        private string _displayedIconUrl;
        private string _pendingIconUrl;
        private Texture2D _iconTexture;

        public WeatherPresenter(
            Tabs.Tabs tabs,
            WeatherView view,
            [Inject(Id = WeatherInstaller.WeatherRequestIntervalId)] Interval requestInterval,
            [Inject(Id = WebRequestInstaller.WebRequestTaskQueueId)] TaskQueue webRequestQueue)
        {
            _view = view;
            _requestInterval = requestInterval;
            _webRequestQueue = webRequestQueue;

            view.Visible = false;

            var intervalSub = _requestInterval.Completed
                .Subscribe(_ => EnqueueWeatherRequest());

            var tabsSub = tabs
                .Subscribe(tabKind => SetActive(tabKind == ETabs.Weather));

            _sub = Disposable.Combine(intervalSub, tabsSub);
        }

        protected override void OnActiveStateChanged()
        {
            _view.gameObject.SetActive(IsActive);
            _requestInterval.Paused = !IsActive;

            if (IsActive)
                _requestInterval.SetTimer(0f);
            else
                CancelActiveRequests();
        }

        public void Dispose()
        {
            CancelActiveRequests();
            ReleaseIconTexture();
            _sub.Dispose();
        }

        private void EnqueueWeatherRequest()
        {
            if (_hasActiveWeatherRequest)
                return;

            _hasActiveWeatherRequest = true;
            _weatherRequestHandle = _webRequestQueue.Enqueue(FetchWeatherAsync);
            HandleWeatherCompletion(_weatherRequestHandle);
        }

        private async UniTask FetchWeatherAsync(System.Threading.CancellationToken ct)
        {
            using var request = UnityWebRequest.Get(ForecastUrl);
            using var abortRegistration = ct.Register(request.Abort);

            var operation = await request.SendWebRequest();

            if (ct.IsCancellationRequested)
                return;

            if (operation.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning($"Weather request is not succeeded: {operation.result}.");
                return;
            }

            var json = request.downloadHandler.text;
            var firstPeriodJson = GetFirstPeriodJson(json);
            if (firstPeriodJson == null)
            {
                Debug.LogWarning("Weather response does not contain forecast periods.");
                return;
            }

            var name = GetJsonStringValue(firstPeriodJson, "\"name\"");
            var temperature = GetJsonIntValue(firstPeriodJson, "\"temperature\"");
            var temperatureUnit = GetJsonStringValue(firstPeriodJson, "\"temperatureUnit\"");
            var icon = GetJsonStringValue(firstPeriodJson, "\"icon\"");

            if (name == null || temperature == null || temperatureUnit == null || icon == null)
            {
                Debug.LogWarning("Weather response does not contain first period forecast data.");
                return;
            }

            _view.MainLabel.text = $"{name} - {temperature}{temperatureUnit}";
            _view.Visible = true;
            EnqueueIconRequestIfNeeded(icon);
        }

        private void EnqueueIconRequestIfNeeded(string iconUrl)
        {
            if (string.IsNullOrWhiteSpace(iconUrl))
                return;

            if (string.Equals(iconUrl, _displayedIconUrl, StringComparison.Ordinal))
                return;

            if (string.Equals(iconUrl, _pendingIconUrl, StringComparison.Ordinal))
                return;

            if (_iconRequestHandle.IsValid)
                return;

            _pendingIconUrl = iconUrl;
            _iconRequestHandle = _webRequestQueue.Enqueue(iconCt => FetchWeatherIconAsync(iconUrl, iconCt));
            HandleIconCompletion(_iconRequestHandle, iconUrl);
        }

        private async UniTask FetchWeatherIconAsync(string iconUrl, System.Threading.CancellationToken ct)
        {
            using var iconRequest = UnityWebRequestTexture.GetTexture(iconUrl);
            using var abortRegistration = ct.Register(iconRequest.Abort);

            var operation = await iconRequest.SendWebRequest();

            if (ct.IsCancellationRequested)
                return;

            if (operation.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning($"Weather icon request is not succeeded: {operation.result}.");
                return;
            }

            var texture = DownloadHandlerTexture.GetContent(iconRequest);
            if (!texture)
            {
                Debug.LogWarning("Weather icon response does not contain a texture.");
                return;
            }

            if (_iconTexture && _iconTexture != texture)
                UnityEngine.Object.Destroy(_iconTexture);

            _iconTexture = texture;
            _view.Icon.texture = _iconTexture;

            _displayedIconUrl = iconUrl;
        }

        private void CancelActiveRequests()
        {
            CancelQueueHandle(ref _weatherRequestHandle);
            _hasActiveWeatherRequest = false;

            CancelQueueHandle(ref _iconRequestHandle);
            _pendingIconUrl = null;
        }

        private void CancelQueueHandle(ref QueuedTaskHandle handle)
        {
            if (!handle.IsValid)
                return;

            _webRequestQueue.Remove(handle);
            _webRequestQueue.Cancel(handle);
            handle = default;
        }

        private void HandleWeatherCompletion(QueuedTaskHandle handle)
        {
            handle.Task
                .ContinueWith(_ => Reset(handle))
                .Forget(_ => Reset(handle));

            void Reset(QueuedTaskHandle finishedHandle)
            {
                if (_weatherRequestHandle.Id != finishedHandle.Id)
                    return;

                _weatherRequestHandle = default;
                _hasActiveWeatherRequest = false;
            }
        }

        private void HandleIconCompletion(QueuedTaskHandle handle, string iconUrl)
        {
            handle.Task
                .ContinueWith(_ => Reset(handle))
                .Forget(_ => Reset(handle));

            void Reset(QueuedTaskHandle finishedHandle)
            {
                if (_iconRequestHandle.Id != finishedHandle.Id)
                    return;

                _iconRequestHandle = default;
                if (string.Equals(_pendingIconUrl, iconUrl, StringComparison.Ordinal))
                    _pendingIconUrl = null;
            }
        }

        private void ReleaseIconTexture()
        {
            if (!_iconTexture)
                return;

            UnityEngine.Object.Destroy(_iconTexture);
            _iconTexture = null;
            _view.Icon.texture = null;
        }

        private static string GetJsonStringValue(string json, string key)
        {
            var keyStart = json.IndexOf(key, StringComparison.Ordinal);
            if (keyStart < 0)
                return null;

            var valueStart = FindJsonValueStart(json, keyStart + key.Length);
            if (valueStart < 0 || valueStart >= json.Length || json[valueStart] != '"')
                return null;

            valueStart++;
            var valueEnd = json.IndexOf('"', valueStart);
            if (valueEnd < 0)
                return null;

            return json.Substring(valueStart, valueEnd - valueStart);
        }

        private static int? GetJsonIntValue(string json, string key)
        {
            var keyStart = json.IndexOf(key, StringComparison.Ordinal);
            if (keyStart < 0)
                return null;

            var valueStart = FindJsonValueStart(json, keyStart + key.Length);
            if (valueStart < 0 || valueStart >= json.Length)
                return null;

            var valueEnd = valueStart;

            if (valueEnd < json.Length && json[valueEnd] == '-')
                valueEnd++;

            while (valueEnd < json.Length && char.IsDigit(json[valueEnd]))
                valueEnd++;

            if (valueEnd == valueStart)
                return null;

            if (!int.TryParse(json.Substring(valueStart, valueEnd - valueStart), out var value))
                return null;

            return value;
        }

        private static string GetFirstPeriodJson(string json)
        {
            const string periodsKey = "\"periods\"";
            var periodsStart = json.IndexOf(periodsKey, StringComparison.Ordinal);
            if (periodsStart < 0)
                return null;

            var arrayStart = FindJsonValueStart(json, periodsStart + periodsKey.Length);
            if (arrayStart < 0 || arrayStart >= json.Length || json[arrayStart] != '[')
                return null;

            var firstObjectStart = json.IndexOf('{', arrayStart + 1);
            if (firstObjectStart < 0)
                return null;

            var depth = 0;
            for (var i = firstObjectStart; i < json.Length; i++)
            {
                if (json[i] == '{')
                    depth++;
                else if (json[i] == '}')
                {
                    depth--;
                    if (depth == 0)
                        return json.Substring(firstObjectStart, i - firstObjectStart + 1);
                }
            }

            return null;
        }

        private static int FindJsonValueStart(string json, int startIndex)
        {
            var colonIndex = json.IndexOf(':', startIndex);
            if (colonIndex < 0)
                return -1;

            var valueStart = colonIndex + 1;
            while (valueStart < json.Length && char.IsWhiteSpace(json[valueStart]))
                valueStart++;

            return valueStart;
        }
    }
}
