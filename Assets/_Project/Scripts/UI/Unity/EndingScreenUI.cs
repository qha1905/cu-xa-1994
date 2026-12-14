using HorrorGame.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HorrorGame.UI
{
    /// <summary>
    /// Full-screen ending overlay presenting Normal Ending vs True Ending results
    /// with Replay and Quit actions.
    /// </summary>
    public sealed class EndingScreenUI : MonoBehaviour
    {
        private GameObject _rootPanel;
        private TMP_Text _badgeText;
        private TMP_Text _titleText;
        private TMP_Text _bodyText;
        private TMP_Text _witnessSummaryText;

        private void Awake()
        {
            BuildUi();
            _rootPanel.SetActive(false);
        }

        public void Show(EndingResult result)
        {
            if (_rootPanel == null)
            {
                BuildUi();
            }

            if (_badgeText != null)
            {
                _badgeText.text = result.BadgeText;
                _badgeText.color = result.Type == EndingType.TrueEnding
                    ? new Color(0.95f, 0.78f, 0.32f, 1f)
                    : new Color(0.75f, 0.25f, 0.22f, 1f);
            }

            if (_titleText != null)
            {
                _titleText.text = result.Title;
            }

            if (_bodyText != null)
            {
                _bodyText.text = result.Description;
            }

            if (_witnessSummaryText != null)
            {
                _witnessSummaryText.text = $"Chứng nhân rối gỗ đã thu thập: {result.WitnessesFound} / {result.WitnessesTotal}";
            }

            _rootPanel.SetActive(true);
            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.TrySetMode(PlayerMode.Paused);
            }
        }

        private void OnReplayClicked()
        {
            Time.timeScale = 1f;
            Scene current = SceneManager.GetActiveScene();
            SceneManager.LoadScene(current.buildIndex);
        }

        private void OnQuitClicked()
        {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void BuildUi()
        {
            _rootPanel = new GameObject("EndingScreen_Overlay");
            _rootPanel.transform.SetParent(transform, false);

            RectTransform rt = _rootPanel.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image bg = _rootPanel.AddComponent<Image>();
            bg.color = new Color(0.03f, 0.03f, 0.04f, 0.94f);

            _badgeText = CreateText("BadgeText", _rootPanel.transform, new Vector2(0.5f, 0.76f), new Vector2(760f, 44f), 22f, FontStyles.Bold, new Color(0.85f, 0.25f, 0.2f, 1f));
            _titleText = CreateText("TitleText", _rootPanel.transform, new Vector2(0.5f, 0.66f), new Vector2(880f, 64f), 42f, FontStyles.Bold, new Color(0.96f, 0.93f, 0.86f, 1f));
            _bodyText = CreateText("BodyText", _rootPanel.transform, new Vector2(0.5f, 0.48f), new Vector2(780f, 160f), 22f, FontStyles.Normal, new Color(0.86f, 0.84f, 0.80f, 1f));
            _witnessSummaryText = CreateText("WitnessSummaryText", _rootPanel.transform, new Vector2(0.5f, 0.33f), new Vector2(640f, 40f), 20f, FontStyles.Italic, new Color(0.92f, 0.72f, 0.42f, 1f));

            CreateButton("ReplayButton", _rootPanel.transform, new Vector2(0.41f, 0.20f), "Chơi lại", OnReplayClicked);
            CreateButton("QuitButton", _rootPanel.transform, new Vector2(0.59f, 0.20f), "Thoát", OnQuitClicked);
        }

        private static TMP_Text CreateText(string name, Transform parent, Vector2 anchorPos, Vector2 size, float fontSize, FontStyles style, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorPos;
            rt.anchorMax = anchorPos;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            TMP_Text tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            return tmp;
        }

        private static void CreateButton(string name, Transform parent, Vector2 anchorPos, string label, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorPos;
            rt.anchorMax = anchorPos;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(210f, 52f);

            Image img = go.AddComponent<Image>();
            img.color = new Color(0.18f, 0.08f, 0.08f, 0.92f);

            Button btn = go.AddComponent<Button>();
            btn.onClick.AddListener(onClick);

            TMP_Text txt = CreateText("Label", go.transform, new Vector2(0.5f, 0.5f), new Vector2(190f, 42f), 22f, FontStyles.Bold, new Color(0.96f, 0.94f, 0.90f, 1f));
            txt.text = label;
        }
    }
}
