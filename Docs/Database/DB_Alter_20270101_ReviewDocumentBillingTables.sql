-- CZ-218 job report review, CZ-297 document upload, CZ-427 credit notes and invoice versions. SQL Server.
-- New tables and indexes only: nothing existing is altered, dropped or backfilled. Safe to re-run.
-- Run this BEFORE deploying the code that maps these tables, or invoice and job report screens fail.
-- To remove (loses what was recorded in them): DROP TABLE tblJobReportReview, tblTechnicianDocumentFile, tblCreditNote, tblInvoiceVersion;

IF OBJECT_ID('dbo.tblJobReportReview', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.tblJobReportReview
    (
        JobReportReviewId BIGINT IDENTITY(1,1) NOT NULL,
        JobReportId BIGINT NOT NULL,
        PreviousStatus INT NOT NULL,
        ReviewStatus INT NOT NULL,
        Reason NVARCHAR(512) NOT NULL,
        ReviewedByUserId BIGINT NULL,
        ReviewedOnUtc DATETIME2 NOT NULL,
        CompanyId       INT NOT NULL CONSTRAINT DF_tblJobReportReview_CompanyId DEFAULT (1),
        SiteId          INT NOT NULL CONSTRAINT DF_tblJobReportReview_SiteId DEFAULT (1),
        BranchId        INT NOT NULL CONSTRAINT DF_tblJobReportReview_BranchId DEFAULT (1),
        DepartmentId    INT NULL,
        Tag             NVARCHAR(64) NULL,
        Comments        NVARCHAR(512) NULL,
        DisplayOnWeb    BIT NOT NULL CONSTRAINT DF_tblJobReportReview_DisplayOnWeb DEFAULT (1),
        IsPublished     BIT NOT NULL CONSTRAINT DF_tblJobReportReview_IsPublished DEFAULT (1),
        DatePublished   DATETIME2 NULL,
        PublishedBy     NVARCHAR(128) NULL,
        SortOrder       INT NOT NULL CONSTRAINT DF_tblJobReportReview_SortOrder DEFAULT (0),
        IPAddress       NVARCHAR(64) NOT NULL CONSTRAINT DF_tblJobReportReview_IPAddress DEFAULT ('127.0.0.1'),
        CreatedBy       NVARCHAR(128) NOT NULL CONSTRAINT DF_tblJobReportReview_CreatedBy DEFAULT ('System'),
        DateCreated     DATETIME2 NOT NULL CONSTRAINT DF_tblJobReportReview_DateCreated DEFAULT (GETUTCDATE()),
        UpdatedBy       NVARCHAR(128) NULL,
        LastUpdated     DATETIME2 NULL,
        DeletedBy       NVARCHAR(128) NULL,
        DateDeleted     DATETIME2 NULL,
        IsDeleted       BIT NOT NULL CONSTRAINT DF_tblJobReportReview_IsDeleted DEFAULT (0),
        CONSTRAINT PK_tblJobReportReview_JobReportReviewId PRIMARY KEY (JobReportReviewId),
        CONSTRAINT FK_tblJobReportReview_JobReportId_tblJobReport_JobReportId FOREIGN KEY (JobReportId) REFERENCES dbo.tblJobReport (JobReportId)
    );
    CREATE INDEX IDX_tblJobReportReview_JobReportId_ReviewedOnUtc ON dbo.tblJobReportReview (JobReportId, ReviewedOnUtc);
END;

IF OBJECT_ID('dbo.tblTechnicianDocumentFile', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.tblTechnicianDocumentFile
    (
        TechnicianDocumentFileId BIGINT IDENTITY(1,1) NOT NULL,
        TechnicianDocumentId BIGINT NOT NULL,
        FileName NVARCHAR(256) NOT NULL,
        ContentType NVARCHAR(64) NOT NULL,
        FileSizeBytes INT NOT NULL,
        FileContent VARBINARY(MAX) NOT NULL,
        CompanyId       INT NOT NULL CONSTRAINT DF_tblTechnicianDocumentFile_CompanyId DEFAULT (1),
        SiteId          INT NOT NULL CONSTRAINT DF_tblTechnicianDocumentFile_SiteId DEFAULT (1),
        BranchId        INT NOT NULL CONSTRAINT DF_tblTechnicianDocumentFile_BranchId DEFAULT (1),
        DepartmentId    INT NULL,
        Tag             NVARCHAR(64) NULL,
        Comments        NVARCHAR(512) NULL,
        DisplayOnWeb    BIT NOT NULL CONSTRAINT DF_tblTechnicianDocumentFile_DisplayOnWeb DEFAULT (1),
        IsPublished     BIT NOT NULL CONSTRAINT DF_tblTechnicianDocumentFile_IsPublished DEFAULT (1),
        DatePublished   DATETIME2 NULL,
        PublishedBy     NVARCHAR(128) NULL,
        SortOrder       INT NOT NULL CONSTRAINT DF_tblTechnicianDocumentFile_SortOrder DEFAULT (0),
        IPAddress       NVARCHAR(64) NOT NULL CONSTRAINT DF_tblTechnicianDocumentFile_IPAddress DEFAULT ('127.0.0.1'),
        CreatedBy       NVARCHAR(128) NOT NULL CONSTRAINT DF_tblTechnicianDocumentFile_CreatedBy DEFAULT ('System'),
        DateCreated     DATETIME2 NOT NULL CONSTRAINT DF_tblTechnicianDocumentFile_DateCreated DEFAULT (GETUTCDATE()),
        UpdatedBy       NVARCHAR(128) NULL,
        LastUpdated     DATETIME2 NULL,
        DeletedBy       NVARCHAR(128) NULL,
        DateDeleted     DATETIME2 NULL,
        IsDeleted       BIT NOT NULL CONSTRAINT DF_tblTechnicianDocumentFile_IsDeleted DEFAULT (0),
        CONSTRAINT PK_tblTechnicianDocumentFile_TechnicianDocumentFileId PRIMARY KEY (TechnicianDocumentFileId),
        CONSTRAINT FK_tblTechnicianDocumentFile_TechnicianDocumentId_tblTechnicianDocument_TechnicianDocumentId FOREIGN KEY (TechnicianDocumentId) REFERENCES dbo.tblTechnicianDocument (TechnicianDocumentId)
    );
    CREATE INDEX IDX_tblTechnicianDocumentFile_TechnicianDocumentId ON dbo.tblTechnicianDocumentFile (TechnicianDocumentId);
END;

IF OBJECT_ID('dbo.tblCreditNote', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.tblCreditNote
    (
        CreditNoteId BIGINT IDENTITY(1,1) NOT NULL,
        CreditNoteNumber NVARCHAR(64) NOT NULL,
        InvoiceHeaderId BIGINT NOT NULL,
        TaxableAmount DECIMAL(18,2) NOT NULL,
        TaxAmount DECIMAL(18,2) NOT NULL,
        TotalAmount DECIMAL(18,2) NOT NULL,
        Reason NVARCHAR(256) NOT NULL,
        IssuedByUserId BIGINT NULL,
        IssuedOnUtc DATETIME2 NOT NULL,
        CompanyId       INT NOT NULL CONSTRAINT DF_tblCreditNote_CompanyId DEFAULT (1),
        SiteId          INT NOT NULL CONSTRAINT DF_tblCreditNote_SiteId DEFAULT (1),
        BranchId        INT NOT NULL CONSTRAINT DF_tblCreditNote_BranchId DEFAULT (1),
        DepartmentId    INT NULL,
        Tag             NVARCHAR(64) NULL,
        Comments        NVARCHAR(512) NULL,
        DisplayOnWeb    BIT NOT NULL CONSTRAINT DF_tblCreditNote_DisplayOnWeb DEFAULT (1),
        IsPublished     BIT NOT NULL CONSTRAINT DF_tblCreditNote_IsPublished DEFAULT (1),
        DatePublished   DATETIME2 NULL,
        PublishedBy     NVARCHAR(128) NULL,
        SortOrder       INT NOT NULL CONSTRAINT DF_tblCreditNote_SortOrder DEFAULT (0),
        IPAddress       NVARCHAR(64) NOT NULL CONSTRAINT DF_tblCreditNote_IPAddress DEFAULT ('127.0.0.1'),
        CreatedBy       NVARCHAR(128) NOT NULL CONSTRAINT DF_tblCreditNote_CreatedBy DEFAULT ('System'),
        DateCreated     DATETIME2 NOT NULL CONSTRAINT DF_tblCreditNote_DateCreated DEFAULT (GETUTCDATE()),
        UpdatedBy       NVARCHAR(128) NULL,
        LastUpdated     DATETIME2 NULL,
        DeletedBy       NVARCHAR(128) NULL,
        DateDeleted     DATETIME2 NULL,
        IsDeleted       BIT NOT NULL CONSTRAINT DF_tblCreditNote_IsDeleted DEFAULT (0),
        CONSTRAINT PK_tblCreditNote_CreditNoteId PRIMARY KEY (CreditNoteId),
        CONSTRAINT FK_tblCreditNote_InvoiceHeaderId_tblInvoiceHeader_InvoiceHeaderId FOREIGN KEY (InvoiceHeaderId) REFERENCES dbo.tblInvoiceHeader (InvoiceHeaderId)
    );
    CREATE UNIQUE INDEX UK_tblCreditNote_CreditNoteNumber ON dbo.tblCreditNote (CreditNoteNumber);
    CREATE INDEX IDX_tblCreditNote_InvoiceHeaderId ON dbo.tblCreditNote (InvoiceHeaderId);
END;

IF OBJECT_ID('dbo.tblInvoiceVersion', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.tblInvoiceVersion
    (
        InvoiceVersionId BIGINT IDENTITY(1,1) NOT NULL,
        InvoiceHeaderId BIGINT NOT NULL,
        VersionNumber INT NOT NULL,
        ChangeType INT NOT NULL,
        Reason NVARCHAR(256) NOT NULL,
        PreviousGrandTotalAmount DECIMAL(18,2) NOT NULL,
        NewGrandTotalAmount DECIMAL(18,2) NOT NULL,
        SnapshotJson NVARCHAR(MAX) NOT NULL,
        ChangedByUserId BIGINT NULL,
        ChangedOnUtc DATETIME2 NOT NULL,
        CompanyId       INT NOT NULL CONSTRAINT DF_tblInvoiceVersion_CompanyId DEFAULT (1),
        SiteId          INT NOT NULL CONSTRAINT DF_tblInvoiceVersion_SiteId DEFAULT (1),
        BranchId        INT NOT NULL CONSTRAINT DF_tblInvoiceVersion_BranchId DEFAULT (1),
        DepartmentId    INT NULL,
        Tag             NVARCHAR(64) NULL,
        Comments        NVARCHAR(512) NULL,
        DisplayOnWeb    BIT NOT NULL CONSTRAINT DF_tblInvoiceVersion_DisplayOnWeb DEFAULT (1),
        IsPublished     BIT NOT NULL CONSTRAINT DF_tblInvoiceVersion_IsPublished DEFAULT (1),
        DatePublished   DATETIME2 NULL,
        PublishedBy     NVARCHAR(128) NULL,
        SortOrder       INT NOT NULL CONSTRAINT DF_tblInvoiceVersion_SortOrder DEFAULT (0),
        IPAddress       NVARCHAR(64) NOT NULL CONSTRAINT DF_tblInvoiceVersion_IPAddress DEFAULT ('127.0.0.1'),
        CreatedBy       NVARCHAR(128) NOT NULL CONSTRAINT DF_tblInvoiceVersion_CreatedBy DEFAULT ('System'),
        DateCreated     DATETIME2 NOT NULL CONSTRAINT DF_tblInvoiceVersion_DateCreated DEFAULT (GETUTCDATE()),
        UpdatedBy       NVARCHAR(128) NULL,
        LastUpdated     DATETIME2 NULL,
        DeletedBy       NVARCHAR(128) NULL,
        DateDeleted     DATETIME2 NULL,
        IsDeleted       BIT NOT NULL CONSTRAINT DF_tblInvoiceVersion_IsDeleted DEFAULT (0),
        CONSTRAINT PK_tblInvoiceVersion_InvoiceVersionId PRIMARY KEY (InvoiceVersionId),
        CONSTRAINT FK_tblInvoiceVersion_InvoiceHeaderId_tblInvoiceHeader_InvoiceHeaderId FOREIGN KEY (InvoiceHeaderId) REFERENCES dbo.tblInvoiceHeader (InvoiceHeaderId)
    );
    CREATE UNIQUE INDEX UK_tblInvoiceVersion_InvoiceHeaderId_VersionNumber ON dbo.tblInvoiceVersion (InvoiceHeaderId, VersionNumber);
END;

