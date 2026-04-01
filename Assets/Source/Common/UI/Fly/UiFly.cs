using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace Source.Common.Ui
{
    public static class UiFly
    {
        public sealed class Runner
        {
            private readonly Canvas _canvas;
            private readonly Point _start;
            private readonly Point _end;
            private readonly Action<RectTransform> _onComplete;
            private readonly float _moveDuration;
            private readonly float _scaleInDuration;
            private readonly float _scaleOutDuration;
            private readonly Ease _moveEase;
            private readonly Ease _scaleInEase;
            private readonly Ease _scaleOutEase;

            public Runner(
                Canvas canvas,
                Point start,
                Point end, 
                Action<RectTransform> onComplete = null,
                float moveDuration = 0.5f,
                float scaleInDuration = 0.12f,
                float scaleOutDuration = 0.12f,
                Ease moveEase = Ease.InOutQuad,
                Ease scaleInEase = Ease.OutBack,
                Ease scaleOutEase = Ease.InBack)
            {
                _start = start;
                _end = end;
                _canvas = canvas;
                _onComplete = onComplete;
                _moveDuration = moveDuration;
                _scaleInDuration = scaleInDuration;
                _scaleOutDuration = scaleOutDuration;
                _moveEase = moveEase;
                _scaleInEase = scaleInEase;
                _scaleOutEase = scaleOutEase;
            }

            public Tween Do(RectTransform agent) =>
                UiFly.Do(
                    _canvas,
                    agent,
                    _start,
                    _end,
                    _onComplete,
                    _moveDuration,
                    _scaleInDuration,
                    _scaleOutDuration,
                    _moveEase,
                    _scaleInEase,
                    _scaleOutEase);
        }

        public readonly struct Point
        {
            private readonly RectTransform _rectTransform;
            private readonly Vector2 _screenPosition;
            private readonly bool _useRectTransform;

            private Point(RectTransform rectTransform)
            {
                _rectTransform = rectTransform;
                _screenPosition = default;
                _useRectTransform = true;
            }

            private Point(Vector2 screenPosition)
            {
                _rectTransform = null;
                _screenPosition = screenPosition;
                _useRectTransform = false;
            }

            public static Point From(RectTransform rectTransform) => new(rectTransform);

            public static Point From(Vector2 screenPosition) => new(screenPosition);

            public Vector2 ResolveScreenPosition(Canvas canvas) =>
                _useRectTransform ? GetScreenPosition(canvas, _rectTransform) : _screenPosition;
        }

        public static Tween Do(
            Canvas canvas,
            RectTransform agent,
            Point start,
            Point end,
            Action<RectTransform> onComplete = null,
            float moveDuration = 0.5f,
            float scaleInDuration = 0.12f,
            float scaleOutDuration = 0.12f,
            Ease moveEase = Ease.InOutQuad,
            Ease scaleInEase = Ease.OutBack,
            Ease scaleOutEase = Ease.InBack)
        {
            if(agent.root.gameObject != canvas.gameObject)
                agent.SetParent(canvas.transform);
            
            var root = ResolveRoot(agent, canvas);
            var startScreenPosition = start.ResolveScreenPosition(canvas);
            var endScreenPosition = end.ResolveScreenPosition(canvas);
            var startAnchoredPosition = ScreenToAnchoredPosition(canvas, root, startScreenPosition);
            var endAnchoredPosition = ScreenToAnchoredPosition(canvas, root, endScreenPosition);
            var scaleOutStartTime = Mathf.Max(0f, moveDuration - scaleOutDuration);

            agent.SetParent(root, false);
            agent.anchorMin = agent.anchorMax = new Vector2(0.5f, 0.5f);
            agent.anchoredPosition = startAnchoredPosition;
            var localPosition = agent.localPosition;
            agent.localPosition = new Vector3(localPosition.x, localPosition.y, 0f);
            agent.localScale = Vector3.zero;
            agent.SetAsLastSibling();

            DisableRaycasts(agent);

            return DOTween.Sequence()
                .Append(agent.DOScale(Vector3.one, scaleInDuration).SetEase(scaleInEase))
                .Join(agent.DOAnchorPos(endAnchoredPosition, moveDuration).SetEase(moveEase))
                .Insert(scaleOutStartTime, agent.DOScale(Vector3.zero, scaleOutDuration).SetEase(scaleOutEase))
                .OnComplete(() => onComplete?.Invoke(agent));
        }

        private static RectTransform ResolveRoot(RectTransform agent, Canvas canvas) =>
            agent.parent as RectTransform ?? (RectTransform)canvas.transform;

        private static Vector2 GetScreenPosition(Canvas canvas, RectTransform rectTransform)
        {
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var worldPoint = rectTransform.TransformPoint(rectTransform.rect.center);
            return RectTransformUtility.WorldToScreenPoint(camera, worldPoint);
        }

        private static Vector2 ScreenToAnchoredPosition(Canvas canvas, RectTransform root, Vector2 screenPosition)
        {
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screenPosition, camera, out var localPoint);
            return localPoint;
        }

        private static void DisableRaycasts(RectTransform animatedVisual)
        {
            foreach (var graphic in animatedVisual.GetComponentsInChildren<Graphic>(true))
                graphic.raycastTarget = false;
        }
    }
}
