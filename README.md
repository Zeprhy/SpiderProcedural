# LearnProceduralAnimation - Spider System Documentation

## Project Overview
**LearnProceduralAnimation** is a Unity project focused on learning procedural animation techniques. This repository features a sophisticated spider locomotion system that enables walking on flat ground and climbing walls.

## Spider Locomotion System

The spider system consists of several interconnected components that work together to create realistic eight-legged movement:

### Core Components

#### 1. `SpiderLeg.cs`
The fundamental building block for each spider leg.

**Key Features:**
- Foot positioning with `footHome` reference
- Step execution with horizontal distance sensing
- Raycasting for surface detection and automatic rotation to terrain
- Gizmo visualization (green when stepping, red when idle)

**Parameters:**
- `footHome` (Transform): Reference point for the foot's home position
- `WalkableLayer` (LayerMask): Which layers count as walkable
- `stepDistance` (float): 0.8f - How far the foot must extend before stepping
- `stepHeight` (float): 0.35f - Vertical lift during step
- `stepSpeed` (float): 9f - Speed of the stepping movement
- `stepOvershoot` (float): 0.4f - How far beyond the target the foot goes

**Properties:**
- `IsStepping` (bool): Read-only, true when leg is currently moving

**Methods:**
- `GetHorizontalDistance()`: Returns distance from foot to home position
- `ExecuteStep(Vector3 moveDirection)`: Initiates a step in the given direction
- `OnDrawGizmos()`: Visual debugging line

#### 2. `SpiderGaitManager.cs`
Manages the stepping pattern for a basic 4-leg configuration.

**Movement Pattern:**
- Two alternating groups (Group A: FL+BR, Group B: FR+BL)
- Alternating step groups to maintain stability
- Step distance sensitivity control

**Note:** This script appears to be in commented-out format (lines 1-5 are comments)

#### 3. `SpiderGaitManager8.cs`
Advanced gait manager for 8-legged spiders with two groups of 4 legs.

**Key Features:**
- Two leg groups (Group A: 4 legs, Group B: 4 legs)
- Step distance validation (`stepDistance` = 0.75f)
- Integration with `SpiderHybridController`
- Prevents stepping while in airborne state
- Group stepping triggers with synchronization

**Groups:**
- **Group A**: `SpiderLeg[] groupA` (L_First, R_Second, L_Third, R_Fourth)
- **Group B**: `SpiderLeg[] groupB` (R_First, L_Second, R_Third, L_Fourth)

**Methods:**
- `ShouldGroupStep(SpiderLeg[] group)`: Checks if any leg in group needs to step
- `TriggerGroupStep(SpiderLeg[] group, Vector3 moveDir)`: Executes step for all legs in group
- `Update()`: Main gait cycle logic

#### 4. `SpiderHybridController.cs`
Complete movement controller with 3 state modes.

**Movement States:**
- `GroundWalk`: Standard ground movement with camera-relative controls
- `WallClimb`: Vertical surface climbing
- `Airborne`: Jumping and falling physics

**Key Features:**
- CharacterController integration
- Camera-relative movement directions
- Ground-to-wall transition detection (Raycast forward from character)
- Wall climbing with horizontal and vertical input
- Jumping from ground and walls
- Automatic state transitions based on surface detection

**Parameters:**
- `moveSpeed` (float): 4f - General movement speed
- `groundTurnSpeed` (float): 10f - Turning speed on ground
- `wallTurnSpeed` (float): 120f - Turning speed on walls
- `tiltSmoothSpeed` (float): 8f - Rotation smoothing
- `jumpForce` (float): 9f - Jump impulse
- `gravity` (float): -20f - Gravity strength
- `hoverHeight` (float): 0.28f - Height above surfaces

**State Management:**
- `CurrentState` (MovementState): Read-only current movement state
- Transitions: Ground ↔ Wall (via forward raycast), Wall ↔ Airborne (Space key), Airborne ↔ Ground (raycast down)

#### 5. `SpiderWallCrawler.cs`
Simplified wall crawling controller (legacy/simplified version).

**Features:**
- Ground/wall detection via raycasting
- Hover height maintenance against surfaces
- Jump feature with gravity
- Corner detection for angle changes
- Surface-following rotation

### Installation & Setup

1. **Add to GameObject:**
   - Create a new GameObject or use an existing spider prefab
   - Add `SpiderHybridController` component (recommended for full features)
   - Add `SpiderLeg` components for each of the 8 legs (typically 8 instances)
   - Add `SpiderGaitManager8` component to coordinate the gait

2. **Required Setup:**
   - Assign all 8 `SpiderLeg` references to the `SpiderGaitManager8`
   - Set `groundLayer` and `wallLayer` LayerMasks appropriately
   - Assign `cameraTransform` (or use Main Camera automatically)
   - Configure step distances and speeds to preference

3. **Leg Hierarchy:**
   Typically arranged as:
   - Front-Left (FL)
   - Front-Right (FR)
   - Back-Left (BL)
   - Back-Right (BR)
   - Plus 4 additional legs for 8-legged configuration

### Usage

**Basic Ground Movement:**
- The spider automatically walks on flat surfaces
- Camera-relative controls (WASD moves relative to camera)
- Automatic rotation to match terrain normal

**Wall Climbing:**
- Move forward toward a wall
- Automatically transitions to `WallClimb` state when hitting a wall
- Use Space to jump off wall
- Arrow keys/HWDS for movement on wall surface

**Jumping:**
- Ground: Space bar triggers jump
- Wall: Space bar while climbing jumps off wall
- Airborne physics with gravity simulation

### Troubleshooting

**Common Issues:**

1. **Spider won't move:**
   - Check that all 8 `SpiderLeg` references are assigned
   - Verify `WalkableLayer` includes correct layers
   - Ensure `SpiderGaitManager8` has groups populated

2. **Won't transition to wall climbing:**
   - Check `wallLayer` LayerMask
   - Ensure raycast from forward position detects wall
   - Verify character isn't already airborne

3. **Legs moving out of sync:**
   - This is normal for procedural animation
   - The gait managers alternate groups to maintain rhythm
   - Adjust `stepDistance` if steps look too short/long

4. **Rotation issues:**
   - Ensure `footHome` references are properly set for each leg
   - Check `WalkableLayer` for surface detection
   - Verify `stepOvershoot` value

### Customization

- **Step Parameters:** Adjust `stepDistance`, `stepHeight`, `stepSpeed` in inspector
- **Movement Speed:** Modify `moveSpeed` in `SpiderHybridController`
- **Turning:** Adjust `groundTurnSpeed` (ground) or `wallTurnSpeed` (walls)
- **Jump Height:** Modify `jumpForce` in respective controllers
- **Hover Height:** Change `hoverHeight` for closer/farther surface positioning

### Related Files

- `ProceduralAbdormenSpring.cs` - Additional procedural animation component
- SimpleNaturePack assets - Additional environment assets used in project

### Notes

This spider system demonstrates advanced procedural animation techniques including:
- Inverse kinematics-style foot placement
- State machine transitions between movement types
- Surface-adaptive rotation
- Coordinated multi-legged locomotion

The system is designed to be flexible and can be extended for:
- Different spider species with varying leg counts
- Different terrain types
- Animation blending with traditional keyframe animation
- Networked multiplayer spider control