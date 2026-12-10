using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

public class DialogueGraphEditorWindow : EditorWindow
{
    private DialogueGraph currentGraph;
    private DialogueGraphView graphView;
    private ObjectField graphObjectField;

    [MenuItem("Window/Dialogue/Dialogue Graph Editor")]
    public static void OpenDialogueGraphEditorWindow()
    {
        var window = GetWindow<DialogueGraphEditorWindow>("Dialogue Graph");
        window.minSize = new Vector2(800, 500);
    }

    [OnOpenAsset(1)]
    public static bool OnOpenAsset(int instanceID, int line)
    {
        var asset = EditorUtility.InstanceIDToObject(instanceID) as DialogueGraph;
        if (asset != null)
        {
            var window = GetWindow<DialogueGraphEditorWindow>("Dialogue Graph");
            window.minSize = new Vector2(800, 500);
            window.SetCurrentGraph(asset);
            return true;
        }
        return false;
    }

    private void OnEnable()
    {
        ConstructGraphView();
        GenerateToolbar();
    }

    private void OnDisable()
    {
        if (graphView != null)
        {
            rootVisualElement.Remove(graphView);
        }
    }

    public void SetCurrentGraph(DialogueGraph graph)
    {
        currentGraph = graph;
        if (graphObjectField != null)
        {
            graphObjectField.value = currentGraph;
        }

        if (currentGraph != null)
        {
            DialogueSaveLoadUtility.LoadGraph(currentGraph, graphView);
        }
    }

    private void ConstructGraphView()
    {
        graphView = new DialogueGraphView
        {
            name = "Dialogue Graph View"
        };
        graphView.StretchToParentSize();
        rootVisualElement.Add(graphView);
    }

    private void GenerateToolbar()
    {
        Toolbar toolbar = new Toolbar();
        toolbar.style.height = 26;

        // 1. Asset Selector
        graphObjectField = new ObjectField("Graph Asset:")
        {
            objectType = typeof(DialogueGraph),
            value = currentGraph
        };
        graphObjectField.style.width = 300;
        graphObjectField.RegisterValueChangedCallback(evt =>
        {
            currentGraph = evt.newValue as DialogueGraph;
            if (currentGraph != null)
            {
                DialogueSaveLoadUtility.LoadGraph(currentGraph, graphView);
            }
        });
        toolbar.Add(graphObjectField);

        // 2. Nút Save
        Button saveBtn = new Button(() =>
        {
            if (currentGraph == null)
            {
                EditorUtility.DisplayDialog("Lỗi", "Vui lòng chọn hoặc tạo một DialogueGraph asset trước khi lưu!", "OK");
                return;
            }
            DialogueSaveLoadUtility.SaveGraph(currentGraph, graphView);
        })
        {
            text = "Save Graph"
        };
        toolbar.Add(saveBtn);

        // 3. Nút Load
        Button loadBtn = new Button(() =>
        {
            if (currentGraph == null)
            {
                EditorUtility.DisplayDialog("Lỗi", "Vui lòng chọn một DialogueGraph asset để tải!", "OK");
                return;
            }
            DialogueSaveLoadUtility.LoadGraph(currentGraph, graphView);
        })
        {
            text = "Reload"
        };
        toolbar.Add(loadBtn);

        // 4. Nút Create Dialogue Node
        Button createNodeBtn = new Button(() =>
        {
            graphView.CreateNewDialogueNode(new Vector2(200, 200));
        })
        {
            text = "+ Add Node"
        };
        toolbar.Add(createNodeBtn);

        // 5. Nút Create Entry Node
        Button createEntryBtn = new Button(() =>
        {
            graphView.CreateDialogueNode("Start", "Start conversation", new Vector2(50, 200), true);
        })
        {
            text = "* Add Entry Node"
        };
        toolbar.Add(createEntryBtn);

        // 6. Nút Auto Layout Tree
        Button autoLayoutBtn = new Button(() =>
        {
            graphView.AutoLayoutTree();
        })
        {
            text = "Auto Layout Tree"
        };
        toolbar.Add(autoLayoutBtn);

        // 7. Nút Group Selected Nodes
        Button groupBtn = new Button(() =>
        {
            graphView.GroupSelectedNodes();
        })
        {
            text = "Group Selected"
        };
        toolbar.Add(groupBtn);

        // 8. Nút Clear
        Button clearBtn = new Button(() =>
        {
            if (EditorUtility.DisplayDialog("Xác nhận", "Bạn có chắc chắn muốn xóa sạch các node trên màn hình hiện tại không?", "Xóa", "Hủy"))
            {
                graphView.ClearGraph();
            }
        })
        {
            text = "Clear"
        };
        toolbar.Add(clearBtn);

        rootVisualElement.Add(toolbar);
    }
}
