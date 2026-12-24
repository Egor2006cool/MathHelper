using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Web.Http.Controllers;
using System.Web.Http.Filters;

namespace TutorAiSystem.Services
{
    public class AuthSession
    {
        public string Id { get; set; } // Уникальный токен
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime ExpiresAt { get; set; }
        public bool IsRevoked { get; set; }
    }

    public static class AuthService
    {
        // Выпуск уникального криптографического токена со сроком жизни 7 дней
        public static string IssueToken()
        {
            string token = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");
            var session = new AuthSession
            {
                Id = token,
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddDays(7),
                IsRevoked = false
            };

            using (var db = DatabaseService.GetDatabase())
            {
                var col = db.GetCollection<AuthSession>("auth_sessions");
                col.EnsureIndex(x => x.Id, true);
                col.Insert(session);
            }

            return token;
        }

        // Проверка токена: должен существовать в базе, не быть отозван и не быть просрочен
        public static bool ValidateToken(string token)
        {
            if (string.IsNullOrWhiteSpace(token)) return false;
            token = token.Trim();

            using (var db = DatabaseService.GetDatabase())
            {
                var col = db.GetCollection<AuthSession>("auth_sessions");
                var session = col.FindById(token);

                if (session != null && !session.IsRevoked && session.ExpiresAt > DateTime.UtcNow)
                {
                    return true;
                }
            }

            return false;
        }

        // Отзыв токена при выходе (Logout)
        public static void RevokeToken(string token)
        {
            if (string.IsNullOrWhiteSpace(token)) return;
            token = token.Trim();

            using (var db = DatabaseService.GetDatabase())
            {
                var col = db.GetCollection<AuthSession>("auth_sessions");
                var session = col.FindById(token);
                if (session != null)
                {
                    session.IsRevoked = true;
                    col.Update(session);
                }
            }
        }
    }

    public class TutorAuthorizeAttribute : AuthorizationFilterAttribute
    {
        public override void OnAuthorization(HttpActionContext actionContext)
        {
            bool isAnonymous = actionContext.ActionDescriptor.GetCustomAttributes<System.Web.Http.AllowAnonymousAttribute>().Any()
                || actionContext.ControllerContext.ControllerDescriptor.GetCustomAttributes<System.Web.Http.AllowAnonymousAttribute>().Any();

            if (isAnonymous)
            {
                return;
            }

            string token = null;

            if (actionContext.Request.Headers.TryGetValues("X-Tutor-Token", out var values))
            {
                token = values.FirstOrDefault();
            }
            else if (actionContext.Request.Headers.Authorization != null)
            {
                token = actionContext.Request.Headers.Authorization.Parameter;
            }

            if (string.IsNullOrWhiteSpace(token) || !AuthService.ValidateToken(token))
            {
                actionContext.Response = actionContext.Request.CreateResponse(
                    HttpStatusCode.Unauthorized,
                    new { Message = "Доступ запрещен. Сессия истекла или требуется авторизация преподавателя." }
                );
            }
        }
    }
}