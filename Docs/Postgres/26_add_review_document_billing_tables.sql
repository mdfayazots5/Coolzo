-- CZ-218 job report review, CZ-297 document upload, CZ-427 credit notes and invoice versions. PostgreSQL.
-- New tables and indexes only: nothing existing is altered, dropped or backfilled. Safe to re-run.
-- Run this BEFORE deploying the code that maps these tables, or invoice and job report screens fail.
-- To remove (loses what was recorded in them): DROP TABLE public."tblJobReportReview", public."tblTechnicianDocumentFile", public."tblCreditNote", public."tblInvoiceVersion";

BEGIN;

CREATE TABLE IF NOT EXISTS public."tblJobReportReview" (
  "JobReportReviewId" BIGINT GENERATED ALWAYS AS IDENTITY NOT NULL,
  "JobReportId" BIGINT NOT NULL,
  "PreviousStatus" INTEGER NOT NULL,
  "ReviewStatus" INTEGER NOT NULL,
  "Reason" VARCHAR(512) NOT NULL,
  "ReviewedByUserId" BIGINT,
  "ReviewedOnUtc" TIMESTAMPTZ NOT NULL,
  "CompanyId" INTEGER DEFAULT 1 NOT NULL,
  "SiteId" INTEGER DEFAULT 1 NOT NULL,
  "BranchId" INTEGER DEFAULT 1 NOT NULL,
  "DepartmentId" INTEGER,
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
  CONSTRAINT "PK_tblJobReportReview_JobReportReviewId" PRIMARY KEY ("JobReportReviewId"),
  CONSTRAINT "FK_tblJobReportReview_JobReportId_tblJobReport_JobReportId" FOREIGN KEY ("JobReportId") REFERENCES public."tblJobReport" ("JobReportId")
);
CREATE INDEX IF NOT EXISTS "IDX_tblJobReportReview_JobReportId_ReviewedOnUtc" ON public."tblJobReportReview" ("JobReportId", "ReviewedOnUtc");

CREATE TABLE IF NOT EXISTS public."tblTechnicianDocumentFile" (
  "TechnicianDocumentFileId" BIGINT GENERATED ALWAYS AS IDENTITY NOT NULL,
  "TechnicianDocumentId" BIGINT NOT NULL,
  "FileName" VARCHAR(256) NOT NULL,
  "ContentType" VARCHAR(64) NOT NULL,
  "FileSizeBytes" INTEGER NOT NULL,
  "FileContent" BYTEA NOT NULL,
  "CompanyId" INTEGER DEFAULT 1 NOT NULL,
  "SiteId" INTEGER DEFAULT 1 NOT NULL,
  "BranchId" INTEGER DEFAULT 1 NOT NULL,
  "DepartmentId" INTEGER,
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
  CONSTRAINT "PK_tblTechnicianDocumentFile_TechnicianDocumentFileId" PRIMARY KEY ("TechnicianDocumentFileId"),
  CONSTRAINT "FK_tblTechnicianDocumentFile_TechnicianDocumentId_tblTechnician" FOREIGN KEY ("TechnicianDocumentId") REFERENCES public."tblTechnicianDocument" ("TechnicianDocumentId")
);
CREATE INDEX IF NOT EXISTS "IDX_tblTechnicianDocumentFile_TechnicianDocumentId" ON public."tblTechnicianDocumentFile" ("TechnicianDocumentId");

CREATE TABLE IF NOT EXISTS public."tblCreditNote" (
  "CreditNoteId" BIGINT GENERATED ALWAYS AS IDENTITY NOT NULL,
  "CreditNoteNumber" VARCHAR(64) NOT NULL,
  "InvoiceHeaderId" BIGINT NOT NULL,
  "TaxableAmount" NUMERIC(18,2) NOT NULL,
  "TaxAmount" NUMERIC(18,2) NOT NULL,
  "TotalAmount" NUMERIC(18,2) NOT NULL,
  "Reason" VARCHAR(256) NOT NULL,
  "IssuedByUserId" BIGINT,
  "IssuedOnUtc" TIMESTAMPTZ NOT NULL,
  "CompanyId" INTEGER DEFAULT 1 NOT NULL,
  "SiteId" INTEGER DEFAULT 1 NOT NULL,
  "BranchId" INTEGER DEFAULT 1 NOT NULL,
  "DepartmentId" INTEGER,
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
  CONSTRAINT "PK_tblCreditNote_CreditNoteId" PRIMARY KEY ("CreditNoteId"),
  CONSTRAINT "FK_tblCreditNote_InvoiceHeaderId_tblInvoiceHeader_InvoiceHeader" FOREIGN KEY ("InvoiceHeaderId") REFERENCES public."tblInvoiceHeader" ("InvoiceHeaderId")
);
CREATE UNIQUE INDEX IF NOT EXISTS "UK_tblCreditNote_CreditNoteNumber" ON public."tblCreditNote" ("CreditNoteNumber");
CREATE INDEX IF NOT EXISTS "IDX_tblCreditNote_InvoiceHeaderId" ON public."tblCreditNote" ("InvoiceHeaderId");

CREATE TABLE IF NOT EXISTS public."tblInvoiceVersion" (
  "InvoiceVersionId" BIGINT GENERATED ALWAYS AS IDENTITY NOT NULL,
  "InvoiceHeaderId" BIGINT NOT NULL,
  "VersionNumber" INTEGER NOT NULL,
  "ChangeType" INTEGER NOT NULL,
  "Reason" VARCHAR(256) NOT NULL,
  "PreviousGrandTotalAmount" NUMERIC(18,2) NOT NULL,
  "NewGrandTotalAmount" NUMERIC(18,2) NOT NULL,
  "SnapshotJson" TEXT NOT NULL,
  "ChangedByUserId" BIGINT,
  "ChangedOnUtc" TIMESTAMPTZ NOT NULL,
  "CompanyId" INTEGER DEFAULT 1 NOT NULL,
  "SiteId" INTEGER DEFAULT 1 NOT NULL,
  "BranchId" INTEGER DEFAULT 1 NOT NULL,
  "DepartmentId" INTEGER,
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
  CONSTRAINT "PK_tblInvoiceVersion_InvoiceVersionId" PRIMARY KEY ("InvoiceVersionId"),
  CONSTRAINT "FK_tblInvoiceVersion_InvoiceHeaderId_tblInvoiceHeader_InvoiceHe" FOREIGN KEY ("InvoiceHeaderId") REFERENCES public."tblInvoiceHeader" ("InvoiceHeaderId")
);
CREATE UNIQUE INDEX IF NOT EXISTS "UK_tblInvoiceVersion_InvoiceHeaderId_VersionNumber" ON public."tblInvoiceVersion" ("InvoiceHeaderId", "VersionNumber");

COMMIT;
