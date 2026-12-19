# Overview
Whole gameplay logic runs through match simulator which directs simulation via Simulators.  
The system is designed to run quickly and allow thousands of entities to calculate complex interactions.

## Architecture
First simulators calculate each entity intent and add its execution to simulation stack.  
After simulation is finished and results are gathered, they are applied to match state in following order:  
	Firstly solving data structure changes (troops spawned/destroyed) and then applying each entity state change.

## Match Simulator
Runs on fixed update for deterministic delta time and regular updates provided by engine.  
Calls each simulator to runs its simulation step.  
Prepares each simulation step and sends updates to MatchStateServerManager and broadcasts it via NetworkReplicator.  
[MatchSimulator.cs](MatchSimulator.cs)

Troop simulator sample:  
[TroopSimulator.cs](TroopSimulator.cs)

## Troop Simulator
Simulator responsible for all troops logic.  
It's split into intent-execution, so each troop updates its intent and only executes when requirements are met.  
Each executed action is added to simulation queue.  
[TroopSimulator.cs](TroopSimulator.cs)

Main loops iterates on optimized item pool with swap back, allowing continous iteration without item validation.  
[ItemPool.cs](CoreStructures/ItemPool.cs)

Action context calculation tries to minimize unnecessary or duplicate calculations.

Simulator also contains logic for modyfing paths for better movement:  
-Particle force avoidance  
-Clamping movement to navmesh  
-Adjusting path corners with gates  
-Lowering speed when squeezed by other units

Path is generated async in PathingManager:  
[PathingManager.cs](PathingManager.cs)

## Troop State Server
Contains every variable required to simulating troop logic (no visuals).  
Apart from data shared between server and client, it holds server specific data for simulation like ActionIntent and Path.  
[TroopStateServer.cs](TroopStateServer.cs)

PackedEntityId is usigng IdPacked:  
[IdPacked.cs](CoreStructures/IdPacked.cs)

## Pathing Manager
All navigation paths are generated in this manager.  
This system is designed to lower and spread out needed calculations over time.  
Due to simplicity of my game levels and many troops following same path, I've added path caching for reusing already calculated paths.  
-If stored path points to the same target and is close to requesting troop position reuse it.  
[PathingManager.cs](PathingManager.cs)

I've chose to implement my own async spreading due to built in async managing to use more resources than required by visuals.  
Also calculated paths are never sent set to troop data, only applied in next simulation step to avoid mid simulation data changes.  
[PathingManager.cs](PathingManager.cs#L205)

## Notes
Current simulation only allows troops basic movement with distance based attacks.  
However in future I plan to expand troops versatility with different attack patterns and player commands allowing steering units.

There is space for optimization, like implementing my own pathing instead of using built in detailed navmesh.