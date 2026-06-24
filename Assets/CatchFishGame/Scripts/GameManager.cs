using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

// [SerializeField] 字段由 Inspector 赋值,禁用 CS0649 误报
#pragma warning disable CS0649

namespace CatchFish
{
    // 游戏总控:分数、金币、倒计时、结算、规则面板。
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("UI 引用")]
        [SerializeField] Text _scoreText;
        [SerializeField] Text _coinText;
        [SerializeField] Text _timeText;
        [SerializeField] GameObject _resultPanel;   // 结算面板(默认隐藏)
        [SerializeField] Text _resultText;
        [SerializeField] GameObject _rulePanel;     // 规则面板(默认隐藏)

        [Header("数值")]
        [SerializeField] int _initCoins = 50;
        [SerializeField] float _gameTime = 60f;

        int _score, _coins;
        float _timeLeft;
        bool _over;

        void Awake() { Instance = this; }

        void Start()
        {
            _coins = _initCoins;
            _timeLeft = _gameTime;
            if (_resultPanel) _resultPanel.SetActive(false);
            if (_rulePanel) _rulePanel.SetActive(false);
            UpdateUI();
        }

        void Update()
        {
            if (_over) return;
            _timeLeft -= Time.deltaTime;
            if (_timeLeft <= 0f) { _timeLeft = 0f; GameOver(); }
            UpdateUI();
        }

        // 撒网前扣金币,不够返回 false(不撒)
        public bool SpendCoins(int n)
        {
            if (_coins < n) return false;
            _coins -= n; UpdateUI(); return true;
        }

        public void AddScore(int s) { _score += s; UpdateUI(); }
        public void AddCoins(int c) { _coins += c; UpdateUI(); }

        void UpdateUI()
        {
            if (_scoreText) _scoreText.text = "分数 " + _score;
            if (_coinText) _coinText.text = "金币 " + _coins;
            if (_timeText) _timeText.text = Mathf.CeilToInt(_timeLeft) + "s";
        }

        void GameOver()
        {
            _over = true;
            Time.timeScale = 0;
            if (_resultPanel) _resultPanel.SetActive(true);
            if (_resultText) _resultText.text = $"🏆 最终分数:{_score}";
        }

        // 按钮:重玩
        public void Restart() { Time.timeScale = 1; SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }
        // 按钮:显示/隐藏规则
        public void ToggleRule() { if (_rulePanel) _rulePanel.SetActive(!_rulePanel.activeSelf); }
    }
}
