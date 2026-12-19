using CORE.Runtime.Data;
using CORE.Runtime.Logger;
using CORE.Runtime.Player;
using GRID.Runtime.Managers;
using NETWORK.Data.NetworkRequests;
using NETWORK.Runtime.Managers;

//client side
namespace NETWORK.Runtime.Communication
{
    public static class NetworkRequester
    {
        static NetworkRequestEnvelope MessageEnv = new(NetworkRequestEnvelopeType.Message);
        static Serialization.NetworkWriter Writer = new();

        static bool MirrorPosition => !NetworkManager.Host;

        static NetworkRequestContext CreateContext(PlayerId playerID)
        {
            return new NetworkRequestContext
            (
                playerID,
                System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                UnityEngine.Time.frameCount
            );
        }
        static bool Validate()
        {
            //Validate if values are correctly formated and exists
            if (string.IsNullOrWhiteSpace(MessageEnv.Context.SenderId.Id))
            {
                throw new System.ArgumentException("Invalid SenderId", nameof(MessageEnv.Context.SenderId.Id));
            }

            if (MessageEnv.IsEmpty())
            {
                return false;
            }

            return true;
        }
        
        static void PrepareMessage(PlayerId playerID)
        {
            MessageEnv.Clear(CreateContext(playerID));
        }
        static void SendMessage()
        {
            if (!Validate())
            {
                GameLogger.Log("Invalid envelope", GameLogType.Relay, GameLogLevel.Error);
                return;
            }

            Writer.Clear();
            MessageEnv.Write(Writer);

            GameLogger.LogFile($"Client sends {MessageEnv.Message.ClientType} {MessageEnv.Message.PlayerType}", GameLogType.Relay);
            NetworkManager.SendDataToServer(Writer.ToArray());
        }

        public static void RequestAction_MatchClientReady(PlayerId playerID)
        {
            PrepareMessage(playerID);

            MessageEnv.Message.SetClientReady(new());

            SendMessage();
        }

        //Temporary, change to spawnAbility
        public static void RequestAction_SpawnTroop(PlayerId playerId, int troopTypeId, UnityEngine.Vector2 position)
        {
            PrepareMessage(playerId);

            if (MirrorPosition)
            {
                position = GridManager.GridConfig.MirrorGridPos(position);
            }
            MessageEnv.Message.SetSpawnTroop(new(troopTypeId, position));

            SendMessage();
        }

        public static void RequestAction_SpawnBuilding(PlayerId playerId, int buildingTypeId, UnityEngine.Vector2Int coord)
        {
            PrepareMessage(playerId);

            if (MirrorPosition)
            {
                UnityEngine.Vector2Int buildingSize = GameDataManager.GetBuildingCellSize(buildingTypeId);
                buildingSize.x -= 1;
                buildingSize.y -= 1;

                coord = GridManager.GridConfig.MirrorGridCoord(coord) - buildingSize;
            }
            MessageEnv.Message.SetSpawnBuilding(new(buildingTypeId, coord));

            SendMessage();
        }
        public static void RequestAction_DestroyBuilding(PlayerId playerId, int buildingNetIndex)
        {
            PrepareMessage(playerId);

            MessageEnv.Message.SetDestroyBuilding(new(buildingNetIndex));

            SendMessage();
        }
        
        public static void RequestAction_SpawnAbility(PlayerId playerId, int abilityTypeId, UnityEngine.Vector2 position)
        {
            PrepareMessage(playerId);
            
            if (MirrorPosition)
            {
                position = GridManager.GridConfig.MirrorGridPos(position);
            }
            MessageEnv.Message.SetSpawnAbility(new(abilityTypeId, position));

            SendMessage();
        }

        public static void RequestAction_QueueAction(PlayerId playerId, int buildingNetIndex, int actionTypeId)
        {
            PrepareMessage(playerId);

            MessageEnv.Message.SetQueueAction(new(buildingNetIndex, actionTypeId));
            
            SendMessage();
        }
        public static void RequestAction_CancelAction(PlayerId playerId, int buildingNetIndex, int queueIndex, int actionTypeId)
        {
            PrepareMessage(playerId);

            MessageEnv.Message.SetCancelAction(new(buildingNetIndex, queueIndex, actionTypeId));

            SendMessage();
        }
    }
}
