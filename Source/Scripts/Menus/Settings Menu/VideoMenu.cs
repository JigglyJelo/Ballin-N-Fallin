using Godot;
using System;

public partial class VideoMenu : VerticalMenu, ILeftRightSelections{
    private Label resolutionText, fpsText, vsyncText, fullscreenText;
    public static readonly int[] RESOLUTIONS = {360,486,720,1080,1440,2160,2880,4320};
    
    private static byte resolutionIndex = 0;
    private static int fpsCap = 0; //0 is Unlimited
    private static bool vSyncEnabled = true;

    public override void _Ready(){
        base._Ready();
        Selection = 1;
        totalSelections = 4;
        defaultFontSize = 1;
        LoadData();
        resolutionText = GetNode<Label>("Selections/Resolution Text");
        fpsText = GetNode<Label>("Selections/FPS Text");
        vsyncText = GetNode<Label>("Selections/V-Sync Text");
        fullscreenText = GetNode<Label>("Selections/Fullscreen Text");
		UpdateTexts();
        UpdateSelectionVisual();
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
			case 3:
				vSyncEnabled = !vSyncEnabled;
				UpdateTexts();
				break;
			case 4:
				ToggleFullscreen();
				UpdateTexts();
				break;
		}
	}

    public override void MenuBack(){
        SFX.Play("Back");
        SaveData();
        MenuScene.LoadMenu("Settings/SettingsMenu");
    }

    public void MenuRight(){
        SFX.Play("Move",Game.Random.Next(80,110)/100f);
        switch(Selection){
            case 1:
                if(resolutionIndex < RESOLUTIONS.Length - 1) resolutionIndex++;
                break;
            case 2: 
                if(fpsCap == 0) fpsCap = 60;
                else if(fpsCap < 1000) fpsCap++;
                break;
        }
        joystickTimer = 0;
        UpdateTexts();
    }

    public void MenuLeft(){
        SFX.Play("Move",Game.Random.Next(80,110)/100f);
        switch(Selection){
            case 1:
                if(resolutionIndex > 0) resolutionIndex--;
                break;
            case 2: 
                if(fpsCap == 60) fpsCap = 0;
                else if(fpsCap > 60) fpsCap--;
                break;
        }
        joystickTimer = 0;
        UpdateTexts();
    }

    private void ToggleFullscreen(){
        if(DisplayServer.WindowGetMode() == DisplayServer.WindowMode.ExclusiveFullscreen) DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        else DisplayServer.WindowSetMode(DisplayServer.WindowMode.ExclusiveFullscreen);
    }

    private async void UpdateTexts(){
        resolutionText.Text = "Resolution: " + Math.Ceiling(16f/9f * RESOLUTIONS[resolutionIndex]) + " x " + RESOLUTIONS[resolutionIndex];
        fpsText.Text = "FPS Cap: " + (fpsCap == 0 ? "Unlimited" : fpsCap);
        vsyncText.Text = vSyncEnabled ? "V-Sync: On" : "V-Sync: Off";
        fullscreenText.Text = (DisplayServer.WindowGetMode().Equals(DisplayServer.WindowMode.ExclusiveFullscreen)) ? "Fullscreen: On" : "Fullscreen: Off";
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

    private void SaveData(){
        SaveManager.SettingsConfig.SetValue(SaveManager.VIDEO_SECTION,"Resolution",resolutionIndex);
        SaveManager.SettingsConfig.SetValue(SaveManager.VIDEO_SECTION,"Framerate Cap",fpsCap);
        SaveManager.SettingsConfig.SetValue(SaveManager.VIDEO_SECTION,"VSync",vSyncEnabled);
        SaveManager.SettingsConfig.SetValue(SaveManager.VIDEO_SECTION,"Fullscreen",(int)DisplayServer.WindowGetMode());
        SaveManager.SettingsConfig.Save(SaveManager.SETTINGS_PATH);
    }

    public static void LoadData(){
        SaveManager.SettingsConfig.Load(SaveManager.SETTINGS_PATH);
        //Resolution
        resolutionIndex = (byte)SaveManager.SettingsConfig.GetValue(SaveManager.VIDEO_SECTION,"Resolution", GetDefaultResolution());
        int oldResolution = Game.Resolution;
        Game.Resolution = RESOLUTIONS[resolutionIndex];

        //Framerate
        fpsCap = (int)SaveManager.SettingsConfig.GetValue(SaveManager.VIDEO_SECTION,"Framerate Cap", GetDefaultFPS());
        //Clamp loaded data just in case of file modification
        if (fpsCap < 60 && fpsCap != 0) fpsCap = 0;
        Engine.MaxFps = fpsCap;

        //VSync
        vSyncEnabled = (bool) SaveManager.SettingsConfig.GetValue(SaveManager.VIDEO_SECTION,"VSync", true);
        DisplayServer.WindowSetVsyncMode(vSyncEnabled ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled);

        //Screen Mode
        if((int)SaveManager.SettingsConfig.GetValue(SaveManager.VIDEO_SECTION,"Fullscreen", (int)DisplayServer.WindowMode.ExclusiveFullscreen) == (int)DisplayServer.WindowMode.ExclusiveFullscreen){
            DisplayServer.WindowSetMode(DisplayServer.WindowMode.ExclusiveFullscreen);
        }else if((int)SaveManager.SettingsConfig.GetValue(SaveManager.VIDEO_SECTION,"Fullscreen",(int)DisplayServer.WindowMode.ExclusiveFullscreen) == (int)DisplayServer.WindowMode.Windowed){
            if(oldResolution != Game.Resolution) DisplayServer.WindowSetMode(DisplayServer.WindowMode.ExclusiveFullscreen);
            DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
            Game.UpdateWindowSize();
        }
        Game.SetResolution();
    }

	private void SetToDefaultSettings(){
		resolutionIndex = (byte)GetDefaultResolution();
        Game.Resolution = RESOLUTIONS[resolutionIndex];
		fpsCap = GetDefaultFPS();
		vSyncEnabled = true;
		DisplayServer.WindowSetMode(DisplayServer.WindowMode.ExclusiveFullscreen);
		Game.SetResolution();
		UpdateTexts();
	}

    public static int GetDefaultResolution(){
        int resolution = DisplayServer.ScreenGetSize().Y;
        int index = RESOLUTIONS.Length-1;
        for(int i = 0; i < RESOLUTIONS.Length; i++){
            if(resolution <= RESOLUTIONS[i]){
                index = i;
                break;
            }
        }
        GD.Print("Monitor Resolution: " + resolution + " Setting target resolution to " + RESOLUTIONS[index]);
        return index;
    }

    public static int GetDefaultFPS(){
        float refreshRate = DisplayServer.ScreenGetRefreshRate();
        int targetFps = 0; //Default to Unlimited

        if(refreshRate >= 60f){
            targetFps = (int)Math.Round(refreshRate); // Round so 143.99 snaps to 144
            if(targetFps > 1000) targetFps = 1000;
        }else if(refreshRate > 0f){
            targetFps = 60;
        }

        GD.Print("Monitor Refresh Rate: " + (refreshRate > 0 ? refreshRate : "UNABLE TO DETECT ") + " Setting FPS Cap to " + (targetFps == 0 ? "Unlimited" : targetFps.ToString()));
        return targetFps;
    }
}