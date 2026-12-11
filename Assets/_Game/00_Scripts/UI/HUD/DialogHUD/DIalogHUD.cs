using System;
using System.Collections;
using Slafurry.System.Audio;
using Slafurry.System.Pause;
using Slafurry.System.Player;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Game.UI.HUD
{
    public class DialogHUD : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField]
        private TextMeshProUGUI nameText;

        [SerializeField]
        private TextMeshProUGUI dialogText;

        [SerializeField]
        private Image spriteImage;

        [SerializeField]
        private GameObject nextDialogClue;

        [SerializeField]
        private GameObject dialogUIPrefab;

        [Header("Type Effect")]
        [SerializeField]
        private float typingSpeed = 0.03f;

        [Header("SFX")]
        [SerializeField]
        private string sfxCategory = "UI";

        [SerializeField]
        private string typingSfxName = "Typing";

        [Header("Options")]
        [SerializeField]
        private bool allowSkip = true;

        [Header("Personalization")]
        [Tooltip(
            "Speaker names equal to this (case-insensitive) are shown as the player's name when one is set."
        )]
        [SerializeField]
        private string playerSpeakerAlias = "Kamu";

        [SerializeField]
        private bool usePlayerNameForAlias = true;

        [Tooltip(
            "This token inside dialog text is replaced with the player's name (or the alias if no name is set)."
        )]
        [SerializeField]
        private string playerNameToken = "{name}";

        [Header("Events")]
        [SerializeField]
        private UnityEvent onShow;

        [SerializeField]
        private UnityEvent onDialogStart;

        [SerializeField]
        private UnityEvent onNewLine;

        [SerializeField]
        private UnityEvent onTypingComplete;

        [SerializeField]
        private UnityEvent onDialogComplete;

        [SerializeField]
        private UnityEvent onHide;

        [SerializeField]
        private UnityEvent onSkip;

        public event Action OnShow;
        public event Action OnDialogStart;
        public event Action OnNewLine;
        public event Action OnTypingComplete;
        public event Action OnDialogComplete;
        public event Action OnHide;
        public event Action OnSkip;

        private DialogBucket currentBucket;
        private int currentIndex;
        private bool isLast;
        private bool isTyping;
        private bool currentFireOnNewLine;
        private string currentDialog;
        private Coroutine typingCoroutine;
        private bool holdsPause;

        private void Awake()
        {
            if (dialogUIPrefab == null)
                dialogUIPrefab = gameObject;
        }

        private void OnDestroy()
        {
            // If this HUD is destroyed mid-dialog (e.g. a scene change), release
            // the pause it holds, otherwise timeScale stays 0 in the next scene.
            if (isTyping && AudioSystem.Instance != null)
                StopTypeSfx();
            ReleasePause();
        }

        public void StartDialog(DialogBucket bucket)
        {
            if (bucket == null || bucket.dialogs == null || bucket.dialogs.Length == 0)
            {
                Debug.LogWarning(
                    $"[DialogHUD] StartDialog called with an empty bucket on '{name}'."
                );
                return;
            }

            currentBucket = bucket;
            currentIndex = 0;

            Show();
            ShowCurrentDialog();
        }

        public void Show()
        {
            if (currentBucket != null && currentIndex < currentBucket.dialogs.Length)
            {
                Dialog dialog = currentBucket.dialogs[currentIndex];
                if (spriteImage != null)
                {
                    Sprite sprite = dialog.GetSprite(PlayerData.IsBoy);
                    spriteImage.sprite = sprite;
                    spriteImage.gameObject.SetActive(sprite != null);
                }
            }

            if (!holdsPause)
            {
                Pause.On("Dialog");
                holdsPause = true;
            }
            dialogUIPrefab.SetActive(true);
            OnShow?.Invoke();
            onShow?.Invoke();
        }

        public void Hide()
        {
            ReleasePause();
            dialogUIPrefab.SetActive(false);
            OnHide?.Invoke();
            onHide?.Invoke();
        }

        public void NextDialog()
        {
            if (currentBucket == null)
                return;

            if (isTyping)
            {
                if (typingCoroutine != null)
                {
                    StopCoroutine(typingCoroutine);
                    typingCoroutine = null;
                }

                StopTypeSfx();
                dialogText.maxVisibleCharacters = int.MaxValue;
                isTyping = false;

                OnTypingComplete?.Invoke();
                onTypingComplete?.Invoke();

                if (!isLast)
                    nextDialogClue.SetActive(true);

                return;
            }

            if (isLast)
            {
                OnDialogComplete?.Invoke();
                onDialogComplete?.Invoke();
                isLast = false;
                Hide();
                return;
            }

            currentIndex++;
            ShowCurrentDialog();
        }

        public void SkipDialog()
        {
            if (!allowSkip)
                return;

            if (typingCoroutine != null)
            {
                StopCoroutine(typingCoroutine);
                typingCoroutine = null;
            }

            StopTypeSfx();
            isTyping = false;
            isLast = false;

            OnSkip?.Invoke();
            onSkip?.Invoke();

            Hide();
        }

        private void ShowCurrentDialog()
        {
            Dialog dialog = currentBucket.dialogs[currentIndex];
            isLast = currentIndex >= currentBucket.dialogs.Length - 1;
            currentFireOnNewLine = dialog.fireOnNewLine;

            if (spriteImage != null)
            {
                Sprite sprite = dialog.GetSprite(PlayerData.IsBoy);
                if (sprite != null)
                {
                    spriteImage.sprite = sprite;
                    spriteImage.gameObject.SetActive(true);
                }
                else
                {
                    spriteImage.gameObject.SetActive(false);
                }
            }

            nameText.text = ResolveSpeakerName(dialog.name);
            currentDialog = ResolveDialogText(dialog.dialog);

            nextDialogClue.SetActive(false);

            if (typingCoroutine != null)
            {
                StopCoroutine(typingCoroutine);
                typingCoroutine = null;
            }

            OnDialogStart?.Invoke();
            onDialogStart?.Invoke();

            typingCoroutine = StartCoroutine(TypeDialog());
        }

        private IEnumerator TypeDialog()
        {
            isTyping = true;

            // Reveal via maxVisibleCharacters instead of appending characters:
            // rich-text tags (<b>, <color>) never show half-typed, and no
            // string is allocated per character.
            dialogText.text = currentDialog;
            dialogText.maxVisibleCharacters = 0;
            dialogText.ForceMeshUpdate();
            int totalCharacters = dialogText.textInfo.characterCount;

            if (currentFireOnNewLine)
            {
                OnNewLine?.Invoke();
                onNewLine?.Invoke();
            }

            PlayTypeSfx();

            var wait = new WaitForSecondsRealtime(typingSpeed);
            for (int visible = 1; visible <= totalCharacters; visible++)
            {
                dialogText.maxVisibleCharacters = visible;
                yield return wait;
            }

            StopTypeSfx();
            dialogText.maxVisibleCharacters = int.MaxValue;
            isTyping = false;
            typingCoroutine = null;

            OnTypingComplete?.Invoke();
            onTypingComplete?.Invoke();

            if (!isLast)
                nextDialogClue.SetActive(true);
        }

        private void ReleasePause()
        {
            if (!holdsPause)
                return;

            holdsPause = false;
            if (PauseSystem.Instance != null)
                Pause.Off("Dialog");
        }

        private bool HasPlayerName => !string.IsNullOrWhiteSpace(PlayerData.PlayerName);

        private string ResolveSpeakerName(string speaker)
        {
            if (
                usePlayerNameForAlias
                && HasPlayerName
                && !string.IsNullOrEmpty(playerSpeakerAlias)
                && string.Equals(
                    speaker?.Trim(),
                    playerSpeakerAlias,
                    StringComparison.OrdinalIgnoreCase
                )
            )
                return PlayerData.PlayerName.Trim();

            return speaker;
        }

        private string ResolveDialogText(string text)
        {
            if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(playerNameToken))
                return text;

            string replacement = HasPlayerName ? PlayerData.PlayerName.Trim() : playerSpeakerAlias;
            return text.Replace(playerNameToken, replacement);
        }

        private void PlayTypeSfx()
        {
            Audio.PlaySFX2D(sfxCategory, typingSfxName, true);
        }

        private void StopTypeSfx()
        {
            Audio.StopSFX(sfxCategory, typingSfxName);
        }
    }
}
