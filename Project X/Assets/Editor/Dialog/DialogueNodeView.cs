using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor.Experimental.GraphView;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

public class DialogueNodeView : Node
{
    public string GUID;
    public string SpeakerName = "NPC";
    public Sprite CharacterSprite;
    public string DialogueText = "Dialogue text...";
    public DialogFlagSO RequiredFlag;
    public DialogFlagSO SetFlag;
    public DialogEventSO LineEvent;
    public bool EndDialogueHere = false;
    public bool IsEntryNode = false;

    public Port InputPort;
    public Port OutputPort; // Port mặc định cho nhánh tuần tự (khi không có choices)
    public Port FallbackPort; // Port cho trường hợp chưa có RequiredFlag
    public List<ChoicePortEntry> ChoicePorts = new List<ChoicePortEntry>();

    private VisualElement choiceContainer;
    private Button addChoiceButton;
    private Foldout choiceFoldout;
    private ObjectField spriteField;
    private ObjectField lineEventField;
    private ObjectField reqFlagField;
    private ObjectField setFlagField;
    private Toggle endToggle;
    private Image avatarPreview;
    private ScrollView textScrollView;

    public class ChoicePortEntry
    {
        public Port Port;
        public Port FallbackPort;
        public DialogueChoiceData Data;
        public VisualElement Container;
    }

    public DialogueNodeView()
    {
        GUID = Guid.NewGuid().ToString();
    }

    public void Initialize(string speaker = "NPC", string text = "Dialogue text...", bool isEntry = false)
    {
        SpeakerName = speaker;
        DialogueText = text;
        IsEntryNode = isEntry;

        title = isEntry ? "★ Entry Node" : (!string.IsNullOrEmpty(SpeakerName) ? $"💬 {SpeakerName}" : "💬 Dialogue Node");
        UpdateNodeVisualState();

        style.width = 290;
        style.minWidth = 290;
        style.borderTopLeftRadius = 8;
        style.borderTopRightRadius = 8;
        style.borderBottomLeftRadius = 8;
        style.borderBottomRightRadius = 8;

        // 1. Tạo Input Port (nếu không phải là Entry Node)
        if (!isEntry)
        {
            InputPort = InstantiatePort(Orientation.Horizontal, UnityEditor.Experimental.GraphView.Direction.Input, Port.Capacity.Multi, typeof(bool));
            InputPort.portName = "Input";
            inputContainer.Add(InputPort);
        }

        // 2. Tạo Output Port mặc định (Next / True)
        OutputPort = InstantiatePort(Orientation.Horizontal, UnityEditor.Experimental.GraphView.Direction.Output, Port.Capacity.Single, typeof(bool));
        OutputPort.portName = "Next";
        outputContainer.Add(OutputPort);

        // Tạo Output Port Fallback (False - khi chưa có Flag)
        FallbackPort = InstantiatePort(Orientation.Horizontal, UnityEditor.Experimental.GraphView.Direction.Output, Port.Capacity.Single, typeof(bool));
        FallbackPort.portName = "False (Chưa Cờ)";
        FallbackPort.portColor = new Color(0.95f, 0.45f, 0.15f);
        outputContainer.Add(FallbackPort);
        UpdateFallbackPortVisibility();

        // 3. Nội dung Node (Speaker, Avatar, Dialogue Text, Flags)
        VisualElement customContainer = new VisualElement();
        customContainer.style.paddingLeft = 8;
        customContainer.style.paddingRight = 8;
        customContainer.style.paddingTop = 6;
        customContainer.style.paddingBottom = 6;
        customContainer.style.backgroundColor = new StyleColor(new Color(0.18f, 0.18f, 0.18f));

        // Speaker Name Field
        TextField speakerField = new TextField("Speaker:") { value = SpeakerName };
        speakerField.RegisterValueChangedCallback(evt =>
        {
            SpeakerName = evt.newValue;
            if (!IsEntryNode)
            {
                title = !string.IsNullOrEmpty(SpeakerName) ? $"💬 {SpeakerName}" : "💬 Dialogue Node";
            }
        });
        customContainer.Add(speakerField);

        // Character Sprite / Avatar Field & Preview
        spriteField = new ObjectField("Avatar:")
        {
            objectType = typeof(Sprite),
            value = CharacterSprite
        };
        spriteField.RegisterValueChangedCallback(evt =>
        {
            CharacterSprite = evt.newValue as Sprite;
            UpdateAvatarPreview();
        });
        customContainer.Add(spriteField);

        avatarPreview = new Image();
        avatarPreview.style.width = 44;
        avatarPreview.style.height = 44;
        avatarPreview.style.borderTopLeftRadius = 6;
        avatarPreview.style.borderTopRightRadius = 6;
        avatarPreview.style.borderBottomLeftRadius = 6;
        avatarPreview.style.borderBottomRightRadius = 6;
        avatarPreview.style.backgroundColor = new StyleColor(new Color(0.12f, 0.12f, 0.12f));
        avatarPreview.style.alignSelf = Align.Center;
        avatarPreview.style.marginTop = 2;
        avatarPreview.style.marginBottom = 4;
        customContainer.Add(avatarPreview);
        UpdateAvatarPreview();

        // Dialogue Text Area (có thanh trượt khi text dài)
        Label textLabel = new Label("Text:");
        textLabel.style.marginTop = 4;
        textLabel.style.marginBottom = 2;
        customContainer.Add(textLabel);

        textScrollView = new ScrollView(ScrollViewMode.Vertical);
        textScrollView.style.height = 75;
        textScrollView.style.maxHeight = 75;
        textScrollView.style.minHeight = 45;
        textScrollView.style.flexShrink = 0;
        textScrollView.style.marginBottom = 4;
        textScrollView.style.backgroundColor = new StyleColor(new Color(0.14f, 0.14f, 0.14f));
        textScrollView.style.borderTopLeftRadius = 4;
        textScrollView.style.borderTopRightRadius = 4;
        textScrollView.style.borderBottomLeftRadius = 4;
        textScrollView.style.borderBottomRightRadius = 4;

        TextField dialogueField = new TextField { multiline = true, value = DialogueText };
        dialogueField.style.minHeight = 40;
        dialogueField.style.flexGrow = 0;
        dialogueField.style.whiteSpace = WhiteSpace.Normal;
        dialogueField.RegisterValueChangedCallback(evt => { DialogueText = evt.newValue; });
        textScrollView.Add(dialogueField);
        customContainer.Add(textScrollView);

        // Line Event (Sự kiện kích hoạt khi chuyển tới dòng này)
        lineEventField = new ObjectField("Line Event:")
        {
            objectType = typeof(DialogEventSO),
            value = LineEvent
        };
        lineEventField.RegisterValueChangedCallback(evt => { LineEvent = evt.newValue as DialogEventSO; });
        customContainer.Add(lineEventField);

        // Foldout cho Flags
        Foldout flagFoldout = new Foldout { text = "Flags & Conditions", value = false };
        
        reqFlagField = new ObjectField("Required Flag:")
        {
            objectType = typeof(DialogFlagSO),
            value = RequiredFlag
        };
        reqFlagField.RegisterValueChangedCallback(evt =>
        {
            RequiredFlag = evt.newValue as DialogFlagSO;
            UpdateFallbackPortVisibility();
        });
        flagFoldout.Add(reqFlagField);

        setFlagField = new ObjectField("Set Flag:")
        {
            objectType = typeof(DialogFlagSO),
            value = SetFlag
        };
        setFlagField.RegisterValueChangedCallback(evt => { SetFlag = evt.newValue as DialogFlagSO; });
        flagFoldout.Add(setFlagField);

        endToggle = new Toggle("End Dialogue Here") { value = EndDialogueHere };
        endToggle.RegisterValueChangedCallback(evt =>
        {
            EndDialogueHere = evt.newValue;
            UpdateNodeVisualState();
        });
        flagFoldout.Add(endToggle);

        customContainer.Add(flagFoldout);

        extensionContainer.Add(customContainer);

        // 4. Container chứa các Lựa chọn (Choices) có Foldout thu gọn / mở rộng
        choiceFoldout = new Foldout { text = "Choices (0)", value = true };
        choiceFoldout.style.marginTop = 4;

        choiceContainer = new VisualElement();
        choiceFoldout.Add(choiceContainer);

        // Nút thêm lựa chọn
        addChoiceButton = new Button(() => AddChoicePort()) { text = "+ Add Choice" };
        addChoiceButton.style.marginTop = 4;
        addChoiceButton.style.marginBottom = 4;
        choiceFoldout.Add(addChoiceButton);

        extensionContainer.Add(choiceFoldout);

        AddResizeHandle();

        RefreshExpandedState();
        RefreshPorts();
    }

    private void AddResizeHandle()
    {
        Label resizeHandle = new Label("◢");
        resizeHandle.tooltip = "Kéo để phóng to / thu nhỏ Node";
        resizeHandle.style.position = Position.Absolute;
        resizeHandle.style.right = 2;
        resizeHandle.style.bottom = 0;
        resizeHandle.style.width = 16;
        resizeHandle.style.height = 16;
        resizeHandle.style.fontSize = 11;
        resizeHandle.style.unityTextAlign = TextAnchor.LowerRight;
        resizeHandle.style.color = new StyleColor(new Color(0.7f, 0.7f, 0.7f, 0.8f));

        bool isResizing = false;
        Vector2 startPointerPos = Vector2.zero;
        float startWidth = 290f;
        float startTextHeight = 75f;

        // Chặn SelectionDragger của GraphView bắt sự kiện chuột khi bấm vào góc resize
        resizeHandle.RegisterCallback<MouseDownEvent>(evt =>
        {
            if (evt.button == 0) evt.StopPropagation();
        });

        resizeHandle.RegisterCallback<PointerDownEvent>(evt =>
        {
            if (evt.button != 0) return;
            isResizing = true;
            startPointerPos = evt.position;
            startWidth = resolvedStyle.width > 0 ? resolvedStyle.width : 290f;
            startTextHeight = textScrollView != null && textScrollView.resolvedStyle.height > 0
                ? textScrollView.resolvedStyle.height
                : 75f;
            resizeHandle.CapturePointer(evt.pointerId);
            evt.StopPropagation();
        });

        resizeHandle.RegisterCallback<PointerMoveEvent>(evt =>
        {
            if (!isResizing || !resizeHandle.HasPointerCapture(evt.pointerId)) return;

            var graph = GetFirstAncestorOfType<GraphView>();
            float zoomScale = graph != null && graph.viewTransform.scale.x > 0.01f ? graph.viewTransform.scale.x : 1f;
            Vector2 delta = ((Vector2)evt.position - startPointerPos) / zoomScale;

            style.width = Mathf.Max(290f, startWidth + delta.x);
            if (textScrollView != null)
            {
                float newHeight = Mathf.Max(45f, startTextHeight + delta.y);
                textScrollView.style.height = newHeight;
                textScrollView.style.maxHeight = newHeight;
            }

            evt.StopPropagation();
        });

        resizeHandle.RegisterCallback<PointerUpEvent>(evt =>
        {
            if (!isResizing) return;
            isResizing = false;
            if (resizeHandle.HasPointerCapture(evt.pointerId))
            {
                resizeHandle.ReleasePointer(evt.pointerId);
            }
            evt.StopPropagation();
        });

        mainContainer.Add(resizeHandle);
    }

    public void SetCharacterSprite(Sprite sprite)
    {
        CharacterSprite = sprite;
        if (spriteField != null)
        {
            spriteField.value = CharacterSprite;
        }
        UpdateAvatarPreview();
    }

    public void SetLineEvent(DialogEventSO evt)
    {
        LineEvent = evt;
        if (lineEventField != null)
        {
            lineEventField.value = LineEvent;
        }
    }

    public void SetRequiredFlag(DialogFlagSO flag)
    {
        RequiredFlag = flag;
        if (reqFlagField != null)
        {
            reqFlagField.SetValueWithoutNotify(RequiredFlag);
        }
        UpdateFallbackPortVisibility();
    }

    public void SetTargetFlag(DialogFlagSO flag)
    {
        SetFlag = flag;
        if (setFlagField != null)
        {
            setFlagField.SetValueWithoutNotify(SetFlag);
        }
    }

    public void SetEndDialogueHere(bool endHere)
    {
        EndDialogueHere = endHere;
        if (endToggle != null)
        {
            endToggle.SetValueWithoutNotify(EndDialogueHere);
        }
        UpdateNodeVisualState();
    }

    private void UpdateNodeVisualState()
    {
        if (EndDialogueHere)
        {
            titleContainer.style.backgroundColor = new StyleColor(new Color(0.68f, 0.16f, 0.16f));
            var redBorder = new StyleColor(new Color(0.9f, 0.25f, 0.25f));
            style.borderTopColor = redBorder;
            style.borderBottomColor = redBorder;
            style.borderLeftColor = redBorder;
            style.borderRightColor = redBorder;
            style.borderTopWidth = 2f;
            style.borderBottomWidth = 2f;
            style.borderLeftWidth = 2f;
            style.borderRightWidth = 2f;
        }
        else
        {
            if (IsEntryNode)
            {
                titleContainer.style.backgroundColor = new StyleColor(new Color(0.2f, 0.5f, 0.25f));
            }
            else
            {
                titleContainer.style.backgroundColor = new StyleColor(new Color(0.22f, 0.28f, 0.42f));
            }
            style.borderTopWidth = 0f;
            style.borderBottomWidth = 0f;
            style.borderLeftWidth = 0f;
            style.borderRightWidth = 0f;
        }
    }

    private void UpdateAvatarPreview()
    {
        if (avatarPreview != null)
        {
            avatarPreview.sprite = CharacterSprite;
            avatarPreview.style.display = CharacterSprite != null ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }

    public void UpdateFallbackPortVisibility()
    {
        if (OutputPort == null || FallbackPort == null) return;

        if (RequiredFlag != null)
        {
            // Trường hợp có Flag: Phân nhánh nhị phân rõ ràng True (Có Cờ) vs False (Chưa Cờ)
            if (ChoicePorts.Count > 0)
            {
                OutputPort.style.display = DisplayStyle.None;
            }
            else
            {
                OutputPort.portName = "True (Có Cờ)";
                OutputPort.portColor = new Color(0.2f, 0.85f, 0.35f);
                OutputPort.style.display = DisplayStyle.Flex;
            }

            FallbackPort.portName = "False (Chưa Cờ)";
            FallbackPort.portColor = new Color(0.95f, 0.45f, 0.15f);
            FallbackPort.style.display = DisplayStyle.Flex;
        }
        else
        {
            // Trường hợp bình thường không có Flag
            OutputPort.portName = "Next";
            OutputPort.portColor = new Color(0.85f, 0.85f, 0.85f);

            if (FallbackPort.connected)
            {
                FallbackPort.portName = "Else";
                FallbackPort.style.display = DisplayStyle.Flex;
            }
            else
            {
                FallbackPort.style.display = DisplayStyle.None;
            }

            if (ChoicePorts.Count > 0)
            {
                OutputPort.style.display = DisplayStyle.None;
            }
            else
            {
                OutputPort.style.display = DisplayStyle.Flex;
            }
        }

        RefreshPorts();
    }

    public ChoicePortEntry AddChoicePort(DialogueChoiceData choiceData = null)
    {
        if (choiceData == null)
        {
            choiceData = new DialogueChoiceData();
        }

        // Ngắt kết nối và ẩn OutputPort Next nếu đã có Choice để tránh rối và tránh lưu nhầm nextNodeGuid
        if (OutputPort != null)
        {
            DisconnectPort(OutputPort);
            OutputPort.style.display = DisplayStyle.None;
        }

        ChoicePortEntry entry = new ChoicePortEntry();
        entry.Data = choiceData;

        VisualElement choiceBox = new VisualElement();
        choiceBox.style.marginTop = 3;
        choiceBox.style.paddingLeft = 4;
        choiceBox.style.paddingRight = 4;
        choiceBox.style.paddingTop = 2;
        choiceBox.style.paddingBottom = 2;
        choiceBox.style.backgroundColor = new StyleColor(new Color(0.22f, 0.22f, 0.22f));

        VisualElement choiceRow = new VisualElement();
        choiceRow.style.flexDirection = FlexDirection.Row;
        choiceRow.style.alignItems = Align.Center;

        // Nút xóa lựa chọn đặt ở bên trái để không bị đè bởi Port
        Button deleteBtn = new Button(() => RemoveChoicePort(entry)) { text = "✕" };
        deleteBtn.style.color = new StyleColor(new Color(1f, 0.35f, 0.35f));
        deleteBtn.style.backgroundColor = new StyleColor(new Color(0.35f, 0.15f, 0.15f));
        deleteBtn.style.borderTopLeftRadius = 4;
        deleteBtn.style.borderTopRightRadius = 4;
        deleteBtn.style.borderBottomLeftRadius = 4;
        deleteBtn.style.borderBottomRightRadius = 4;
        deleteBtn.style.width = 24;
        deleteBtn.style.height = 20;
        deleteBtn.style.marginRight = 4;
        deleteBtn.style.paddingLeft = 0;
        deleteBtn.style.paddingRight = 0;
        deleteBtn.tooltip = "Xóa lựa chọn này";
        choiceRow.Add(deleteBtn);

        TextField choiceTextField = new TextField { value = choiceData.choiceText };
        choiceTextField.style.flexGrow = 1;
        choiceTextField.style.flexShrink = 1;
        choiceTextField.style.minWidth = 60;
        choiceTextField.RegisterValueChangedCallback(evt => { choiceData.choiceText = evt.newValue; });
        choiceRow.Add(choiceTextField);

        // Cổng kết nối của lựa chọn này ở ngoài cùng bên phải
        Port choicePort = InstantiatePort(Orientation.Horizontal, UnityEditor.Experimental.GraphView.Direction.Output, Port.Capacity.Single, typeof(bool));
        choicePort.portName = "Out";
        choicePort.style.flexShrink = 0;
        choicePort.style.marginLeft = 4;
        entry.Port = choicePort;
        choiceRow.Add(choicePort);

        choiceBox.Add(choiceRow);

        // Cổng Fallback khi chưa có Required Flag cho lựa chọn này
        Port choiceFallbackPort = InstantiatePort(Orientation.Horizontal, UnityEditor.Experimental.GraphView.Direction.Output, Port.Capacity.Single, typeof(bool));
        choiceFallbackPort.portName = "False (Chưa Cờ)";
        choiceFallbackPort.portColor = new Color(0.95f, 0.45f, 0.15f);
        choiceFallbackPort.style.alignSelf = Align.FlexEnd;
        entry.FallbackPort = choiceFallbackPort;
        choiceBox.Add(choiceFallbackPort);

        // Cờ điều kiện của lựa chọn (Need Flag)
        ObjectField choiceFlagField = new ObjectField("Need Flag:")
        {
            objectType = typeof(DialogFlagSO),
            value = choiceData.requiredFlag
        };
        choiceFlagField.style.fontSize = 10;
        choiceFlagField.RegisterValueChangedCallback(evt =>
        {
            choiceData.requiredFlag = evt.newValue as DialogFlagSO;
            UpdateChoicePortVisibility(entry);
        });
        choiceBox.Add(choiceFlagField);

        UpdateChoicePortVisibility(entry);

        // Sự kiện khi bấm vào lựa chọn (Choice Event)
        ObjectField choiceEventField = new ObjectField("Trigger Event:")
        {
            objectType = typeof(DialogEventSO),
            value = choiceData.choiceEvent
        };
        choiceEventField.style.fontSize = 10;
        choiceEventField.RegisterValueChangedCallback(evt => { choiceData.choiceEvent = evt.newValue as DialogEventSO; });
        choiceBox.Add(choiceEventField);

        entry.Container = choiceBox;
        choiceContainer.Add(choiceBox);
        ChoicePorts.Add(entry);

        if (choiceFoldout != null)
        {
            choiceFoldout.text = $"Choices ({ChoicePorts.Count})";
        }

        RefreshExpandedState();
        RefreshPorts();

        return entry;
    }

    public void RemoveChoicePort(ChoicePortEntry entry)
    {
        if (entry == null) return;

        // 1. Ngắt kết nối tất cả các dây (Edges) đang nối vào port này
        DisconnectPort(entry.Port);
        DisconnectPort(entry.FallbackPort);

        // 2. Xóa Container khỏi choiceContainer
        if (entry.Container != null && choiceContainer.Contains(entry.Container))
        {
            choiceContainer.Remove(entry.Container);
        }
        ChoicePorts.Remove(entry);

        if (choiceFoldout != null)
        {
            choiceFoldout.text = $"Choices ({ChoicePorts.Count})";
        }

        // 3. Cập nhật lại cổng Next / Fallback
        UpdateFallbackPortVisibility();

        RefreshExpandedState();
        RefreshPorts();
    }

    private void UpdateChoicePortVisibility(ChoicePortEntry entry)
    {
        if (entry == null || entry.Port == null || entry.FallbackPort == null) return;

        if (entry.Data != null && entry.Data.requiredFlag != null)
        {
            entry.Port.portName = "True (Có Cờ)";
            entry.Port.portColor = new Color(0.2f, 0.85f, 0.35f);
            entry.FallbackPort.style.display = DisplayStyle.Flex;
        }
        else
        {
            entry.Port.portName = "Out";
            entry.Port.portColor = new Color(0.85f, 0.85f, 0.85f);
            DisconnectPort(entry.FallbackPort);
            entry.FallbackPort.style.display = DisplayStyle.None;
        }

        RefreshPorts();
    }

    private void DisconnectPort(Port port)
    {
        if (port == null) return;

        var graph = GetFirstAncestorOfType<GraphView>();
        if (port.connected && graph != null)
        {
            var edgesToDelete = port.connections.ToList();
            foreach (var edge in edgesToDelete)
            {
                edge.input?.Disconnect(edge);
                edge.output?.Disconnect(edge);
                graph.RemoveElement(edge);
            }
        }
        port.DisconnectAll();
    }
}
