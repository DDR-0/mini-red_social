using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using mini_red_social1.Data;
using mini_red_social1.Models;
using mini_red_social1.Security;

namespace mini_red_social1.Controllers
{
    [Authorize(Policy = AuthorizationPolicies.ManageGroups)]
    public class RolesController : Controller
    {
        private readonly SocialDBcontext _context;

        public RolesController(SocialDBcontext context)
        {
            _context = context;
        }

        // GET: Roles
        public async Task<IActionResult> Index()
        {
            return View(await _context.Roles.ToListAsync());
        }

        // GET: Roles/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var roles = await _context.Roles
                .FirstOrDefaultAsync(m => m.roles_id == id);
            if (roles == null)
            {
                return NotFound();
            }

            return View(roles);
        }

        // GET: Roles/Create
        public IActionResult Create()
        {
            return View(new Roles());
        }

        // POST: Roles/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("roles_id,nombre,descripcion,activo,api_read,api_write,users_manage,groups_manage,admin_screens,modificado_en")]
            Roles roles)
        {
            if (ModelState.IsValid)
            {
                roles.creado_en = DateTime.Now;
                _context.Add(roles);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(roles);
        }

        // GET: Roles/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var roles = await _context.Roles.FindAsync(id);
            if (roles == null)
            {
                return NotFound();
            }
            return View(roles);
        }

        // POST: Roles/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("roles_id,nombre,descripcion,activo,api_read,api_write,users_manage,groups_manage,admin_screens,creado_en,modificado_en")]
            Roles roles)
        {
            if (id != roles.roles_id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                var existingRole = await _context.Roles.FindAsync(id);
                if (existingRole == null)
                {
                    return NotFound();
                }

                if ((!roles.activo || !roles.groups_manage) &&
                    !await _context.Roles.AnyAsync(role =>
                        role.roles_id != id && role.activo && role.groups_manage))
                {
                    ModelState.AddModelError(
                        nameof(roles.groups_manage),
                        "Al menos un grupo debe conservar el permiso para administrar grupos y permisos.");
                }

                if (!ModelState.IsValid)
                {
                    return View(roles);
                }

                existingRole.nombre = roles.nombre;
                existingRole.descripcion = roles.descripcion;
                existingRole.activo = roles.activo;
                existingRole.api_read = roles.api_read;
                existingRole.api_write = roles.api_write;
                existingRole.users_manage = roles.users_manage;
                existingRole.groups_manage = roles.groups_manage;
                existingRole.admin_screens = roles.admin_screens;
                existingRole.modificado_en = DateTime.UtcNow;
                try
                {
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!RolesExists(roles.roles_id))
                    {
                        return NotFound();
                    }

                    throw;
                }

                return RedirectToAction(nameof(Index));
            }
            return View(roles);
        }

        // GET: Roles/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var roles = await _context.Roles
                .FirstOrDefaultAsync(m => m.roles_id == id);
            if (roles == null)
            {
                return NotFound();
            }

            return View(roles);
        }

        // POST: Roles/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var roles = await _context.Roles.FindAsync(id);
            if (roles != null)
            {
                if (await _context.Usuarios.AnyAsync(user => user.rol_id == id))
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "No se puede eliminar este grupo mientras tenga usuarios asignados.");
                    return View("Delete", roles);
                }

                if (roles.activo && roles.groups_manage &&
                    !await _context.Roles.AnyAsync(role =>
                        role.roles_id != id && role.activo && role.groups_manage))
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "Debe conservarse al menos un grupo activo con permiso para administrar grupos y permisos.");
                    return View("Delete", roles);
                }

                _context.Roles.Remove(roles);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool RolesExists(int id)
        {
            return _context.Roles.Any(e => e.roles_id == id);
        }
    }
}
