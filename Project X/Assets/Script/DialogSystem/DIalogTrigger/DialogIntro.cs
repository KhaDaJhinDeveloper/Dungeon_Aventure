using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class DialogIntro : BaseInteraction
{
    [SerializeField] private DialogueGraph dialogGraph;
    private DialogueGraphRunner dialogueGraphRunner;
    protected override void LoadComponent()
    {
        this.dialogueGraphRunner = FindFirstObjectByType<DialogueGraphRunner>();
    }
    public void StartIntro()
    {
        if (!DialogStateManager.Instance.IsDialogCompleted(this.dialogGraph.graphID))
            this.dialogueGraphRunner.StartDialogue(this.dialogGraph);
    }
}
