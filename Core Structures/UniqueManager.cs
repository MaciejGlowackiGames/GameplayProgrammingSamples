namespace CORE.Runtime.Singleton
{
    public abstract class UniqueManager<T> where T : UniqueManager<T>, new ()
    {
        protected static T Instance { get; private set; }

        // Prevent external instantiation except by Create()
        protected UniqueManager() { }

        internal static async System.Threading.Tasks.Task<T> CreateManager()
            => await CreateManager(null);
        internal static async System.Threading.Tasks.Task<T> CreateManager(object config)
        {
            await ClearManager();
            Instance = new T();

            await Instance.InitializeAsync(config);
            
            return Instance;
        }
        internal static async System.Threading.Tasks.Task ClearManager()
        {
            if (IsValid())
            {
                await Instance.ClearAsync();
                Instance = null;
            }
        }
        internal static bool IsValid()
        {
            return Instance != null;
        }

        protected virtual System.Threading.Tasks.Task InitializeAsync(object config)
        {
            return System.Threading.Tasks.Task.CompletedTask;
        }
        protected virtual System.Threading.Tasks.Task ClearAsync()
        {
            return System.Threading.Tasks.Task.CompletedTask;
        }
    }
}
