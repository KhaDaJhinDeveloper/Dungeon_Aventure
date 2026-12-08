using System.Collections.Generic;
using System.Linq;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

public class DialogueGraphView : GraphView
{
    public DialogueGraphView()
    {
        // 1. Thêm hình nền lưới caro (Grid Background)
        GridBackground grid = new GridBackground();
        Insert(0, grid);
        grid.StretchToParentSize();

        // 2. Thêm các thao tác tương tác chuột (Zoom, Pan, Drag, Select)
        this.AddManipulator(new ContentZoomer());
        this.AddManipulator(new ContentDragger());
        this.AddManipulator(new SelectionDragger());
        this.AddManipulator(new RectangleSelector());

        // 3. Cho phép kéo giãn toàn màn hình
        style.flexGrow = 1;
    }

    public override List<Port> GetCompatiblePorts(Port startPort, NodeAdapter nodeAdapter)
    {
        List<Port> compatiblePorts = new List<Port>();

        ports.ForEach(port =>
        {
            // Không nối cùng port, không nối trên cùng 1 node, và phải khác chiều (Input nối Output)
            if (startPort != port && startPort.node != port.node && startPort.direction != port.direction)
            {
                compatiblePorts.Add(port);
            }
        });

        return compatiblePorts;
    }

    public override void BuildContextualMenu(ContextualMenuPopulateEvent evt)
    {
        base.BuildContextualMenu(evt);

        Vector2 mousePos = evt.localMousePosition;
        evt.menu.AppendAction("Create Dialogue Node", action =>
        {
            CreateNewDialogueNode(mousePos);
        });

        evt.menu.AppendAction("Create Entry Node", action =>
        {
            CreateDialogueNode("Start", "Start of conversation", mousePos, true);
        });
    }

    /// <summary>
    /// Tạo Dialogue Node mới và tự động ánh xạ Speaker + Avatar từ Entry Node (nếu có)
    /// </summary>
    public DialogueNodeView CreateNewDialogueNode(Vector2 position)
    {
        string defaultSpeaker = "NPC";
        Sprite defaultAvatar = null;

        var entryNode = nodes.ToList().OfType<DialogueNodeView>().FirstOrDefault(n => n.IsEntryNode);
        if (entryNode != null)
        {
            if (!string.IsNullOrEmpty(entryNode.SpeakerName))
            {
                defaultSpeaker = entryNode.SpeakerName;
            }
            defaultAvatar = entryNode.CharacterSprite;
        }

        DialogueNodeView nodeView = CreateDialogueNode(defaultSpeaker, "Dialogue text...", position, false);
        if (defaultAvatar != null)
        {
            nodeView.SetCharacterSprite(defaultAvatar);
        }
        return nodeView;
    }

    public DialogueNodeView CreateDialogueNode(string speaker, string text, Vector2 position, bool isEntry = false)
    {
        DialogueNodeView nodeView = new DialogueNodeView();
        nodeView.Initialize(speaker, text, isEntry);
        nodeView.SetPosition(new Rect(position, Vector2.zero));

        AddElement(nodeView);
        return nodeView;
    }

    public void ClearGraph()
    {
        // Xóa tất cả các đường dây nối (Edges)
        foreach (var edge in edges.ToList())
        {
            RemoveElement(edge);
        }

        // Xóa tất cả các node
        foreach (var node in nodes.ToList())
        {
            RemoveElement(node);
        }
    }

    /// <summary>
    /// Tự động tính toán cấp bậc và dàn các Node theo cấu trúc Cây (Tree Hierarchy)
    /// </summary>
    public void AutoLayoutTree()
    {
        var allNodes = nodes.ToList().Cast<DialogueNodeView>().ToList();
        if (allNodes.Count == 0) return;

        // 1. Tìm Root / Entry Node
        var root = allNodes.FirstOrDefault(n => n.IsEntryNode);
        if (root == null)
        {
            // Nếu không có IsEntryNode, tìm node không có Input nào nối vào
            root = allNodes.FirstOrDefault(n => n.InputPort == null || !n.InputPort.connected) ?? allNodes[0];
        }

        // 2. Thu thập danh sách node con của từng node
        Dictionary<DialogueNodeView, List<DialogueNodeView>> childrenMap = new Dictionary<DialogueNodeView, List<DialogueNodeView>>();
        foreach (var node in allNodes)
        {
            childrenMap[node] = new List<DialogueNodeView>();

            // Nhánh Next / True
            if (node.OutputPort != null && node.OutputPort.connected)
            {
                foreach (var edge in node.OutputPort.connections)
                {
                    if (edge.input != null && edge.input.node is DialogueNodeView target && !childrenMap[node].Contains(target))
                        childrenMap[node].Add(target);
                }
            }

            // Nhánh False (Else)
            if (node.FallbackPort != null && node.FallbackPort.connected)
            {
                foreach (var edge in node.FallbackPort.connections)
                {
                    if (edge.input != null && edge.input.node is DialogueNodeView target && !childrenMap[node].Contains(target))
                        childrenMap[node].Add(target);
                }
            }

            // Nhánh Choices
            foreach (var choiceEntry in node.ChoicePorts)
            {
                Port[] choicePorts = { choiceEntry.Port, choiceEntry.FallbackPort };
                foreach (var port in choicePorts)
                {
                    if (port != null && port.connected)
                    {
                        foreach (var edge in port.connections)
                        {
                            if (edge.input != null && edge.input.node is DialogueNodeView target && !childrenMap[node].Contains(target))
                                childrenMap[node].Add(target);
                        }
                    }
                }
            }
        }

        // 3. Phân tầng theo BFS
        Dictionary<int, List<DialogueNodeView>> levels = new Dictionary<int, List<DialogueNodeView>>();
        HashSet<DialogueNodeView> visited = new HashSet<DialogueNodeView>();
        Queue<(DialogueNodeView node, int depth)> queue = new Queue<(DialogueNodeView, int)>();

        queue.Enqueue((root, 0));
        visited.Add(root);

        while (queue.Count > 0)
        {
            var (curr, depth) = queue.Dequeue();

            if (!levels.ContainsKey(depth))
                levels[depth] = new List<DialogueNodeView>();
            levels[depth].Add(curr);

            foreach (var child in childrenMap[curr])
            {
                if (!visited.Contains(child))
                {
                    visited.Add(child);
                    queue.Enqueue((child, depth + 1));
                }
            }
        }

        // Đưa các node rời rạc (chưa kết nối) vào tầng cuối
        foreach (var node in allNodes)
        {
            if (!visited.Contains(node))
            {
                int maxDepth = levels.Keys.Count > 0 ? levels.Keys.Max() + 1 : 0;
                if (!levels.ContainsKey(maxDepth)) levels[maxDepth] = new List<DialogueNodeView>();
                levels[maxDepth].Add(node);
            }
        }

        // 4. Định vị tọa độ Node trên sơ đồ cây (dàn sang phải theo tầng, dãn cách theo chiều dọc)
        float horizontalSpacing = 370f;
        float verticalSpacing = 280f;

        foreach (var kvp in levels)
        {
            int depth = kvp.Key;
            var nodesInLevel = kvp.Value;
            float totalHeight = (nodesInLevel.Count - 1) * verticalSpacing;
            float startY = -totalHeight / 2f + 250f;

            for (int i = 0; i < nodesInLevel.Count; i++)
            {
                var n = nodesInLevel[i];
                float posX = depth * horizontalSpacing + 60f;
                float posY = startY + (i * verticalSpacing);
                n.SetPosition(new Rect(new Vector2(posX, posY), Vector2.zero));
            }
        }
    }
}
