using UnityEngine;

// [SerializeField] 字段由 Unity Inspector 赋值,编译期 CS0649(字段未赋值)为误报,禁用。
#pragma warning disable CS0649

namespace CatchFish
{
    // 鱼:沿水平方向游动,游出屏幕后销毁。
    // 被网捕获时不自己检测碰撞,而是由 NetController 判定后调用 Die()。
    public class Fish : MonoBehaviour
    {
        [Header("移动")]
        [SerializeField] float _moveSpeed = 2f;   // 游动速度(世界单位/秒)
        [SerializeField] int _direction = 1;       // +1 向右游,-1 向左游

        [Header("得分 / 捕获概率")]
        [SerializeField] int _score = 10;          // 被捕获时给的分
        [Range(0f, 1f)]
        [SerializeField] float _catchRate = 0.8f;  // 被网判定时的捕获概率(小鱼高、大鱼低)

        [Header("死亡特效(可空)")]
        [SerializeField] GameObject _dieEffectPrefab;

        SpriteRenderer _sprite;
        bool _wasVisible;   // 是否曾经进入过相机视野(用于判断"游出屏幕")

        void Awake()
        {
            _sprite = GetComponent<SpriteRenderer>();
            ApplyDirection();
        }

        void Update()
        {
            // 沿自身水平方向匀速移动
            transform.Translate(Vector3.right * (_direction * _moveSpeed) * Time.deltaTime);
        }

        // 生成时由 FishSpawner 调用,设定朝向并翻转贴图
        public void SetDirection(int dir)
        {
            _direction = dir;
            ApplyDirection();
        }

        void ApplyDirection()
        {
            if (_sprite != null) _sprite.flipX = _direction < 0;
        }

        // 供 NetController 读取捕获概率
        public float CatchRate => _catchRate;

        // 被网捕获时调用:播放特效、销毁自身,返回得分
        public int Die()
        {
            if (_dieEffectPrefab != null)
            {
                var fx = Instantiate(_dieEffectPrefab, transform.position, transform.rotation);
                Destroy(fx, 1f);
            }
            Destroy(gameObject);
            return _score;
        }

        // —— 屏幕外自动销毁(不依赖边界墙,简化场景配置)——
        // 鱼从屏幕边缘外生成时一开始不可见,必须先"进入过视野"才算正常游动;
        // 之后一旦离开所有相机视野,即视为游出屏幕,销毁。
        void OnBecameVisible() => _wasVisible = true;

        void OnBecameInvisible()
        {
            if (_wasVisible) Destroy(gameObject);
        }
    }
}
