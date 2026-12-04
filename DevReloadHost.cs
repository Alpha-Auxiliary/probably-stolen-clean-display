using System;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace CleanDisplay
{
    public sealed class DevReloadHost : MonoBehaviour
    {
        ModLog log;
        GameObject activePlanner;
        string payloadDirectory;
        string attemptedRevision;
        float nextPoll;

        public void Initialize(ModLog modLog)
        {
            log = modLog;
            var config = Path.Combine(Path.GetDirectoryName(Application.dataPath), "CleanDisplayDev.txt");
            try
            {
                if (File.Exists(config)) payloadDirectory = File.ReadAllText(config).Trim();
            }
            catch (IOException ex)
            {
                log.Log("CleanDisplay development configuration could not be read: " + ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                log.Log("CleanDisplay development configuration could not be read: " + ex.Message);
            }
            ReplacePlanner(typeof(PlannerPanel));
        }

        void Update()
        {
            if (string.IsNullOrEmpty(payloadDirectory) || Time.unscaledTime < nextPoll) return;
            nextPoll = Time.unscaledTime + 1;

            string revision;
            try
            {
                var marker = Path.Combine(payloadDirectory, "current.txt");
                using var stream = new FileStream(marker, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
                using var reader = new StreamReader(stream);
                revision = reader.ReadToEnd().Trim();
            }
            catch (IOException) { return; }
            catch (UnauthorizedAccessException) { return; }

            if (revision == attemptedRevision || !Guid.TryParseExact(revision, "N", out _)) return;
            attemptedRevision = revision;
            try
            {
                var path = Path.Combine(payloadDirectory, "CleanDisplayHot_" + revision + ".dll");
                var assembly = Assembly.Load(File.ReadAllBytes(path));
                var planner = assembly.GetType(typeof(PlannerPanel).FullName, throwOnError: true);
                if (planner.Assembly != assembly || !typeof(MonoBehaviour).IsAssignableFrom(planner) || planner.IsAbstract)
                    throw new InvalidOperationException("The update does not contain a usable PlannerPanel.");

                ReplacePlanner(planner);
                log.Log("CleanDisplay reloaded: " + revision);
            }
            catch (Exception ex)
            {
                log.Log("CleanDisplay reload failed for " + revision + ": " + ex);
            }
        }

        void ReplacePlanner(Type planner)
        {
            var replacement = new GameObject("CleanDisplay Planner Revision");
            replacement.SetActive(false);
            replacement.transform.SetParent(transform, false);
            try
            {
                if (replacement.AddComponent(planner) == null)
                    throw new InvalidOperationException("Unity could not create the new planner.");
            }
            catch
            {
                Destroy(replacement);
                throw;
            }

            if (activePlanner != null)
            {
                activePlanner.SetActive(false);
                Destroy(activePlanner);
            }
            activePlanner = replacement;
            activePlanner.SetActive(true);
        }
    }
}
