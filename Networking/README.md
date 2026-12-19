# Overview
Sample of network communication showing client request flow.  
The system is designed to split networking layer for client and server separately, to allow future transfer from host/client to dedicated servers.

## Architecture
Requests:  
	Client: Controller->NetworkRequester->NetworkManager  
	Server: NetworkManager->NetworkValidator->Simulation

Replication:  
	Server: Simulation->NetworkReplicator->NetworkManager  
	Client: NetworkManager->NetworkReceiver->Presentation

NetworkManager works inbetween for sending byte buffers via UnityRelay/UnityLobby.

## Network Request Envelope
I've decided to create main structure containing every possible player request and only pack relevant data.  
This removes ambiguity and casting, allowing for quicker calculations.  
[NetworkRequestEnvelope.cs](NetworkRequestEnvelope.cs)

## Network Requester
Main system living on client side for requesting actions to server.  
[NetworkRequester.cs](NetworkRequester.cs)

### Notes
Currently this pipeline works as intended, working on single device with multiple games running or even cross play pc-mobile.