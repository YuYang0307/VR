using UnityEngine;
using UnityEngine.UI;

// [SerializeField] 字段由 Unity Inspector 赋值,编译期 CS0649(字段未赋值)为误报,禁用。
#pragma warning disable CS0649

namespace CatchFish
{
    // 游戏总控(最小版):管理分数并刷新 UI 文本。
    // 单例,供 NetController 捕鱼后调用 AddScore()。
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] Text _scoreText;   // 拖入 Canvas 上的分数 Text
        [SerializeField] string _scorePrefix = "分数: ";

        int _score;

        void Awake()
        {
            Instance = this;
            UpdateUI();
        }

        public void AddScore(int delta)
        {
            _score += delta;
            UpdateUI();
        }

        void UpdateUI()
        {
            if (_scoreText != null) _scoreText.text = _scorePrefix + _score;
        }
    }
}
