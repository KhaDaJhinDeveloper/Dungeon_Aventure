using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;

public static class DialogueSaveLoadUtility
{
    public static void SaveGraph(DialogueGraph targetGraph, DialogueGraphView graphView)
    {
        if (targetGraph == null || graphView == null) return;

        List<DialogueNodeView> nodeViews = graphView.nodes.ToList().Cast<DialogueNodeView>().ToList();
        List<Edge> edges = graphView.edges.ToList();

        targetGraph.nodes.Clear();

        foreach (var nodeView in nodeViews)
        {
            DialogueNodeData data = new DialogueNodeData
            {
                nodeGuid = nodeView.GUID,
                speakerName = nodeView.SpeakerName,
                characterSprite = nodeView.CharacterSprite,
                dialogueText = nodeView.DialogueText,
                position = nodeView.GetPosition().position,
                isEntryNode = nodeView.IsEntryNode,
                requiredFlag = nodeView.RequiredFlag,
                setFlag = nodeView.SetFlag,
                lineEvent = nodeView.LineEvent,
                endDialogueHere = nodeView.EndDialogueHere,
                choices = new List<DialogueChoiceData>()
            };

            if (nodeView.IsEntryNode)
            {
                targetGraph.entryNodeGuid = nodeView.GUID;
            }

            // 1. Kiểm tra kết nối từ cổng Next mặc định (chỉ dùng khi không có Choices)
            if (nodeView.ChoicePorts.Count == 0 && nodeView.OutputPort != null && nodeView.OutputPort.connected)
            {
                var edge = edges.FirstOrDefault(e => e.output == nodeView.OutputPort);
                if (edge != null && edge.input.node is DialogueNodeView targetNode)
                {
                    data.nextNodeGuid = targetNode.GUID;
                }
            }

            // Kiểm tra kết nối từ cổng Fallback (Else - khi thiếu cờ)
            if (nodeView.FallbackPort != null && nodeView.FallbackPort.connected)
            {
                var edge = edges.FirstOrDefault(e => e.output == nodeView.FallbackPort);
                if (edge != null && edge.input.node is DialogueNodeView targetNode)
                {
                    data.fallbackNodeGuid = targetNode.GUID;
                }
            }

            // 2. Kiểm tra kết nối từ các cổng Choices
            foreach (var choiceEntry in nodeView.ChoicePorts)
            {
                DialogueChoiceData choiceData = new DialogueChoiceData
                {
                    portGuid = choiceEntry.Data.portGuid,
                    choiceText = choiceEntry.Data.choiceText,
                    requiredFlag = choiceEntry.Data.requiredFlag,
                    setFlag = choiceEntry.Data.setFlag,
                    choiceEvent = choiceEntry.Data.choiceEvent
                };

                if (choiceEntry.Port.connected)
                {
                    var edge = edges.FirstOrDefault(e => e.output == choiceEntry.Port);
                    if (edge != null && edge.input.node is DialogueNodeView targetNode)
                    {
                        choiceData.targetNodeGuid = targetNode.GUID;
                    }
                }

                if (choiceEntry.Data.requiredFlag != null && choiceEntry.FallbackPort != null && choiceEntry.FallbackPort.connected)
                {
                    var fallbackEdge = edges.FirstOrDefault(e => e.output == choiceEntry.FallbackPort);
                    if (fallbackEdge != null && fallbackEdge.input.node is DialogueNodeView fallbackNode)
                    {
                        choiceData.fallbackNodeGuid = fallbackNode.GUID;
                    }
                }

                data.choices.Add(choiceData);
            }

            targetGraph.nodes.Add(data);
        }

        EditorUtility.SetDirty(targetGraph);
        AssetDatabase.SaveAssets();
        Debug.Log($"<color=green>[Dialogue Graph]</color> Saved {targetGraph.nodes.Count} nodes successfully into '{targetGraph.name}'!");
    }

    public static void LoadGraph(DialogueGraph targetGraph, DialogueGraphView graphView)
    {
        if (targetGraph == null || graphView == null) return;

        graphView.ClearGraph();

        if (targetGraph.nodes == null || targetGraph.nodes.Count == 0) return;

        Dictionary<string, DialogueNodeView> nodeMap = new Dictionary<string, DialogueNodeView>();

        // 1. Tạo lại các NodeView trên đồ thị
        foreach (var data in targetGraph.nodes)
        {
            DialogueNodeView nodeView = graphView.CreateDialogueNode(data.speakerName, data.dialogueText, data.position, data.isEntryNode);
            nodeView.GUID = data.nodeGuid;
            nodeView.SetCharacterSprite(data.characterSprite);
            nodeView.SetRequiredFlag(data.requiredFlag);
            nodeView.SetTargetFlag(data.setFlag);
            nodeView.SetLineEvent(data.lineEvent);
            nodeView.SetEndDialogueHere(data.endDialogueHere);

            // Khôi phục các Choice ports
            if (data.choices != null)
            {
                foreach (var choiceData in data.choices)
                {
                    nodeView.AddChoicePort(choiceData);
                }
            }

            nodeMap[data.nodeGuid] = nodeView;
        }

        // 2. Nối lại các dây liên kết (Edges)
        foreach (var data in targetGraph.nodes)
        {
            if (!nodeMap.ContainsKey(data.nodeGuid)) continue;
            DialogueNodeView sourceView = nodeMap[data.nodeGuid];

            // Nối cổng Next mặc định (chỉ nối khi không có Choices)
            if ((data.choices == null || data.choices.Count == 0) && !string.IsNullOrEmpty(data.nextNodeGuid) && nodeMap.ContainsKey(data.nextNodeGuid))
            {
                DialogueNodeView targetView = nodeMap[data.nextNodeGuid];
                if (sourceView.OutputPort != null && targetView.InputPort != null)
                {
                    Edge edge = sourceView.OutputPort.ConnectTo(targetView.InputPort);
                    graphView.AddElement(edge);
                }
            }

            // Nối cổng Fallback (Else - khi thiếu cờ)
            if (!string.IsNullOrEmpty(data.fallbackNodeGuid) && nodeMap.ContainsKey(data.fallbackNodeGuid))
            {
                DialogueNodeView targetView = nodeMap[data.fallbackNodeGuid];
                if (sourceView.FallbackPort != null && targetView.InputPort != null)
                {
                    Edge edge = sourceView.FallbackPort.ConnectTo(targetView.InputPort);
                    graphView.AddElement(edge);
                    sourceView.UpdateFallbackPortVisibility();
                }
            }

            // Nối các cổng Choices
            if (data.choices != null && data.choices.Count == sourceView.ChoicePorts.Count)
            {
                for (int i = 0; i < data.choices.Count; i++)
                {
                    var choiceData = data.choices[i];
                    var portEntry = sourceView.ChoicePorts[i];

                    if (!string.IsNullOrEmpty(choiceData.targetNodeGuid) && nodeMap.ContainsKey(choiceData.targetNodeGuid))
                    {
                        DialogueNodeView targetView = nodeMap[choiceData.targetNodeGuid];
                        if (targetView.InputPort != null)
                        {
                            Edge edge = portEntry.Port.ConnectTo(targetView.InputPort);
                            graphView.AddElement(edge);
                        }
                    }

                    if (choiceData.requiredFlag != null && !string.IsNullOrEmpty(choiceData.fallbackNodeGuid) && nodeMap.ContainsKey(choiceData.fallbackNodeGuid))
                    {
                        DialogueNodeView fallbackView = nodeMap[choiceData.fallbackNodeGuid];
                        if (portEntry.FallbackPort != null && fallbackView.InputPort != null)
                        {
                            Edge fallbackEdge = portEntry.FallbackPort.ConnectTo(fallbackView.InputPort);
                            graphView.AddElement(fallbackEdge);
                        }
                    }
                }
            }
        }
    }
}
