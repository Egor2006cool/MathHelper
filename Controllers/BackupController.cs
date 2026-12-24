using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Http;
using TutorAiSystem.Services;

namespace TutorAiSystem.Controllers
{
    public class DatabaseBackupDto
    {
        public string Version { get; set; } = "1.0";
        public DateTime ExportedAt { get; set; } = DateTime.UtcNow;
        public List<StudentProfileDto> Students { get; set; } = new List<StudentProfileDto>();
        public List<GeneratedTaskDto> GeneratedTasks { get; set; } = new List<GeneratedTaskDto>();
    }

    [TutorAuthorize]
    [RoutePrefix("api/backup")]
    public class BackupController : ApiController
    {
        // GET: api/backup/export
        [HttpGet]
        [Route("export")]
        public IHttpActionResult ExportDatabase()
        {
            try
            {
                var students = DatabaseService.GetAllStudents();
                var tasks = new List<GeneratedTaskDto>();

                using (var db = DatabaseService.GetDatabase())
                {
                    var col = db.GetCollection<GeneratedTaskDto>("generated_tasks");
                    tasks = col.FindAll().ToList();
                }

                var backup = new DatabaseBackupDto
                {
                    Version = "1.0",
                    ExportedAt = DateTime.UtcNow,
                    Students = students,
                    GeneratedTasks = tasks
                };

                return Ok(backup);
            }
            catch (Exception ex)
            {
                return InternalServerError(new Exception("Ошибка создания резервной копии: " + ex.Message));
            }
        }

        // POST: api/backup/import
        [HttpPost]
        [Route("import")]
        public IHttpActionResult ImportDatabase([FromBody] DatabaseBackupDto backup)
        {
            if (backup == null || backup.Students == null || !backup.Students.Any())
            {
                return BadRequest("Некорректный или пустой файл резервной копии.");
            }

            try
            {
                // P1.17: Атомарная полная очистка всех таблиц перед импортом
                DatabaseService.ClearAllForRestore();

                using (var db = DatabaseService.GetDatabase())
                {
                    // 1. Восстанавливаем учеников с калибровкой метрик
                    var studentCol = db.GetCollection<StudentProfileDto>("students");
                    foreach (var student in backup.Students)
                    {
                        StudentsController.UpdateStudentReadinessMetrics(student);
                    }
                    studentCol.InsertBulk(backup.Students);

                    // 2. Восстанавливаем сгенерированные задачи
                    if (backup.GeneratedTasks != null && backup.GeneratedTasks.Any())
                    {
                        var taskCol = db.GetCollection<GeneratedTaskDto>("generated_tasks");
                        taskCol.EnsureIndex(x => x.Id, true);
                        taskCol.InsertBulk(backup.GeneratedTasks);
                    }
                }

                return Ok(new
                {
                    Success = true,
                    Message = $"База успешно восстановлена: {backup.Students.Count} учеников, {backup.GeneratedTasks?.Count ?? 0} задач."
                });
            }
            catch (Exception ex)
            {
                return InternalServerError(new Exception("Ошибка восстановления базы: " + ex.Message));
            }
        }
    }
}