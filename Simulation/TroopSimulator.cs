using CORE.Runtime.Settings;
using ACTION.Runtime.Core;
using SERVER.Runtime.Core;
using SERVER.Runtime.Managers;
using UnityEngine;
using UnityEngine.AI;
using SERVER.Data.MatchStates;
using SERVER.Data.EntityStates;
using CORE.Runtime.Data;

namespace SERVER.Runtime.Simulators
{
    static class TroopSimulator
    {
        public static void Simulate(in MatchStateServer matchState, float dt)
        {
            for (int i = 0; i < matchState.Troops.Count; i++)
            {
                ref TroopStateServer troop = ref matchState.Troops.Ref(i);
                troop.ActionIntent.TimeLeft -= dt;

                TroopActionContext context = new TroopActionContext();
                CreateActionContext(matchState, troop, ref context, dt);

                if (ValidateIntent(matchState, troop, context))
                {
                    ExecuteIntent(matchState, ref troop, context, i, dt);
                    continue;
                }

                if (!SelectNewIntent(matchState, ref troop, ref context, i, dt))
                {
                    continue;
                }

                ExecuteIntent(matchState, ref troop, context, i, dt);
            }
        }
        static void CreateActionContext(in MatchStateServer matchState, in TroopStateServer troop, ref TroopActionContext context, float dt)
        {
            context.TimerExpired = troop.ActionIntent.TimeLeft <= 0f;
            context.MoveStep = matchState.GetEntityStat(troop, StatType.MoveSpeed) * dt;

            if (matchState.GetNearbyEntityCount(troop.PackedEntityId, 0) > 10)
            {
                context.MoveStep *= .25f;
            }

            if (!matchState.IsEntityIdValid(troop.ActionIntent.TargetPackedEntityId))
            {
                return;
            }

            context.TargetIsValid = true;
            context.TargetPosition = matchState.GetEntityPositionBounds(troop.ActionIntent.TargetPackedEntityId, troop.Position);
            context.DistanceSqrToTarget = (context.TargetPosition - troop.Position).sqrMagnitude;

            float thresholdSqr = matchState.GetEntityStat(troop, StatType.AttackRange);
            thresholdSqr *= thresholdSqr;

            thresholdSqr += GameDataManager.GetTroopRadius(troop.TypeId);//owner size
            context.TargetInRange = context.DistanceSqrToTarget <= thresholdSqr;

            //Repathing
            if (!troop.PathRequested)
            {
                if (!troop.PathValid)
                {
                    context.NeedsRepath = true;
                }
                else
                {
                    //I need some way to repath if new target happens to be on top of this unit, so units dont follow blindly enemies when new are closer!
                    //like some timer or fatigue of trying to reach the same unit?
                    //in clash there isnt such thing but on bigger scale it shows up.

                    //THIS might be too heavy for every tick every unit check :/ only periodically
                    //Might be also usefull to check if enemy is moving on unit path as it just means to simplify current path!

                    thresholdSqr = Mathf.Pow(Mathf.Lerp(1f, 5f, context.DistanceSqrToTarget / (40f * 40f)), 2f);
                    float difSqr = (troop.Path[troop.Path.Length - 1] - context.TargetPosition).sqrMagnitude;
                    context.NeedsRepath = difSqr > thresholdSqr; //target moved too much
                }
            }
        }
        static bool ValidateIntent(in MatchStateServer matchState, in TroopStateServer troop, in TroopActionContext context)
        {
            switch (troop.ActionIntent.Type)
            {
                case TroopActionType.Move:
                    if (context.TimerExpired)
                    {
                        return false;
                    }
                    if (!context.TargetIsValid)
                    {
                        return false;
                    }
                    if (context.TargetInRange)
                    {
                        return false;
                    }
                    if (context.NeedsRepath)
                    {
                        return false;
                    }
                    return troop.PathValid;
                case TroopActionType.Attack:
                    if (!context.TargetIsValid)
                    {
                        return false;
                    }
                    if (!context.TargetInRange)
                    {
                        return false;
                    }

                    return true;
                case TroopActionType.None:
                    return false;
            }
            return false;
        }
        static void ExecuteIntent(in MatchStateServer matchState, ref TroopStateServer troop, in TroopActionContext context, in int poolIndex, float dt)
        {
            switch (troop.ActionIntent.Type)
            {
                case TroopActionType.Move:
                    if (!troop.PathValid)
                    {
                        return;
                    }

                    //REDUCE MOVEMENT STEP IF LOT OF NEIGHBOURHS
                    Vector2 nextPos = troop.Position;
                    float distMoved = 0f;
                    Vector2 curCorner = context.TargetPosition;
                    do
                    {
                        curCorner = troop.PathOnLastSegment() ?
                            context.TargetPosition ://Directly to target
                            troop.GetCurrentPathPoint();//Use corner gate


                        if (troop.PathIndex < troop.Path.Length - 1)
                        {
                            //skip corner if already behind it or closer to next
                            Vector2 toCurCor = curCorner - troop.Position;
                            Vector2 toNextCor = troop.GetNextPathPoint() - troop.Position;

                            if (toNextCor.sqrMagnitude <= toCurCor.sqrMagnitude ||
                                Vector2.Dot(toCurCor, toNextCor) < 0f)
                            {
                                if (!troop.IncrementPath())
                                    break;
                            }
                        }

                        float distToCorner = Vector2.Distance(troop.Position, curCorner);

                        if (distToCorner > context.MoveStep)
                        {
                            nextPos += (curCorner - nextPos).normalized * (context.MoveStep - distMoved);
                            break;
                        }

                        nextPos += (curCorner - nextPos).normalized * distToCorner;
                        distMoved += distToCorner;

                        if (!troop.IncrementPath())
                            break;
                    }
                    while (distMoved <= context.MoveStep);

                    Vector2 avoidMove = CalculateAvoidanceMove(matchState, troop, nextPos, dt);
                    nextPos += avoidMove;
                    nextPos = ClampMovementToNavMesh(troop.Position, nextPos);

                    Vector2 targetDirection = curCorner - nextPos;
                    float rotation = (Mathf.Atan2(targetDirection.x, targetDirection.y) * Mathf.Rad2Deg + 360f) % 360f;
                    SimulationEvent evt = new SimulationEvent(SimulationEventType.MoveTroop, troop.PackedEntityId, nextPos, rotation);
                    
                    matchState.AddSimulationEvent(evt);
                    break;
                case TroopActionType.Attack:
                    if (context.TimerExpired)
                    {
                        //troop performing attack
                        SimulationEvent ev = new SimulationEvent(SimulationEventType.EntityAttacked, troop.PackedEntityId, context.TargetPosition, 0);

                        matchState.AddSimulationEvent(ev);

                        //target being attacked
                        ev = new SimulationEvent(SimulationEventType.EntityDamaged, troop.ActionIntent.TargetPackedEntityId, troop.Position, matchState.GetEntityStat(troop, StatType.AttackDamage));

                        matchState.AddSimulationEvent(ev);

                        troop.ActionIntent = default;
                    }

                    Vector2 avoidPos = troop.Position + CalculateAvoidanceMove(matchState, troop, troop.Position, dt);
                    avoidPos = ClampMovementToNavMesh(troop.Position, avoidPos);

                    targetDirection = context.TargetPosition - avoidPos;
                    rotation = (Mathf.Atan2(targetDirection.x, targetDirection.y) * Mathf.Rad2Deg + 360f) % 360f;
                    evt = new SimulationEvent(SimulationEventType.MoveTroop, troop.PackedEntityId, avoidPos, rotation);

                    matchState.AddSimulationEvent(evt);
                    break;
            }
        }
        static bool SelectNewIntent(in MatchStateServer matchState, ref TroopStateServer troop, ref TroopActionContext context, in int poolIndex, float dt)
        {
            //after move/cooldown/attack always check previous target if its still alive and continue attacking
            if (context.TargetIsValid && context.TargetInRange)
            {
                troop.ActionIntent.Type = TroopActionType.Attack;
                troop.ActionIntent.TimeLeft = matchState.GetEntityStat(troop, StatType.AttackSpeed);
                return true;
            }
            else if (troop.ActionIntent.Type == TroopActionType.Move && context.NeedsRepath)//timer for full new target select
            {
                troop.SetRequestedPath();
                troop.ActionIntent.TimeLeft = PhysicsSettings.PATHING_REPATHTIMER;
                int packedPoolIndex = IdPacked.Pack(poolIndex, troop.Type, troop.Player);
                PathingManager.RequestPath(packedPoolIndex, troop.Position, context.TargetPosition, MatchStateServerManager.EntityPathReady);
                return true;
            }

            int closestTroop = matchState.GetClosestEntity(troop.PackedEntityId, EntityType.Troop);
            troop.ActionIntent.TargetPackedEntityId = matchState.GetClosestEntity(troop.PackedEntityId, EntityType.Building);//Buildings always are present

            if (matchState.IsEntityIdValid(closestTroop))
            {
                //hack for testing
                if (matchState.IsEntityIdValid(troop.ActionIntent.TargetPackedEntityId))
                {
                    float troopDistsq = (troop.Position - matchState.GetEntityPosition(closestTroop)).sqrMagnitude;
                    float buildingDistsq = (troop.Position - matchState.GetEntityPosition(troop.ActionIntent.TargetPackedEntityId)).sqrMagnitude;

                    if (troopDistsq < buildingDistsq)
                    {
                        troop.ActionIntent.TargetPackedEntityId = closestTroop;
                    }
                }
                else
                {
                    troop.ActionIntent.TargetPackedEntityId = closestTroop;
                }

            }

            CreateActionContext(matchState, troop, ref context, dt);

            if (!context.TargetIsValid)
            {
                troop.ActionIntent = default;
                return false;
            }

            if (context.TargetInRange)
            {
                troop.ActionIntent.Type = TroopActionType.Attack;
                troop.ActionIntent.TimeLeft = matchState.GetEntityStat(troop, StatType.AttackSpeed);
                context.TimerExpired = false;
            }
            else
            {
                troop.ActionIntent.Type = TroopActionType.Move;
                troop.ActionIntent.TimeLeft = PhysicsSettings.PATHING_REPATHTIMER;
                troop.SetRequestedPath();
                int packedPoolIndex = IdPacked.Pack(poolIndex, troop.Type, troop.Player);
                PathingManager.RequestPath(packedPoolIndex, troop.Position, context.TargetPosition, MatchStateServerManager.EntityPathReady);
            }
            return true;
        }
        
        static Vector2 CalculateAvoidanceMove(in MatchStateServer matchState, in TroopStateServer troop, in Vector2 nextPos, float dt)
        {
            float troopRadius = GameDataManager.GetTroopRadius(troop.TypeId);

            Vector2 pushedPos = nextPos;
            int[] neighbours = matchState.GetNearbyEntities(troop.PackedEntityId);
            for (int n = 0; n < neighbours.Length; n++)
            {
                Vector2 neighbourPos = matchState.GetEntityPosition(neighbours[n]);
                float otherRadius = GameDataManager.GetTroopRadius(matchState.GetEntityTypeId(neighbours[n]));

                float combinedMin = troopRadius + otherRadius - PhysicsSettings.PATHING_AVOIDANCEOVERLAP;
                float combinedMax = troopRadius + otherRadius + PhysicsSettings.PATHING_AVOIDANCEDISTANCE;

                Vector2 offset = nextPos - neighbourPos;
                float dist = offset.magnitude;
                // If within soft avoidance range, apply scaled push
                if (dist < combinedMax)
                {
                    dist = Mathf.Max(combinedMin, dist);//clamp to not shoot out
                    float t = 1f - (dist - combinedMin) / (combinedMax - combinedMin);
                    Vector2 push = offset.normalized * t * (combinedMax - dist);

                    if (troop.Player != IdPacked.GetPlayer(neighbours[n]))
                        push *= .25f;//half influence from enemies

                    pushedPos += push * dt;
                }
            }
            Vector2 clampedPos = pushedPos;
            for (int n = 0; n < neighbours.Length; n++)
            {
                Vector2 neighbourPos = matchState.GetEntityPosition(neighbours[n]);
                float otherRadius = GameDataManager.GetTroopRadius(matchState.GetEntityTypeId(neighbours[n]));

                float combinedMin = troopRadius + otherRadius - PhysicsSettings.PATHING_AVOIDANCEOVERLAP;

                Vector2 offset = pushedPos - neighbourPos;
                float dist = offset.magnitude;
                if (dist >= combinedMin)
                    continue;

                clampedPos += offset.normalized * (combinedMin - dist);// * .95f
            }

            Vector2 pushedMove = (clampedPos - nextPos);

            return pushedMove * .95f;//skin offset
        }
        static Vector2 ClampMovementToNavMesh(Vector2 curPos, Vector2 newPos)
        {
            if (NavMesh.Raycast(
                new Vector3(curPos.x, 0f, curPos.y),
                new Vector3(newPos.x, 0f, newPos.y),
                out NavMeshHit hit, PhysicsSettings.NAVAREA_NONWALKABLE))
            {
                //hit.position/normal is 3d so Z is my y component

                Vector2 move = new Vector2(hit.position.x - curPos.x, hit.position.z - curPos.y);
                Vector2 moveLeft = new Vector2(newPos.x - hit.position.x, newPos.y - hit.position.z);

                // If trying to move at the corner to the next point thats exactly parralel to normal try to go side ways fully

                //Project remaining move
                Vector2 normal = new Vector2(hit.normal.x, hit.normal.z).normalized;
                if (normal.sqrMagnitude < .00001f)
                {
                    Vector3 right = (new Vector3(newPos.x, 0f, newPos.y) - new Vector3(curPos.x, 0f, curPos.y)).normalized;
                    right = Vector3.Cross(right, Vector3.up).normalized * 0.01f;

                    if (NavMesh.Raycast(
                        hit.position + right,
                        hit.position - right,
                        out NavMeshHit temphit, PhysicsSettings.NAVAREA_NONWALKABLE))
                    {
                        normal = new Vector2(temphit.normal.x, temphit.normal.z).normalized;
                    }
                    else
                    {
                        return newPos;
                    }
                }
                Vector2 tangent = new Vector2(normal.y, -normal.x);

                if (false && Vector2.Dot(moveLeft.normalized, normal) < .8f)
                {
                    //this compresses units on nav area edges when packed against enemy

                    //slide full force sideways
                    moveLeft = Mathf.Sign(Vector2.Dot(moveLeft, tangent)) * tangent.normalized * moveLeft.magnitude * .15f;
                }
                else
                {
                    //project slide
                    moveLeft = Vector2.Dot(moveLeft, tangent) * tangent.normalized;
                }

                newPos = curPos + move;

                //additional sliding check
                if (NavMesh.Raycast(
                    new Vector3(newPos.x, 0f, newPos.y),
                    new Vector3(newPos.x + moveLeft.x, 0f, newPos.y + moveLeft.y),
                    out hit, PhysicsSettings.NAVAREA_NONWALKABLE))
                {
                    return new Vector2(hit.position.x, hit.position.z);
                }
                else
                {
                    return newPos + moveLeft;
                }
            }
            return newPos;
        }
    }
}