using CORE.Runtime.Resources;
using CORE.Runtime.Settings;
using GRID.Data;
using GRID.Runtime.Managers;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace SERVER.Runtime.Managers
{
    public struct PathCached
    {
        public Vector2 start;
        public Vector2 end;
        public Vector2[] corners;

        public PathCached(Vector2[] c)
        {
            if (c.Length > 0)
            {
                corners = c;
                start = c[0];
                end = c[c.Length - 1];
            }
            else
            {
                corners = null;
                start = Vector2.zero;
                end = Vector2.zero;
            }
        }

        public bool IsValid()
        {
            return corners != null && corners.Length > 0;
        }
        public bool Similar(Vector2 s, Vector2 e, out Vector2[] cornersShort)
        {
            cornersShort = null;
            if (!IsValid() || corners.Length < 2)
                return false;

            float threshSq = PhysicsSettings.PATHING_REQUESTMATCHTHRESHOLD
                                   * PhysicsSettings.PATHING_REQUESTMATCHTHRESHOLD;

            int sIndex = -1;
            int eIndex = -1;

            for (int i = 0; i < corners.Length - 1; i++)
            {
                Vector2 a = corners[i];
                Vector2 b = corners[i + 1];
                Vector2 ab = b - a;
                float abSqr = ab.sqrMagnitude;

                // --- Start point projection ---
                Vector2 ap = s - a;
                float t = Vector2.Dot(ap, ab) / abSqr;
                t = Mathf.Clamp01(t);
                Vector2 closest = a + t * ab;
                if ((closest - s).sqrMagnitude <= threshSq)
                    sIndex = i; // segment index where start projects

                // --- End point projection ---
                ap = e - a;
                t = Vector2.Dot(ap, ab) / abSqr;
                t = Mathf.Clamp01(t);
                closest = a + t * ab;
                if ((closest - e).sqrMagnitude <= threshSq)
                    eIndex = i;
            }

            if (sIndex == -1 || eIndex == -1)
                return false;

            if (sIndex == eIndex)
            {
                //return just segment between because its on valid path anyways
                cornersShort = new Vector2[]
                {
                    s, e
                };
                return true;
            }

            bool forward = sIndex < eIndex;
            if (forward)
            {
                int len = (eIndex - sIndex) + 2;// s + e
                cornersShort = new Vector2[len];
                //cornersShort[0] = s;

                for (int i = 0; i < len - 1; i++)
                {
                    cornersShort[i] = corners[i + sIndex];
                }
                cornersShort[len - 1] = e;
            }
            else
            {
                int len = (sIndex - eIndex) + 2;// s + e
                cornersShort = new Vector2[len];
                //cornersShort[0] = s;
                //skipping 0 corner results in first corner right vec fucked up
                for (int i = 0; i < len - 1; i++)
                {
                    cornersShort[i] = corners[sIndex - i + 1];
                }
                cornersShort[len - 1] = e;
            }
            return true;
        }
    }
    public class PathRequest
    {
        public int entityId;
        public Vector2 start;
        public Vector2 end;
        public System.Action<int, Vector2[]> callback;

        public PathRequest(int id, Vector2 s, Vector2 e, System.Action<int, Vector2[]> cb)
        {
            entityId = id;
            start = s;
            end = e;
            callback = cb;
        }
    }

    public class PathingManager : CORE.Runtime.Singleton.UniqueManagerMonobehaviour<PathingManager>
    {
        readonly bool bAsynchronous = true;

        NavMeshAgent Agent;

        ushort pathCacheOldestInd = 0;
        PathCached[] pathCache;

        bool AgentInitialized = false;
        bool isProcessing = false;
        Queue<PathRequest> requestQueue = new Queue<PathRequest>();

        protected override System.Threading.Tasks.Task InitializeAsync(object config)
        {
            pathCache = new PathCached[PhysicsSettings.PATHING_MAXCACHEDPATHS];
            return System.Threading.Tasks.Task.CompletedTask;
        }
        //bind this to level loaded
        public static void InitializeAgent()
        {
            GridData gridData = GameResourcesManager.GetMap(MatchSessionManager.GetSelectedMapInd());
            GameObject agentGO = new GameObject("Pathing Agent");
            //need to move him to valid positiong
            agentGO.transform.position = new Vector3(gridData.GetTotalWidth() * .5f, 0f, gridData.GetTotalHeight()) * .5f;

            //Follow up when gameManager reports scene is loaded
            Instance.Agent = agentGO.AddComponent<NavMeshAgent>();
            Instance.Agent.transform.SetParent(Instance.transform);

            Instance.Agent.agentTypeID = PhysicsSettings.NAVAGENT_HUMANOID;//which navmesh surface to use
            Instance.Agent.updatePosition = false;
            Instance.Agent.updateRotation = false;

            Instance.AgentInitialized = true;
        }

        public static void RequestPath(int entityId, Vector2 start, Vector2 end, System.Action<int, Vector2[]> callback)
        {
            Instance.RequestPathInternal(entityId, start, end, callback);
        }
        void RequestPathInternal(int entityId, Vector2 start, Vector2 end, System.Action<int, Vector2[]> callback)
        {
            if (!AgentInitialized)
            {
                return;
            }

            // 1. Try cache
            for (int i = 0; i < pathCache.Length; i++)
            {
                if (pathCache[i].Similar(start, end, out Vector2[] corners))
                {
                    callback(entityId, corners);
                    return;
                }
            }

            if (bAsynchronous)
            {
                // 2. Queue new path
                requestQueue.Enqueue(new PathRequest(entityId, start, end, callback));

                if (!isProcessing)
                {
                    StartCoroutine(ProcessQueue());
                    return;
                }
            }
            else
            {
                CalculatePath(entityId, start, end, callback);
            }
        }

        IEnumerator<WaitForEndOfFrame> ProcessQueue()
        {
            isProcessing = true;

            var stopwatch = new System.Diagnostics.Stopwatch();
            while (requestQueue.Count > 0)
            {
                stopwatch.Reset();
                stopwatch.Start();
                while (requestQueue.Count > 0)
                {
                    // Break out if we exceed our frame budget
                    if (stopwatch.ElapsedMilliseconds >= PhysicsSettings.PATHING_MAXQUERYDURATION)
                        break;
                    
                    CalculatePath(requestQueue.Dequeue());
                }

                yield return new WaitForEndOfFrame();
            }
            isProcessing = false;
        }
        void CalculatePath(PathRequest req)
        {
            CalculatePath(req.entityId, req.start, req.end, req.callback);
        }
        void CalculatePath(int entityId, Vector2 start, Vector2 end, System.Action<int, Vector2[]> callback)
        {
            start = GridManager.GridConfig.ClampToGrid(start);
            end = GridManager.GridConfig.ClampToGrid(end);

            Vector3 start3 = new Vector3(start.x, 0f, start.y);
            Vector3 end3 = new Vector3(end.x, 0f, end.y);

            // Teleport agent to start
            Agent.Warp(start3);

            NavMeshPath navPath = new NavMeshPath();
            Agent.CalculatePath(end3, navPath);

            //can fail if path is invalid
            if (navPath.corners.Length < 2)
            {
                Vector2[] cor = new Vector2[] { start, end };
                callback(entityId, cor);
                return;
            }

            Vector2[] corners = new Vector2[navPath.corners.Length];
            for (int i = 0; i < corners.Length; i++)
            {
                corners[i] = new Vector2(navPath.corners[i].x, navPath.corners[i].z);
            }

            pathCacheOldestInd = (ushort)((pathCacheOldestInd + 1) % pathCache.Length);
            pathCache[pathCacheOldestInd] = new PathCached(corners);

            callback(entityId, corners);
        }
    }
}