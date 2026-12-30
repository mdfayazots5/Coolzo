-- SQL Server form of Docs/Postgres/23_add_user_branch.sql. Run before deploying the mapping.
IF COL_LENGTH('dbo.tblUser', 'BranchId') IS NULL
BEGIN
    ALTER TABLE dbo.tblUser ADD BranchId INT NOT NULL CONSTRAINT DF_tblUser_BranchId DEFAULT (1);
END
