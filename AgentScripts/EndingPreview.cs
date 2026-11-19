public static class EndingPreview
{
    public static string Win() { EndingScreen.Show(true); return "shown"; }
    public static string Lose() { EndingScreen.Show(false); return "shown"; }
}
