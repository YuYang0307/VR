using UnityEngine;
using UnityEngine.UI;

namespace CatchFish
{
    // 分数飘字:向上飘 + 淡出,自动销毁。
    public class FloatingText : MonoBehaviour
    {
        const float Life = 0.8f;
        const float Rise = 50f;
        Text _txt;
        Color _color;
        float _t = Life;

        void Start()
        {
            _txt = GetComponent<Text>();
            _color = _txt.color;
        }

        void Update()
        {
            _t -= Time.deltaTime;
            if (_t <= 0f) { Destroy(gameObject); return; }
            ((RectTransform)transform).anchoredPosition += Vector2.up * Rise * Time.deltaTime;
            _color.a = Mathf.Clamp01(_t / Life);
            _txt.color = _color;
        }
    }
}
