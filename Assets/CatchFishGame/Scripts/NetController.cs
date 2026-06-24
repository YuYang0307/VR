using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// [SerializeField] 字段由 Inspector 赋值,禁用 CS0649 误报
#pragma warning disable CS0649

namespace CatchFish
{
    // 渔网控制器:平滑跟随手掌;握拳扣金币撒网,网内鱼按概率判定,得分+金币+飘字。
    public class NetController : MonoBehaviour
    {
        [Header("引用")]
        [SerializeField] HandGestureDetector _detector;
        [SerializeField] Camera _camera;
        [SerializeField] RectTransform _floatCanvas;   // 飘字所在 Canvas(全屏)
        [SerializeField] int _netCost = 5;              // 每次撒网耗金币

        [Header("渔网")]
        [SerializeField] float _netRadius = 1.2f;
        [SerializeField] float _followSmooth = 12f;     // 跟手平滑(越大越跟手)

        [Header("音效")]
        [SerializeField] AudioSource _swingSound;
        [SerializeField] AudioSource _catchSound;

        SpriteRenderer _sprite;
        Vector3 _baseScale;

        void Awake()
        {
            _sprite = GetComponent<SpriteRenderer>();
            if (_sprite != null) { _baseScale = transform.localScale; _sprite.enabled = false; }
            if (_camera == null) _camera = Camera.main;
        }

        void OnEnable() { if (_detector != null) _detector.OnFistTriggered += HandleCatch; }
        void OnDisable() { if (_detector != null) _detector.OnFistTriggered -= HandleCatch; }

        void LateUpdate()
        {
            if (_detector == null) return;
            if (_detector.HandDetected)
            {
                if (_sprite != null) _sprite.enabled = true;
                var target = _camera.ViewportToWorldPoint(
                    new Vector3(_detector.HandPosition.x, _detector.HandPosition.y, 0));
                target.z = 0;
                transform.position = Vector3.Lerp(transform.position, target, Time.deltaTime * _followSmooth);
            }
            else if (_sprite != null) _sprite.enabled = false;
        }

        void HandleCatch()
        {
            // 撒网扣金币,不够则不撒(无声、无动画)
            if (GameManager.Instance != null && !GameManager.Instance.SpendCoins(_netCost)) return;

            if (_swingSound != null) _swingSound.Play();
            StartCoroutine(CatchAnim());

            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, _netRadius);
            int totalScore = 0, caught = 0;
            foreach (var hit in hits)
            {
                if (!hit.CompareTag("Fish")) continue;
                var fish = hit.GetComponent<Fish>();
                if (fish == null) continue;
                if (Random.value <= fish.CatchRate)
                {
                    Vector3 fpos = fish.transform.position;
                    int s = fish.Die();
                    totalScore += s; caught++;
                    SpawnFloat("+" + s, fpos);
                }
            }

            if (caught > 0)
            {
                GameManager.Instance?.AddScore(totalScore);
                GameManager.Instance?.AddCoins(totalScore);
                if (_catchSound != null) _catchSound.Play();
            }
        }

        // 在世界位置生成一个向上飘的分数文字
        void SpawnFloat(string s, Vector3 worldPos)
        {
            if (_floatCanvas == null) return;
            var go = new GameObject("float");
            go.transform.SetParent(_floatCanvas, false);
            var t = go.AddComponent<Text>();
            t.text = s; t.alignment = TextAnchor.MiddleCenter; t.color = Color.yellow;
            t.fontSize = 30; t.raycastTarget = false;
            var rt = (RectTransform)go.transform;
            rt.position = _camera.WorldToScreenPoint(worldPos);
            rt.sizeDelta = new Vector2(100, 40);
            go.AddComponent<FloatingText>();
        }

        // 网收紧动画(握拳时缩一下再弹回)
        IEnumerator CatchAnim()
        {
            if (_sprite == null) yield break;
            float dur = 0.25f, e = 0;
            while (e < dur)
            {
                e += Time.deltaTime;
                float k = Mathf.Sin((e / dur) * Mathf.PI);
                transform.localScale = _baseScale * (1f - 0.5f * k);
                yield return null;
            }
            transform.localScale = _baseScale;
        }

        void OnDrawGizmosSelected() { Gizmos.color = Color.cyan; Gizmos.DrawWireSphere(transform.position, _netRadius); }
    }
}
