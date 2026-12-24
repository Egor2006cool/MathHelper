using System;
using System.Configuration;
using System.Linq;
using System.Web.Http;
using TutorAiSystem.Services;

namespace TutorAiSystem.Controllers
{
    public class LoginRequestDto
    {
        public string Password { get; set; }
    }

    [RoutePrefix("api/auth")]
    public class AuthController : ApiController
    {
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, (int Attempts, DateTime LockoutUntil)> _loginAttempts =
            new System.Collections.Concurrent.ConcurrentDictionary<string, (int, DateTime)>();

        [HttpPost]
        [Route("login")]
        public IHttpActionResult Login([FromBody] LoginRequestDto request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Password))
                return BadRequest("Введите пароль.");

            string clientIp = System.Web.HttpContext.Current?.Request?.UserHostAddress ?? "unknown";

            // Проверка блокировки по IP при подборе пароля
            if (_loginAttempts.TryGetValue(clientIp, out var state) && state.LockoutUntil > DateTime.UtcNow)
            {
                int remainingSeconds = (int)(state.LockoutUntil - DateTime.UtcNow).TotalSeconds;
                return Content(System.Net.HttpStatusCode.Forbidden, new { Message = $"Слишком много неверных попыток. Доступ заблокирован на {remainingSeconds} сек." });
            }

            string masterPass = ConfigurationManager.AppSettings["TutorMasterPassword"];
            if (string.IsNullOrWhiteSpace(masterPass))
            {
                return InternalServerError(new Exception("Критическая ошибка конфигурации: параметр TutorMasterPassword не задан в Web.config."));
            }

            if (request.Password.Trim() == masterPass.Trim())
            {
                _loginAttempts.TryRemove(clientIp, out _);
                string token = AuthService.IssueToken();
                return Ok(new { Success = true, Token = token });
            }

            // Фиксация неудачной попытки (5 ошибок -> блокировка на 15 минут)
            _loginAttempts.AddOrUpdate(clientIp,
                (1, DateTime.MinValue),
                (ip, cur) =>
                {
                    int next = cur.Attempts + 1;
                    return (next, next >= 5 ? DateTime.UtcNow.AddMinutes(15) : DateTime.MinValue);
                });

            return Unauthorized();
        }

        [HttpGet]
        [Route("verify")]
        [TutorAuthorize]
        public IHttpActionResult Verify()
        {
            return Ok(new { Success = true, Message = "Сессия активна" });
        }

        [HttpPost]
        [Route("logout")]
        public IHttpActionResult Logout()
        {
            string token = null;

            if (Request.Headers.TryGetValues("X-Tutor-Token", out var values))
            {
                token = values.FirstOrDefault();
            }
            else if (Request.Headers.Authorization != null)
            {
                token = Request.Headers.Authorization.Parameter;
            }

            if (!string.IsNullOrWhiteSpace(token))
            {
                AuthService.RevokeToken(token);
            }

            return Ok(new { Success = true, Message = "Сессия успешно завершена." });
        }
    }
}