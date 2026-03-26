using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace SurveyAdmin.Filters
{
    public class AuthFilter : IActionFilter
    {
        public void OnActionExecuting(ActionExecutingContext context)
        {
            var descriptor = context.ActionDescriptor
                as Microsoft.AspNetCore.Mvc.Controllers
                    .ControllerActionDescriptor;

            if (descriptor == null) return;

            if (descriptor.ControllerName == "Auth")
                return;

            string json = context.HttpContext.Session.GetString("AuthUser");

            if (string.IsNullOrEmpty(json))
            {
                context.Result =
                    new RedirectToActionResult(
                        "Login", "Auth", null);
            }
        }

        public void OnActionExecuted(ActionExecutedContext context) { }
    }
}