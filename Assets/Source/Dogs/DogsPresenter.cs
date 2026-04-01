using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using R3;
using Source.Common.Optional;
using Source.Common.Presentation;
using Source.Common.Requests;
using Source.Popup;
using Source.Tabs;
using Source.WebRequests;
using UnityEngine;
using UnityEngine.Networking;
using Zenject;

namespace Source.Dogs
{
    public class DogsPresenter : APresenter, IDisposable
    {
        private const string BreedsUrl = "https://dogapi.dog/api/v2/breeds";

        private readonly DogsView _dogsView;
        private readonly PopupService _popupService;
        private readonly TaskQueue _webRequestQueue;
        private readonly int _breedCount;
        private readonly Dictionary<DogTitleView, string> _titleViewToBreedIdMap = new();
        private readonly IDisposable _sub;

        private Option<QueuedTaskHandle> _mainRequestHandle;
        private Option<QueuedTaskHandle> _breedRequestHandle;
        private DogTitleView _breedRequestTitleView;
        private bool _mainRequestCompleted;

        public DogsPresenter(
            Tabs.Tabs tabs,
            DogsView dogsView,
            PopupService popupService,
            [Inject(Id = WebRequestInstaller.WebRequestTaskQueueId)] TaskQueue webRequestQueue,
            int breedCount)
        {
            _dogsView = dogsView;
            _popupService = popupService;
            _webRequestQueue = webRequestQueue;
            _breedCount = breedCount;

            var titleClickedSub = dogsView.TitleClicked.Subscribe(OnTitleClicked);

            var tabsSub = tabs
                .Subscribe(tabKind => SetActive(tabKind == ETabs.Dogs));
            
            _sub = Disposable.Combine(titleClickedSub, tabsSub);
        }

        protected override void OnActiveStateChanged()
        {
            _dogsView.gameObject.SetActive(IsActive);

            if (IsActive)
                EnqueueMainRequestIfNeeded();
            else
            {
                CancelMainRequestIfAny();
                CancelBreedRequestIfAny();
            }
        }

        public void Dispose()
        {
            CancelMainRequestIfAny();
            CancelBreedRequestIfAny();
            _sub.Dispose();
        }

        private void EnqueueMainRequestIfNeeded()
        {
            if (_mainRequestCompleted || _mainRequestHandle.IsSome)
                return;

            var handle = _webRequestQueue.Enqueue(FetchBreedsAsync);
            _mainRequestHandle = Option<QueuedTaskHandle>.Some(handle);
            _dogsView.IsLoading = true;
            HandleMainCompletion(handle);
        }

        private async UniTask FetchBreedsAsync(System.Threading.CancellationToken ct)
        {
            using var request = UnityWebRequest.Get(BreedsUrl);
            using var abortRegistration = ct.Register(request.Abort);

            var operation = await request.SendWebRequest();

            if (ct.IsCancellationRequested)
                return;

            if (operation.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning($"Dogs request is not succeeded: {operation.result}.");
                return;
            }

            var json = request.downloadHandler.text;
            _titleViewToBreedIdMap.Clear();
            var searchStart = 0;
            var index = 0;
            while (index < _breedCount && TryReadNextBreed(json, ref searchStart, out var breed))
            {
                var titleView = _dogsView.DisplayTitleView();
                _titleViewToBreedIdMap[titleView] = breed.Id;
                titleView.NameLabel.text = breed.Name;
                titleView.NumberLabel.text = (index + 1).ToString();
                index++;
            }

            _mainRequestCompleted = true;
        }

        private void OnTitleClicked(DogTitleView titleView)
        {
            if (!_titleViewToBreedIdMap.TryGetValue(titleView, out var breedId) || string.IsNullOrWhiteSpace(breedId))
                return;

            CancelBreedRequestIfAny();

            var handle = _webRequestQueue.Enqueue(ct => FetchBreedAsync(breedId, ct));
            _breedRequestHandle = Option<QueuedTaskHandle>.Some(handle);
            _breedRequestTitleView = titleView;
            _breedRequestTitleView.IsLoading = true;
            HandleBreedCompletion(handle);
        }

        private async UniTask FetchBreedAsync(string breedId, System.Threading.CancellationToken ct)
        {
            var url = $"{BreedsUrl}/{UnityWebRequest.EscapeURL(breedId)}";
            using var request = UnityWebRequest.Get(url);
            using var abortRegistration = ct.Register(request.Abort);

            var operation = await request.SendWebRequest();

            if (ct.IsCancellationRequested)
                return;

            if (operation.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning($"Dogs breed request is not succeeded: {operation.result}.");
                return;
            }

            var json = request.downloadHandler.text;
            var searchStart = 0;
            if (!TryReadNextBreed(json, ref searchStart, out var breed))
            {
                Debug.LogWarning("Dogs breed response does not contain data.");
                return;
            }

            _popupService.ShowPopup(breed.Name, breed.Description);
        }

        private void CancelMainRequestIfAny()
        {
            if (!_mainRequestHandle.IsSome)
                return;

            var handle = _mainRequestHandle.Value;
            if (handle.IsValid)
            {
                _webRequestQueue.Remove(handle);
                _webRequestQueue.Cancel(handle);
            }

            _mainRequestHandle = Option<QueuedTaskHandle>.None;
            _dogsView.IsLoading = false;
        }

        private void CancelBreedRequestIfAny()
        {
            if (!_breedRequestHandle.IsSome)
                return;

            var handle = _breedRequestHandle.Value;
            if (handle.IsValid)
            {
                _webRequestQueue.Remove(handle);
                _webRequestQueue.Cancel(handle);
            }

            _breedRequestHandle = Option<QueuedTaskHandle>.None;
            if (_breedRequestTitleView)
                _breedRequestTitleView.IsLoading = false;
            _breedRequestTitleView = null;
        }

        private void HandleMainCompletion(QueuedTaskHandle handle)
        {
            handle.Task
                .ContinueWith(_ => Reset(handle))
                .Forget(_ => Reset(handle));

            void Reset(QueuedTaskHandle finishedHandle)
            {
                if (!_mainRequestHandle.IsSome || _mainRequestHandle.Value.Id != finishedHandle.Id)
                    return;

                _mainRequestHandle = Option<QueuedTaskHandle>.None;
                _dogsView.IsLoading = false;
            }
        }

        private void HandleBreedCompletion(QueuedTaskHandle handle)
        {
            handle.Task
                .ContinueWith(_ => Reset(handle))
                .Forget(_ => Reset(handle));

            void Reset(QueuedTaskHandle finishedHandle)
            {
                if (!_breedRequestHandle.IsSome || _breedRequestHandle.Value.Id != finishedHandle.Id)
                    return;

                _breedRequestHandle = Option<QueuedTaskHandle>.None;
                if (_breedRequestTitleView)
                    _breedRequestTitleView.IsLoading = false;
                _breedRequestTitleView = null;
            }
        }

        private static bool TryReadNextBreed(string json, ref int searchStart, out BreedData breed)
        {
            breed = default;

            var attributesKeyStart = json.IndexOf("\"attributes\"", searchStart, StringComparison.Ordinal);
            if (attributesKeyStart < 0)
                return false;

            var idKeyStart = json.LastIndexOf("\"id\"", attributesKeyStart, StringComparison.Ordinal);
            var id = idKeyStart >= 0 ? GetJsonStringValue(json, "\"id\"", idKeyStart) : null;

            var attributesValueStart = FindJsonValueStart(json, attributesKeyStart + "\"attributes\"".Length);
            if (attributesValueStart < 0 || attributesValueStart >= json.Length || json[attributesValueStart] != '{')
                return false;

            var attributesValueEnd = FindMatchingObjectEnd(json, attributesValueStart);
            if (attributesValueEnd < 0)
                return false;

            var attributesJson = json.Substring(attributesValueStart, attributesValueEnd - attributesValueStart + 1);
            var name = GetJsonStringValue(attributesJson, "\"name\"");
            var description = GetJsonStringValue(attributesJson, "\"description\"") ?? string.Empty;
            searchStart = attributesValueEnd + 1;

            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(name))
                return false;

            breed = new BreedData(id, name, description);
            return true;
        }

        private static string GetJsonStringValue(string json, string key)
        {
            return GetJsonStringValue(json, key, 0);
        }

        private static string GetJsonStringValue(string json, string key, int startIndex)
        {
            var keyStart = json.IndexOf(key, startIndex, StringComparison.Ordinal);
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

        private static int FindMatchingObjectEnd(string json, int objectStart)
        {
            var depth = 0;
            for (var i = objectStart; i < json.Length; i++)
            {
                if (json[i] == '{')
                    depth++;
                else if (json[i] == '}')
                {
                    depth--;
                    if (depth == 0)
                        return i;
                }
            }

            return -1;
        }

        private readonly struct BreedData
        {
            public BreedData(string id, string name, string description)
            {
                Id = id;
                Name = name;
                Description = description;
            }

            public string Id { get; }
            public string Name { get; }
            public string Description { get; }
        }
    }
}
