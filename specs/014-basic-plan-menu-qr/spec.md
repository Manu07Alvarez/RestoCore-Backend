# Feature Specification: Generación de Código QR sin Mesa para Plan Básico y Standard

**Feature Branch**: `feature/014-basic-plan-menu-qr`  
**Created**: 2026-12-03  
**Status**: Approved  
**Input**: Requerimiento funcional para restringir la vinculación de códigos QR a mesas físicas en los planes `Basic` y `Standard`, permitiendo únicamente la generación de un QR general hacia el menú público con `tableId = null`.

---

## User Scenarios & Testing

### User Story 1 - Código QR General de Menú para Plan Básico / Standard (Priority: P1)

Como administrador de un restaurante con plan `Basic` o `Standard` (que no cuenta con módulo de mesas), necesito generar el código QR del menú sin especificar ninguna mesa (`tableId = null`), de modo que todos los códigos QR generados apunten directamente al menú público (`/r/{tenant_slug}`) sin parámetro `table_token`.

**Acceptance Scenarios**:

1. **Given** un tenant autenticado con `PlanTier` igual a `"Basic"` o `"Standard"`, **When** solicita `GET /api/v1/admin/qr?format=svg` (o `png`) sin `tableId` (`tableId == null`), **Then** el sistema genera el código QR con payload `{BaseUrl}/r/{tenant_slug}` sin `table_token` y retorna `200 OK`.
2. **Given** un tenant autenticado con `PlanTier` igual a `"Basic"` o `"Standard"`, **When** solicita `GET /api/v1/admin/qr?tableId={guid}` con un `tableId` no nulo o invoca `GET /api/v1/admin/tables/{id}/qr`, **Then** el sistema rechaza la operación con `403 Forbidden` (`ProblemDetails` RFC 7807) indicando que la vinculación de QR a mesas no está disponible en el plan actual.
3. **Given** un tenant autenticado con `PlanTier` igual a `"Pro"` o `"Enterprise"`, **When** solicita `GET /api/v1/admin/qr?tableId={guid}` o `GET /api/v1/admin/tables/{id}/qr`, **Then** el sistema genera el código QR vinculado a la mesa (`{BaseUrl}/r/{tenant_slug}?table_token={table.Token}`), o bien el QR general del menú si `tableId` es `null`.

---

## Requirements (EARS)

* **FR-001 (Ubiquitous):** El sistema DEBERÁ exponer el endpoint `GET /api/v1/admin/qr` aceptando `tableId` opcional (`Guid?`) y `format` (`svg` o `png`).
* **FR-002 (State-Driven):** MIENTRAS el tenant tenga `PlanTier` igual a `"Basic"` o `"Standard"` (insensible a mayúsculas), el sistema DEBERÁ permitir únicamente la generación de QR general (`/r/{tenant_slug}`) con `tableId = null`.
* **FR-003 (Unwanted Behavior):** SI un tenant con `PlanTier` igual a `"Basic"` o `"Standard"` intenta generar un QR con `tableId` no nulo o mediante `GET /api/v1/admin/tables/{id}/qr`, ENTONCES el sistema DEBERÁ rechazar la solicitud con `403 Forbidden` (`ProblemDetails`).
* **FR-004 (Event-Driven):** CUANDO un tenant con `PlanTier` igual a `"Pro"` o `"Enterprise"` solicite un QR con `tableId` válido perteneciente al tenant, el sistema DEBERÁ generar el QR con `{BaseUrl}/r/{tenant_slug}?table_token={table.Token}`.
