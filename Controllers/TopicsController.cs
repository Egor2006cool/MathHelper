using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Http;
using TutorAiSystem.Services;

namespace TutorAiSystem.Controllers
{
    [TutorAuthorize]
    [RoutePrefix("api/topics")]
    public class TopicsController : ApiController
    {
        // GET: api/topics?grade=9&subject=algebra
        [HttpGet]
        [Route("")]
        public IHttpActionResult GetTopics([FromUri] int? grade = null, [FromUri] string subject = null)
        {
            TopicCatalogService.EnsureLoaded();
            var list = TopicCatalogService.GetAll();

            if (grade.HasValue)
            {
                list = list.Where(t => t.Grade <= grade.Value).ToList();
            }

            if (!string.IsNullOrWhiteSpace(subject))
            {
                list = list.Where(t => string.Equals(t.Subject, subject.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
            }

            return Ok(list);
        }
    }
}