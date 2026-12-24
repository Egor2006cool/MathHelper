using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Http;
using TutorAiSystem.Services;

namespace TutorAiSystem.Controllers
{
    public class AttemptEventDto
    {
        [JsonProperty("attempt")] public int? Attempt { get; set; }
        [JsonProperty("gaveUp")] public bool GaveUp { get; set; }
        [JsonProperty("isCorrect")] public bool IsCorrect { get; set; } = true;
        [JsonProperty("date")] public string Date { get; set; }
    }

    public class TaskRecordDto
    {
        [JsonProperty("taskId")] public string TaskId { get; set; }
        [JsonProperty("difficulty")] public string Difficulty { get; set; } = "Средний";
        [JsonProperty("text")] public string Text { get; set; }
        [JsonProperty("solution")] public string Solution { get; set; }
        [JsonProperty("attempt")] public int? Attempt { get; set; }
        [JsonProperty("gaveUp")] public bool GaveUp { get; set; }
        [JsonProperty("isCorrect")] public bool IsCorrect { get; set; } = true;
        [JsonProperty("date")] public string Date { get; set; }
        [JsonProperty("history")] public List<AttemptEventDto> History { get; set; } = new List<AttemptEventDto>();
        [JsonProperty("structuredSolution")] public StructuredSolution StructuredSolution { get; set; }
    }

    public class HomeworkTaskDto
    {
        [JsonProperty("taskId")] public string TaskId { get; set; }
        [JsonProperty("topicId")] public string TopicId { get; set; }
        [JsonProperty("topic")] public string Topic { get; set; }
        [JsonProperty("difficulty")] public string Difficulty { get; set; }
        [JsonProperty("question")] public string Question { get; set; }
        [JsonProperty("solution")] public string Solution { get; set; }
        [JsonProperty("answer")] public string Answer { get; set; }
        [JsonProperty("assignedDate")] public string AssignedDate { get; set; }
    }

    public class HomeworkCheckItemDto
    {
        [JsonProperty("taskId")] public string TaskId { get; set; }
        [JsonProperty("isCorrect")] public bool IsCorrect { get; set; }
    }

    public class TopicMetricDto
    {
        [JsonProperty("score")] public double Score { get; set; }
        [JsonProperty("total")] public int Total { get; set; }
        [JsonProperty("tasks")] public List<TaskRecordDto> Tasks { get; set; } = new List<TaskRecordDto>();
    }

    public class LessonSessionRecord
    {
        [JsonProperty("id")] public string Id { get; set; } = Guid.NewGuid().ToString("N");
        [JsonProperty("date")] public DateTime Date { get; set; } = DateTime.UtcNow;
        [JsonProperty("sessionType")] public string SessionType { get; set; } = "Урок"; // Урок, Домашнее задание, Работа над ошибками
        [JsonProperty("totalTasks")] public int TotalTasks { get; set; }
        [JsonProperty("solvedCount")] public int SolvedCount { get; set; }
        [JsonProperty("gaveUpCount")] public int GaveUpCount { get; set; }
        [JsonProperty("topicsCovered")] public List<string> TopicsCovered { get; set; } = new List<string>();
        [JsonProperty("scoreBefore")] public int ScoreBefore { get; set; }
        [JsonProperty("scoreAfter")] public int ScoreAfter { get; set; }
    }

    public class StudentProfileDto
    {
        [JsonProperty("id")] public int Id { get; set; }
        [JsonProperty("name")] public string Name { get; set; }
        [JsonProperty("grade")] public int Grade { get; set; }
        [JsonProperty("desc")] public string Desc { get; set; }
        [JsonProperty("notes")] public string Notes { get; set; }
        [JsonProperty("disabledTopics")] public List<string> DisabledTopics { get; set; } = new List<string>();
        [JsonProperty("metrics")] public Dictionary<string, TopicMetricDto> Metrics { get; set; } = new Dictionary<string, TopicMetricDto>();
        [JsonProperty("activeHomework")] public List<HomeworkTaskDto> ActiveHomework { get; set; } = new List<HomeworkTaskDto>();
        [JsonProperty("curriculumReadiness")] public double CurriculumReadiness { get; set; }
        [JsonProperty("activeMastery")] public double ActiveMastery { get; set; }
        [JsonProperty("coverageRatio")] public double CoverageRatio { get; set; }
        [JsonProperty("totalAttempted")] public int TotalAttempted { get; set; }
        [JsonProperty("solvedCount")] public int SolvedCount { get; set; }
        [JsonProperty("lessonHistory")] public List<LessonSessionRecord> LessonHistory { get; set; } = new List<LessonSessionRecord>();
    }

    public class TaskSubmissionItemDto
    {
        [JsonProperty("taskId")] public string TaskId { get; set; }
        [JsonProperty("topicId")] public string TopicId { get; set; }
        [JsonProperty("difficulty")] public string Difficulty { get; set; }
        [JsonProperty("text")] public string Text { get; set; }
        [JsonProperty("solution")] public string Solution { get; set; }
        [JsonProperty("attempt")] public int? Attempt { get; set; }
        [JsonProperty("gaveUp")] public bool GaveUp { get; set; }
    }

    public class AttemptUpdateItemDto
    {
        [JsonProperty("topicId")] public string TopicId { get; set; }
        [JsonProperty("taskId")] public string TaskId { get; set; }
        [JsonProperty("attempt")] public int? Attempt { get; set; }
        [JsonProperty("gaveUp")] public bool GaveUp { get; set; }
    }

    [TutorAuthorize]
    [RoutePrefix("api/students")]
    public class StudentsController : ApiController
    {
        // GET: api/students
        [HttpGet]
        [Route("")]
        public IHttpActionResult GetAll()
        {
            try
            {
                var students = DatabaseService.GetAllStudents();

                foreach (var s in students)
                {
                    var report = AssessmentService.EvaluateStudent(s);
                    s.CurriculumReadiness = report.CurriculumReadiness;
                    s.ActiveMastery = report.ActiveMastery;
                    s.CoverageRatio = report.CoverageRatio;
                    s.TotalAttempted = report.TotalTasksAttempted;
                    s.SolvedCount = report.SolvedSuccessfully;
                }

                return Ok(students);
            }
            catch (Exception ex)
            {
                return InternalServerError(new Exception("Ошибка чтения LiteDB: " + ex.Message));
            }
        }

        // GET: api/students/{id}/assessment
        [HttpGet]
        [Route("{id:int}/assessment")]
        public IHttpActionResult GetAssessment(int id)
        {
            try
            {
                var student = DatabaseService.GetStudentById(id);
                if (student == null) return NotFound();

                var report = AssessmentService.EvaluateStudent(student);
                return Ok(report);
            }
            catch (Exception ex)
            {
                return InternalServerError(new Exception("Ошибка расчета готовности ученика: " + ex.Message));
            }
        }

        // POST: api/students/{id}/task-results (Сохранение результатов урока с фиксацией в журнале)
        [HttpPost]
        [Route("{id:int}/task-results")]
        [Route("{id:int}/tasks/session")]
        public IHttpActionResult SaveTaskResults(int id, [FromBody] List<TaskSubmissionItemDto> items)
        {
            if (items == null || !items.Any()) return BadRequest("Список результатов пуст.");

            // Дедупликация повторных отправлений одного и того же TaskId в рамках одной сессии
            items = items
                .Where(x => !string.IsNullOrWhiteSpace(x.TaskId))
                .GroupBy(x => x.TaskId, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.Last())
                .ToList();

            try
            {
                var student = DatabaseService.GetStudentById(id);
                if (student == null) return NotFound();

                if (student.Metrics == null)
                    student.Metrics = new Dictionary<string, TopicMetricDto>(StringComparer.OrdinalIgnoreCase);

                if (student.LessonHistory == null)
                    student.LessonHistory = new List<LessonSessionRecord>();

                // Фиксация прогноза балла ДО урока
                var reportBefore = AssessmentService.EvaluateStudent(student);
                int scoreBefore = reportBefore.EstimatedTestScore;

                TopicCatalogService.EnsureLoaded();
                string saveDate = DateTime.UtcNow.ToString("o");

                int solvedCount = 0;
                int gaveUpCount = 0;
                var topicsSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                foreach (var item in items)
                {
                    if (string.IsNullOrWhiteSpace(item.TaskId)) continue;

                    if (item.Attempt.HasValue && (item.Attempt.Value < 1 || item.Attempt.Value > 5))
                    {
                        return BadRequest($"Недопустимый номер попытки ({item.Attempt.Value}) для задачи {item.TaskId}. Разрешено от 1 до 5.");
                    }

                    // 1. Проверяем задачу в надежной серверной базе
                    var serverTask = DatabaseService.GetGeneratedTask(item.TaskId);

                    if (serverTask != null && serverTask.StudentId != 0 && serverTask.StudentId != id)
                    {
                        return BadRequest($"Задание {item.TaskId} принадлежит другому ученику.");
                    }

                    bool isTaskSuccess = !item.GaveUp && item.Attempt.HasValue && item.Attempt.Value >= 1 && item.Attempt.Value <= 5;
                    if (isTaskSuccess)
                        solvedCount++;
                    else
                        gaveUpCount++;

                    string topicKey = serverTask != null && !string.IsNullOrWhiteSpace(serverTask.TopicId)
                        ? serverTask.TopicId
                        : item.TopicId;

                    var meta = TopicCatalogService.ResolveTopic(topicKey);
                    string targetTopicId = meta != null ? meta.Id : (topicKey ?? "general");
                    string topicDisplayName = meta != null ? meta.Name : targetTopicId;
                    topicsSet.Add(topicDisplayName);

                    if (!student.Metrics.ContainsKey(targetTopicId))
                    {
                        student.Metrics[targetTopicId] = new TopicMetricDto
                        {
                            Score = 0,
                            Total = 0,
                            Tasks = new List<TaskRecordDto>()
                        };
                    }

                    var metric = student.Metrics[targetTopicId];
                    if (metric.Tasks == null) metric.Tasks = new List<TaskRecordDto>();

                    var existingTask = metric.Tasks.FirstOrDefault(t =>
                        string.Equals(t.TaskId, item.TaskId, StringComparison.OrdinalIgnoreCase));

                    if (existingTask != null)
                    {
                        existingTask.Attempt = item.Attempt;
                        existingTask.GaveUp = item.GaveUp;
                        existingTask.IsCorrect = isTaskSuccess;
                        existingTask.Date = saveDate;
                        if (existingTask.History == null) existingTask.History = new List<AttemptEventDto>();
                        existingTask.History.Add(new AttemptEventDto
                        {
                            Attempt = item.Attempt,
                            GaveUp = item.GaveUp,
                            IsCorrect = isTaskSuccess,
                            Date = saveDate
                        });
                    }
                    else
                    {
                        // P1.14: Сохраняем задачу только если она зарегистрирована на сервере,
                        // либо является валидным внешним номером, добавленным через форму
                        if (serverTask == null && string.IsNullOrWhiteSpace(item.Text))
                        {
                            continue;
                        }

                        string taskText = serverTask != null ? serverTask.Question : item.Text;
                        string taskSol = serverTask != null
                            ? $"{serverTask.Solution}\nОтвет: {serverTask.Answer}"
                            : (!string.IsNullOrWhiteSpace(item.Solution) ? item.Solution : "Решение автора задания");
                        string taskDiff = serverTask != null ? serverTask.Difficulty : (item.Difficulty ?? "Средний");

                        StructuredSolution structuredSol = null;

                        if (serverTask != null && !string.IsNullOrWhiteSpace(serverTask.StructuredSolutionJson))
                        {
                            structuredSol = StructuredSolution.FromJson(serverTask.StructuredSolutionJson);
                        }

                        if (structuredSol == null && !string.IsNullOrWhiteSpace(taskSol))
                        {
                            structuredSol = LlmSolutionParser.Parse(taskSol, serverTask?.Answer ?? "", targetTopicId);
                        }

                        // Валидация перед сохранением: если решение повреждено, создаем базовый шаг
                        if (structuredSol == null || structuredSol.Steps == null || structuredSol.Steps.Count == 0)
                        {
                            structuredSol = new StructuredSolution
                            {
                                TemplateId = targetTopicId,
                                MethodName = "Пошаговое решение",
                                FinalAnswerLatex = serverTask?.Answer ?? "—",
                                FinalAnswerPlain = serverTask?.Answer ?? "—"
                            };
                            structuredSol.AddStep("Ход решения", null, StripHtmlMarkup(taskSol));
                        }

                        var taskRecord = new TaskRecordDto
                        {
                            TaskId = item.TaskId,
                            Difficulty = taskDiff,
                            Text = StripHtmlMarkup(taskText),
                            Solution = StripHtmlMarkup(taskSol),
                            StructuredSolution = structuredSol,
                            Attempt = item.Attempt,
                            GaveUp = item.GaveUp,
                            IsCorrect = isTaskSuccess,
                            Date = saveDate,
                            History = new List<AttemptEventDto>
                            {
                                new AttemptEventDto
                                {
                                    Attempt = item.Attempt,
                                    GaveUp = item.GaveUp,
                                    IsCorrect = isTaskSuccess,
                                    Date = saveDate
                                }
                            }
                        };
                        metric.Tasks.Add(taskRecord);
                    }
                }

                UpdateStudentReadinessMetrics(student);

                // Фиксация прогноза балла ПОСЛЕ урока
                var reportAfter = AssessmentService.EvaluateStudent(student);
                int scoreAfter = reportAfter.EstimatedTestScore;

                // Добавление записи в журнал проведенных занятий
                student.LessonHistory.Insert(0, new LessonSessionRecord
                {
                    Date = DateTime.UtcNow,
                    SessionType = "Урок",
                    TotalTasks = items.Count,
                    SolvedCount = solvedCount,
                    GaveUpCount = gaveUpCount,
                    TopicsCovered = topicsSet.ToList(),
                    ScoreBefore = scoreBefore,
                    ScoreAfter = scoreAfter
                });

                if (student.LessonHistory.Count > 100)
                {
                    student.LessonHistory = student.LessonHistory.Take(100).ToList();
                }

                DatabaseService.UpsertStudent(student);

                return Ok(student);
            }
            catch (Exception ex)
            {
                return InternalServerError(new Exception("Ошибка сохранения результатов в LiteDB: " + ex.Message));
            }
        }

        // POST: api/students/{id}/attempts (Точечное сохранение работы над ошибками)
        [HttpPost]
        [Route("{id:int}/attempts")]
        public IHttpActionResult SaveAttempts(int id, [FromBody] List<AttemptUpdateItemDto> updates)
        {
            if (updates == null || !updates.Any()) return BadRequest("Нет данных для обновления.");

            try
            {
                var student = DatabaseService.GetStudentById(id);
                if (student == null) return NotFound();

                string nowTime = DateTime.UtcNow.ToString("o");
                int updatedCount = 0;

                foreach (var upd in updates)
                {
                    if (student.Metrics == null || string.IsNullOrWhiteSpace(upd.TaskId))
                        continue;

                    if (upd.Attempt.HasValue && (upd.Attempt.Value < 1 || upd.Attempt.Value > 5))
                    {
                        return BadRequest($"Недопустимый номер попытки ({upd.Attempt.Value}) для задачи {upd.TaskId}. Допустимо от 1 до 5.");
                    }

                    TopicMetricDto metric = null;
                    if (!string.IsNullOrWhiteSpace(upd.TopicId))
                    {
                        student.Metrics.TryGetValue(upd.TopicId, out metric);
                        if (metric == null)
                        {
                            var meta = TopicCatalogService.ResolveTopic(upd.TopicId);
                            if (meta != null)
                            {
                                student.Metrics.TryGetValue(meta.Id, out metric);
                                if (metric == null) student.Metrics.TryGetValue(meta.Name, out metric);
                            }
                        }
                    }

                    TaskRecordDto task = null;
                    if (metric != null && metric.Tasks != null)
                    {
                        task = metric.Tasks.FirstOrDefault(t => string.Equals(t.TaskId, upd.TaskId, StringComparison.OrdinalIgnoreCase));
                    }

                    if (task == null)
                    {
                        foreach (var m in student.Metrics.Values)
                        {
                            if (m.Tasks == null) continue;
                            task = m.Tasks.FirstOrDefault(t => string.Equals(t.TaskId, upd.TaskId, StringComparison.OrdinalIgnoreCase));
                            if (task != null) break;
                        }
                    }

                    if (task != null)
                    {
                        if (task.History == null) task.History = new List<AttemptEventDto>();

                        bool isTaskSuccess = !upd.GaveUp && upd.Attempt.HasValue && upd.Attempt.Value >= 1 && upd.Attempt.Value <= 5;

                        task.History.Add(new AttemptEventDto
                        {
                            Attempt = upd.Attempt,
                            GaveUp = upd.GaveUp,
                            IsCorrect = isTaskSuccess,
                            Date = nowTime
                        });

                        task.Attempt = upd.Attempt;
                        task.GaveUp = upd.GaveUp;
                        task.IsCorrect = isTaskSuccess;
                        task.Date = nowTime;
                        updatedCount++;
                    }
                }

                if (updatedCount == 0)
                    return BadRequest("Задачи для обновления не найдены.");

                UpdateStudentReadinessMetrics(student);
                DatabaseService.UpsertStudent(student);

                return Ok(student);
            }
            catch (Exception ex)
            {
                return InternalServerError(new Exception("Ошибка обновления попыток в LiteDB: " + ex.Message));
            }
        }

        // GET: api/students/{id}/quotas?total=6&topicId=alg-08-quad-eq
        [HttpGet]
        [Route("{id:int}/quotas")]
        public IHttpActionResult GetDifficultyQuotas(int id, [FromUri] int total, [FromUri] string topicId = null)
        {
            var student = DatabaseService.GetStudentById(id);
            if (student == null) return NotFound();

            double mastery = 0.50;
            if (!string.IsNullOrWhiteSpace(topicId) && student.Metrics != null)
            {
                var canonicalId = TaskBankService.NormalizeTopicId(topicId);
                if (student.Metrics.TryGetValue(canonicalId, out var m) && m.Total > 0)
                {
                    mastery = Math.Min(1.0, m.Score / m.Total);
                }
            }
            else
            {
                mastery = student.ActiveMastery > 0 ? (student.ActiveMastery / 100.0) : 0.50;
            }

            var quotas = AdaptivePlanningService.CalculateDifficultyQuotas(mastery, total);
            return Ok(new
            {
                easy = quotas.Easy,
                medium = quotas.Medium,
                hard = quotas.Hard
            });
        }

        // POST: api/students (Создание ученика)
        [HttpPost]
        [Route("")]
        public IHttpActionResult CreateStudent([FromBody] StudentProfileDto student)
        {
            if (student == null || string.IsNullOrWhiteSpace(student.Name))
                return BadRequest("Укажите имя ученика.");

            try
            {
                lock (typeof(StudentsController))
                {
                    var all = DatabaseService.GetAllStudents();
                    student.Id = all.Any() ? all.Max(s => s.Id) + 1 : 1;
                }
                if (student.Metrics == null) student.Metrics = new Dictionary<string, TopicMetricDto>(StringComparer.OrdinalIgnoreCase);
                if (student.DisabledTopics == null) student.DisabledTopics = new List<string>();
                if (student.ActiveHomework == null) student.ActiveHomework = new List<HomeworkTaskDto>();
                if (student.LessonHistory == null) student.LessonHistory = new List<LessonSessionRecord>();

                RecalculateStudentMetrics(student);

                var report = AssessmentService.EvaluateStudent(student);
                student.CurriculumReadiness = report.CurriculumReadiness;
                student.ActiveMastery = report.ActiveMastery;
                student.CoverageRatio = report.CoverageRatio;
                student.TotalAttempted = report.TotalTasksAttempted;
                student.SolvedCount = report.SolvedSuccessfully;

                DatabaseService.UpsertStudent(student);
                return Ok(student);
            }
            catch (Exception ex)
            {
                return InternalServerError(new Exception("Ошибка создания ученика: " + ex.Message));
            }
        }

        // PUT: api/students/{id} (Обновление профиля)
        [HttpPut]
        [Route("{id:int}")]
        public IHttpActionResult UpdateStudent(int id, [FromBody] StudentProfileDto updatedData)
        {
            if (updatedData == null) return BadRequest("Пустые данные.");

            try
            {
                var student = DatabaseService.GetStudentById(id);
                if (student == null) return NotFound();

                student.Name = updatedData.Name ?? student.Name;
                student.Grade = updatedData.Grade > 0 ? updatedData.Grade : student.Grade;
                student.Desc = updatedData.Desc ?? student.Desc;
                student.Notes = updatedData.Notes ?? student.Notes;
                student.DisabledTopics = updatedData.DisabledTopics ?? student.DisabledTopics;

                RecalculateStudentMetrics(student);

                var report = AssessmentService.EvaluateStudent(student);
                student.CurriculumReadiness = report.CurriculumReadiness;
                student.ActiveMastery = report.ActiveMastery;
                student.CoverageRatio = report.CoverageRatio;
                student.TotalAttempted = report.TotalTasksAttempted;
                student.SolvedCount = report.SolvedSuccessfully;

                DatabaseService.UpsertStudent(student);
                return Ok(student);
            }
            catch (Exception ex)
            {
                return InternalServerError(new Exception("Ошибка обновления ученика: " + ex.Message));
            }
        }

        // DELETE: api/students/{id} (Удаление)
        [HttpDelete]
        [Route("{id:int}")]
        public IHttpActionResult DeleteStudent(int id)
        {
            try
            {
                var student = DatabaseService.GetStudentById(id);
                if (student == null) return NotFound();

                DatabaseService.DeleteStudent(id);
                return Ok(new { Success = true, Message = "Ученик удален." });
            }
            catch (Exception ex)
            {
                return InternalServerError(new Exception("Ошибка удаления ученика: " + ex.Message));
            }
        }

        // POST: api/students/{id}/homework (Назначение ДЗ)
        [HttpPost]
        [Route("{id:int}/homework")]
        public IHttpActionResult AssignHomework(int id, [FromBody] List<HomeworkTaskDto> newTasks)
        {
            if (newTasks == null || !newTasks.Any()) return BadRequest("Список заданий пуст.");

            try
            {
                var student = DatabaseService.GetStudentById(id);
                if (student == null) return NotFound();

                if (student.ActiveHomework == null)
                    student.ActiveHomework = new List<HomeworkTaskDto>();

                string dateNow = DateTime.UtcNow.ToString("o");
                foreach (var t in newTasks)
                {
                    if (string.IsNullOrWhiteSpace(t.AssignedDate))
                        t.AssignedDate = dateNow;

                    if (!student.ActiveHomework.Any(x => x.TaskId == t.TaskId))
                    {
                        student.ActiveHomework.Add(t);
                    }
                }

                DatabaseService.UpsertStudent(student);
                return Ok(student);
            }
            catch (Exception ex)
            {
                return InternalServerError(new Exception("Ошибка назначения ДЗ: " + ex.Message));
            }
        }

        // POST: api/students/{id}/homework/check (Проверка ДЗ)
        [HttpPost]
        [Route("{id:int}/homework/check")]
        public IHttpActionResult CheckHomework(int id, [FromBody] List<HomeworkCheckItemDto> checks)
        {
            if (checks == null || !checks.Any()) return BadRequest("Нет данных для проверки.");

            try
            {
                var student = DatabaseService.GetStudentById(id);
                if (student == null) return NotFound();

                if (student.ActiveHomework == null || !student.ActiveHomework.Any())
                    return BadRequest("У ученика нет активных домашних заданий.");

                if (student.Metrics == null)
                    student.Metrics = new Dictionary<string, TopicMetricDto>(StringComparer.OrdinalIgnoreCase);

                if (student.LessonHistory == null)
                    student.LessonHistory = new List<LessonSessionRecord>();

                var reportBefore = AssessmentService.EvaluateStudent(student);
                int scoreBefore = reportBefore.EstimatedTestScore;

                string checkDate = DateTime.UtcNow.ToString("o");
                var checkedTaskIds = new HashSet<string>(checks.Select(c => c.TaskId), StringComparer.OrdinalIgnoreCase);
                TopicCatalogService.EnsureLoaded();

                int solvedCount = 0;
                var topicsSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                foreach (var check in checks)
                {
                    var hwTask = student.ActiveHomework.FirstOrDefault(t => string.Equals(t.TaskId, check.TaskId, StringComparison.OrdinalIgnoreCase));
                    if (hwTask == null) continue;

                    var meta = TopicCatalogService.ResolveTopic(hwTask.TopicId);
                    string targetTopicId = meta != null ? meta.Id : (hwTask.TopicId ?? "general");
                    string topicDisplayName = meta != null ? meta.Name : targetTopicId;
                    topicsSet.Add(topicDisplayName);

                    if (check.IsCorrect) solvedCount++;

                    if (!student.Metrics.ContainsKey(targetTopicId))
                    {
                        student.Metrics[targetTopicId] = new TopicMetricDto
                        {
                            Score = 0,
                            Total = 0,
                            Tasks = new List<TaskRecordDto>()
                        };
                    }

                    var metric = student.Metrics[targetTopicId];
                    if (metric.Tasks == null) metric.Tasks = new List<TaskRecordDto>();

                    // При ошибке в ДЗ ученик не сдался — он решил неверно (Attempt = 1, IsCorrect = false, GaveUp = false)
                    int? finalAttempt = 1;
                    bool gaveUp = false;
                    bool isCorrect = check.IsCorrect;

                    var taskRecord = new TaskRecordDto
                    {
                        TaskId = hwTask.TaskId,
                        Difficulty = string.IsNullOrWhiteSpace(hwTask.Difficulty) ? "Средний" : hwTask.Difficulty,
                        Text = StripHtmlMarkup(hwTask.Question),
                        Solution = StripHtmlMarkup($"{hwTask.Solution}\nОтвет: {hwTask.Answer}"),
                        Attempt = finalAttempt,
                        GaveUp = gaveUp,
                        IsCorrect = isCorrect,
                        Date = checkDate,
                        History = new List<AttemptEventDto>
                        {
                            new AttemptEventDto
                            {
                                Attempt = finalAttempt,
                                GaveUp = gaveUp,
                                IsCorrect = isCorrect,
                                Date = checkDate
                            }
                        }
                    };

                    metric.Tasks.Add(taskRecord);
                }

                student.ActiveHomework.RemoveAll(t => checkedTaskIds.Contains(t.TaskId));

                UpdateStudentReadinessMetrics(student);

                var reportAfter = AssessmentService.EvaluateStudent(student);
                int scoreAfter = reportAfter.EstimatedTestScore;

                student.LessonHistory.Insert(0, new LessonSessionRecord
                {
                    Date = DateTime.UtcNow,
                    SessionType = "Домашнее задание",
                    TotalTasks = checks.Count,
                    SolvedCount = solvedCount,
                    GaveUpCount = checks.Count - solvedCount,
                    TopicsCovered = topicsSet.ToList(),
                    ScoreBefore = scoreBefore,
                    ScoreAfter = scoreAfter
                });

                if (student.LessonHistory.Count > 100)
                {
                    student.LessonHistory = student.LessonHistory.Take(100).ToList();
                }

                DatabaseService.UpsertStudent(student);

                return Ok(student);
            }
            catch (Exception ex)
            {
                return InternalServerError(new Exception("Ошибка сохранения проверки ДЗ: " + ex.Message));
            }
        }

        public static void RecalculateStudentMetrics(StudentProfileDto student)
        {
            if (student.Metrics == null) return;

            foreach (var metric in student.Metrics.Values)
            {
                if (metric.Tasks == null) metric.Tasks = new List<TaskRecordDto>();

                double recalculatedScore = 0.0;
                foreach (var task in metric.Tasks)
                {
                    // Баллы начисляются только если задача реально решена верно (IsCorrect == true)
                    if (!task.GaveUp && task.Attempt.HasValue && task.IsCorrect)
                    {
                        switch (task.Attempt.Value)
                        {
                            case 1: recalculatedScore += 1.0; break;
                            case 2: recalculatedScore += 0.8; break;
                            case 3: recalculatedScore += 0.6; break;
                            case 4: recalculatedScore += 0.4; break;
                            case 5: recalculatedScore += 0.2; break;
                        }
                    }
                }

                metric.Score = Math.Round(recalculatedScore, 2);
                metric.Total = metric.Tasks.Count;
            }
        }

        private static string StripHtmlMarkup(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return "";
            string s = Regex.Replace(text, @"<mjx-container[\s\S]*?<\/mjx-container>", " ");
            s = Regex.Replace(s, @"<[^>]+>", "");
            s = s.Replace("&gt;", ">").Replace("&lt;", "<").Replace("&amp;", "&");
            return Regex.Replace(s, @"\s+", " ").Trim();
        }

        public static void UpdateStudentReadinessMetrics(StudentProfileDto student)
        {
            if (student == null) return;
            RecalculateStudentMetrics(student);

            var report = AssessmentService.EvaluateStudent(student);
            student.CurriculumReadiness = report.CurriculumReadiness;
            student.ActiveMastery = report.ActiveMastery;
            student.CoverageRatio = report.CoverageRatio;
            student.TotalAttempted = report.TotalTasksAttempted;
            student.SolvedCount = report.SolvedSuccessfully;
        }
    }
}