-- Script to clear all data in the opc schema tables
-- Deletes data in correct order of foreign key dependencies and resets identity seeds

-- 1. Clear dependent tables
IF OBJECT_ID('opc.opc_command_queue', 'U') IS NOT NULL
BEGIN
    DELETE FROM opc.opc_command_queue;
    DBCC CHECKIDENT ('opc.opc_command_queue', RESEED, 0);
    PRINT 'Cleared opc.opc_command_queue and reset identity seed.';
END
GO

IF OBJECT_ID('opc.opc_user_commands', 'U') IS NOT NULL
BEGIN
    DELETE FROM opc.opc_user_commands;
    DBCC CHECKIDENT ('opc.opc_user_commands', RESEED, 0);
    PRINT 'Cleared opc.opc_user_commands and reset identity seed.';
END
GO

-- IF OBJECT_ID('opc.opc_event_queue', 'U') IS NOT NULL
-- BEGIN
--     DELETE FROM opc.opc_event_queue;
--     DBCC CHECKIDENT ('opc.opc_event_queue', RESEED, 0);
--     PRINT 'Cleared opc.opc_event_queue and reset identity seed.';
-- END
-- GO

-- IF OBJECT_ID('opc.opc_tag_cache', 'U') IS NOT NULL
-- BEGIN
--     DELETE FROM opc.opc_tag_cache;
--     PRINT 'Cleared opc.opc_tag_cache.';
-- END
-- GO

-- 2. Clear master/config tables (commented out by default to preserve configuration)
IF OBJECT_ID('opc.opc_tag_mappings', 'U') IS NOT NULL
BEGIN
    DELETE FROM opc.opc_tag_mappings;
    DBCC CHECKIDENT ('opc.opc_tag_mappings', RESEED, 0);
    PRINT 'Cleared opc.opc_tag_mappings and reset identity seed.';
End
GO

-- IF OBJECT_ID('opc.opc_devices', 'U') IS NOT NULL
-- BEGIN
--     DELETE FROM opc.opc_devices;
--     PRINT 'Cleared opc.opc_devices.';
-- END
-- GO
