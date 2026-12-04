namespace CleanDisplay
{
    public sealed class ModEntry : IMod
    {
        private ModLog log;
        private UnityEngine.GameObject host;

        public void Init(ModManifest manifest)
        {
            log = new ModLog(manifest);
        }

        public void OnEnable()
        {
            if (host != null) return;
            host = new UnityEngine.GameObject("CleanDisplay Planner");
            UnityEngine.Object.DontDestroyOnLoad(host);
#if CLEAN_DISPLAY_DEV_HOST
            host.AddComponent<DevReloadHost>().Initialize(log);
#else
            host.AddComponent<PlannerPanel>();
#endif
            log?.Log("CleanDisplay planner loaded.");
        }

        public void OnDisable()
        {
            if (host != null) {
                host.SetActive(false);
                UnityEngine.Object.Destroy(host);
                host = null;
            }
            log?.Log("CleanDisplay stopped.");
        }
    }
}
