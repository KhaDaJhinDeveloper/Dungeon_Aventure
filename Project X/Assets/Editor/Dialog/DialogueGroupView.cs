using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

public class DialogueGroupView : Group
{
    public string GUID;
    public bool IsCollapsed { get; private set; }

    private Button collapseButton;
    private Label summaryLabel;
    private Port groupInputPort;
    private Port groupOutputPort;

    // Lưu vị trí tương đối của từng node khi nhóm bị thu gọn để không bị đè lên nhau và di chuyển theo group
    private readonly Dictionary<DialogueNodeView, Vector2> collapsedNodeOffsets = new Dictionary<DialogueNodeView, Vector2>();

    // Lưu lại Port gốc của các dây nối bên ngoài khi tạm thời gắn vào Group lúc thu gọn
    private static readonly Dictionary<Edge, Port> originalInputPorts = new Dictionary<Edge, Port>();
    private static readonly Dictionary<Edge, Port> originalOutputPorts = new Dictionary<Edge, Port>();

    public DialogueGroupView()
    {
        GUID = Guid.NewGuid().ToString();
        InitializeHeaderControls();
    }

    public static Port GetOriginalInputPort(Edge edge)
    {
        if (edge == null) return null;
        return originalInputPorts.TryGetValue(edge, out var orig) ? orig : edge.input;
    }

    public static Port GetOriginalOutputPort(Edge edge)
    {
        if (edge == null) return null;
        return originalOutputPorts.TryGetValue(edge, out var orig) ? orig : edge.output;
    }

    public static void ClearPortOverrides()
    {
        originalInputPorts.Clear();
        originalOutputPorts.Clear();
    }

    private void InitializeHeaderControls()
    {
        style.backgroundColor = new StyleColor(new Color(0.15f, 0.22f, 0.30f, 0.38f));
        style.borderTopLeftRadius = 8;
        style.borderTopRightRadius = 8;
        style.borderBottomLeftRadius = 8;
        style.borderBottomRightRadius = 8;

        groupInputPort = Port.Create<Edge>(Orientation.Horizontal, UnityEditor.Experimental.GraphView.Direction.Input, Port.Capacity.Multi, typeof(bool));
        groupInputPort.portName = "";
        groupInputPort.pickingMode = PickingMode.Ignore;
        groupInputPort.style.alignSelf = Align.Center;
        groupInputPort.style.display = DisplayStyle.None;
        headerContainer.Insert(0, groupInputPort);

        collapseButton = new Button(ToggleCollapse) { text = "▼" };
        collapseButton.tooltip = "Thu gọn / Mở rộng nhóm";
        collapseButton.style.width = 24;
        collapseButton.style.height = 20;
        collapseButton.style.marginLeft = 4;
        collapseButton.style.marginRight = 4;
        collapseButton.style.alignSelf = Align.Center;
        headerContainer.Insert(1, collapseButton);

        summaryLabel = new Label("");
        summaryLabel.style.fontSize = 11;
        summaryLabel.style.color = new StyleColor(new Color(0.75f, 0.85f, 0.95f));
        summaryLabel.style.alignSelf = Align.Center;
        summaryLabel.style.marginLeft = 6;
        summaryLabel.style.marginRight = 8;
        summaryLabel.style.display = DisplayStyle.None;
        headerContainer.Add(summaryLabel);

        groupOutputPort = Port.Create<Edge>(Orientation.Horizontal, UnityEditor.Experimental.GraphView.Direction.Output, Port.Capacity.Multi, typeof(bool));
        groupOutputPort.portName = "";
        groupOutputPort.pickingMode = PickingMode.Ignore;
        groupOutputPort.style.alignSelf = Align.Center;
        groupOutputPort.style.display = DisplayStyle.None;
        headerContainer.Add(groupOutputPort);
    }

    public List<DialogueNodeView> GetAllGroupedNodes()
    {
        if (IsCollapsed)
        {
            return collapsedNodeOffsets.Keys.Where(n => n != null).ToList();
        }
        return containedElements.OfType<DialogueNodeView>().ToList();
    }

    public void ToggleCollapse()
    {
        SetCollapsed(!IsCollapsed);
    }

    public void SetCollapsed(bool collapsed)
    {
        if (IsCollapsed == collapsed) return;
        IsCollapsed = collapsed;
        collapseButton.text = IsCollapsed ? "▶" : "▼";

        var graph = GetFirstAncestorOfType<GraphView>();
        Vector2 groupPos = GetPosition().position;

        if (IsCollapsed)
        {
            collapsedNodeOffsets.Clear();
            var nodesToCollapse = containedElements.OfType<DialogueNodeView>().ToList();
            var nodeSet = new HashSet<DialogueNodeView>(nodesToCollapse);

            foreach (var node in nodesToCollapse)
            {
                Vector2 relOffset = node.GetPosition().position - groupPos;
                collapsedNodeOffsets[node] = relOffset;

                // Tách tạm khỏi layout của Group để Group không bị khóa tọa độ tại (0,0)
                RemoveElement(node);
                node.style.display = DisplayStyle.None;
            }

            if (graph != null)
            {
                foreach (var edge in graph.edges.ToList())
                {
                    var origInPort = GetOriginalInputPort(edge);
                    var origOutPort = GetOriginalOutputPort(edge);
                    bool inInside = origInPort?.node is DialogueNodeView inNode && nodeSet.Contains(inNode);
                    bool outInside = origOutPort?.node is DialogueNodeView outNode && nodeSet.Contains(outNode);

                    if (inInside && !outInside)
                    {
                        if (!originalInputPorts.ContainsKey(edge))
                            originalInputPorts[edge] = edge.input;
                        edge.input?.Disconnect(edge);
                        edge.input = groupInputPort;
                        groupInputPort.Connect(edge);
                    }
                    else if (outInside && !inInside)
                    {
                        if (!originalOutputPorts.ContainsKey(edge))
                            originalOutputPorts[edge] = edge.output;
                        edge.output?.Disconnect(edge);
                        edge.output = groupOutputPort;
                        groupOutputPort.Connect(edge);
                    }
                }
            }

            groupInputPort.style.display = groupInputPort.connected ? DisplayStyle.Flex : DisplayStyle.None;
            groupOutputPort.style.display = groupOutputPort.connected ? DisplayStyle.Flex : DisplayStyle.None;
        }
        else
        {
            var restoredNodeSet = new HashSet<DialogueNodeView>(collapsedNodeOffsets.Keys.Where(n => n != null));

            foreach (var kvp in collapsedNodeOffsets.ToList())
            {
                var node = kvp.Key;
                if (node == null) continue;

                node.style.display = DisplayStyle.Flex;
                node.SetPosition(new Rect(groupPos + kvp.Value, Vector2.zero));
                AddElement(node);
            }
            collapsedNodeOffsets.Clear();

            if (graph != null)
            {
                foreach (var edge in graph.edges.ToList())
                {
                    if (edge.input == groupInputPort && originalInputPorts.TryGetValue(edge, out var origIn))
                    {
                        groupInputPort.Disconnect(edge);
                        edge.input = origIn;
                        origIn?.Connect(edge);
                        originalInputPorts.Remove(edge);
                    }

                    if (edge.output == groupOutputPort && originalOutputPorts.TryGetValue(edge, out var origOut))
                    {
                        groupOutputPort.Disconnect(edge);
                        edge.output = origOut;
                        origOut?.Connect(edge);
                        originalOutputPorts.Remove(edge);
                    }
                }
            }

            groupInputPort.style.display = DisplayStyle.None;
            groupOutputPort.style.display = DisplayStyle.None;
        }

        RefreshEdgesVisibility(graph);
        UpdateSummaryLabel();
    }

    public void RestoreHiddenNodesOnDelete()
    {
        if (!IsCollapsed) return;
        SetCollapsed(false);
    }

    private void RefreshEdgesVisibility(GraphView graph)
    {
        if (graph == null) return;

        var edgesList = graph.edges.ToList();
        foreach (var edge in edgesList)
        {
            bool inputHidden = edge.input?.node is DialogueNodeView inNode && inNode.style.display == DisplayStyle.None;
            bool outputHidden = edge.output?.node is DialogueNodeView outNode && outNode.style.display == DisplayStyle.None;
            edge.style.display = (inputHidden || outputHidden) ? DisplayStyle.None : DisplayStyle.Flex;
        }

        // Cập nhật lại đường vẽ mũi tên sau khi layout của các node / group đã được tính lại
        graph.schedule.Execute(() =>
        {
            foreach (var edge in edgesList)
            {
                if (edge != null && edge.style.display == DisplayStyle.Flex)
                {
                    edge.UpdateEdgeControl();
                }
            }
        });
    }

    public override void SetPosition(Rect newPos)
    {
        base.SetPosition(newPos);

        if (IsCollapsed)
        {
            foreach (var kvp in collapsedNodeOffsets)
            {
                var node = kvp.Key;
                if (node != null)
                {
                    node.SetPosition(new Rect(newPos.position + kvp.Value, Vector2.zero));
                }
            }
        }
    }

    private void UpdateSummaryLabel()
    {
        if (summaryLabel == null) return;
        int count = IsCollapsed
            ? collapsedNodeOffsets.Count
            : containedElements.OfType<DialogueNodeView>().Count();

        if (IsCollapsed)
        {
            summaryLabel.text = $"({count} nodes)";
            summaryLabel.style.display = DisplayStyle.Flex;
        }
        else
        {
            summaryLabel.style.display = DisplayStyle.None;
        }
    }

    protected override void OnElementsAdded(IEnumerable<GraphElement> elements)
    {
        base.OnElementsAdded(elements);
        UpdateSummaryLabel();
    }

    protected override void OnElementsRemoved(IEnumerable<GraphElement> elements)
    {
        base.OnElementsRemoved(elements);
        UpdateSummaryLabel();
    }
}
