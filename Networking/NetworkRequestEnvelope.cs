namespace NETWORK.Data.NetworkRequests
{
    public enum ClientMessageType : byte
    {
        None,
        ClientReady,
    }
    public enum PlayerMessageType : byte
    {
        None,
        SpawnBuilding,
        DestroyBuilding,

        SpawnAbility,

        QueueAction,
        CancelAction,

        //Temporary
        SpawnTroop,
    }
    public sealed class RequestMessage
    {
        public ClientMessageType ClientType { private set; get; }
        public ClientReadyMessage ClientReady { private set; get; }

        public PlayerMessageType PlayerType { private set; get; }
        public SpawnTroopRequest SpawnTroop { private set; get; }

        public SpawnBuildingRequest SpawnBuilding { private set; get; }
        public DestroyBuildingRequest DestroyBuilding { private set; get; }

        public SpawnAbilityRequest SpawnAbility { private set; get; }

        public QueueActionRequest QueueAction { private set; get; }
        public CancelActionRequest CancelAction { private set; get; }

        public void Clear()
        {
            ClientType = ClientMessageType.None;
            PlayerType = PlayerMessageType.None;
        }
        public bool IsEmpty => 
            ClientType == ClientMessageType.None &&
            PlayerType == PlayerMessageType.None;

        public void Read(Runtime.Serialization.NetworkReader reader)
        {
            ClientType = (ClientMessageType)reader.ReadByte();
            switch (ClientType)
            {
                case ClientMessageType.ClientReady:
                    ClientReady = ClientReadyMessage.Read(reader);
                    break;
            }

            PlayerType = (PlayerMessageType)reader.ReadByte();
            switch (PlayerType)
            {
                case PlayerMessageType.SpawnTroop:
                    SpawnTroop = SpawnTroopRequest.Read(reader);
                    break;
                case PlayerMessageType.SpawnBuilding:
                    SpawnBuilding = SpawnBuildingRequest.Read(reader);
                    break;
                case PlayerMessageType.DestroyBuilding:
                    DestroyBuilding = DestroyBuildingRequest.Read(reader);
                    break;
                case PlayerMessageType.SpawnAbility:
                    SpawnAbility = SpawnAbilityRequest.Read(reader);
                    break;
                case PlayerMessageType.QueueAction:
                    QueueAction = QueueActionRequest.Read(reader);
                    break;
                case PlayerMessageType.CancelAction:
                    CancelAction = CancelActionRequest.Read(reader);
                    break;
            }
        }
        public void Write(Runtime.Serialization.NetworkWriter writer)
        {
            writer.WriteByte((byte)ClientType);
            switch (ClientType)
            {
                case ClientMessageType.ClientReady:
                    ClientReady.Write(writer);
                    break;
            }

            writer.WriteByte((byte)PlayerType);
            switch (PlayerType)
            {
                case PlayerMessageType.SpawnTroop:
                    SpawnTroop.Write(writer);
                    break;
                case PlayerMessageType.QueueAction:
                    QueueAction.Write(writer);
                    break;
                case PlayerMessageType.SpawnBuilding:
                    SpawnBuilding.Write(writer);
                    break;
            }
        }

        public void SetClientReady(ClientReadyMessage clientReady)
        {
            ClientReady = clientReady;
            ClientType = ClientMessageType.ClientReady;
        }
        
        //Temporary, change to spawnAbility
        public void SetSpawnTroop(SpawnTroopRequest spawnTroop)
        {
            SpawnTroop = spawnTroop;
            PlayerType = PlayerMessageType.SpawnTroop;
        }

        public void SetSpawnBuilding(SpawnBuildingRequest spawnBuilding)
        {
            SpawnBuilding = spawnBuilding;
            PlayerType = PlayerMessageType.SpawnBuilding;
        }
        public void SetDestroyBuilding(DestroyBuildingRequest destroyBuilding)
        {
            DestroyBuilding = destroyBuilding;
            PlayerType = PlayerMessageType.DestroyBuilding;
        }

        public void SetSpawnAbility(SpawnAbilityRequest spawnAbility)
        {
            SpawnAbility = spawnAbility;
            PlayerType = PlayerMessageType.SpawnAbility;
        }

        public void SetQueueAction(QueueActionRequest queueAction)
        {
            QueueAction = queueAction;
            PlayerType = PlayerMessageType.QueueAction;
        }
        public void SetCancelAction(CancelActionRequest cancelAction)
        {
            CancelAction = cancelAction;
            PlayerType = PlayerMessageType.CancelAction;
        }
    }

    public enum NetworkRequestEnvelopeType
    {
        None = 0,
        Reader = 1,
        Message = 2,
    }
    public struct NetworkRequestContext
    {
        public CORE.Runtime.Player.PlayerId SenderId { private set; get; }
        public long ClientTimestamp { private set; get; }
        public int ClientTick { private set; get; }

        public NetworkRequestContext(CORE.Runtime.Player.PlayerId senderId, long clientTimestamp, int clientTick)
        {
            SenderId = senderId;
            ClientTimestamp = clientTimestamp;
            ClientTick = clientTick;
        }
        public void Read(Runtime.Serialization.NetworkReader reader)
        {
            SenderId = reader.ReadPlayerId();
            ClientTimestamp = reader.ReadLong();
            ClientTick = reader.ReadInt();
        }
        public void Write(Runtime.Serialization.NetworkWriter writer)
        {
            writer.WritePlayerId(SenderId);
            writer.WriteLong(ClientTimestamp);
            writer.WriteInt(ClientTick);
        }
    }

    public sealed class NetworkRequestEnvelope
    {
        public readonly NetworkRequestEnvelopeType UseType;
        public NetworkRequestEnvelopeType ReadType;
        public NetworkRequestContext Context;

        public RequestMessage Message;

        public NetworkRequestEnvelope(NetworkRequestEnvelopeType useType)
        {
            UseType = useType;

            switch (UseType)
            {
                case NetworkRequestEnvelopeType.Reader:
                    Message = new RequestMessage();
                    break;
                case NetworkRequestEnvelopeType.Message:
                    Message = new RequestMessage();
                    break;

                default:
                    throw new System.ArgumentException("Error wrong network envelope type");
            }
        }
        public void Clear(NetworkRequestContext context)
        {
            Context = context;
            
            switch (UseType)
            {
                case NetworkRequestEnvelopeType.Reader:
                    Message.Clear();
                    break;
                case NetworkRequestEnvelopeType.Message:
                    Message.Clear();
                    break;

                default:
                    throw new System.ArgumentException("Error wrong network envelope type");
            }
        }
        public bool IsEmpty()
        {
            switch (UseType)
            {
                case NetworkRequestEnvelopeType.Reader:
                    return Message.IsEmpty;
                case NetworkRequestEnvelopeType.Message:
                    return Message.IsEmpty;

                default:
                    throw new System.ArgumentException("Error wrong network envelope type");
            }
        }

        #region Serialization
        public void Read(Runtime.Serialization.NetworkReader reader)
        {
            Context.Read(reader);
            Clear(Context);

            ReadType = (NetworkRequestEnvelopeType)reader.ReadByte();

            switch (ReadType)
            {
                case NetworkRequestEnvelopeType.Message:
                    Message.Read(reader);
                    break;

                default:
                    throw new System.ArgumentException("Error wrong network envelope type");
            }
        }
        public void Write(Runtime.Serialization.NetworkWriter writer)
        {
            Context.Write(writer);

            writer.WriteByte((byte)UseType);

            switch (UseType)
            {
                case NetworkRequestEnvelopeType.Reader:
                    Message.Write(writer);
                    break;
                case NetworkRequestEnvelopeType.Message:
                    Message.Write(writer);
                    break;

                default:
                    throw new System.ArgumentException("Error wrong network envelope type");
            }
        }
        #endregion
    }
}


