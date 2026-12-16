using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using mini_red_social1.Data;
using mini_red_social1.Models;
using mini_red_social1.Security;

namespace mini_red_social1.Controllers
{
    [Authorize(Policy = AuthorizationPolicies.ManageUsers)]
    public class UsuarioController : Controller
    {
        private readonly SocialDBcontext _context;
        private readonly IPasswordHasher<Usuario> _passwordHasher;

        public UsuarioController(
            SocialDBcontext context,
            IPasswordHasher<Usuario> passwordHasher)
        {
            _context = context;
            _passwordHasher = passwordHasher;
        }

        // GET: Usuario
        public async Task<IActionResult> Index()
        {
            var socialDBcontext = _context.Usuarios.Include(u => u.role);
            return View(await socialDBcontext.ToListAsync());
        }

        // GET: Usuario/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var usuario = await _context.Usuarios
                .Include(u => u.role)
                .FirstOrDefaultAsync(m => m.user_id == id);
            if (usuario == null)
            {
                return NotFound();
            }

            return View(usuario);
        }

        // GET: Usuario/Create
        public IActionResult Create()
        {
            ViewData["rol_id"] = new SelectList(_context.Roles, "roles_id", "roles_id");
            return View(new Usuario());
        }

        // POST: Usuario/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("user_id,rol_id,nombre,apellido,correo,descripcion,estado_usuario,visiblity,modificado_en,estado_cuenta")] Usuario usuario,
            string password)
        {
            if (string.IsNullOrWhiteSpace(password) || password.Length < 12)
            {
                ModelState.AddModelError(nameof(password),
                    "La contraseña inicial debe tener al menos 12 caracteres.");
            }

            if (ModelState.IsValid)
            {
                usuario.creado_en = DateTime.Now;
                usuario.contrasena_hash = _passwordHasher.HashPassword(usuario, password);
                _context.Add(usuario);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["rol_id"] = new SelectList(_context.Roles, "roles_id", "roles_id", usuario.rol_id);
            return View(usuario);
        }

        // GET: Usuario/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var usuario = await _context.Usuarios.FindAsync(id);
            if (usuario == null)
            {
                return NotFound();
            }
            ViewData["rol_id"] = new SelectList(_context.Roles, "roles_id", "roles_id", usuario.rol_id);
            return View(usuario);
        }

        // POST: Usuario/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("user_id,rol_id,nombre,apellido,correo,descripcion,estado_usuario,visiblity,estado_cuenta")] Usuario usuario)
        {
            if (id != usuario.user_id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                var existing = await _context.Usuarios.FindAsync(id);
                if (existing == null)
                {
                    return NotFound();
                }

                existing.rol_id = usuario.rol_id;
                existing.nombre = usuario.nombre;
                existing.apellido = usuario.apellido;
                existing.correo = usuario.correo;
                existing.descripcion = usuario.descripcion;
                existing.estado_usuario = usuario.estado_usuario;
                existing.visiblity = usuario.visiblity;
                existing.estado_cuenta = usuario.estado_cuenta;
                existing.modificado_en = DateTime.UtcNow;
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["rol_id"] = new SelectList(_context.Roles, "roles_id", "roles_id", usuario.rol_id);
            return View(usuario);
        }

        // GET: Usuario/ResetPassword/5
        public async Task<IActionResult> ResetPassword(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var usuario = await _context.Usuarios.FindAsync(id);
            if (usuario == null)
            {
                return NotFound();
            }

            ViewData["UserName"] = $"{usuario.nombre} {usuario.apellido}".Trim();
            ViewData["UserEmail"] = usuario.correo;
            ViewData["UserId"] = usuario.user_id;
            return View();
        }

        // POST: Usuario/ResetPassword/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(
            int id,
            string password,
            string confirmPassword)
        {
            var usuario = await _context.Usuarios.FindAsync(id);
            if (usuario == null)
            {
                return NotFound();
            }

            if (string.IsNullOrWhiteSpace(password) || password.Length < 12)
            {
                ModelState.AddModelError(nameof(password),
                    "La nueva contraseña debe tener al menos 12 caracteres.");
            }
            else if (!string.Equals(password, confirmPassword, StringComparison.Ordinal))
            {
                ModelState.AddModelError(nameof(confirmPassword),
                    "La confirmación no coincide con la nueva contraseña.");
            }

            if (!ModelState.IsValid)
            {
                ViewData["UserName"] = $"{usuario.nombre} {usuario.apellido}".Trim();
                ViewData["UserEmail"] = usuario.correo;
                ViewData["UserId"] = usuario.user_id;
                return View();
            }

            usuario.contrasena_hash = _passwordHasher.HashPassword(usuario, password);
            usuario.modificado_en = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            TempData["PasswordResetSuccess"] =
                $"La contraseña de {usuario.correo} fue restablecida correctamente.";
            return RedirectToAction(nameof(Index));
        }

        // GET: Usuario/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var usuario = await _context.Usuarios
                .Include(u => u.role)
                .FirstOrDefaultAsync(m => m.user_id == id);
            if (usuario == null)
            {
                return NotFound();
            }

            return View(usuario);
        }

        // POST: Usuario/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var usuario = await _context.Usuarios.FindAsync(id);
            if (usuario != null)
            {
                _context.Usuarios.Remove(usuario);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool UsuarioExists(int id)
        {
            return _context.Usuarios.Any(e => e.user_id == id);
        }
    }
}
