using NETWORK.Runtime.Communication;
using SERVER.Runtime.Managers;

namespace SERVER.Runtime.Simulators
{
    public class MatchSimulator : CORE.Runtime.Singleton.UniqueManagerMonobehaviour<MatchSimulator>
    {
        bool SimulationActive;

        protected override System.Threading.Tasks.Task InitializeAsync(object config)
        {
            SimulationActive = false;
            return System.Threading.Tasks.Task.CompletedTask;
        }

        public static void StartSimulation()
        {
            //clear simulation events
            MatchStateServerManager.PrepareSimulationStep();
            
            Instance.SimulationActive = true;
        }
        public static void StopSimulation()
        {
            Instance.SimulationActive = false;
        }
        public static bool IsSimulationActive()
        {
            return Instance.SimulationActive;
        }

        void FixedUpdate()
        {
            if (!SimulationActive)
            {
                return;
            }

            //Increment match frame
            MatchStateServerManager.PrepareSimulationStep();

            //Create new envelope
            NetworkReplicator.CreateSnapshotEnvelope();

            //Resolve commands
            SimulationCommandResolver.Resolve(MatchStateServerManager.GetMatchStateRef());

            //Simulate
            TroopSimulator.Simulate(MatchStateServerManager.GetMatchStateRef(), UnityEngine.Time.fixedDeltaTime);
            BuildingSimulator.Simulate(MatchStateServerManager.GetMatchStateRef(), UnityEngine.Time.fixedDeltaTime);
            ProjectileSimulator.Simulate(MatchStateServerManager.GetMatchStateRef(), UnityEngine.Time.fixedDeltaTime);

            //apply simulation collisions and queue network events
            SimulationEventResolver.Resolve(MatchStateServerManager.GetMatchStateRef());

            //apply simulation changes
            SimulationEventResolver.ResolveStateChange(MatchStateServerManager.GetMatchStateRef());

            //apply entity state changes 
            NetworkReplicator.FillSnapshotEnvelope();

            //broadcast simulation state changes
            NetworkReplicator.BroadcastSnapshot();

            //clear simulation events and state changes
            MatchStateServerManager.ClearSimulationStep();
        }
    }
}