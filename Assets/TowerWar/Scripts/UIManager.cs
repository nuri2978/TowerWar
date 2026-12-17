using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TowerWar
{
    /// <summary>Ust bar ile kazanma/kaybetme panelleri.</summary>
    public class UIManager : MonoBehaviour
    {
        [SerializeField] private RectTransform safeArea;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private Button restartButton;
        [SerializeField] private GameObject winPanel;
        [SerializeField] private TMP_Text winTitle;
        [SerializeField] private Button nextButton;
        [SerializeField] private TMP_Text nextLabel;
        [SerializeField] private GameObject losePanel;
        [SerializeField] private Button retryButton;

        private Rect appliedSafeArea;

        public event Action RestartClicked;
        public event Action NextClicked;

        private void Awake()
        {
            restartButton.onClick.AddListener(RaiseRestart);
            retryButton.onClick.AddListener(RaiseRestart);
            nextButton.onClick.AddListener(RaiseNext);
        }

        private void Update()
        {
            if (Screen.safeArea != appliedSafeArea) ApplySafeArea();
        }

        public void ShowLevel(int number, int total, string displayName)
        {
            levelText.text = string.IsNullOrEmpty(displayName)
                ? string.Format("Level {0} / {1}", number, total)
                : string.Format("Level {0} / {1}  <size=70%>{2}</size>", number, total, displayName);
            winPanel.SetActive(false);
            losePanel.SetActive(false);
        }

        public void ShowWin(bool isLastLevel)
        {
            winTitle.text = isLastLevel ? "Tüm Bölümler Tamamlandı!" : "Bölüm Tamamlandı";
            nextLabel.text = isLastLevel ? "Baştan Oyna" : "Sonraki Level";
            winPanel.SetActive(true);
        }

        public void ShowLose() { losePanel.SetActive(true); }

        private void RaiseRestart() { if (RestartClicked != null) RestartClicked(); }
        private void RaiseNext() { if (NextClicked != null) NextClicked(); }

        /// <summary>Centikli telefonlarda ust bari guvenli alana alir.</summary>
        private void ApplySafeArea()
        {
            if (Screen.width <= 0 || Screen.height <= 0) return;
            appliedSafeArea = Screen.safeArea;
            safeArea.anchorMin = new Vector2(appliedSafeArea.xMin / Screen.width, appliedSafeArea.yMin / Screen.height);
            safeArea.anchorMax = new Vector2(appliedSafeArea.xMax / Screen.width, appliedSafeArea.yMax / Screen.height);
        }
    }
}
