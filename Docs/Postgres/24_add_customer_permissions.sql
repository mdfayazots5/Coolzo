-- CZ-205: customer records get their own permissions, so Admin and Customer Support can work
-- with customers without managing users. Safe to re-run.
-- Run this BEFORE deploying the code that asks for them, or even SuperAdmin loses the customer screens.
BEGIN;

INSERT INTO public."tblPermission" ("PermissionName", "DisplayName", "ModuleName", "ActionName", "CreatedBy")
SELECT v.name, v.display, 'Customer', v.action, 'CZ-205'
FROM (VALUES
        ('customer.read', 'View customers', 'read'),
        ('customer.manage', 'Add and edit customers', 'manage')
     ) AS v(name, display, action)
WHERE NOT EXISTS (SELECT 1 FROM public."tblPermission" p WHERE p."PermissionName" = v.name);

INSERT INTO public."tblRolePermission" ("RoleId", "PermissionId", "CreatedBy")
SELECT r."RoleId", p."PermissionId", 'CZ-205'
FROM public."tblRole" r
CROSS JOIN public."tblPermission" p
WHERE r."RoleName" IN ('SuperAdmin', 'Admin', 'CustomerSupportExecutive')
  AND p."PermissionName" IN ('customer.read', 'customer.manage')
  AND NOT r."IsDeleted"
  AND NOT EXISTS (
        SELECT 1 FROM public."tblRolePermission" rp
        WHERE rp."RoleId" = r."RoleId" AND rp."PermissionId" = p."PermissionId");

COMMIT;
