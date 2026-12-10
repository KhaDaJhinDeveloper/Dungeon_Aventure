using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DialogView : MonoBehaviour
{
    [SerializeField] private GameObject dialogBox;
    [SerializeField] private Image imageCharacter;
    [SerializeField] private TextMeshProUGUI textNameCharacter;
    [SerializeField] private TextMeshProUGUI textDialog;
    [SerializeField] private Button[] choices;
    [SerializeField] private Button buttonNextDialog;
    private DialogueGraphRunner dialogueGraphRunner;
    private Coroutine typingCoroutine;
    private void Awake()
    {
        this.dialogueGraphRunner = FindFirstObjectByType<DialogueGraphRunner>();
    }
    private void Start()
    {
        foreach (var choice in this.choices)
            choice.gameObject.SetActive(false);
        this.dialogBox.SetActive(false);
    }
    public void ShowDialogBox(DialogueNodeData node, List<DialogueChoiceData> validChoices = null)
    {
        this.dialogBox.SetActive(true);
        LoadDialog(node, validChoices);
        TimeManager.TimePause();
    }
    public void LoadDialog(DialogueNodeData node, List<DialogueChoiceData> validChoices = null)
    {
        this.imageCharacter.sprite = node.characterSprite;
        this.textNameCharacter.text = node.speakerName;
        TypeWritterEffect(node.dialogueText, this.textDialog);
        ShowChoices(validChoices ?? node.choices);
    }
    public void CloseDialogBox()
    {
        TimeManager.TimeResume();
        this.dialogBox.SetActive(false);
    }
    #region ButtonChoice
    public void ShowChoices(List<DialogueChoiceData> choiceList)
    {
        this.buttonNextDialog.interactable = !this.dialogueGraphRunner.IsWaitingForChoice;
        int count = choiceList != null ? choiceList.Count : 0;
        int limit = Mathf.Min(count, this.choices.Length);
        for (int i = 0; i < this.choices.Length; i++)
        {
            Button btn = this.choices[i];
            if (btn == null) continue;

            btn.onClick.RemoveAllListeners();

            if (i < limit)
            {
                DialogueChoiceData choiceData = choiceList[i];
                btn.gameObject.SetActive(true);

                TextMeshProUGUI label = btn.GetComponentInChildren<TextMeshProUGUI>();
                if (label != null)
                {
                    label.text = choiceData.choiceText;
                }
                else
                {
                    Text legacyText = btn.GetComponentInChildren<Text>();
                    if (legacyText != null)
                        legacyText.text = choiceData.choiceText;
                }

                btn.onClick.AddListener(() =>
                {
                    if (this.dialogueGraphRunner == null)
                        this.dialogueGraphRunner = FindFirstObjectByType<DialogueGraphRunner>();

                    this.dialogueGraphRunner?.SelectChoice(choiceData);
                });
            }
            else
            {
                btn.gameObject.SetActive(false);
            }
        }
    }
    #endregion
    #region TypeWritter
    public void TypeWritterEffect(string text, TextMeshProUGUI textUI)
    {
        if (typingCoroutine != null)
            StopCoroutine(typingCoroutine);
        typingCoroutine = StartCoroutine(RunEffect(text, textUI));
        SoundManager.Instance.PlayMusicSFX(SoundID.SFX_Dialog_Typing);
    }
    IEnumerator RunEffect(string textinput, TextMeshProUGUI textLabel)
    {
        textLabel.text = textinput;
        textLabel.maxVisibleCharacters = 0;
        textLabel.ForceMeshUpdate();

        int total = textLabel.textInfo.characterCount; 
        float time = 0;

        while (textLabel.maxVisibleCharacters < total)
        {
            time += Time.unscaledDeltaTime * 50f;
            textLabel.maxVisibleCharacters = Mathf.Min(Mathf.FloorToInt(time), total);
            yield return null;
        }
    }
    #endregion
}
