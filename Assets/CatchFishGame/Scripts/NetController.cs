using System.Collections;
using UnityEngine;

// [SerializeField] 字段由 Inspector 赋值,禁用 CS0649 误报
#pragma warning disable CS0649

namespace CatchFish
{
    // 渔网控制器:跟随手掌位置移动;握拳瞬间在网位置做概率捕鱼判定。
    public class NetController : MonoBehaviour
    {
        [Header("引用")]
        [SerializeField] HandGestureDetector _detector;  // 手势检测器(拖入)
        [SerializeField] Camera _camera;                  // 正交相机;留空则自动用 Camera.main

        [Header("渔网参数")]
        [SerializeField] float _netRadius = 1.2f;          // 捕鱼判定半径(世界单位)

        [Header("音效(可选)")]
        [SerializeField] AudioSource _catchSound;         // 捕鱼成功音效

        SpriteRenderer _sprite;
        Vector3 _baseScale;

        void Awake()
        {
            _sprite = GetComponent<SpriteRenderer>();
            if (_sprite != null)
            {
                _baseScale = transform.localScale;
                _sprite.enabled = false;  // 初始隐藏,直到检测到手
            }
            if (_camera == null) _camera = Camera.main;
        }

        void OnEnable()
        {
            if (_detector != null) _detector.OnFistTriggered += HandleCatch;
        }

        void OnDisable()
        {
            if (_detector != null) _detector.OnFistTriggered -= HandleCatch;
        }

        void LateUpdate()
        {
            if (_detector == null) return;

            if (_detector.HandDetected)
            {
                if (_sprite != null) _sprite.enabled = true;

                // 手掌归一化坐标(0~1)→ 世界坐标(视口→世界)
                Vector3 wp = _camera.ViewportToWorldPoint(
                    new Vector3(_detector.HandPosition.x, _detector.HandPosition.y, 0));
                wp.z = 0;  // 锁回 2D 平面
                transform.position = wp;
            }
            else if (_sprite != null)
            {
                _sprite.enabled = false;
            }
        }

        // 握拳瞬间:网范围内的鱼,各自按 catchRate 判定是否捕获
        void HandleCatch()
        {
            StartCoroutine(CatchAnim());

            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, _netRadius);
            int totalScore = 0;
            int caught = 0;
            foreach (var hit in hits)
            {
                if (!hit.CompareTag("Fish")) continue;
                var fish = hit.GetComponent<Fish>();
                if (fish == null) continue;

                if (Random.value <= fish.CatchRate)
                {
                    totalScore += fish.Die();
                    caught++;
                }
            }

            if (caught > 0)
            {
                if (GameManager.Instance != null) GameManager.Instance.AddScore(totalScore);
                if (_catchSound != null) _catchSound.Play();
            }
        }

        // 网收紧动画(握拳时缩一下再弹回)
        IEnumerator CatchAnim()
        {
            if (_sprite == null) yield break;
            float dur = 0.18f;
            float e = 0;
            while (e < dur)
            {
                e += Time.deltaTime;
                float k = Mathf.Sin((e / dur) * Mathf.PI);  // 0→1→0
                transform.localScale = _baseScale * (1f - 0.25f * k);
                yield return null;
            }
            transform.localScale = _baseScale;
        }

        // Scene 视图显示捕鱼判定范围(调试用)
        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, _netRadius);
        }
    }
}
