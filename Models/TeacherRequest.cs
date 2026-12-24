using System.Collections.Generic;
using Newtonsoft.Json;

namespace TutorAiSystem.Models
{
    public class TopicConfigDto
    {
        [JsonProperty("topicId")] public string TopicId { get; set; }
        [JsonProperty("easy")] public int Easy { get; set; }
        [JsonProperty("medium")] public int Medium { get; set; }
        [JsonProperty("hard")] public int Hard { get; set; }
    }

    public class TeacherRequest
    {
        public int? StudentId { get; set; }
        public int StudentGrade { get; set; } = 9;
        public string StudentDesc { get; set; }
        public string TeacherPrompt { get; set; }
        public int RequestedTaskCount { get; set; } = 0;
        public List<string> SelectedTopicIds { get; set; } = new List<string>();
        public Dictionary<string, int> TopicTaskCounts { get; set; } = new Dictionary<string, int>();
        public List<TopicConfigDto> TopicConfigs { get; set; } = new List<TopicConfigDto>();
    }
}