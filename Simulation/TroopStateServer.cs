using CORE.Runtime.Player;
using CORE.Runtime.Settings;
using ACTION.Runtime.Core;

namespace SERVER.Data.EntityStates
{
    //exclusive to server simulation
    public struct TroopActionContext
    {
        public float MoveStep;
        public bool TimerExpired;

        public bool NeedsRepath;

        public bool TargetIsValid;
        public UnityEngine.Vector2 TargetPosition;
        public float DistanceSqrToTarget;
        public bool TargetInRange;
    }

    public struct TroopStateServer
    {
        //const
        public readonly int PackedEntityId;
        public readonly int TypeId;
        public readonly int NetIndex;

        public readonly int MaxHealth;

        //mutable
        public TroopActionIntent ActionIntent;
        public UnityEngine.Vector2 Position;
        public int Health;

        public UnityEngine.Vector2[] Path { private set; get; }
        public UnityEngine.Vector2 PathCornerGate { private set; get; }
        public bool PathValid { private set; get; }
        public bool PathRequested { private set; get; }
        public int PathIndex { private set; get; }

        public TroopStateServer(int packedEntityId, int typeId, int netInd, UnityEngine.Vector2 position, int health)
        {
            //const
            PackedEntityId = packedEntityId;
            TypeId = typeId;
            NetIndex = netInd;

            MaxHealth = health;

            //mutable
            ActionIntent = default;
            Position = position;
            Health = health;

            Path = default;
            PathCornerGate = default;
            PathValid = false;
            PathRequested = false;
            PathIndex = -1;
        }

        public readonly int EntityId => IdPacked.GetIndex(PackedEntityId);
        public readonly EntityType Type => EntityType.Troop;
        public readonly PlayerIndex Player => IdPacked.GetPlayer(PackedEntityId);
        public readonly int PackedTypeId => IdPacked.Pack(TypeId, Type, Player);

        public readonly float HealthPercent => System.Math.Clamp((float)Health / MaxHealth, 0f, 1f);

        public override string ToString() => "troop #" + EntityId;

        #region Path
        public void SetRequestedPath()
        {
            PathRequested = true;
        }
        public void SetPath(UnityEngine.Vector2[] path)
        {
            PathRequested = false;
            if (path != null && path.Length > 1)
            {
                PathValid = true;
                Path = path;
                PathIndex = 0;
                IncrementPath();//skip corner 0 as its unit starting position. Its needed for path comparison
            }
            else
            {
                InvalidatePath();
            }
        }
        public UnityEngine.Vector2 GetCurrentPathPoint()
        {
            if (PathIndex > 0)
            {
                if (PathIndex < Path.Length - 2)
                {
                    // Return closest point on segment [corner, gateEnd]
                    UnityEngine.Vector2 seg = PathCornerGate - Path[PathIndex];
                    float t = UnityEngine.Vector2.Dot(Position - Path[PathIndex], seg) / seg.sqrMagnitude;
                    t = UnityEngine.Mathf.Clamp01(t);
                    return Path[PathIndex] + t * seg;
                }
                else
                {
                    return Path[PathIndex];
                }
            }
            return UnityEngine.Vector2.zero;
        }
        public UnityEngine.Vector2 GetNextPathPoint()
        {
            if (PathIndex < Path.Length - 1)
            {
                return Path[PathIndex + 1];
            }
            return UnityEngine.Vector2.zero;
        }
        public UnityEngine.Vector2 GetPrevPathPoint()
        {
            if (PathIndex > 0)
            {
                return Path[PathIndex - 1];
            }
            return UnityEngine.Vector2.zero;
        }
        public bool IncrementPath()
        {
            PathIndex++;
            if (PathIndex > 0 && PathIndex < Path.Length - 2)
            {
                CalculateCornerGate();
                return true;
            }
            else if (PathIndex < Path.Length)
            {
                return true;
            }
            InvalidatePath();
            return false;
        }
        void InvalidatePath()
        {
            PathValid = false;
            PathRequested = false;
            PathIndex = -1;
        }
        void CalculateCornerGate()
        {
            // Calculate corner gate
            // Bisector
            UnityEngine.Vector2 toCur = (Path[PathIndex] - Path[PathIndex - 1]).normalized;
            UnityEngine.Vector2 toNext = (Path[PathIndex + 1] - Path[PathIndex]).normalized;

            // Right
            UnityEngine.Vector2 right = new UnityEngine.Vector2(toCur.y, -toCur.x).normalized;
            if (right.x * toNext.x + right.y * toNext.y > 0f)
            {
                right *= -1f;//rotate outwards
            }

            PathCornerGate = Path[PathIndex] + right * PhysicsSettings.PATHING_CORNERGATEWIDTH;
        }
        public bool PathOnLastSegment()
        {
            return PathIndex == Path.Length - 1;
        }
        #endregion

        #region Equals
        public bool Equals(TroopStateServer other) => PackedEntityId == other.PackedEntityId;
        public bool Equals(int other) => PackedEntityId == other;
        public override bool Equals(object obj) => obj is TroopStateServer other && Equals(other);
        public override int GetHashCode() => PackedEntityId.GetHashCode();

        public static bool operator ==(TroopStateServer a, TroopStateServer b) => a.PackedEntityId == b.PackedEntityId;
        public static bool operator !=(TroopStateServer a, TroopStateServer b) => a.PackedEntityId != b.PackedEntityId;

        public static bool operator ==(TroopStateServer a, int b) => a.PackedEntityId == b;
        public static bool operator !=(TroopStateServer a, int b) => a.PackedEntityId != b;
        #endregion
    }
}