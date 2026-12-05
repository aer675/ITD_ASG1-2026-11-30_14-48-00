using System.Collections.Generic;

public static class SceneBridge
{
    // Exact scene names in File -> Build Profiles -> Scene List
    public const string LoginSceneName      = "LoginScene";
    public const string ARSceneName         = "ARGameScene";
    public const string CollectionSceneName = "CollectionScene";

    // Keeps collected drinks intact when switching to CollectionScene and back
    public static List<string> sessionCollectedDrinks = new List<string>();
}