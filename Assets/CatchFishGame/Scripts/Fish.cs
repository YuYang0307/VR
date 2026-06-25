using UnityEngine;

#pragma warning disable CS0649

namespace CatchFish
{
    public class Fish : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] float _moveSpeed = 2f;
        [SerializeField] int _direction = 1;
        [SerializeField] float _verticalDrift = 0f;
        [SerializeField] Vector2 _swimDirection = Vector2.right;

        [Header("Score / Catch Rate")]
        [SerializeField] int _score = 10;
        [Range(0f, 1f)]
        [SerializeField] float _catchRate = 0.8f;

        [Header("Death Effect")]
        [SerializeField] GameObject _dieEffectPrefab;

        SpriteRenderer _sprite;
        bool _wasVisible;

        void Awake()
        {
            _sprite = GetComponent<SpriteRenderer>();
            ApplyDirection();
        }

        void Update()
        {
            Vector3 velocity = new Vector3(_swimDirection.x, _swimDirection.y, 0f).normalized * _moveSpeed;
            transform.Translate(velocity * Time.deltaTime, Space.World);
        }

        public void SetDirection(int dir)
        {
            SetSwimVector(dir, _verticalDrift);
        }

        public void SetSwimVector(int dir, float verticalDrift)
        {
            _direction = dir >= 0 ? 1 : -1;
            _verticalDrift = Mathf.Clamp(verticalDrift, -0.45f, 0.45f);
            _swimDirection = new Vector2(_direction, _verticalDrift).normalized;
            ApplyDirection();
        }

        public void SetSwimDirection(Vector2 direction)
        {
            if (direction.sqrMagnitude < 0.001f) direction = Vector2.right;
            _swimDirection = direction.normalized;
            _direction = _swimDirection.x >= 0f ? 1 : -1;
            _verticalDrift = _swimDirection.y;
            ApplyDirection();
        }

        public void SetMoveSpeed(float speed)
        {
            _moveSpeed = Mathf.Max(0.05f, speed);
        }

        void ApplyDirection()
        {
            if (_sprite == null) return;

            bool facingLeft = _swimDirection.x < 0f;
            _sprite.flipX = facingLeft;

            float horizontal = Mathf.Max(Mathf.Abs(_swimDirection.x), 0.2f);
            float angle = Mathf.Atan2(_swimDirection.y, horizontal) * Mathf.Rad2Deg;
            if (facingLeft) angle = -angle;
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Clamp(angle, -45f, 45f));
        }

        public float CatchRate => _catchRate;
        public float MoveSpeed => _moveSpeed;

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

        void OnBecameVisible()
        {
            _wasVisible = true;
        }

        void OnBecameInvisible()
        {
            if (_wasVisible) Destroy(gameObject);
        }
    }
}
