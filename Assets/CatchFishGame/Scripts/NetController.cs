using System.Collections;
using UnityEngine;
using UnityEngine.UI;

#pragma warning disable CS0649

namespace CatchFish
{
    public class NetController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] HandGestureDetector _detector;
        [SerializeField] Camera _camera;
        [SerializeField] RectTransform _floatCanvas;
        [SerializeField] int _netCost = 5;

        [Header("Net")]
        [SerializeField] float _netRadius = 1.2f;
        [SerializeField] float _followSmooth = 12f;

        [Header("Net Bag Catch Rate")]
        [SerializeField] float _smallFishRateThreshold = 0.65f;
        [SerializeField] float _netBagSmallFishMultiplier = 1.4f;
        [SerializeField] float _netBagBigFishMultiplier = 0.55f;

        [Header("Tool Visuals")]
        [SerializeField] Sprite _normalNetSprite;
        [SerializeField] Sprite _netBagSprite;
        [SerializeField] Color _normalNetColor = Color.white;
        [SerializeField] Color _netBagColor = Color.white;
        [SerializeField] float _netBagVisualScale = 0.62f;
        [SerializeField] float _pinchVisualEnterDelay = 0.12f;
        [SerializeField] float _pinchVisualExitDelay = 0.18f;
        [SerializeField] Color _normalScoreColor = Color.yellow;
        [SerializeField] Color _netBagScoreColor = new Color(0.2f, 0.9f, 1f, 1f);

        [Header("Audio")]
        [SerializeField] AudioSource _swingSound;
        [SerializeField] AudioSource _catchSound;

        SpriteRenderer _sprite;
        Sprite _runtimeNetBagSprite;
        Vector3 _baseScale;
        bool _showNetBag;
        bool _isCatching;
        float _toolSwitchTimer;

        void Awake()
        {
            _sprite = GetComponent<SpriteRenderer>();
            if (_sprite != null)
            {
                _baseScale = transform.localScale;
                _sprite.enabled = false;
                if (_normalNetSprite == null) _normalNetSprite = _sprite.sprite;
                _sprite.color = _normalNetColor;
            }

            if (_camera == null) _camera = Camera.main;
        }

        void OnEnable()
        {
            if (_detector == null) return;
            _detector.OnFistTriggered += HandleCatch;
            _detector.OnPinchTriggered += HandleNetBagCatch;
        }

        void OnDisable()
        {
            if (_detector == null) return;
            _detector.OnFistTriggered -= HandleCatch;
            _detector.OnPinchTriggered -= HandleNetBagCatch;
        }

        void LateUpdate()
        {
            if (_detector == null || _camera == null) return;

            if (_detector.HandDetected)
            {
                UpdateToolMode(_detector.IsNetBagPose);
                SetToolVisual(_showNetBag);
                if (_sprite != null) _sprite.enabled = true;
                if (!_isCatching) ApplyToolScale(_showNetBag);

                var target = _camera.ViewportToWorldPoint(
                    new Vector3(_detector.HandPosition.x, _detector.HandPosition.y, 0));
                target.z = 0;
                transform.position = Vector3.Lerp(transform.position, target, Time.deltaTime * _followSmooth);
            }
            else
            {
                if (_sprite != null)
                {
                    _showNetBag = false;
                    _toolSwitchTimer = 0f;
                    SetToolVisual(false);
                    if (!_isCatching) ApplyToolScale(false);
                    _sprite.enabled = false;
                }

                var target = _camera.ViewportToWorldPoint(new Vector3(0.5f, 0.5f, 0));
                target.z = 0;
                transform.position = Vector3.Lerp(transform.position, target, Time.deltaTime * _followSmooth);
            }
        }

        void HandleCatch()
        {
            TryCatch(false);
        }

        void HandleNetBagCatch()
        {
            _showNetBag = true;
            _toolSwitchTimer = 0f;
            TryCatch(true);
        }

        float GetCatchRate(Fish fish, bool netBag)
        {
            if (!netBag) return fish.CatchRate;

            bool isSmallFish = fish.CatchRate >= _smallFishRateThreshold;
            float multiplier = isSmallFish ? _netBagSmallFishMultiplier : _netBagBigFishMultiplier;
            return Mathf.Clamp01(fish.CatchRate * multiplier);
        }

        void UpdateToolMode(bool rawPinch)
        {
            if (rawPinch == _showNetBag)
            {
                _toolSwitchTimer = 0f;
                return;
            }

            _toolSwitchTimer += Time.deltaTime;
            float delay = rawPinch ? _pinchVisualEnterDelay : _pinchVisualExitDelay;
            if (_toolSwitchTimer < delay) return;

            _showNetBag = rawPinch;
            _toolSwitchTimer = 0f;
        }

        void ApplyToolScale(bool netBag)
        {
            float scale = netBag ? _netBagVisualScale : 1f;
            transform.localScale = _baseScale * scale;
        }

        void SetToolVisual(bool netBag)
        {
            if (_sprite == null) return;

            if (netBag)
            {
                _sprite.sprite = GetNetBagSprite();
                _sprite.color = _netBagColor;
            }
            else
            {
                if (_normalNetSprite != null) _sprite.sprite = _normalNetSprite;
                _sprite.color = _normalNetColor;
            }
        }

        Sprite GetNetBagSprite()
        {
            if (_netBagSprite != null) return _netBagSprite;
            if (_runtimeNetBagSprite != null) return _runtimeNetBagSprite;

            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;

            var clear = new Color(0f, 0f, 0f, 0f);
            var fill = new Color(0.74f, 0.95f, 1f, 0.28f);
            var mesh = new Color(0.92f, 1f, 1f, 0.9f);
            var rim = new Color(0.5f, 0.86f, 0.95f, 0.95f);
            var handle = new Color(0.63f, 0.91f, 1f, 0.95f);
            var handleShadow = new Color(0.18f, 0.48f, 0.62f, 0.5f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    texture.SetPixel(x, y, clear);
                }
            }

            DrawEllipse(texture, new Vector2(55f, 77f), 32f, 27f, fill, true, 2f);
            DrawEllipse(texture, new Vector2(55f, 77f), 32f, 27f, rim, false, 4f);

            for (int offset = -28; offset <= 28; offset += 14)
            {
                DrawLine(texture, new Vector2(29f + offset, 55f), new Vector2(77f + offset, 98f), mesh, 1);
                DrawLine(texture, new Vector2(83f - offset, 55f), new Vector2(35f - offset, 98f), mesh, 1);
            }

            DrawLine(texture, new Vector2(70f, 55f), new Vector2(104f, 25f), handleShadow, 7);
            DrawLine(texture, new Vector2(70f, 55f), new Vector2(104f, 25f), handle, 5);
            DrawEllipse(texture, new Vector2(55f, 77f), 17f, 13f, new Color(1f, 1f, 1f, 0.12f), true, 1f);

            texture.Apply();
            _runtimeNetBagSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            _runtimeNetBagSprite.name = "Runtime Net Bag";
            return _runtimeNetBagSprite;
        }

        void DrawEllipse(Texture2D texture, Vector2 center, float radiusX, float radiusY, Color color, bool fill, float thickness)
        {
            for (int y = 0; y < texture.height; y++)
            {
                for (int x = 0; x < texture.width; x++)
                {
                    float dx = (x - center.x) / radiusX;
                    float dy = (y - center.y) / radiusY;
                    float distance = dx * dx + dy * dy;
                    bool inside = fill ? distance <= 1f : Mathf.Abs(distance - 1f) <= thickness / Mathf.Min(radiusX, radiusY);
                    if (!inside) continue;

                    texture.SetPixel(x, y, Blend(texture.GetPixel(x, y), color));
                }
            }
        }

        void DrawLine(Texture2D texture, Vector2 start, Vector2 end, Color color, int thickness)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(start, end)));
            for (int i = 0; i <= steps; i++)
            {
                Vector2 point = Vector2.Lerp(start, end, i / (float)steps);
                for (int oy = -thickness; oy <= thickness; oy++)
                {
                    for (int ox = -thickness; ox <= thickness; ox++)
                    {
                        if (ox * ox + oy * oy > thickness * thickness) continue;

                        int x = Mathf.RoundToInt(point.x) + ox;
                        int y = Mathf.RoundToInt(point.y) + oy;
                        if (x < 0 || y < 0 || x >= texture.width || y >= texture.height) continue;

                        texture.SetPixel(x, y, Blend(texture.GetPixel(x, y), color));
                    }
                }
            }
        }

        Color Blend(Color background, Color foreground)
        {
            float alpha = foreground.a + background.a * (1f - foreground.a);
            if (alpha <= 0f) return Color.clear;

            float red = (foreground.r * foreground.a + background.r * background.a * (1f - foreground.a)) / alpha;
            float green = (foreground.g * foreground.a + background.g * background.a * (1f - foreground.a)) / alpha;
            float blue = (foreground.b * foreground.a + background.b * background.a * (1f - foreground.a)) / alpha;
            return new Color(red, green, blue, alpha);
        }

        void TryCatch(bool netBag)
        {
            if (GameManager.Instance != null && !GameManager.Instance.SpendCoins(_netCost)) return;

            SetToolVisual(netBag);
            if (_swingSound != null) _swingSound.Play();
            StartCoroutine(CatchAnim(netBag));

            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, _netRadius);
            int totalScore = 0;
            int caught = 0;

            foreach (var hit in hits)
            {
                if (!hit.CompareTag("Fish")) continue;

                var fish = hit.GetComponent<Fish>();
                if (fish == null) continue;

                if (Random.value <= GetCatchRate(fish, netBag))
                {
                    Vector3 fishPosition = fish.transform.position;
                    int score = fish.Die();
                    totalScore += score;
                    caught++;
                    SpawnFloat("+" + score, fishPosition, netBag ? _netBagScoreColor : _normalScoreColor);
                }
            }

            if (caught > 0)
            {
                GameManager.Instance?.AddScore(totalScore);
                GameManager.Instance?.AddCoins(totalScore);
                if (_catchSound != null) _catchSound.Play();
            }
        }

        void SpawnFloat(string text, Vector3 worldPosition, Color color)
        {
            if (_floatCanvas == null || _camera == null) return;

            var go = new GameObject("float");
            go.transform.SetParent(_floatCanvas, false);

            var label = go.AddComponent<Text>();
            label.text = text;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = color;
            label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            label.fontSize = 34;
            label.fontStyle = FontStyle.Bold;
            label.raycastTarget = false;

            var rt = (RectTransform)go.transform;
            rt.position = _camera.WorldToScreenPoint(worldPosition);
            rt.sizeDelta = new Vector2(120, 46);
            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.7f);
            shadow.effectDistance = new Vector2(2f, -2f);
            go.AddComponent<FloatingText>();
        }

        IEnumerator CatchAnim(bool netBag)
        {
            if (_sprite == null) yield break;

            _isCatching = true;
            SetToolVisual(netBag);

            float duration = 0.25f;
            float baseVisualScale = netBag ? _netBagVisualScale : 1f;
            float elapsed = 0f;
            Color originalColor = _sprite.color;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                float pulse = Mathf.Sin(progress * Mathf.PI);
                float squeeze = netBag ? 0.78f : 0.5f;
                transform.localScale = _baseScale * baseVisualScale * (1f - squeeze * pulse);
                if (netBag)
                {
                    _sprite.color = Color.Lerp(originalColor, new Color(0.72f, 1f, 1f, 1f), pulse);
                    transform.Rotate(Vector3.forward, 180f * Time.deltaTime);
                }
                yield return null;
            }

            _sprite.color = originalColor;
            transform.rotation = Quaternion.identity;
            _isCatching = false;
            ApplyToolScale(_showNetBag);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, _netRadius);
        }
    }
}
