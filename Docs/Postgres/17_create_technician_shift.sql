-- Weekly shift per technician. The code maps this table (TechnicianShiftConfiguration) but no script created it,
-- so /api/scheduling/board fails with 42P01. Creates a new empty table only. Safe to re-run.
-- Run on live on 2026-12-30; DepartmentId added on 2026-12-31.
BEGIN;

CREATE TABLE IF NOT EXISTS public."tblTechnicianShift" (
  "TechnicianShiftId" BIGINT GENERATED ALWAYS AS IDENTITY NOT NULL,
  "TechnicianId" BIGINT NOT NULL,
  "DayOfWeekNumber" INTEGER NOT NULL,
  "ShiftStartTimeLocal" TIME,
  "ShiftEndTimeLocal" TIME,
  "BreakStartTimeLocal" TIME,
  "BreakEndTimeLocal" TIME,
  "IsOffDuty" BOOLEAN DEFAULT FALSE NOT NULL,
  "CompanyId" INTEGER DEFAULT 1 NOT NULL,
  "SiteId" INTEGER DEFAULT 1 NOT NULL,
  "Tag" VARCHAR(64),
  "Comments" VARCHAR(512),
  "DisplayOnWeb" BOOLEAN DEFAULT TRUE NOT NULL,
  "IsPublished" BOOLEAN DEFAULT TRUE NOT NULL,
  "DatePublished" TIMESTAMPTZ,
  "PublishedBy" VARCHAR(128),
  "SortOrder" INTEGER DEFAULT 0 NOT NULL,
  "IPAddress" VARCHAR(64) DEFAULT '127.0.0.1' NOT NULL,
  "CreatedBy" VARCHAR(128) DEFAULT 'System' NOT NULL,
  "DateCreated" TIMESTAMPTZ DEFAULT NOW() NOT NULL,
  "UpdatedBy" VARCHAR(128),
  "LastUpdated" TIMESTAMPTZ,
  "DeletedBy" VARCHAR(128),
  "DateDeleted" TIMESTAMPTZ,
  "IsDeleted" BOOLEAN DEFAULT FALSE NOT NULL,
  "BranchId" INTEGER DEFAULT 1 NOT NULL,
  "DepartmentId" INTEGER,
  CONSTRAINT "PK_tblTechnicianShift_TechnicianShiftId" PRIMARY KEY ("TechnicianShiftId"),
  CONSTRAINT "FK_tblTechnicianShift_TechnicianId_tblTechnician_TechnicianId"
    FOREIGN KEY ("TechnicianId") REFERENCES public."tblTechnician" ("TechnicianId")
);

-- For a table made by the first version of this script.
ALTER TABLE public."tblTechnicianShift" ADD COLUMN IF NOT EXISTS "DepartmentId" INTEGER;

CREATE UNIQUE INDEX IF NOT EXISTS "UK_tblTechnicianShift_TechnicianId_DayOfWeekNumber"
  ON public."tblTechnicianShift" ("TechnicianId", "DayOfWeekNumber");

COMMIT;
