# Feature Specification: Sistema de Roles Personalizados desde Plantillas y Permisos Granulares

**Feature Branch**: `feature/015-custom-roles-templates`  
**Created**: 2026-12-04  
**Status**: Approved  
**Input**: Implementar sistema de creación y gestión de roles a partir de plantillas preexistentes con permisos granulares de visibilidad (qué puede ver) y acción (qué puede hacer), accesible para el dueño de cada restaurante (`owner`) dentro de su tenant y para el Tenant Master (`super_admin`) a nivel global y por restaurante.

---

## User Scenarios & Testing

### User Story 1 - Catálogo de Permisos (Ver / Hacer) y Plantillas de Roles (Priority: P1)

Como dueño de restaurante (`owner`) o Tenant Master (`super_admin`), necesito consultar el catálogo maestro de permisos clasificados en visibilidad (`view`) y acción (`action`), así como las plantillas de roles preexistentes (`waiter`, `cook`, `cashier`, `manager`), para usarlas como punto de partida al crear roles.

### User Story 2 - Creación y Personalización de Roles desde Plantillas (Priority: P1)

Como dueño de restaurante (`owner`) o Tenant Master (`super_admin`), necesito crear un rol seleccionando una plantilla existente (conservando su nombre por defecto o asignando un nombre nuevo personalizado) y eligiendo qué permisos de visibilidad y acción habilito o deshabilito, así como editar o eliminar roles personalizados de mi restaurante (o del restaurante indicado vía `tenantId` en el caso de `super_admin`).

### User Story 3 - Gestión Global de Plantillas por Tenant Master y Asignación a Staff (Priority: P1)

Como Tenant Master (`super_admin`), necesito crear o actualizar plantillas globales de roles para toda la plataforma, y tanto `owner` como `super_admin` necesitan asignar roles personalizados a colaboradores (`GET`/`PUT /api/v1/admin/staff/{user_id}/roles`) haciendo que sus permisos efectivos se emitan en el JWT y sean evaluados dinámicamente por OPA.

---

## Requirements (EARS)

* **FR-001 (Ubiquitous):** El sistema DEBERÁ exponer `GET /api/v1/admin/permissions` con permisos clasificados por categoría (`view` para qué puede ver y `action` para qué puede hacer).
* **FR-002 (Ubiquitous):** El sistema DEBERÁ persistir roles y plantillas (`TenantId == null` y `IsTemplate == true` para plantillas globales; `TenantId != null` para roles de restaurante) en PostgreSQL.
* **FR-003 (Event-Driven):** CUANDO un `owner` o `super_admin` cree un rol (`POST /api/v1/admin/roles`) indicando `templateId` o `templateKey`, el sistema DEBERÁ inicializar el rol desde la plantilla usando `name` si se provee o el nombre de la plantilla si se omite, y aplicar `permissions` si se especifican o los permisos por defecto de la plantilla.
* **FR-004 (Unwanted Behavior):** SI se intenta eliminar o despojar de `manage_roles` a un rol protegido del sistema (`owner`, `super_admin`), o eliminar un rol que tiene colaboradores asignados, ENTONCES el sistema DEBERÁ rechazar la operación con `409 Conflict` (`InvalidOperationException`).
* **FR-005 (Event-Driven):** CUANDO un `super_admin` gestione roles (`GET`/`POST`/`PATCH`/`DELETE /api/v1/admin/roles`) pasando `tenantId`, el sistema DEBERÁ operar sobre el tenant indicado; y CUANDO gestione plantillas globales (`POST`/`PATCH /api/v1/admin/role-templates`), el sistema DEBERÁ exigir rol `super_admin`.
* **FR-006 (Event-Driven):** CUANDO un usuario autenticado inicie sesión, el sistema DEBERÁ resolver sus permisos efectivos desde sus roles asignados en base de datos, incluirlos como claims `permission` en el JWT y permitir su evaluación dinámica en `authz.rego` (`input.action in input.user.permissions`).
