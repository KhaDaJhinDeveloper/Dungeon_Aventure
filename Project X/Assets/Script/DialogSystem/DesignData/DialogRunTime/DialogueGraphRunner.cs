using System;
using System.Collections;
using System.Collections.Generic;
using UnityEditor.Experimental.GraphView;
using UnityEngine;

public class DialogueGraphRunner : MonoBehaviour
{
    [Header("Data")]
    [SerializeField] private DialogueGraph currentDialogueGraph;
    private DialogView dialogView;

    [Header("Events & Callbacks")]
    //public Action<DialogueNodeData> OnNodeStarted;
    //public Action<List<DialogueChoiceData>> OnChoicesRequested;
    //public Action OnDialogueEnded;

    private DialogueNodeData currentNode;
    private bool isWaitingForChoice = false;
    private bool isRunning = false;

    public bool IsRunning => isRunning;
    public DialogueNodeData CurrentNode => currentNode;
    public bool IsWaitingForChoice => isWaitingForChoice;
    private void Awake()
    {
        this.dialogView = FindFirstObjectByType<DialogView>();
    }
    public void StartDialogue(DialogueGraph graph = null)
    {
        if (graph != null)
            this.currentDialogueGraph = graph;
        if (this.currentDialogueGraph == null)
        {
            DebugLogger.LogWarning("DialogueGraph is null");
            return;
        }

        isRunning = true;
        isWaitingForChoice = false;

        DialogueNodeData entry = this.currentDialogueGraph.GetEntryNode();
        if (entry == null)
        {
            DebugLogger.LogWarning("Entry is null");
            EndDialogue();
            return;
        }

        MovetoNode(entry);
    }

    public void MovetoNode(DialogueNodeData node)
    {
        if (node == null)
        {
            EndDialogue();
            return;
        }

        if (node.requiredFlag != null)
        {
            if (!DialogStateManager.Instance.HasFlag(node.requiredFlag))
            {
                if (!string.IsNullOrEmpty(node.fallbackNodeGuid))
                {
                    MovetoNode(this.currentDialogueGraph.GetNode(node.fallbackNodeGuid));
                    return;
                }
                else if (!string.IsNullOrEmpty(node.nextNodeGuid))
                {
                    MovetoNode(this.currentDialogueGraph.GetNode(node.nextNodeGuid));
                    return;
                }
                else
                {
                    EndDialogue();
                    return;
                }
            }
        }

        if (node.setFlag != null) 
            DialogStateManager.Instance.SetFlag(node.setFlag);
        //if (node.lineEvent != null)
        //    node.lineEvent.Execute();
        currentNode = node;
        List<DialogueChoiceData> validChoices = GetValidChoices(node);
        isWaitingForChoice = validChoices.Count > 0;

        // Bắn event báo UI mở hộp thoại (nếu đang đóng) và cập nhật đúng node hiện tại
        this.dialogView.ShowDialogBox(node, validChoices);
        //OnNodeStarted?.Invoke(node);

        // Phát event hệ thống nếu đang dùng EventManager
        if (EventManager.Instance != null)
        {
            EventManager.Instance.TriggerEvent<string>(NameEvent.Event_LoadDialogText, node.dialogueText);
        }
    }

    private List<DialogueChoiceData> GetValidChoices(DialogueNodeData node)
    {
        List<DialogueChoiceData> validChoices = new List<DialogueChoiceData>();
        if (node?.choices == null || node.choices.Count == 0)
            return validChoices;

        foreach (var choice in node.choices)
        {
            if (choice.requiredFlag == null ||
                !string.IsNullOrEmpty(choice.fallbackNodeGuid) ||
                (DialogStateManager.Instance != null && DialogStateManager.Instance.HasFlag(choice.requiredFlag)))
            {
                validChoices.Add(choice);
            }
        }

        return validChoices;
    }

    public void SelectChoice(DialogueChoiceData choice)
    {
        if (!isWaitingForChoice || choice == null) return;

        isWaitingForChoice = false;

        if (choice.requiredFlag != null &&(DialogStateManager.Instance == null || !DialogStateManager.Instance.HasFlag(choice.requiredFlag)))       
        {
            if (!string.IsNullOrEmpty(choice.fallbackNodeGuid))
            {
                DialogueNodeData fallbackNode = this.currentDialogueGraph.GetNode(choice.fallbackNodeGuid);
                MovetoNode(fallbackNode);
            }
            else
            {
                EndDialogue();
            }
            return;
        }

        if (choice.setFlag != null && DialogStateManager.Instance != null)
        {
            DialogStateManager.Instance.SetFlag(choice.setFlag);
        }

        // Kích hoạt Event của Choice nếu có
        if (choice.choiceEvent != null)
        {
            choice.choiceEvent.Execute();
        }

        if (!string.IsNullOrEmpty(choice.targetNodeGuid))
        {
            DialogueNodeData next = this.currentDialogueGraph.GetNode(choice.targetNodeGuid);
            MovetoNode(next);
        }
        else
        {
            EndDialogue();
        }
    }

    public void AdvanceNext()
    {
        if (!isRunning || isWaitingForChoice) return;
        if (currentNode == null || currentNode.endDialogueHere)
        {
            if (currentNode.lineEvent != null)
                currentNode.lineEvent.Execute();
            EndDialogue();
            return;
        }

        if (!string.IsNullOrEmpty(currentNode.nextNodeGuid))
        {
            DialogueNodeData next = this.currentDialogueGraph.GetNode(currentNode.nextNodeGuid);
            MovetoNode(next);
        }
        else
        {
            EndDialogue();
            return;
        }
    }

    public void EndDialogue()
    {
        isRunning = false;
        isWaitingForChoice = false;

        if (currentDialogueGraph != null && !string.IsNullOrEmpty(currentDialogueGraph.graphID))
            DialogStateManager.Instance?.MarkDialogCompleted(currentDialogueGraph.graphID);
        currentNode = null;
        this.dialogView.CloseDialogBox();
    }
}
