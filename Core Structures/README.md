# Overview
Core structures which other systems use.

## Item Pool
Uses O(1) swap-back removal to maintain continuous active elements, enabling cache-friendly sequential iteration.  
This is basis for all my entity storage as I needed a fast iterating and spawning/despawning of thousands of units every frame.  
[ItemPool.cs](ItemPool.cs)

### Usage
I've used this version for core simulation:  
[TroopSimulator.cs](Simulation/TroopSimulator.cs)

There is also a stable index version for networking preventing index missmatching ("NetIndex"):  
[NetworkRequester.cs](Networking/NetworkRequester.cs#L101-L137)

## Id Packed
Entity identification packed into one uint32, decreasing memory cost.  
Depending on use case it provided info for spawning new units, (typeIndex, typeEnum,ownerPlayer).  
[IdPacked.cs](IdPacked.cs)

### Usage
I've used this for identifying entities:  
[TroopStateServer.cs](Simulation/TroopStateServer.cs#L24)

## Unique Manager
Along with UniqueMonoBehaviourManager it's base singleton class for all of my managers implementing required by me async creation, initialization and clearing.  
Depending on use, managers can intialize synchronously or as monobehaviour enabling access to world data.  
Every manager is controlled by main GameManager, providing deterministic execution order.  
Allows passing custom configuration in creation.  
[UniqueManager.cs](UniqueManager.cs)

### Usage
I've used this as a base for my PathingManager, allowing me direct injection when level loads:  
[PathingManager.cs](Simulation/PathingManager.cs)  
And for match simulator to access Fixed Update:  
[MatchSimulator.cs](Simulation/MatchSimulator.cs)

### Notes
One limitation of unstable item pools is for examplpe modyfing their state via client requests required additional mapping.  
