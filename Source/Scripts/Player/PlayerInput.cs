using Godot;
using System;

public partial class PlayerInput{
	private Player player;
	private PlayerData.PlayerInputDevice InputDevice; // Player's Controller #0-7, 8 mouse, -1 None (Online player)
	private int InputId;
	private float strongVibration, weakVibration;
	private float vibrationTimer;

	public PlayerInput(Player player){
		this.player = player;
		InputDevice = player.PlayerData.InputDevice;
		InputId = (int)InputDevice;
	}

	public void DoPlayerInputs(float delta){
		if(InputDevice > PlayerData.PlayerInputDevice.None && InputDevice < PlayerData.PlayerInputDevice.Mouse){
			ControllerControls(delta);
		}else if(InputDevice == PlayerData.PlayerInputDevice.Mouse){
			MouseControls(delta);
		}
	}
	
	private void ControllerControls(float delta){
		player.RawInputVector = Input.GetVector("Aim Left" + InputId,"Aim Right" + InputId,"Aim Up" + InputId,"Aim Down" + InputId);
		player.InputVector = player.RawInputVector.Normalized();
		
		if(Input.IsActionPressed($"{Controls.LAUNCH_ACTION}{InputId}") && player.LaunchPower < PlayerPhysics.MAX_LAUNCH_POWER && player.CanLaunch){
			player.LaunchPower += delta * ((PlayerPhysics.MAX_LAUNCH_POWER/PlayerPhysics.MAX_LAUNCH_TIME) * player.GetChargeSpeedMultiplier());
		}
		if(Input.IsActionJustReleased($"{Controls.LAUNCH_ACTION}{InputId}")) player.Launch();
		if(Input.IsActionJustPressed($"{Controls.SLAM_ACTION}{InputId}")) player.Slam();
		if(Input.IsActionJustPressed($"{Controls.INFO_ACTION}{InputId}")) player.Visuals.Rpc(nameof(player.Visuals.ShowPlayerText));
		if(Input.IsActionJustPressed($"{Controls.ITEM_ACTION}{InputId}")) player.Inventory.ItemButtonPressed();
		if(Input.IsActionJustPressed($"{Controls.START_ACTION}{InputId}")){
			PauseMenu.Pauser = player.Id;
			Mode.ModeNode.AddChild(GD.Load<PackedScene>("res://Source/Scenes/Menus/PauseMenu.tscn").Instantiate());
		}

		if(vibrationTimer > 0) vibrationTimer -= delta;
		else if(vibrationTimer < 0){
			vibrationTimer = 0;
			strongVibration = 0;
			ApplyVibration();
		}
	}
	private void MouseControls(float delta){
		if(Input.GetLastMouseVelocity() != Vector2.Zero || true){
			switch(Game.MouseMode){
				case Game.MouseModeEnum.Cursor:
					player.RawInputVector = player.Rb.GlobalPosition.DirectionTo(player.GetGlobalMousePosition()); //Cursor based aim
					break;
				case Game.MouseModeEnum.Direction:
					MouseAiming(); //Direction based aim
					break;
			}
			player.InputVector = player.RawInputVector;
		}
		
		if(Input.IsActionPressed(Controls.MK_LAUNCH_ACTION) && player.LaunchPower < PlayerPhysics.MAX_LAUNCH_POWER && player.CanLaunch){
			player.LaunchPower += delta * ((PlayerPhysics.MAX_LAUNCH_POWER/PlayerPhysics.MAX_LAUNCH_TIME) * player.GetChargeSpeedMultiplier());
		}
		if(Input.IsActionJustReleased(Controls.MK_LAUNCH_ACTION)) player.Launch();
		if(Input.IsActionJustPressed(Controls.MK_SLAM_ACTION)) player.Slam();
		if(Input.IsActionPressed(Controls.MK_INFO_ACTION)) player.Visuals.Rpc(nameof(player.Visuals.ShowPlayerText));
		if(player.Inventory.Item != null && Input.IsActionJustReleased(Controls.MK_ITEM_ACTION) && !player.Visuals.ItemRouletteAnimation.Visible) player.Inventory.ItemButtonPressed();
		if(Input.IsActionPressed(Controls.MK_PAUSE_ACTION)){
			PauseMenu.Pauser = player.Id;
			Mode.ModeNode.AddChild(GD.Load<PackedScene>("res://Source/Scenes/Menus/PauseMenu.tscn").Instantiate());
		}

		void MouseAiming(){
			// Get the size of the viewport
			Vector2 viewportSize = player.GetViewportRect().Size;
			Vector2 viewportCenter = viewportSize / 2;
			// Get the mouse position relative to the viewport
			Vector2 mousePosition = player.GetViewport().GetMousePosition();
			// Define the radii of the inner and outer circles
			float outerCircleRadius = viewportCenter.Y * 0.3125f; // Adjust as needed
			float innerCircleRadius = outerCircleRadius / 10f;  // Adjust as needed
			// Calculate the vector from the center of the viewport to the mouse position
			Vector2 offset = mousePosition - viewportCenter;
			// Calculate the distance from the center
			float distanceSquared = offset.LengthSquared();//offset.Length();
			// Check if the cursor is outside the outer circle
			if(distanceSquared > outerCircleRadius*outerCircleRadius){
				// Calculate the angle from the center to the mouse position
				float angle = MathF.Atan2(offset.Y, offset.X);
				// Calculate the new position on the outer circle's edge
				float newX = MathF.Cos(angle) * outerCircleRadius;
				float newY = MathF.Sin(angle) * outerCircleRadius;
				// Update the cursor position to the edge of the outer circle
				mousePosition = viewportCenter + new Vector2(newX, newY);
				// Set the cursor position
				player.GetViewport().WarpMouse(mousePosition);
			}else if(distanceSquared < innerCircleRadius*innerCircleRadius){
				// Calculate the angle from the center to the mouse position
				float angle = MathF.Atan2(offset.Y, offset.X);
				// Calculate the new position on the inner circle's edge
				float newX = MathF.Cos(angle) * innerCircleRadius;
				float newY = MathF.Sin(angle) * innerCircleRadius;
				// Update the cursor position to the edge of the inner circle
				mousePosition = viewportCenter - new Vector2(newX, newY);
				// Set the cursor position
				player.GetViewport().WarpMouse(mousePosition);
			}
			// Normalize the raw input vector
			player.RawInputVector = (player.GetGlobalMousePosition() - player.GlobalPosition).Normalized();
		}
	}

	//Does Vibration only if enabled and not already vibrating from charge as it would get overwritten
	public void ApplyVibration(){
		if(!Mode.Finished && player.PlayerData.VibrationEnabled && !Game.UsingMouse() && player.OwnsPlayer()){
			if(weakVibration == 0 && strongVibration == 0) Input.StopJoyVibration((int)player.PlayerData.InputDevice);
			else Input.StartJoyVibration((int)player.PlayerData.InputDevice, weakVibration, strongVibration);
		}
	}

	public void TriggerStrongVibration(float strength, float duration){
    	strongVibration = strength;
    	vibrationTimer = duration;
    	ApplyVibration();
	}

	public void SetWeakVibration(float strength){
    	weakVibration = strength;
    	ApplyVibration();
	}
}