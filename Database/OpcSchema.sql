-- CREATE SCHEMA IF NOT EXISTS
IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = 'opc')
BEGIN
    EXEC('CREATE SCHEMA opc')
END
GO

-- 0. opc_devices Table (Master Table)
IF OBJECT_ID('opc.opc_devices', 'U') IS NULL
BEGIN
    CREATE TABLE opc.opc_devices (
        device_name NVARCHAR(100) NOT NULL,
        display_name NVARCHAR(255) NULL,
        ip_address NVARCHAR(50) NULL,
        is_online BIT NOT NULL DEFAULT 0,
        last_seen DATETIME NULL,
        device_type NVARCHAR(50) NULL,
        CONSTRAINT PK_opc_devices PRIMARY KEY (device_name)
    );
END
GO

-- 1. opc_tag_cache Table
IF OBJECT_ID('opc.opc_tag_cache', 'U') IS NULL
BEGIN
    CREATE TABLE opc.opc_tag_cache (
        tag NVARCHAR(255) NOT NULL,
        device_name NVARCHAR(100) NULL,
        value NVARCHAR(MAX) NULL,
        quality NVARCHAR(50) NULL,
        timestamp DATETIME NOT NULL,
        CONSTRAINT PK_opc_tag_cache PRIMARY KEY (tag),
        CONSTRAINT FK_opc_tag_cache_opc_devices FOREIGN KEY (device_name) REFERENCES opc.opc_devices (device_name)
    );
    CREATE INDEX IX_opc_tag_cache_device_name ON opc.opc_tag_cache (device_name);
END
GO

-- 2. opc_event_queue Table
IF OBJECT_ID('opc.opc_event_queue', 'U') IS NULL
BEGIN
    CREATE TABLE opc.opc_event_queue (
        event_id BIGINT IDENTITY(1,1) NOT NULL,
        tag NVARCHAR(255) NOT NULL,
        device_name NVARCHAR(100) NULL,
        value NVARCHAR(MAX) NULL,
        timestamp DATETIME NOT NULL,
        is_processed BIT NOT NULL DEFAULT 0,
        is_pending_confirm BIT NOT NULL DEFAULT 0,
        CONSTRAINT PK_opc_event_queue PRIMARY KEY (event_id),
        CONSTRAINT FK_opc_event_queue_opc_devices FOREIGN KEY (device_name) REFERENCES opc.opc_devices (device_name)
    );
    CREATE INDEX IX_opc_event_queue_is_processed ON opc.opc_event_queue (is_processed);
    CREATE INDEX IX_opc_event_queue_device_name ON opc.opc_event_queue (device_name);
END
GO

-- 3. opc_command_queue Table
IF OBJECT_ID('opc.opc_command_queue', 'U') IS NULL
BEGIN
    CREATE TABLE opc.opc_command_queue (
        command_id BIGINT IDENTITY(1,1) NOT NULL,
        tag NVARCHAR(255) NOT NULL,
        device_name NVARCHAR(100) NULL,
        value NVARCHAR(MAX) NULL,
        status NVARCHAR(50) NOT NULL DEFAULT 'Pending', -- 'Pending', 'Processing', 'Completed', 'Failed'
        created_timestamp DATETIME NOT NULL,
        processed_timestamp DATETIME NULL,
        error_message NVARCHAR(MAX) NULL,
        CONSTRAINT PK_opc_command_queue PRIMARY KEY (command_id),
        CONSTRAINT FK_opc_command_queue_opc_devices FOREIGN KEY (device_name) REFERENCES opc.opc_devices (device_name)
    );
    CREATE INDEX IX_opc_command_queue_status ON opc.opc_command_queue (status);
    CREATE INDEX IX_opc_command_queue_device_name ON opc.opc_command_queue (device_name);
END
GO

-- 4. opc_tag_mappings Table
IF OBJECT_ID('opc.opc_tag_mappings', 'U') IS NULL
BEGIN
    CREATE TABLE opc.opc_tag_mappings (
        mapping_id INT IDENTITY(1,1) NOT NULL,
        device_type NVARCHAR(50) NOT NULL,
        logical_key NVARCHAR(100) NOT NULL,
        tag_suffix NVARCHAR(255) NOT NULL,
        data_type NVARCHAR(50) NOT NULL DEFAULT 'String', -- 'Int16', 'Int32', 'Boolean', 'String', 'Float'
        CONSTRAINT PK_opc_tag_mappings PRIMARY KEY (mapping_id),
        CONSTRAINT UQ_device_type_logical_key UNIQUE (device_type, logical_key)
    );
    CREATE INDEX IX_opc_tag_mappings_device_type ON opc.opc_tag_mappings (device_type);
END
GO

-- 5. opc_user_commands Table
IF OBJECT_ID('opc.opc_user_commands', 'U') IS NULL
BEGIN
    CREATE TABLE opc.opc_user_commands (
        command_id BIGINT IDENTITY(1,1) NOT NULL,
        device_name NVARCHAR(100) NOT NULL,
        payload_json NVARCHAR(MAX) NOT NULL,
        status NVARCHAR(50) NOT NULL DEFAULT 'Pending', -- 'Pending', 'Processing', 'Completed', 'Failed'
        created_timestamp DATETIME NOT NULL DEFAULT GETDATE(),
        processed_timestamp DATETIME NULL,
        error_message NVARCHAR(MAX) NULL,
        CONSTRAINT PK_opc_user_commands PRIMARY KEY (command_id),
        CONSTRAINT FK_opc_user_commands_opc_devices FOREIGN KEY (device_name) REFERENCES opc.opc_devices (device_name)
    );
    CREATE INDEX IX_opc_user_commands_status ON opc.opc_user_commands (status);
END
GO
