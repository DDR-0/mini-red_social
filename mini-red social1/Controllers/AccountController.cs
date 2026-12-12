using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using mini_red_social1.Data;
using mini_red_social1.Models;
using mini_red_social1.Security;

namespace mini_red_social1.Controllers;

public sealed class AccountController : Controller
{
    private readonly SocialDBcontext _context;
    private readonly IPasswordHasher<Usuario> _passwordHasher;

    public AccountController(
        SocialDBcontext context,
        IPasswordHasher<Usuario> passwordHasher)
    {
        _context = context;
        _passwordHasher = passwordHasher;
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var email = model.Email.Trim();
        var usuario = await _context.Usuarios
            .Include(user => user.role)
            .SingleOrDefaultAsync(user => user.correo.ToUpper() == email.ToUpper());

        if (usuario == null ||
            usuario.estado_usuario != Usuario.EstadoUsuario.Activo ||
            usuario.estado_cuenta != Usuario.EstadoCuenta.Activa ||
            !usuario.role.activo ||
            !IsPasswordValid(usuario, model.Password))
        {
            ModelState.AddModelError(string.Empty, "Correo o contraseña incorrectos, o cuenta inactiva.");
            return View(model);
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, usuario.user_id.ToString()),
            new(ClaimTypes.Name, usuario.nombre),
            new(ClaimTypes.Email, usuario.correo),
            new(ClaimTypes.Role, usuario.role.nombre)
        };
        claims.AddRange(AuthorizationPolicies.GetPermissions(usuario.role.nombre)
            .Select(permission => new Claim(AuthorizationPolicies.PermissionClaim, permission)));

        var identity = new ClaimsIdentity(
            claims,
            CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties
            {
                IsPersistent = model.RememberMe,
                AllowRefresh = true
            });

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return LocalRedirect(model.ReturnUrl);
        }

        return RedirectToAction("Index", "Home");
    }

    private bool IsPasswordValid(Usuario usuario, string password)
    {
        if (string.IsNullOrWhiteSpace(usuario.contrasena_hash))
        {
            return false;
        }

        byte[] decodedHash;
        try
        {
            decodedHash = Convert.FromBase64String(usuario.contrasena_hash);
        }
        catch (FormatException)
        {
            return false;
        }

        if (decodedHash.Length < 1 ||
            (decodedHash[0] == 0x00 && decodedHash.Length != 49) ||
            (decodedHash[0] == 0x01 && decodedHash.Length < 61) ||
            decodedHash[0] is not 0x00 and not 0x01)
        {
            return false;
        }

        return _passwordHasher.VerifyHashedPassword(usuario, usuario.contrasena_hash, password)
               != PasswordVerificationResult.Failed;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }
}
