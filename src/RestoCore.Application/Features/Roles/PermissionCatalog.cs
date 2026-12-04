namespace RestoCore.Application.Features.Roles;

public record PermissionDefinition(
    string Key,
    string Name,
    string Description,
    string Category // "view" (qué puede ver) | "action" (qué puede hacer)
);

public record RoleTemplateSeed(
    string Key,
    string Name,
    string Description,
    string[] Permissions
);

public static class PermissionCatalog
{
    public static readonly IReadOnlyList<PermissionDefinition> All = new List<PermissionDefinition>
    {
        // Visibilidad ("view" - qué puede ver)
        new("read_dashboard", "Ver Dashboard", "Permite visualizar el panel principal y resumen operativo.", "view"),
        new("view_menu", "Ver Menú y Platos", "Permite visualizar el catálogo de platos en el panel administrativo.", "view"),
        new("view_categories", "Ver Categorías", "Permite visualizar las categorías de la carta.", "view"),
        new("read_tables", "Ver Mesas y QR", "Permite visualizar mesas físicas, tokens y códigos QR.", "view"),
        new("read_orders", "Ver Pedidos", "Permite visualizar el listado e historial de pedidos.", "view"),
        new("read_kitchen_orders", "Ver Cocina (KDS)", "Permite visualizar las comandas entrantes en pantalla de cocina.", "view"),
        new("read_metrics", "Ver Analítica y Reportes", "Permite visualizar métricas de tráfico QR e ingeniería de menú.", "view"),
        new("view_branding", "Ver Branding y Perfil", "Permite visualizar la configuración visual y datos del local.", "view"),
        new("view_staff", "Ver Personal", "Permite visualizar la lista de colaboradores del restaurante.", "view"),
        new("view_roles", "Ver Roles y Permisos", "Permite visualizar los roles configurados en el restaurante.", "view"),

        // Acciones ("action" - qué puede hacer)
        new("manage_menu", "Gestionar Platos", "Permite crear y editar platos y modificadores.", "action"),
        new("manage_prices", "Gestionar Precios", "Permite modificar precios y costos estimados de platos.", "action"),
        new("manage_categories", "Gestionar Categorías", "Permite crear, editar y eliminar categorías.", "action"),
        new("archive_dish", "Archivar Platos", "Permite dar de baja suave a platos del catálogo.", "action"),
        new("restore_dish", "Restaurar Platos", "Permite restaurar platos archivados dentro de la ventana de retención.", "action"),
        new("manage_layout", "Editar Lienzo (Canvas)", "Permite diseñar la disposición visual del menú.", "action"),
        new("publish_menu", "Publicar Menú", "Permite compilar y publicar cambios a la carta pública.", "action"),
        new("manage_tables", "Gestionar Mesas y QR", "Permite crear/editar mesas y descargar códigos QR.", "action"),
        new("create_order", "Crear Pedidos", "Permite registrar nuevas comandas para mesas.", "action"),
        new("manage_orders", "Gestionar Pedidos", "Permite administrar y cancelar pedidos existentes.", "action"),
        new("update_order_status", "Actualizar Estado de Pedidos", "Permite avanzar o cambiar el estado de comandas.", "action"),
        new("kitchen_stock", "Gestionar Stock en Cocina", "Permite pausar o reanudar disponibilidad de platos desde cocina.", "action"),
        new("manage_branding", "Editar Branding y Perfil", "Permite modificar colores, logo, banner y datos de contacto.", "action"),
        new("generate_presigned_url", "Subir Imágenes", "Permite generar URLs pre-firmadas para subir imágenes a SeaweedFS.", "action"),
        new("manage_staff", "Gestionar Personal", "Permite asignar o revocar roles a colaboradores.", "action"),
        new("manage_roles", "Gestionar Roles", "Permite crear, editar y eliminar roles personalizados.", "action")
    };

    public static readonly IReadOnlySet<string> ValidKeys = All
        .Select(p => p.Key)
        .ToHashSet(StringComparer.OrdinalIgnoreCase);

    public static readonly string[] AllKeys = All.Select(p => p.Key).ToArray();

    public static readonly IReadOnlyList<RoleTemplateSeed> DefaultTemplates = new List<RoleTemplateSeed>
    {
        new(
            "waiter",
            "Mozo",
            "Atención de salón, toma de pedidos y consulta de mesas.",
            new[] { "read_tables", "read_orders", "view_menu", "create_order", "update_order_status" }
        ),
        new(
            "cook",
            "Cocinero",
            "Operación de pantalla KDS de cocina y control de disponibilidad de platos.",
            new[] { "read_kitchen_orders", "view_menu", "update_order_status", "kitchen_stock" }
        ),
        new(
            "cashier",
            "Cajero",
            "Gestión de pedidos, consulta de carta y cierre de comandas.",
            new[] { "read_dashboard", "read_orders", "read_tables", "view_menu", "create_order", "manage_orders", "update_order_status" }
        ),
        new(
            "manager",
            "Encargado",
            "Gestión operativa integral de carta, mesas, cocina, analítica y personal.",
            new[]
            {
                "read_dashboard", "view_menu", "view_categories", "read_tables", "read_orders",
                "read_kitchen_orders", "read_metrics", "view_branding", "view_staff", "view_roles",
                "manage_menu", "manage_prices", "manage_categories", "archive_dish", "restore_dish",
                "manage_layout", "publish_menu", "manage_tables", "create_order", "manage_orders",
                "update_order_status", "kitchen_stock", "manage_branding", "generate_presigned_url",
                "manage_staff"
            }
        )
    };
}
