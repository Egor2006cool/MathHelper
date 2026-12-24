using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Hosting;
using LiteDB;
using Newtonsoft.Json;
using TutorAiSystem.Controllers;

namespace TutorAiSystem.Services
{
    public static class DatabaseService
    {
        private static readonly string _dbPath;
        private static readonly object _initLock = new object();
        private static bool _isMigrated = false;

        static DatabaseService()
        {
            string appData = HostingEnvironment.MapPath("~/App_Data");
            if (!Directory.Exists(appData))
            {
                Directory.CreateDirectory(appData);
            }
            _dbPath = Path.Combine(appData, "tutor.db");
            EnsureInitialized();
        }

        private static string ConnectionString => $"Filename={_dbPath}; Connection=Shared;";

        public static LiteDatabase GetDatabase()
        {
            EnsureInitialized();
            return new LiteDatabase(ConnectionString);
        }

        private static void EnsureInitialized()
        {
            if (_isMigrated) return;
            lock (_initLock)
            {
                if (_isMigrated) return;

                using (var db = new LiteDatabase(ConnectionString))
                {
                    var col = db.GetCollection<StudentProfileDto>("students");
                    col.EnsureIndex(x => x.Id, true);

                    // 1. Начальная миграция из students.json, если база пустая
                    if (col.Count() == 0)
                    {
                        string jsonPath = HostingEnvironment.MapPath("~/App_Data/students.json");
                        if (File.Exists(jsonPath))
                        {
                            try
                            {
                                string json = File.ReadAllText(jsonPath, Encoding.UTF8);
                                var oldStudents = JsonConvert.DeserializeObject<List<StudentProfileDto>>(json);
                                if (oldStudents != null && oldStudents.Any())
                                {
                                    foreach (var s in oldStudents)
                                    {
                                        StudentsController.RecalculateStudentMetrics(s);
                                    }
                                    col.InsertBulk(oldStudents);
                                }
                            }
                            catch (Exception ex)
                            {
                                System.Diagnostics.Debug.WriteLine("Ошибка начальной миграции в LiteDB: " + ex.Message);
                            }
                        }
                    }
                    else
                    {
                        // 2. Калибровка уже созданной базы tutor.db под единую математическую формулу
                        var existing = col.FindAll().ToList();
                        foreach (var s in existing)
                        {
                            StudentsController.RecalculateStudentMetrics(s);
                            col.Update(s);
                        }
                    }

                    // P1.11: Помечаем незавершенные задачи как прерванные рестартом IIS
                    var jobCol = db.GetCollection<DurableJobEntity>("generation_jobs");
                    var hangingJobs = jobCol.Find(j => !j.IsCompleted).ToList();
                    foreach (var hJob in hangingJobs)
                    {
                        hJob.IsCompleted = true;
                        hJob.HasError = true;
                        hJob.ErrorMessage = "Процесс генерации был прерван перезапуском рабочего процесса сервера.";
                        jobCol.Update(hJob);
                    }
                }

                _isMigrated = true;
            }
        }

        public static List<StudentProfileDto> GetAllStudents()
        {
            using (var db = GetDatabase())
            {
                var col = db.GetCollection<StudentProfileDto>("students");
                return col.FindAll().OrderBy(s => s.Id).ToList();
            }
        }

        public static StudentProfileDto GetStudentById(int id)
        {
            using (var db = GetDatabase())
            {
                var col = db.GetCollection<StudentProfileDto>("students");
                return col.FindById(id);
            }
        }

        public static void UpsertStudent(StudentProfileDto student)
        {
            using (var db = GetDatabase())
            {
                var col = db.GetCollection<StudentProfileDto>("students");
                col.Upsert(student);
            }
        }

        public static void SyncAllStudents(List<StudentProfileDto> incomingStudents)
        {
            using (var db = GetDatabase())
            {
                var col = db.GetCollection<StudentProfileDto>("students");
                var currentIds = new HashSet<int>(incomingStudents.Select(s => s.Id));

                // Удаляем учеников, которых удалили в UI
                col.DeleteMany(s => !currentIds.Contains(s.Id));

                // Обновляем / вставляем актуальных
                foreach (var s in incomingStudents)
                {
                    col.Upsert(s);
                }
            }
        }

        public static void DeleteStudent(int id)
        {
            using (var db = GetDatabase())
            {
                var col = db.GetCollection<StudentProfileDto>("students");
                col.Delete(id);

                var taskCol = db.GetCollection<GeneratedTaskDto>("generated_tasks");
                taskCol.DeleteMany(x => x.StudentId == id);
            }
        }

        public static void SaveGeneratedTasks(IEnumerable<GeneratedTaskDto> tasks)
        {
            if (tasks == null || !tasks.Any()) return;
            using (var db = GetDatabase())
            {
                var col = db.GetCollection<GeneratedTaskDto>("generated_tasks");
                col.EnsureIndex(x => x.Id, true);
                col.EnsureIndex(x => x.StudentId);
                col.Upsert(tasks);
            }
        }

        public static GeneratedTaskDto GetGeneratedTask(string taskId)
        {
            if (string.IsNullOrWhiteSpace(taskId)) return null;
            using (var db = GetDatabase())
            {
                var col = db.GetCollection<GeneratedTaskDto>("generated_tasks");
                return col.FindById(taskId);
            }
        }

        public static void UpsertJob(DurableJobEntity job)
        {
            if (job == null || string.IsNullOrWhiteSpace(job.Id)) return;
            using (var db = GetDatabase())
            {
                var col = db.GetCollection<DurableJobEntity>("generation_jobs");
                col.EnsureIndex(x => x.Id, true);
                col.Upsert(job);
            }
        }

        public static DurableJobEntity GetJob(string jobId)
        {
            if (string.IsNullOrWhiteSpace(jobId)) return null;
            using (var db = GetDatabase())
            {
                var col = db.GetCollection<DurableJobEntity>("generation_jobs");
                return col.FindById(jobId);
            }
        }

        public static void CleanupOldJobs(int hours = 2)
        {
            using (var db = GetDatabase())
            {
                var col = db.GetCollection<DurableJobEntity>("generation_jobs");
                var threshold = DateTime.UtcNow.AddHours(-hours);
                col.DeleteMany(x => x.CreatedAt < threshold);
            }
        }

        public static void ClearAllForRestore()
        {
            using (var db = GetDatabase())
            {
                db.DropCollection("students");
                db.DropCollection("generated_tasks");
                db.DropCollection("generation_jobs");
            }
        }
    }

    public class GeneratedTaskDto
    {
        public string Id { get; set; } // TaskId
        public int StudentId { get; set; }
        public string TopicId { get; set; }
        public string Difficulty { get; set; }
        public string Question { get; set; }
        public string Solution { get; set; }
        public string Answer { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string StructuredSolutionJson { get; set; }
    }

    public class DurableJobEntity
    {
        public string Id { get; set; } // JobId
        public int ProgressPercent { get; set; }
        public string StatusText { get; set; }
        public bool IsCompleted { get; set; }
        public bool HasError { get; set; }
        public string ErrorMessage { get; set; }
        public GenerateTasksResponseDto Result { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}