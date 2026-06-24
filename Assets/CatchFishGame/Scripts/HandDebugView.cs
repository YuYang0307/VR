using MediaPipe.HandPose;
using UnityEngine;
using UnityEngine.UI;

// [SerializeField] 字段由 Inspector 赋值,禁用 CS0649 误报
#pragma warning disable CS0649

namespace CatchFish
{
    // 全屏手部骨架可视化:在游戏画面上直接绘制 21 个关键点 + 骨架连线,
    // 代替渔网图标作为"手"的视觉。复用 HandGestureDetector.Pipeline。
    // 点坐标与游戏网同一映射 (1-x)/2,(y+1)/2,方向与网一致(镜像直觉)。
    public class HandDebugView : MonoBehaviour
    {
        [SerializeField] HandGestureDetector _detector;
        [SerializeField] RectTransform _container;   // 全屏容器(Canvas 下,锚点 Stretch 覆盖屏幕)
        [SerializeField] Color _pointColor = new Color(1f, 0.4f, 0.7f);
        [SerializeField] Color _boneColor = Color.white;
        [SerializeField] float _pointSize = 14f;
        [SerializeField] float _boneWidth = 4f;

        // MediaPipe 21 关键点的骨架连接
        static readonly int[,] _bones = {
            {0,1},{1,2},{2,3},{3,4},          // 拇指
            {0,5},{5,6},{6,7},{7,8},          // 食指
            {5,9},{9,10},{10,11},{11,12},     // 中指
            {9,13},{13,14},{14,15},{15,16},   // 无名指
            {13,17},{17,18},{18,19},{19,20},  // 小指
            {0,17},                            // 掌底
        };

        Image[] _points;
        Image[] _lines;
        float _w, _h;

        void Start()
        {
            _points = new Image[HandPipeline.KeyPointCount];
            for (int i = 0; i < _points.Length; i++)
                _points[i] = NewDot(_container, _pointColor, _pointSize);

            int n = _bones.GetLength(0);
            _lines = new Image[n];
            for (int i = 0; i < n; i++)
                _lines[i] = NewDot(_container, _boneColor, 0);  // 长度每帧动态设
        }

        Image NewDot(RectTransform parent, Color color, float size)
        {
            var go = new GameObject("kp");
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(size, size);
            return img;
        }

        void LateUpdate()
        {
            var pipeline = _detector != null ? _detector.Pipeline : null;
            if (pipeline == null || _points == null) return;

            _w = _container.rect.width;
            _h = _container.rect.height;
            bool show = _detector.HandDetected;

            for (int i = 0; i < _points.Length; i++)
            {
                _points[i].rectTransform.anchoredPosition = Map(pipeline.GetKeyPoint(i));
                _points[i].enabled = show;
            }

            for (int i = 0; i < _lines.Length; i++)
            {
                var p1 = Map(pipeline.GetKeyPoint(_bones[i, 0]));
                var p2 = Map(pipeline.GetKeyPoint(_bones[i, 1]));
                var delta = p2 - p1;
                var rt = _lines[i].rectTransform;
                rt.anchoredPosition = (p1 + p2) * 0.5f;
                rt.sizeDelta = new Vector2(delta.magnitude, _boneWidth);
                rt.localEulerAngles = new Vector3(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
                _lines[i].enabled = show;
            }
        }

        Vector2 Map(Vector3 kp)
        {
            // NDC(-1~1)直接映射到屏幕,与 TestVisualizer 完全一致(精准,不加灵敏度放大、不镜像)
            float u = (kp.x + 1f) * 0.5f;
            float v = (kp.y + 1f) * 0.5f;
            return new Vector2((u - 0.5f) * _w, (v - 0.5f) * _h);
        }
    }
}
