using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class DialogueGroupData
{
    public string groupGuid;
    public string title = "New Group";
    public Vector2 position;
    public bool isCollapsed = false;
    public List<string> nodeGuids = new List<string>();
}

[CreateAssetMenu(fileName = "NewDialogueGraph", menuName = "Dialogue/Dialogue Graph")]
public class DialogueGraph : ScriptableObject
{
    [Header("Graph Info")]
    public string graphID;
    public string entryNodeGuid;

    [HideInInspector]
    public List<DialogueNodeData> nodes = new List<DialogueNodeData>();

    [HideInInspector]
    public List<DialogueGroupData> groups = new List<DialogueGroupData>();

    public DialogueNodeData GetEntryNode()
    {
        if (nodes == null || nodes.Count == 0) return null;

        if (!string.IsNullOrEmpty(entryNodeGuid))
        {
            var entry = nodes.Find(n => n.nodeGuid == entryNodeGuid);
            if (entry != null) return entry;
        }

        var fallbackEntry = nodes.Find(n => n.isEntryNode);
        if (fallbackEntry != null) return fallbackEntry;

        return nodes[0];
    }

    public DialogueNodeData GetNode(string guid)
    {
        if (string.IsNullOrEmpty(guid) || nodes == null) return null;
        return nodes.Find(n => n.nodeGuid == guid);
    }

    public DialogueNodeData GetNextNode(DialogueNodeData currentNode)
    {
        if (currentNode == null || string.IsNullOrEmpty(currentNode.nextNodeGuid)) return null;
        return GetNode(currentNode.nextNodeGuid);
    }
}
