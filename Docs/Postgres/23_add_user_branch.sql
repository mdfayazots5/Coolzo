-- The branch chosen for a user was never stored: tblUser had no column for it.
-- Existing users get branch 1, the value the code already assumed. Safe to re-run.
-- Run this BEFORE deploying the code that maps the column, or sign-in fails.
BEGIN;

ALTER TABLE public."tblUser"
  ADD COLUMN IF NOT EXISTS "BranchId" INTEGER DEFAULT 1 NOT NULL;

COMMIT;
