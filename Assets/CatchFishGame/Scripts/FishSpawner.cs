using System.Collections;
using UnityEngine;

#pragma warning disable CS0649

namespace CatchFish
{
    public class FishSpawner : MonoBehaviour
    {
        [Header("Fish Prefabs")]
        [SerializeField] GameObject[] _fishPrefabs;

        [Header("Spawn Timing")]
        [SerializeField] float _spawnInterval = 1.5f;
        [SerializeField] int _batchMin = 1;
        [SerializeField] int _batchMax = 3;

        [Header("Movement Randomness")]
        [SerializeField] float _verticalDriftMin = -0.38f;
        [SerializeField] float _verticalDriftMax = 0.38f;
        [SerializeField] float _spawnOutsideMargin = 0.65f;
        [SerializeField] float _batchScatter = 0.55f;
        [SerializeField] float _targetScatter = 1.8f;
        [SerializeField] float _slowFishSpeed = 0.85f;
        [SerializeField] float _fastFishSpeed = 1.65f;
        [SerializeField] float _speedRandomness = 0.18f;

        Camera _cam;
        float _halfWidth;
        float _halfHeight;

        void Start()
        {
            _cam = Camera.main;
            _halfHeight = _cam.orthographicSize;
            _halfWidth = _halfHeight * _cam.aspect;

            StartCoroutine(SpawnLoop());
        }

        IEnumerator SpawnLoop()
        {
            while (true)
            {
                SpawnBatch();
                yield return new WaitForSeconds(_spawnInterval);
            }
        }

        void SpawnBatch()
        {
            if (_fishPrefabs == null || _fishPrefabs.Length == 0) return;

            int count = Random.Range(_batchMin, _batchMax + 1);
            int side = Random.Range(0, 4);
            Vector3 batchCenter = GetSpawnPosition(side);
            Vector3 targetCenter = GetTargetPosition(side);

            for (int i = 0; i < count; i++)
            {
                var prefab = _fishPrefabs[Random.Range(0, _fishPrefabs.Length)];
                Vector3 position = batchCenter + new Vector3(Random.Range(-_batchScatter, _batchScatter), Random.Range(-_batchScatter, _batchScatter), 0f);
                Vector3 target = targetCenter + new Vector3(Random.Range(-_targetScatter, _targetScatter), Random.Range(-_targetScatter, _targetScatter), 0f);
                Vector2 swimDirection = target - position;

                var fishObject = Instantiate(prefab, position, Quaternion.identity);
                var fish = fishObject.GetComponent<Fish>();
                if (fish != null)
                {
                    fish.SetSwimDirection(swimDirection);
                    fish.SetMoveSpeed(GetSpawnSpeed(fish));
                }
            }
        }

        float GetSpawnSpeed(Fish fish)
        {
            float sizeSpeedFactor = Mathf.Clamp01(fish.CatchRate);
            float speed = Mathf.Lerp(_slowFishSpeed, _fastFishSpeed, sizeSpeedFactor);
            speed *= Random.Range(1f - _speedRandomness, 1f + _speedRandomness);
            return Mathf.Clamp(speed, _slowFishSpeed, _fastFishSpeed);
        }

        Vector3 GetSpawnPosition(int side)
        {
            switch (side)
            {
                case 0:
                    return new Vector3(-_halfWidth - _spawnOutsideMargin, Random.Range(-_halfHeight * 0.85f, _halfHeight * 0.85f), 0f);
                case 1:
                    return new Vector3(_halfWidth + _spawnOutsideMargin, Random.Range(-_halfHeight * 0.85f, _halfHeight * 0.85f), 0f);
                case 2:
                    return new Vector3(Random.Range(-_halfWidth * 0.85f, _halfWidth * 0.85f), _halfHeight + _spawnOutsideMargin, 0f);
                default:
                    return new Vector3(Random.Range(-_halfWidth * 0.85f, _halfWidth * 0.85f), -_halfHeight - _spawnOutsideMargin, 0f);
            }
        }

        Vector3 GetTargetPosition(int spawnSide)
        {
            switch (spawnSide)
            {
                case 0:
                    return new Vector3(Random.Range(0f, _halfWidth * 0.75f), Random.Range(-_halfHeight * 0.75f, _halfHeight * 0.75f), 0f);
                case 1:
                    return new Vector3(Random.Range(-_halfWidth * 0.75f, 0f), Random.Range(-_halfHeight * 0.75f, _halfHeight * 0.75f), 0f);
                case 2:
                    return new Vector3(Random.Range(-_halfWidth * 0.75f, _halfWidth * 0.75f), Random.Range(-_halfHeight * 0.75f, 0f), 0f);
                default:
                    return new Vector3(Random.Range(-_halfWidth * 0.75f, _halfWidth * 0.75f), Random.Range(0f, _halfHeight * 0.75f), 0f);
            }
        }
    }
}
