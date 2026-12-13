using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace mini_red_social1.Security;

public sealed class ApiOperationDocumentationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var controllerType = context.MethodInfo.DeclaringType;
        var entityType = controllerType?.BaseType?.GenericTypeArguments.FirstOrDefault();
        var controllerName = controllerType?.Name;
        if (entityType == null || controllerName == null)
        {
            return;
        }

        var resource = entityType.Name switch
        {
            "Recurso" => "recurso",
            "Roles" => "grupo",
            "Usuario" => "usuario",
            "Tipo_Interaccion" => "tipo de interacción",
            "Interaccion_social" => "interacción",
            "Uso_recurso" => "uso de recurso",
            "Registro_auditoria" => "registro de auditoría",
            "Snapshot_diaria" => "snapshot",
            "Historial_interaccion" => "registro de historial",
            _ => "registro"
        };
        var action = context.MethodInfo.Name;
        var method = context.ApiDescription.HttpMethod;
        var permission = controllerName switch
        {
            "UsuariosApiController" => AuthorizationPolicies.ManageUsers,
            "RolesApiController" => AuthorizationPolicies.ManageGroups,
            _ when string.Equals(method, "GET", StringComparison.OrdinalIgnoreCase) =>
                AuthorizationPolicies.ApiRead,
            _ => AuthorizationPolicies.ApiWrite
        };

        operation.Summary = action switch
        {
            "GetAll" => $"Listar {GetPlural(resource)}",
            "GetById" => $"Consultar {resource} por id",
            "Create" => $"Crear {resource}",
            "Replace" => $"Reemplazar {resource}",
            "Patch" => $"Actualizar parcialmente {resource}",
            "Delete" => $"Eliminar {resource}",
            _ => operation.Summary
        };
        operation.Description = action switch
        {
            "GetAll" => $"Devuelve todos los registros de {GetPlural(resource)}.",
            "GetById" => $"Devuelve el registro de {resource} que coincide con el id solicitado.",
            "Create" => $"Crea {GetIndefinite(resource)}. Para usuarios, la contraseña inicial debe tener al menos 12 caracteres y se guarda como hash.",
            "Replace" => $"Reemplaza los datos modificables de {GetDefinite(resource)}; conserva el id y la fecha de creación.",
            "Patch" => $"Actualiza únicamente las propiedades enviadas en un objeto JSON no vacío. No permite cambiar el id ni la contraseña de un usuario.",
            "Delete" => $"Elimina {GetDefinite(resource)} que coincide con el id solicitado.",
            _ => operation.Description
        };

        operation.Description += $"\n\n**Autorización:** requiere autenticación y el permiso `{permission}`.";

        AddResponse(operation, "401", "Falta iniciar sesión.");
        AddResponse(operation, "403", "La cuenta no tiene el permiso requerido.");

        switch (action)
        {
            case "GetAll":
                SetResponseDescription(operation, "200", "Registros encontrados.");
                break;
            case "GetById":
                SetResponseDescription(operation, "200", "Registro encontrado.");
                AddResponse(operation, "404", "No existe un registro con ese id.");
                break;
            case "Create":
                operation.Responses.Remove("200");
                AddResponse(operation, "201", "Registro creado.");
                AddResponse(operation, "400", "Los datos enviados no son válidos.");
                break;
            case "Replace":
            case "Patch":
                operation.Responses.Remove("200");
                AddResponse(operation, "204", "Registro actualizado.");
                AddResponse(operation, "400", "Los datos enviados no son válidos.");
                AddResponse(operation, "404", "No existe un registro con ese id.");
                break;
            case "Delete":
                operation.Responses.Remove("200");
                AddResponse(operation, "204", "Registro eliminado.");
                AddResponse(operation, "404", "No existe un registro con ese id.");
                break;
        }
    }

    private static string GetIndefinite(string resource)
    {
        return resource switch
        {
            "recurso" => "un recurso",
            "grupo" => "un grupo",
            "usuario" => "un usuario",
            "tipo de interacción" => "un tipo de interacción",
            "interacción" => "una interacción",
            "uso de recurso" => "un uso de recurso",
            "registro de auditoría" => "un registro de auditoría",
            "snapshot" => "un snapshot",
            "registro de historial" => "un registro de historial",
            _ => "un registro"
        };
    }

    private static string GetDefinite(string resource)
    {
        return resource switch
        {
            "recurso" => "el recurso",
            "grupo" => "el grupo",
            "usuario" => "el usuario",
            "tipo de interacción" => "el tipo de interacción",
            "interacción" => "la interacción",
            "uso de recurso" => "el uso de recurso",
            "registro de auditoría" => "el registro de auditoría",
            "snapshot" => "el snapshot",
            "registro de historial" => "el registro de historial",
            _ => "el registro"
        };
    }

    private static string GetPlural(string resource)
    {
        return resource switch
        {
            "recurso" => "recursos",
            "grupo" => "grupos",
            "usuario" => "usuarios",
            "tipo de interacción" => "tipos de interacción",
            "interacción" => "interacciones",
            "uso de recurso" => "usos de recursos",
            "registro de auditoría" => "registros de auditoría",
            "snapshot" => "snapshots",
            "registro de historial" => "registros de historial",
            _ => "registros"
        };
    }

    private static void AddResponse(OpenApiOperation operation, string statusCode, string description)
    {
        operation.Responses.TryAdd(statusCode, new OpenApiResponse { Description = description });
    }

    private static void SetResponseDescription(OpenApiOperation operation, string statusCode, string description)
    {
        if (operation.Responses.TryGetValue(statusCode, out var response))
        {
            response.Description = description;
        }
    }
}
