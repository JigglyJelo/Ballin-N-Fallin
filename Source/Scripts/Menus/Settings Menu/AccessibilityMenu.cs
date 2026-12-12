using Godot;
using System;

public partial class AccessibilityMenu : VerticalMenu{
    public static bool DynamicCameraEnabled, AlwaysShowNames;
    private Label cameraText, nameText;

    public override void _Ready(){
        base._Ready();
        Selection = 1;
        totalSelections = 2;
        defaultFontSize = 1;
        LoadData();
        cameraText = GetNode<Label>("Selections/Camera Text");
        nameText = GetNode<Label>("Selections/Name Text");
        UpdateSelectionVisual();
        UpdateTexts();
    }

	public override void _Process(double delta){
		base._Process(delta);
		for(int i = 0; i < Game.MAX_PLAYERS; i++){
			if(Input.IsActionJustReleased($"{Controls.INFO_ACTION}{i}")){
				SetToDefaultSettings();
			}
		}
	}

    protected override void MenuChoose(int choice){
        switch(choice){
            case 1: DynamicCameraEnabled = !DynamicCameraEnabled; break;
            case 2: AlwaysShowNames = !AlwaysShowNames; break;
        }
        UpdateTexts();
    }

    public override void MenuBack(){
        SFX.Play("Back");
        SaveData();
        MenuScene.LoadMenu("Settings/SettingsMenu");
    }

    private async void UpdateTexts(){
        cameraText.Text = "Dynamic Camera: " + (DynamicCameraEnabled ? "On" : "Off");
        nameText.Text = "Display Names: " + (AlwaysShowNames ? "Always" : "At start");
        SaveData();
        LoadData();
		//Manually set back scales to what they should be since updating text sometimes resets it to 1.0
		if(Selections != null){
			Vector2 ogScale = new Vector2(VerticalMenu.SELECTION_SCALE,VerticalMenu.SELECTION_SCALE);
			Label selectedLabel = Selections[Selection-1] as Label;
			selectedLabel.Scale = ogScale;
			await ToSignal(GetTree().CreateTimer(0.001,true,false,true), "timeout");
			selectedLabel.Scale = ogScale;
		}
    }

	private void SetToDefaultSettings(){
		DynamicCameraEnabled = true;
		AlwaysShowNames = false;
		UpdateTexts();
	}

    private void SaveData(){
        SaveManager.SettingsConfig.SetValue(SaveManager.ACCESSIBILITY_SECTION,"Dynamic Camera",DynamicCameraEnabled);
        SaveManager.SettingsConfig.SetValue(SaveManager.ACCESSIBILITY_SECTION,"Always show names",AlwaysShowNames);
        SaveManager.SettingsConfig.Save(SaveManager.SETTINGS_PATH);
    }

    public static void LoadData(){
        SaveManager.SettingsConfig.Load(SaveManager.SETTINGS_PATH);
        DynamicCameraEnabled = (bool)SaveManager.SettingsConfig.GetValue(SaveManager.ACCESSIBILITY_SECTION, "Dynamic Camera", true);
        AlwaysShowNames = (bool)SaveManager.SettingsConfig.GetValue(SaveManager.ACCESSIBILITY_SECTION, "Always show names", false);
    }
}