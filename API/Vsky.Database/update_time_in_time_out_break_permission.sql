/*
    Time In - Out breaks: Permission By. Safe to run more than once.

    dbo.TimeInTimeOutBreakDetail gets ApproverById: the employee the break was approved by / informed to,
    chosen in the Start Break dialog from the same list as the Movement Register's break (Permission By).
    It is NULL on breaks recorded before this change, and those rows stay as they are.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRANSACTION;

IF COL_LENGTH('dbo.TimeInTimeOutBreakDetail', 'ApproverById') IS NULL
    ALTER TABLE dbo.TimeInTimeOutBreakDetail ADD ApproverById nvarchar(450) NULL;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_TimeInTimeOutBreakDetail_Employee_ApproverById')
    EXEC sp_executesql N'
        ALTER TABLE dbo.TimeInTimeOutBreakDetail WITH CHECK
            ADD CONSTRAINT FK_TimeInTimeOutBreakDetail_Employee_ApproverById
            FOREIGN KEY (ApproverById) REFERENCES dbo.Employee (Id);';

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_TimeInTimeOutBreakDetail_ApproverById'
               AND object_id = OBJECT_ID('dbo.TimeInTimeOutBreakDetail'))
    EXEC sp_executesql N'
        CREATE NONCLUSTERED INDEX IX_TimeInTimeOutBreakDetail_ApproverById
            ON dbo.TimeInTimeOutBreakDetail (ApproverById);';

COMMIT TRANSACTION;

SELECT c.TABLE_NAME, c.COLUMN_NAME, c.DATA_TYPE, c.CHARACTER_MAXIMUM_LENGTH, c.IS_NULLABLE
FROM INFORMATION_SCHEMA.COLUMNS c
WHERE c.TABLE_NAME = 'TimeInTimeOutBreakDetail' AND c.COLUMN_NAME = 'ApproverById';
