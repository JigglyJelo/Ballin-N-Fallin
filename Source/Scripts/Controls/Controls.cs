using Godot;
public static class Controls{
    //Gameplay Actions (Controller)
    public const string LAUNCH_ACTION = "LaunchAction";
    public const string SLAM_ACTION = "SlamAction";
    public const string ITEM_ACTION = "ItemAction";
    public const string INFO_ACTION = "InfoAction";
    //Menu Actions (Controller)
    public const string START_ACTION = "StartAction";
    public const string CONFIRM_ACTION = "ConfirmAction";
    public const string BACK_ACTION = "BackAction";

    //Mouse & Keyboard Suffixes
    private const string MOUSE_SUFFIX = " Mouse";
    private const string KEYBOARD_SUFFIX = " Keyboard";
    //Gameplay Actions (Mouse & Keyboard)
    public static readonly StringName MK_LAUNCH_ACTION = LAUNCH_ACTION + MOUSE_SUFFIX;
    public static readonly StringName MK_SLAM_ACTION = SLAM_ACTION + MOUSE_SUFFIX;
    public static readonly StringName MK_ITEM_ACTION = ITEM_ACTION + MOUSE_SUFFIX;
    public static readonly StringName MK_INFO_ACTION = INFO_ACTION + MOUSE_SUFFIX;
    public static readonly StringName MK_PAUSE_ACTION = "Pause" + KEYBOARD_SUFFIX;
    //Menu Actions (Mouse & Keyboard)
    public static readonly StringName MK_START_ACTION = START_ACTION + KEYBOARD_SUFFIX;
    public static readonly StringName MK_CONFIRM_ACTION = CONFIRM_ACTION + MOUSE_SUFFIX; //Left click
    public static readonly StringName MK_SECONDARY_ACTION = "SecondaryAction" + MOUSE_SUFFIX; //Right click
}