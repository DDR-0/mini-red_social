using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace mini_red_social1.Security;

public sealed class ApiPermissionFilter : IAsyncActionFilter
{
    private readonly IAuthorizationService _authorizationService;

    public ApiPermissionFilter(IAuthorizationService authorizationService)
    {
        _authorizationService = authorizationService;
    }

    public async Task OnActionExecutionAsync(
        ActionExecutingContext context,
        ActionExecutionDelegate next)
    {
        if (context.Controller.GetType().Namespace?
                .StartsWith("mini_red_social1.Controllers.Api", StringComparison.Ordinal) != true)
        {
            await next();
            return;
        }

        var controllerName = context.Controller.GetType().Name;
        var requiredPermission = controllerName switch
        {
            "UsuariosApiController" => AuthorizationPolicies.ManageUsers,
            "RolesApiController" => AuthorizationPolicies.ManageGroups,
            _ when HttpMethods.IsGet(context.HttpContext.Request.Method) => AuthorizationPolicies.ApiRead,
            _ => AuthorizationPolicies.ApiWrite
        };
        var authorization = await _authorizationService.AuthorizeAsync(
            context.HttpContext.User,
            requiredPermission);

        if (!authorization.Succeeded)
        {
            context.Result = new ForbidResult();
            return;
        }

        await next();
    }
}
