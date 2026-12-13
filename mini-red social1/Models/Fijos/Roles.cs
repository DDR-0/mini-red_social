using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace mini_red_social1.Models;

public class Roles
{   [Key]
    public int roles_id { get; set; }

    public string nombre { get; set; }
    
    public string? descripcion { get; set; }

    public bool activo { get; set; }

    [Display(Name = "Consultar módulos")]
    public bool api_read { get; set; } = true;

    [Display(Name = "Crear, editar y eliminar")]
    public bool api_write { get; set; }

    [Display(Name = "Administrar usuarios")]
    public bool users_manage { get; set; }

    [Display(Name = "Administrar grupos y permisos")]
    public bool groups_manage { get; set; }

    [Display(Name = "Ver auditoría, historial y snapshots")]
    public bool admin_screens { get; set; }
    
    public DateTime creado_en { get; set; } = DateTime.Now;
    
    public DateTime? modificado_en { get; set; }
}