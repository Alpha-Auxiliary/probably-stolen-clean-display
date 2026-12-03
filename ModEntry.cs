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
            host.AddComponent<PlannerPanel>();
            log?.Log("CleanDisplay planner loaded.");
        }

        public void OnDisable()
        {
            if (host != null) {
                host.GetComponent<PlannerPanel>().Detach();
                host.SetActive(false);
                UnityEngine.Object.Destroy(host);
                host = null;
            }
            log?.Log("CleanDisplay stopped.");
        }
    }
}
