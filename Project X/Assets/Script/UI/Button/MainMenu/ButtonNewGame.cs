public class ButtonNewGame : BaseButton
{
    DialogIntro intro;
    protected override void Start()
    {
        base.Start();
        this.intro = FindFirstObjectByType<DialogIntro>();
    }
    protected override void OnClick()
    {
       this.intro.StartIntro();
    }
}
