# Overview
Goal of achiving thousands of troop running on mobile devices required optimized rendering and simplified visuals.  
Units are displayed as simple quads with basic silhouette and are animated via movement and color changes.  
This is based on the fact that troops on normal mobile screen take roughly 10-15px at the scale where I could display thousands of them.

## Architecture
Presentation Manager receives updates and sends all entity state updates to EntityRenderer.  
There it is packed into EntityRenderData and applied to dataBuffer.  
Shader runs through this buffer and displays every unit.

## Entity Renderer
To enable such high amount of data passing between CPU and GPU I've decided to implement compute buffers.  
They are split into config and data buffers, each responsible for initial and dynamic data respectively.  

It also updates with each simulation tick animations as they are only local.  
[EntityRenderer.cs](EntityRenderer.cs)

## Entity Render Data
Render data is optimized to lower memory cost.  
Position precision was lowered to 2 bytes for each axis due to lower phone screen area and static small map.  
Every parameter is lowered to 1 byte, which later is remapped as it still gives 256 different states.  
Colour is stored as 1 byte due to game using palette for entities and terrain, and only lookup index is required.  
Texture Index is stored as ushort, however it's not neccessary as visual fidelity blocks me from having more than 16 distinct silhouette.   
[EntityRenderData.cs](EntityRenderData.cs)

## Render Data Packer
Helper system for packing data directly into specific integer.  
[RenderDataPacker.cs](RenderDataPacker.cs)

## Entity Instance Shader
Shader for displaying entities using provided data buffer.  
It iterates through buffer to display every entity, even if its disabled. There is a limit to visiblity and at some point units aren't displayed.

This shader was designed with ease of use in mind, rather than great optimization, as there is a lot of calculations happening.  
Each sprite is derived from texture atlas and has colour from EntityPalette.  
Move and hit animations are simple vertex offsets in vert shader.  
For simplicity I've used conversion to hsv for clear greyscale modification.  
[EntityInstanceShader.cs](EntityInstanceShader.cs)

## Icon_Atlas
All 16 silhouettes currently in game, due to low fidelity I had to use very simple shapes and their variations.  
They only describe type of troop and its tier.  
All state data is shown via colour and movement.  
![Icon_Atlas.png](Icon_Atlas.png)

## Notes
Shader could use more optimization and simplification of some parts, as they are unnecessarly heavy.  
Overall this system is complete and achives goals of displaying thousands of troops on mid mobile phone.