using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Web;
using Newtonsoft.Json;

namespace TutorAiSystem.Services
{
    public static class MathGenerationDiagnostics
    {
        private static readonly object Sync = new object();
        public static void Write(string jobId, string stage, string message)
        {
            try
            {
                string directory;
                try
                {
                    directory = HttpContext.Current != null
                        ? HttpContext.Current.Server.MapPath("~/App_Data")
                        : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "App_Data");
                }
                catch { directory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "App_Data"); }
                if (!Directory.Exists(directory)) Directory.CreateDirectory(directory);
                string path = Path.Combine(directory, "math-generation-diagnostics.jsonl");
                string line = JsonConvert.SerializeObject(new
                {
                    timestampUtc = DateTime.UtcNow.ToString("o"),
                    jobId = jobId ?? "",
                    stage = stage ?? "",
                    message = message ?? ""
                }) + Environment.NewLine;
                lock (Sync) File.AppendAllText(path, line, new UTF8Encoding(false));
            }
            catch (Exception ex) { Trace.TraceWarning("[MathGenerationDiagnostics] " + ex.Message); }
        }
    }
}