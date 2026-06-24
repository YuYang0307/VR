using System.Collections;
using UnityEngine;

// [SerializeField] 字段由 Unity Inspector 赋值,编译期 CS0649(字段未赋值)为误报,禁用。
#pragma warning disable CS0649

namespace CatchFish
{
    // 周期性在屏幕左右边缘生成鱼群,让鱼游向屏幕中间。
    // 生成位置根据正交相机的视口自动计算,无需手动摆放生成点。
    public class FishSpawner : MonoBehaviour
    {
        [Header("鱼预制体(随机选一种)")]
        [SerializeField] GameObject[] _fishPrefabs;

        [Header("生成节奏")]
        [SerializeField] float _spawnInterval = 1.5f;  // 每批之间的间隔(秒)
        [SerializeField] int _batchMin = 1;            // 每批最少条数
        [SerializeField] int _batchMax = 3;            // 每批最多条数

        Camera _cam;
        float _halfWidth;
        float _halfHeight;

        void Start()
        {
            _cam = Camera.main;   // 缓存引用(2021.3 中 Camera.main 有性能提示,缓存一次即可)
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

            // 随机从左/右边缘出生,朝屏幕内游
            bool fromLeft = Random.value < 0.5f;
            int dir = fromLeft ? 1 : -1;
            float xEdge = fromLeft ? -_halfWidth : _halfWidth;

            var prefab = _fishPrefabs[Random.Range(0, _fishPrefabs.Length)];
            int count = Random.Range(_batchMin, _batchMax + 1);

            for (int i = 0; i < count; i++)
            {
                float y = Random.Range(-_halfHeight * 0.85f, _halfHeight * 0.85f);
                float jitter = Random.Range(-0.5f, 0.5f);
                var pos = new Vector3(xEdge + jitter, y, 0f);

                var fish = Instantiate(prefab, pos, Quaternion.identity);
                fish.GetComponent<Fish>()?.SetDirection(dir);
            }
        }
    }
}
