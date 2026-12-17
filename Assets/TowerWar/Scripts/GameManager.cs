using UnityEngine;

namespace TowerWar
{
    public enum GameState { Loading, Playing, Won, Lost }

    /// <summary>Oyun akisi: bolum yukleme, kazanma/kaybetme, ilerleme kaydi.</summary>
    public class GameManager : MonoBehaviour
    {
        private const string ProgressKey = "TowerWar.CurrentLevel";

        [SerializeField] private LevelManager levelManager;
        [SerializeField] private EnemyAI enemyAI;
        [SerializeField] private InputController input;
        [SerializeField] private UIManager ui;

        private int levelIndex;

        public GameState State { get; private set; }
        public int LevelIndex { get { return levelIndex; } }
        private bool IsLastLevel { get { return levelIndex >= levelManager.LevelCount - 1; } }

        private void Awake()
        {
            Application.targetFrameRate = 60; // Android varsayilani 30'dur
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            levelManager.LevelFinished += OnLevelFinished;
            ui.RestartClicked += RestartLevel;
            ui.NextClicked += NextLevel;
        }

        private void Start()
        {
            LoadLevel(PlayerPrefs.GetInt(ProgressKey, 0));
        }

        private void OnDestroy()
        {
            levelManager.LevelFinished -= OnLevelFinished;
            ui.RestartClicked -= RestartLevel;
            ui.NextClicked -= NextLevel;
            Time.timeScale = 1f;
        }

        public void RestartLevel() { LoadLevel(levelIndex); }

        /// <summary>Son bolumden sonra basa doner.</summary>
        public void NextLevel() { LoadLevel(IsLastLevel ? 0 : levelIndex + 1); }

        public void LoadLevel(int index)
        {
            State = GameState.Loading;
            levelIndex = Mathf.Clamp(index, 0, levelManager.LevelCount - 1);
            SaveProgress(levelIndex);

            input.CancelGesture();
            levelManager.Load(levelIndex);
            enemyAI.Begin(levelManager.Current);
            ui.ShowLevel(levelIndex + 1, levelManager.LevelCount, levelManager.Current.displayName);

            input.enabled = true;
            Time.timeScale = 1f;
            State = GameState.Playing;
        }

        private void OnLevelFinished(bool playerWon)
        {
            State = playerWon ? GameState.Won : GameState.Lost;
            input.CancelGesture();
            input.enabled = false;
            Time.timeScale = 0f; // sahne donar, arayuz calismaya devam eder

            if (playerWon)
            {
                if (!IsLastLevel) SaveProgress(levelIndex + 1);
                ui.ShowWin(IsLastLevel);
            }
            else
            {
                ui.ShowLose();
            }
        }

        private static void SaveProgress(int index)
        {
            PlayerPrefs.SetInt(ProgressKey, index);
            PlayerPrefs.Save();
        }
    }
}
