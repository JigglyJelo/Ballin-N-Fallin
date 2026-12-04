using Godot;

public partial class DynamicCamera : Camera2D{
	public Vector2 LevelBoundsCenter { get; private set; }
	public Vector2 AbsoluteMinZoomFloor { get; private set; } = Vector2.One;
	public bool HasValidBounds { get; private set; }
	private const float MOVE_SPEED = 3f;
	//Zoom speeds
	private const float ZOOM_OUT_SPEED = 3f;
	private const float ZOOM_IN_SPEED = 1.5f;   

	private const float MAX_ZOOM_LIMIT = 0.5f;
	
	private readonly Vector2 MARGIN = new Vector2(300, 300);

	//Makes the camera push further ahead of moving players
	private const float LOOK_AHEAD_FACTOR = 1f;
	private const float MAX_LOOK_AHEAD_DISTANCE = 600f;
	
	//How fast the camera reacts to sudden changes in direction (higher = snappier)
	private const float VELOCITY_SMOOTH_SPEED = 4f;

	//Keeps the zoom from violently snapping when velocity spikes
	private const float VELOCITY_ZOOM_INFLUENCE = 0.5f; 

	private Vector2 smoothedVelocity = Vector2.Zero; 

	private Vector2 targetPosition;
	private Vector2 targetZoom;
	private Level currentLevel;
	public static DynamicCamera CameraNode;

	public override void _Ready(){
		LimitLeft = -10000000;
		LimitTop = -10000000;
		LimitRight = 10000000;
		LimitBottom = 10000000;
		CameraNode = this;
	}

	public override void _Process(double delta){
		switch(Game.CurrentScene){
			case Game.SceneType.Game:
				CameraMovements((float)delta);
				break;
			case Game.SceneType.Menu:
				MenuScene.SetCamera();
				GlobalPosition = Vector2.Zero;
				break;
			default:
				GlobalPosition = Vector2.Zero;
				break;

		}
	}

	private void CameraMovements(float fDelta){
		if(Level.LevelNode == null) return;

		Node bounds = Level.LevelNode.GetNodeOrNull<Node>("CameraBoundary");
		bool hasBounds = false;
		
		Vector2 trueCenter = Vector2.Zero;
		Vector2 mapExtents = Vector2.Zero;
		
		if(bounds != null){
			if(bounds is CollisionShape2D colShape && colShape.Shape is RectangleShape2D rectShape){
				trueCenter = colShape.GlobalPosition;
				mapExtents = rectShape.Size / 2f;
				hasBounds = true;
			}else if(bounds is ReferenceRect refRect){
				mapExtents = refRect.Size / 2f;
				trueCenter = refRect.GlobalPosition + mapExtents;
				hasBounds = true;
			}
		}

		Vector2 viewportSize = GetViewportRect().Size;
		float absoluteMinZoomFloor = 0.1f; //Safe fallback

		if(hasBounds){
			Vector2 mapSize = mapExtents * 2f;
			float minAllowedZoomX = viewportSize.X / mapSize.X;
			float minAllowedZoomY = viewportSize.Y / mapSize.Y;
			absoluteMinZoomFloor = Mathf.Max(minAllowedZoomX, minAllowedZoomY);
			LevelBoundsCenter = trueCenter;
			AbsoluteMinZoomFloor = new Vector2(absoluteMinZoomFloor, absoluteMinZoomFloor);
			HasValidBounds = true;
		}else{
			HasValidBounds = false;
		}

		if(currentLevel != Level.LevelNode || !AccessibilityMenu.DynamicCameraEnabled){
			currentLevel = Level.LevelNode;
			
			if(hasBounds){
				if(bounds is CollisionShape2D initCol){
					GlobalPosition = initCol.GlobalPosition;
				}else if(bounds is ReferenceRect initRef){
					GlobalPosition = initRef.GlobalPosition + (initRef.Size / 2f);
				}
				
				//Start fully zoomed out so the camera zooms in on the players or stays if disabled
				Zoom = new Vector2(absoluteMinZoomFloor, absoluteMinZoomFloor);
			}else{
				//No boundary, rely on LevelZoom
				Zoom = Game.ContentScaleVector2 * Level.LevelNode.CameraZoom;
			}
			
			targetPosition = GlobalPosition;
			targetZoom = Zoom;
			smoothedVelocity = Vector2.Zero; 
			if(!AccessibilityMenu.DynamicCameraEnabled) return;
		}

		//Gather target data
		Vector2 minPos = new Vector2(float.MaxValue, float.MaxValue);
		Vector2 maxPos = new Vector2(float.MinValue, float.MinValue);
		Vector2 totalRawVelocity = Vector2.Zero;
		
		int activeTargets = 0;
		int velocityContributors = 0;

		//Process Players
		if(Game.Players != null){
			foreach(Player player in Game.Players){
				if(player == null || !IsInstanceValid(player)) continue; 
				if(Level.IsPositionOffscreenOrDead(player.Rb.GlobalPosition)) continue; 
				
				Vector2 pos = player.Rb.GlobalPosition;
				minPos.X = Mathf.Min(minPos.X, pos.X);
				minPos.Y = Mathf.Min(minPos.Y, pos.Y);
				maxPos.X = Mathf.Max(maxPos.X, pos.X);
				maxPos.Y = Mathf.Max(maxPos.Y, pos.Y);
				
				totalRawVelocity += player.Rb.LinearVelocity;
				activeTargets++;
				velocityContributors++;
			}
		}

		//Process Secondary Targets
		if(Mode.GetCameraTargets() != null){
			foreach(Node2D targetNode in Mode.GetCameraTargets()){
				if(targetNode == null || !IsInstanceValid(targetNode)) continue;
				if(Level.IsPositionOffscreenOrDead(targetNode.GlobalPosition)) continue;
				
				Vector2 pos = targetNode.GlobalPosition;
				minPos.X = Mathf.Min(minPos.X, pos.X);
				minPos.Y = Mathf.Min(minPos.Y, pos.Y);
				maxPos.X = Mathf.Max(maxPos.X, pos.X);
				maxPos.Y = Mathf.Max(maxPos.Y, pos.Y);
				
				activeTargets++;
				
				if(targetNode is RigidBody2D rb){
					totalRawVelocity += rb.LinearVelocity;
					velocityContributors++;
				}
			}
		}

		//Handle targets and zoom
		if(activeTargets == 0 || Mode.Finished){
			if(hasBounds){
				targetPosition = trueCenter;
				targetZoom = new Vector2(absoluteMinZoomFloor, absoluteMinZoomFloor);
			}else{
				targetZoom = Game.ContentScaleVector2 * Level.LevelNode.CameraZoom;
			}
			smoothedVelocity = Vector2.Zero;
		}else{
			//Calculate look ahead with velocity smoothing
			Vector2 rawAverageVelocity = velocityContributors > 0 ? (totalRawVelocity / velocityContributors) : Vector2.Zero;
			smoothedVelocity = smoothedVelocity.Lerp(rawAverageVelocity, VELOCITY_SMOOTH_SPEED * fDelta);
			Vector2 lookAheadOffset = smoothedVelocity * LOOK_AHEAD_FACTOR;

			if(lookAheadOffset.Length() > MAX_LOOK_AHEAD_DISTANCE){
				lookAheadOffset = lookAheadOffset.Normalized() * MAX_LOOK_AHEAD_DISTANCE;
			}

			targetPosition = ((minPos + maxPos) / 2f) + lookAheadOffset;

			if(hasBounds){
				//Padding scales gently so the camera doesn't violently zoom out when moving fast
				Vector2 lookAheadPadding = new Vector2(Mathf.Abs(lookAheadOffset.X), Mathf.Abs(lookAheadOffset.Y)) * VELOCITY_ZOOM_INFLUENCE;
				Vector2 requiredSize = maxPos - minPos + MARGIN + lookAheadPadding;

				//Calculate standard required zoom based on targets
				Vector2 baseScale = Game.ContentScaleVector2; 
				float screenSafeZone = 0.8f; 
				Vector2 usableWorldSize = (viewportSize / baseScale) * screenSafeZone;

				float zoomX = usableWorldSize.X / requiredSize.X;
				float zoomY = usableWorldSize.Y / requiredSize.Y;
				float calculatedZoom = Mathf.Min(zoomX, zoomY);
				
				//Dynamically raise the max zoom limit on smaller maps so it doesn't get stuck zooming out
				float dynamicMaxZoom = Mathf.Max(MAX_ZOOM_LIMIT, Level.LevelNode.CameraZoom * 1.25f);
				
				//Never zoom in further than the dynamic limit, but let it zoom out to the boundary
				float clampedZoom = Mathf.Min(calculatedZoom, dynamicMaxZoom);
				Vector2 desiredZoom = baseScale * clampedZoom;

				//Guarantee we never zoom out further than the absolute size of the room boundary
				targetZoom.X = Mathf.Max(desiredZoom.X, absoluteMinZoomFloor);
				targetZoom.Y = Mathf.Max(desiredZoom.Y, absoluteMinZoomFloor);
			}else{
				//NO BOUNDS FALLBACK: Use Level.LevelNode.CameraZoom
				targetZoom = Game.ContentScaleVector2 * Level.LevelNode.CameraZoom;
			}
		}

		//Limits (Only applies if a boundary limits the camera)
		if(hasBounds){
			Vector2 currentLensExtents = (viewportSize / targetZoom) / 2f;

			float minCamX = trueCenter.X - mapExtents.X + currentLensExtents.X;
			float maxCamX = trueCenter.X + mapExtents.X - currentLensExtents.X;
			float minCamY = trueCenter.Y - mapExtents.Y + currentLensExtents.Y;
			float maxCamY = trueCenter.Y + mapExtents.Y - currentLensExtents.Y;

			if(minCamX > maxCamX) targetPosition.X = trueCenter.X;
			else targetPosition.X = Mathf.Clamp(targetPosition.X, minCamX, maxCamX);

			if(minCamY > maxCamY) targetPosition.Y = trueCenter.Y;
			else targetPosition.Y = Mathf.Clamp(targetPosition.Y, minCamY, maxCamY);
		}

		//Apply zoom lerp
		GlobalPosition = GlobalPosition.Lerp(targetPosition, MOVE_SPEED * fDelta);
		float currentZoomSpeed = (targetZoom.X < Zoom.X) ? ZOOM_OUT_SPEED : ZOOM_IN_SPEED;
		Zoom = Zoom.Lerp(targetZoom, currentZoomSpeed * fDelta);
	}
}