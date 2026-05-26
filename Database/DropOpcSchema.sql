-- 1. Drop foreign key tables first (due to dependencies)
IF OBJECT_ID('opc.opc_command_queue', 'U') IS NOT NULL
    DROP TABLE opc.opc_command_queue;
GO

IF OBJECT_ID('opc.opc_user_commands', 'U') IS NOT NULL
    DROP TABLE opc.opc_user_commands;
GO

IF OBJECT_ID('opc.opc_event_queue', 'U') IS NOT NULL
    DROP TABLE opc.opc_event_queue;
GO

IF OBJECT_ID('opc.opc_tag_cache', 'U') IS NOT NULL
    DROP TABLE opc.opc_tag_cache;
GO

IF OBJECT_ID('opc.opc_tag_mappings', 'U') IS NOT NULL
    DROP TABLE opc.opc_tag_mappings;
GO

-- 2. Drop primary key master table
IF OBJECT_ID('opc.opc_devices', 'U') IS NOT NULL
    DROP TABLE opc.opc_devices;
GO

-- 3. Drop the schema
IF EXISTS (SELECT * FROM sys.schemas WHERE name = 'opc')
BEGIN
    EXEC('DROP SCHEMA opc')
END
GO
