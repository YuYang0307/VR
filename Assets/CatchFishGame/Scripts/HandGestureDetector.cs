using Klak.TestTools;
using MediaPipe.HandPose;
using UnityEngine;

// [SerializeField] 字段由 Inspector 赋值;部分私有字段跨方法赋值,
// 编译期 CS0649(字段未赋值)为误报,整个文件禁用。
#pragma warning disable CS0649

namespace CatchFish
{
    // 手势检测器:每帧从 HandPipeline 读取 21 个关键点,
    // 输出"手掌归一化位置(已镜像)"和"握拳状态";握拳瞬间触发 OnFistTriggered。
    // 全场景只此一处 new HandPipeline;NetController / HandDebugView 复用 Pipeline 属性。
    public class HandGestureDetector : MonoBehaviour
    {
        [Header("输入")]
        [SerializeField] ImageSource _source;        // 摄像头源(拖入)
        [SerializeField] ResourceSet _resources;     // HandPose 资源(拖入 Assets/HandPose/ResourceSet)

        [Header("握拳判定")]
        [SerializeField] float _fistThreshold = 1.8f;  // ratio < 此值视为握拳(张开≈2.5,握拳≈1.5)
        [SerializeField] float _pinchThreshold = 0.55f;
        [SerializeField] float _pinchReadyThreshold = 1.55f;
        [SerializeField] float _fingerExtendedThreshold = 1.25f;
        [SerializeField] float _foldedFingerThreshold = 1.9f;
        [SerializeField] float _pinchExitThreshold = 0.72f;
        [SerializeField] int _pinchStableFramesRequired = 3;
        [SerializeField] float _smoothing = 0.3f;      // 低通滤波强度(0~1,越大越跟手)
        [SerializeField] float _minPalmWidth = 0.05f;   // 手掌宽度(归一化 0~1)低于此值视为"没有手"
        [SerializeField] float _fistCooldown = 0.4f;    // 握拳触发后冷却(秒),防止抖动连续抓

        [Header("映射范围")]
        [SerializeField] float _handRange = 0.5f;       // 水平(左右)有效活动范围;手在 ±此值内移动 → 网左右覆盖全屏
        [SerializeField] float _handRangeY = 0.4f;      // 垂直(上下)有效活动范围;画面横向时 y 范围较小,需更灵敏

        [Header("调试")]
        [SerializeField] bool _debugLog = true;        // 勾选则定期打印手势数据到 Console

        HandPipeline _pipeline;
        float _ratio;
        bool _ratioInited;
        bool _prevFist;
        bool _prevPinch;
        float _cooldownTimer;
        int _invalidFrames;
        int _pinchCandidateFrames;

        // —— 对外暴露 ——
        public bool HandDetected { get; private set; }             // 当前是否检测到手
        public Vector2 HandPosition { get; private set; }          // 归一化 0~1,左下原点,x 已镜像

        // 关键点 NDC(-1~1)→ 视口(0~1),带灵敏度;网和骨架共用,保证两者位置一致、满屏
        public Vector2 MapToViewport(Vector2 ndc)
        {
            float tx = Mathf.Clamp(ndc.x / _handRange, -1f, 1f);
            float ty = Mathf.Clamp(ndc.y / _handRangeY, -1f, 1f);
            return new Vector2((1f - tx) * 0.5f, (ty + 1f) * 0.5f);
        }
        public bool IsFist { get; private set; }                    // 当前是否握拳
        public bool IsPinch { get; private set; }
        public bool IsNetBagPose { get; private set; }
        public System.Action OnFistTriggered;                       // 从张开→握拳的瞬间触发一次
        public System.Action OnPinchTriggered;
        internal HandPipeline Pipeline => _pipeline;                // 供 HandDebugView 复用(internal:HandPipeline 类型本身非 public)

        static bool IsValidPoint(Vector3 p)
        {
            if (float.IsNaN(p.x) || float.IsNaN(p.y) || float.IsInfinity(p.x) || float.IsInfinity(p.y))
                return false;
            return Mathf.Abs(p.x) <= 2f && Mathf.Abs(p.y) <= 2f;
        }

        void MarkInvalidKeypoints(string reason)
        {
            _invalidFrames++;
            HandDetected = false;
            IsFist = false;
            IsPinch = false;
            IsNetBagPose = false;
            _prevFist = false;
            _prevPinch = false;
            _pinchCandidateFrames = 0;
            HandPosition = new Vector2(0.5f, 0.5f);
            if (_debugLog && Time.frameCount % 30 == 0)
                Debug.Log($"[Gesture] invalid keypoints ({reason}); resetting pipeline soon ({_invalidFrames})");
            if (_invalidFrames >= 10) ResetPipeline();
        }

        void Start()
        {
            if (_debugLog)
            {
                var devices = WebCamTexture.devices;
                var names = System.Array.ConvertAll(devices, d => d.name);
                Debug.Log("[Gesture] Unity webcam devices: " +
                          (names.Length == 0 ? "(none)" : string.Join(", ", names)));
            }

            ResetPipeline();
        }

        void OnDestroy()
        {
            _pipeline?.Dispose();
        }

        void ResetPipeline()
        {
            _pipeline?.Dispose();
            _pipeline = new HandPipeline(_resources);
            _pipeline.UseAsyncReadback = true;
            _invalidFrames = 0;
            _ratioInited = false;
        }

        void LateUpdate()
        {
            // 0. 引用检查(诊断:便于发现没拖引用的情况)
            if (_pipeline == null || _source == null)
            {
                if (_debugLog && Time.frameCount % 60 == 0)
                    Debug.Log($"[Gesture] 未运行 → pipeline已建:{_pipeline != null} source已拖:{_source != null}(检查 Inspector 引用)");
                return;
            }

            // 握拳冷却倒计时(防抖动连续触发)
            if (_cooldownTimer > 0) _cooldownTimer -= Time.deltaTime;

            // 1. 跑识别
            _pipeline.ProcessImage(_source.Texture);
            if (_debugLog && Time.frameCount % 120 == 0 && _source.Texture != null)
                Debug.Log($"[Gesture] source texture: {_source.Texture.width}x{_source.Texture.height}");

            // 关键点:手腕0、食指根5、小指根17、四指尖 8/12/16/20
            var wrist  = _pipeline.GetKeyPoint(0);
            var thumb4 = _pipeline.GetKeyPoint(4);
            var index1 = _pipeline.GetKeyPoint(5);
            var index4 = _pipeline.GetKeyPoint(8);
            var middle4 = _pipeline.GetKeyPoint(12);
            var ring4 = _pipeline.GetKeyPoint(16);
            var pinky1 = _pipeline.GetKeyPoint(17);
            var pinky4 = _pipeline.GetKeyPoint(20);

            if (!IsValidPoint(wrist) || !IsValidPoint(thumb4) || !IsValidPoint(index1) || !IsValidPoint(index4) || !IsValidPoint(middle4) || !IsValidPoint(ring4) || !IsValidPoint(pinky1) || !IsValidPoint(pinky4))
            {
                MarkInvalidKeypoints("root");
                return;
            }
            _invalidFrames = 0;

            // 2. 用手掌宽度判断"有没有手"
            float palmWidth = Vector3.Distance(index1, pinky1);
            HandDetected = palmWidth > _minPalmWidth;

            // 诊断:打印关键点原始坐标,用于校准坐标空间/镜像方向
            if (_debugLog && Time.frameCount % 30 == 0)
                Debug.Log($"[Gesture-RAW] idx1=({index1.x:F2},{index1.y:F2}) pk1=({pinky1.x:F2},{pinky1.y:F2}) wrist=({wrist.x:F2},{wrist.y:F2}) palmW={palmWidth:F2} detect={HandDetected}");

            if (!HandDetected)
            {
                IsFist = false;
                IsPinch = false;
                IsNetBagPose = false;
                _prevFist = false;
                _prevPinch = false;
                _pinchCandidateFrames = 0;
                if (_debugLog && Time.frameCount % 30 == 0)
                    Debug.Log($"[Gesture] 未检测到手 → palmWidth={palmWidth:F1}(阈值{_minPalmWidth});把手靠近、正对镜头");
                return;
            }

            // 3. 手掌中心 → 视口 0~1(用 MapToViewport,与骨架共用同一映射)
            float cx = (index1.x + pinky1.x) * 0.5f;
            float cy = (index1.y + pinky1.y) * 0.5f;
            HandPosition = MapToViewport(new Vector2(cx, cy));

            // 4. 握拳比值 = 四指尖到手腕的平均距离 / 手掌宽度(张开时大、握拳时小)
            float sum = 0f;
            sum += Vector3.Distance(_pipeline.GetKeyPoint(8),  wrist);
            sum += Vector3.Distance(middle4, wrist);
            sum += Vector3.Distance(ring4, wrist);
            sum += Vector3.Distance(pinky4, wrist);
            float rawRatio = (sum * 0.25f) / palmWidth;

            // 低通滤波(首帧直接赋值,避免启动时误判握拳)
            if (!_ratioInited) { _ratio = rawRatio; _ratioInited = true; }
            else _ratio = Mathf.Lerp(_ratio, rawRatio, _smoothing);

            IsFist = _ratio < _fistThreshold;
            float pinchRatio = Vector3.Distance(thumb4, index4) / palmWidth;
            float indexRatio = Vector3.Distance(index4, wrist) / palmWidth;
            float thumbRatio = Vector3.Distance(thumb4, wrist) / palmWidth;
            float otherFingersRatio = (Vector3.Distance(middle4, wrist) + Vector3.Distance(ring4, wrist) + Vector3.Distance(pinky4, wrist)) / (3f * palmWidth);
            bool indexUp = indexRatio > _fingerExtendedThreshold;
            bool thumbUp = thumbRatio > 0.65f;
            bool otherFingersNotFullyOpen = otherFingersRatio < _foldedFingerThreshold;
            IsNetBagPose = !IsFist && indexUp && thumbUp && otherFingersNotFullyOpen && pinchRatio < _pinchReadyThreshold;
            bool wasPinch = IsPinch;
            bool pinchCandidate = !IsFist && pinchRatio < (wasPinch ? _pinchExitThreshold : _pinchThreshold);
            if (pinchCandidate)
            {
                if (!wasPinch) _pinchCandidateFrames++;
                IsPinch = wasPinch || _pinchCandidateFrames >= _pinchStableFramesRequired;
            }
            else
            {
                _pinchCandidateFrames = 0;
                IsPinch = false;
            }

            // 5. 握拳瞬间(张开→握拳)触发一次,冷却期内不重复触发(防抖动)
            if (IsFist && !_prevFist && _cooldownTimer <= 0)
            {
                OnFistTriggered?.Invoke();
                _cooldownTimer = _fistCooldown;
            }
            if (IsPinch && !_prevPinch && _cooldownTimer <= 0)
            {
                OnPinchTriggered?.Invoke();
                _cooldownTimer = _fistCooldown;
            }
            _prevFist = IsFist;
            _prevPinch = IsPinch;

            if (_debugLog && Time.frameCount % 30 == 0)
                Debug.Log($"[Gesture] hand=True pos=({HandPosition.x:F2},{HandPosition.y:F2}) ratio={_ratio:F2} pinch={pinchRatio:F2} fist={IsFist} netbag={IsPinch}");
        }
    }
}
