using UnityEngine;

public class DialogueGraphTriggerNPC : BaseInteraction
{
    [Header("Dialogue Graph Asset")]
    [SerializeField] private DialogueGraph dialogueGraph;

    private DialogueGraphRunner runner;
    protected override void Awake()
    {
        base.Awake();
        this.canInteract = false; 
    }
    protected override void LoadComponent()
    {
        this.runner = FindFirstObjectByType<DialogueGraphRunner>();
    }

    protected override void Update()
    {
        if (this.canInteract && Input.GetKeyDown(KeyCode.E))
        {
            if (runner != null && !runner.IsRunning)
                runner.StartDialogue(dialogueGraph);
        }
    }

    protected override void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.gameObject.CompareTag(TagManager.TAG_PLAYER))
        {
            EventManager.Instance.TriggerEvent(NameEvent.Event_ShowButtonTrigger);
            canInteract = true;
        }
    }

    protected override void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.gameObject.CompareTag(TagManager.TAG_PLAYER))
        {
            EventManager.Instance?.TriggerEvent(NameEvent.Event_HiddenButtonTrigger);
            canInteract = false;
        }
    }
}
